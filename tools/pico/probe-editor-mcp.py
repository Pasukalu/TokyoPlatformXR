#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
WP-06E-R2：以进程级 NVIDIA Vulkan ICD 启动 PICO Spatial Editor 6.3.8，
并通过 MCP stdio 协议验证 XBird-MCP 连接、列出工具、尝试导入小型 GLB 与视口截图。

用法：
  python probe-editor-mcp.py --gui --hold 300
  python probe-editor-mcp.py --headless

设计说明：
- 仅在本进程子环境内设置 VK_DRIVER_FILES/VK_ICD_FILENAMES，不改全局环境。
- pico-cli editor start 会把 XBird-MCP 以 stdio 方式暴露给本进程；
  这里实现最小 MCP 客户端（initialize / notifications/initialized / tools/list / tools/call）。
- 所有请求与响应均写入 --outdir 下的日志，工具清单写入 tools-list.json。
"""
import argparse
import json
import os
import re
import subprocess
import sys
import threading
import time

PICO_CLI = r"C:\Users\admin\AppData\Local\Programs\PicoCLI\pico-cli.cmd"
NV_ICD = r"C:\Windows\System32\DriverStore\FileRepository\nv_dispi.inf_amd64_feedb8c0271ca811\nv-vk64.json"
PROJECT = r"E:\TokyoPlatformXR\pico-spatial\editor-scene\TokyoPlatformXR.spatialproject"
SMALL_GLB = r"E:\TokyoPlatformXR\reports\WP-06B-1-probe\feature-test.glb"
OUTDIR = r"E:\TokyoPlatformXR\logs\WP-06E-R2\editor"


class McpStdio:
    def __init__(self, proc):
        self.proc = proc
        self.next_id = 1
        self.pending = {}
        self.responses = {}
        self.lock = threading.Lock()
        self.raw_lines = []
        self.tools = []
        self.stderr_lines = []
        self._stop = False
        self.reader = threading.Thread(target=self._read_stdout, daemon=True)
        self.reader.start()
        self.err_reader = threading.Thread(target=self._read_stderr, daemon=True)
        self.err_reader.start()

    def _read_stdout(self):
        for line in self.proc.stdout:
            line = line.rstrip("\n").rstrip("\r")
            if not line.strip():
                continue
            with self.lock:
                self.raw_lines.append(line)
            try:
                msg = json.loads(line)
            except Exception:
                continue
            if isinstance(msg, dict) and "id" in msg and ("result" in msg or "error" in msg):
                with self.lock:
                    self.responses[msg["id"]] = msg

    def _read_stderr(self):
        for line in self.proc.stderr:
            with self.lock:
                self.stderr_lines.append(line.rstrip())

    def send(self, payload):
        data = json.dumps(payload, ensure_ascii=False)
        self.proc.stdin.write(data + "\n")
        self.proc.stdin.flush()

    def request(self, method, params=None, timeout=120):
        with self.lock:
            rid = self.next_id
            self.next_id += 1
        payload = {"jsonrpc": "2.0", "id": rid, "method": method}
        if params is not None:
            payload["params"] = params
        self.send(payload)
        deadline = time.time() + timeout
        while time.time() < deadline:
            with self.lock:
                if rid in self.responses:
                    return self.responses.pop(rid)
            if self.proc.poll() is not None:
                return {"error": {"message": "editor process exited", "code": -1}}
            time.sleep(0.2)
        return {"error": {"message": "timeout waiting for %s" % method, "code": -2}}

    def notify(self, method, params=None):
        payload = {"jsonrpc": "2.0", "method": method}
        if params is not None:
            payload["params"] = params
        self.send(payload)


def log(msg):
    print("[probe] %s" % msg, flush=True)


def walk_json(obj, depth=0):
    """递归遍历 MCP 结果；对 content[].text 中内嵌的 JSON 字符串再次解析。"""
    if depth > 8:
        return
    if isinstance(obj, dict):
        yield obj
        for v in obj.values():
            yield from walk_json(v, depth + 1)
    elif isinstance(obj, list):
        for v in obj:
            yield from walk_json(v, depth + 1)
    elif isinstance(obj, str):
        s = obj.strip()
        if (s.startswith("{") and s.endswith("}")) or (s.startswith("[") and s.endswith("]")):
            try:
                yield from walk_json(json.loads(s), depth + 1)
            except Exception:
                pass


def find_asset_path(obj):
    """在 import_asset / get_import_status 结果中寻找可用于 add_asset_to_scene 的资源路径。"""
    keys = ("asset_path", "assetPath", "targetPath", "target_path",
            "project_path", "asset_project_path", "path")
    for d in walk_json(obj):
        for key in keys:
            v = d.get(key)
            if isinstance(v, str) and v.lower().endswith((".glb", ".gltf", ".usdz")):
                return v
    return None


def find_task_id(obj):
    for d in walk_json(obj):
        for key in ("taskId", "task_id"):
            v = d.get(key)
            if isinstance(v, str) and v:
                return v
    return None


def extract_state(obj):
    for d in walk_json(obj):
        v = d.get("state")
        if isinstance(v, str) and v:
            return v
    return None


def is_success(obj):
    """判定 tools/call 结果是否成功：无 errorCode/failureStage，且出现实体路径或 ok 状态。"""
    texts = []
    for d in walk_json(obj):
        if isinstance(d.get("state"), str) and d["state"].upper() == "FAILED":
            return False
        if d.get("errorCode"):
            return False
        if d.get("failureStage"):
            return False
        ep = d.get("entityPath") or d.get("entity_path")
        if isinstance(ep, str) and ep:
            texts.append("entity_path_ok")
        st = d.get("status")
        if isinstance(st, str) and st.lower() == "ok":
            texts.append("status_ok")
    return bool(texts)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--gui", action="store_true")
    ap.add_argument("--headless", action="store_true")
    ap.add_argument("--hold", type=int, default=0)
    ap.add_argument("--outdir", default=OUTDIR)
    ap.add_argument("--wait-timeout", type=int, default=120)
    ap.add_argument("--import-glb", default=SMALL_GLB)
    ap.add_argument("--add-asset", default=None,
                    help="工程内已存在的相对资产路径（如 Sources/Assets/feature-test.glb），跳过 import_asset")
    ap.add_argument("--actions", dest="actions", action="store_true", default=True)
    ap.add_argument("--no-actions", dest="actions", action="store_false")
    args = ap.parse_args()

    os.makedirs(args.outdir, exist_ok=True)
    logfile = os.path.join(args.outdir, "editor-mcp-probe.log")
    toolsfile = os.path.join(args.outdir, "tools-list.json")
    resultsfile = os.path.join(args.outdir, "mcp-probe-result.json")

    env = os.environ.copy()
    env["VK_DRIVER_FILES"] = NV_ICD
    env["VK_ICD_FILENAMES"] = NV_ICD

    mode = "--no-headless" if args.gui else "--headless"
    editor_log = os.path.join(args.outdir, "editor-nvidia-%s.log" % time.strftime("%Y%m%d-%H%M%S"))
    cmd = ["cmd", "/c", PICO_CLI, "editor", "start", "--project", PROJECT, mode,
           "--wait-timeout", str(args.wait_timeout), "--log-file", editor_log]
    log("launch: %s" % " ".join(cmd[:-1]))
    proc = subprocess.Popen(cmd, stdin=subprocess.PIPE, stdout=subprocess.PIPE,
                            stderr=subprocess.PIPE, text=True, encoding="utf-8",
                            errors="replace", bufsize=1, env=env)
    mcp = McpStdio(proc)

    result = {"ok": False, "editorPid": proc.pid, "mode": mode,
              "nvidiaIcd": NV_ICD, "editorLog": editor_log}

    try:
        init = mcp.request("initialize", {
            "protocolVersion": "2024-11-05",
            "capabilities": {},
            "clientInfo": {"name": "wp06e-r2-probe", "version": "1.0"}
        }, timeout=args.wait_timeout + 60)
        result["initialize"] = init
        si = (init.get("result") or {}).get("serverInfo") or {}
        log("MCP serverInfo: %s" % si)
        mcp.notify("notifications/initialized", {})

        tl = mcp.request("tools/list", {}, timeout=120)
        tools = ((tl.get("result") or {}).get("tools")) or []
        result["toolCount"] = len(tools)
        with open(toolsfile, "w", encoding="utf-8") as f:
            json.dump(tools, f, ensure_ascii=False, indent=1)
        log("tools count = %d" % len(tools))
        names = [t.get("name", "") for t in tools]
        imp_candidates = [n for n in names if any(k in n.lower() for k in ("import", "asset", "model", "glb", "add_node", "load"))]
        shot_candidates = [n for n in names if any(k in n.lower() for k in ("screenshot", "capture", "snapshot", "viewport", "preview", "render"))]
        log("import-like tools: %s" % imp_candidates[:20])
        log("shot-like tools: %s" % shot_candidates[:20])
        result["importCandidates"] = imp_candidates
        result["shotCandidates"] = shot_candidates

        result["ok"] = len(tools) > 0
        with open(resultsfile, "w", encoding="utf-8") as f:
            json.dump(result, f, ensure_ascii=False, indent=1)

        if args.actions:
            actions = {}

            def call(name, arguments, tag):
                log("call %s" % name)
                resp = mcp.request("tools/call", {"name": name, "arguments": arguments}, timeout=300)
                actions[tag] = resp
                log("  -> %s" % json.dumps(resp, ensure_ascii=False)[:700])
                return resp

            call("get_editor_capabilities", {}, "capabilities")
            def poll_task(task_id, label, timeout=90):
                """轮询异步编辑任务（官方工具为 get_async_task_status，完整 public task id）。"""
                cand = [task_id]
                last = None
                deadline = time.time() + timeout
                while time.time() < deadline:
                    for c in cand:
                        st = mcp.request("tools/call",
                                         {"name": "get_async_task_status", "arguments": {"task_id": c}},
                                         timeout=60)
                        state = extract_state(st)
                        if state is None:
                            st_text = json.dumps(st, ensure_ascii=False)
                            m = re.search(r'"stage"\s*:\s*"([A-Z_]+)"', st_text)
                            state = m.group(1) if m else None
                        log("  %s state=%s (task=%s)" % (label, state, c[:24]))
                        if state and state.upper() not in ("RUNNING", "PENDING", "QUEUED", "VALIDATING", "IMPORTING"):
                            return st, state
                        last = st
                    time.sleep(2)
                return last, None

            asset_path = None
            if args.add_asset:
                # 已手工放入工程 Sources/Assets 的本地 GLB：对多个候选路径逐一尝试 add_asset_to_scene
                abs_asset = os.path.join(os.path.dirname(PROJECT), *args.add_asset.replace("/", "\\").split("\\"))
                cand = [
                    args.add_asset,
                    abs_asset,
                    "file:///" + abs_asset.replace("\\", "/"),
                ]
                for i, p in enumerate(cand):
                    resp = call("add_asset_to_scene",
                                {"asset_path": p, "entity_name": "WP06E_R2_Probe"},
                                "add_asset_to_scene_try%d" % i)
                    if is_success(resp):
                        asset_path = p
                        break
                actions["assetPath"] = asset_path
                if asset_path:
                    add_resp = actions.get("add_asset_to_scene_try%d" % (len(cand) - 1)) or actions.get("add_asset_to_scene_try0")
                    tid = find_task_id(add_resp)
                    actions["addTaskId"] = tid
                    if tid:
                        st, terminal = poll_task(tid, "asset_scene_add", timeout=120)
                        actions["add_status_final"] = st
                        actions["addTerminalState"] = terminal
            else:
                import_url = args.import_glb
                if os.path.isabs(import_url) and "://" not in import_url:
                    import_url = "file:///" + import_url.replace("\\", "/")
                log("import url: %s" % import_url)
                imp = call("import_asset", {"url": import_url, "source": "local"}, "import_asset")
                # import_asset 为异步任务：轮询 get_import_status 直到终态
                task_id = find_task_id(imp)
                actions["importTaskId"] = task_id
                if task_id:
                    for _ in range(45):
                        st = mcp.request("tools/call",
                                         {"name": "get_async_task_status", "arguments": {"task_id": task_id}},
                                         timeout=120)
                        state = extract_state(st)
                        log("  import state=%s" % state)
                        if state and state.upper() not in ("RUNNING", "PENDING", "QUEUED", "VALIDATING", "IMPORTING"):
                            actions["import_status_final"] = st
                            imp = st
                            break
                        time.sleep(2)
                asset_path = find_asset_path(imp)
                actions["assetPath"] = asset_path
                if asset_path:
                    call("add_asset_to_scene",
                         {"asset_path": asset_path, "entity_name": "WP06E_R2_Probe"},
                         "add_asset_to_scene")
            call("get_scene_info", {"detail": "summary"}, "scene_info")
            shot_path = os.path.join(args.outdir, "editor-viewport-nvidia.png")
            call("get_viewport_screenshot",
                 {"capture_mode": "auto", "frame": "scene", "delivery": "local_path",
                  "path": shot_path, "delay_ms": 400},
                 "viewport_screenshot")
            shot2 = os.path.join(args.outdir, "editor-viewport-nvidia-selected.png")
            call("get_viewport_screenshot",
                 {"capture_mode": "auto", "frame": "selected", "delivery": "local_path",
                  "path": shot2, "delay_ms": 400},
                 "viewport_screenshot_selected")
            result["actions"] = actions
            with open(os.path.join(args.outdir, "mcp-actions-result.json"), "w", encoding="utf-8") as f:
                json.dump(actions, f, ensure_ascii=False, indent=1)

        if args.hold > 0:
            log("holding %ds (editor stays running for external window capture)" % args.hold)
            time.sleep(args.hold)
    finally:
        with open(logfile, "w", encoding="utf-8") as f:
            f.write("=== probe result ===\n")
            f.write(json.dumps(result, ensure_ascii=False, indent=1))
            f.write("\n\n=== raw MCP lines (%d) ===\n" % len(mcp.raw_lines))
            f.write("\n".join(mcp.raw_lines))
            f.write("\n\n=== stderr ===\n")
            f.write("\n".join(mcp.stderr_lines))
        try:
            proc.stdin.close()
        except Exception:
            pass
        time.sleep(2)
        if proc.poll() is None:
            proc.terminate()
        log("done; result ok=%s tools=%s" % (result.get("ok"), result.get("toolCount")))


if __name__ == "__main__":
    main()
