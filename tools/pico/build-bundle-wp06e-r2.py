#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""WP-06E-R2 验收审查包构建脚本（严格排除大型 GLB、APK、模拟器镜像、SDK、缓存与敏感信息）。"""
import hashlib
import json
import os
import re
import sys
import zipfile
from datetime import datetime

ROOT = r"E:\TokyoPlatformXR"
L = os.path.join(ROOT, "logs", "WP-06E-R2")
E = os.path.join(L, "editor")
G7 = os.path.join(L, "editor-gui7")
OUT_ZIP = os.path.join(ROOT, "reports", "WP-06E-R2-review-bundle.zip")
OUT_SHA = OUT_ZIP + ".sha256"
OUT_VERIFY = os.path.join(ROOT, "reports", "WP-06E-R2-review-bundle.verify.json")
ARC_ROOT = "WP-06E-R2-review-bundle"

SPEC = [
    # 01 报告与更新后的交接文档
    ("01-docs-reports", "STATUS.md", os.path.join(ROOT, "STATUS.md")),
    ("01-docs-reports", "AGENTS.md", os.path.join(ROOT, "AGENTS.md")),
    ("01-docs-reports", "reports/WP-06E-R2-report.md", os.path.join(ROOT, "reports", "WP-06E-R2-report.md")),
    # 02 启动脚本与诊断工具
    ("02-scripts", "tools/pico/start-emulator-nvidia.ps1", os.path.join(ROOT, "tools", "pico", "start-emulator-nvidia.ps1")),
    ("02-scripts", "tools/pico/start-editor-nvidia.ps1", os.path.join(ROOT, "tools", "pico", "start-editor-nvidia.ps1")),
    ("02-scripts", "tools/pico/start-emulator-amd.ps1", os.path.join(ROOT, "tools", "pico", "start-emulator-amd.ps1")),
    ("02-scripts", "tools/pico/start-editor-amd.ps1", os.path.join(ROOT, "tools", "pico", "start-editor-amd.ps1")),
    ("02-scripts", "tools/pico/probe-editor-mcp.py", os.path.join(ROOT, "tools", "pico", "probe-editor-mcp.py")),
    ("02-scripts", "tools/pico/build-bundle-wp06e-r2.py", os.path.join(ROOT, "tools", "pico", "build-bundle-wp06e-r2.py")),
    # 03 环境与 GPU/驱动证据
    ("03-env-gpu-evidence", "logs/environment-snapshot.json", os.path.join(L, "environment-snapshot.json")),
    ("03-env-gpu-evidence", "logs/vulkan-loader-debug.txt", os.path.join(ROOT, "logs", "vulkan-loader-debug.txt")),
    # 04 模拟器日志与指标
    ("04-emulator-logs", "logs/logcat-nvidia-full-run.txt", os.path.join(L, "logcat-nvidia-full-run.txt")),
    ("04-emulator-logs", "logs/logcat-home-nvidia.txt", os.path.join(L, "logcat-home-nvidia.txt")),
    ("04-emulator-logs", "logs/logcat-loading-phase.txt", os.path.join(L, "logcat-loading-phase.txt")),
    ("04-emulator-logs", "logs/logcat-app-nvidia.txt", os.path.join(L, "logcat-app-nvidia.txt")),
    ("04-emulator-logs", "logs/surfaceflinger-errors.txt", os.path.join(L, "surfaceflinger-errors.txt")),
    ("04-emulator-logs", "logs/switch-results-nvidia.json", os.path.join(L, "switch-results-nvidia.json")),
    # 05 NVIDIA / AMD 对照截图（真实 Guest 合成帧与宿主窗口）
    ("05-screenshots", "screenshots/01-home-nvidia.png", os.path.join(L, "screenshots", "01-home-nvidia.png")),
    ("05-screenshots", "screenshots/02-app-2026-nvidia.png", os.path.join(L, "screenshots", "02-app-2026-nvidia.png")),
    ("05-screenshots", "screenshots/03-host-window-printwindow.png", os.path.join(L, "screenshots", "03-host-window-printwindow.png")),
    ("05-screenshots", "screenshots/05-app-2126-nvidia-panel.png", os.path.join(L, "screenshots", "05-app-2126-nvidia-panel.png")),
    ("05-screenshots", "screenshots/06-app-2126-nvidia-clean.png", os.path.join(L, "screenshots", "06-app-2126-nvidia-clean.png")),
    ("05-screenshots", "screenshots/08-final-stable-2026-panel.png", os.path.join(L, "screenshots", "08-final-stable-2026-panel.png")),
    ("05-screenshots", "screenshots/11-amd-2026.png", os.path.join(L, "screenshots", "11-amd-2026.png")),
    ("05-screenshots", "screenshots/12-amd-2126.png", os.path.join(L, "screenshots", "12-amd-2126.png")),
    ("05-screenshots", "screenshots/13-app-loading-25s.png", os.path.join(L, "screenshots", "13-app-loading-25s.png")),
    ("05-screenshots", "screenshots/14-app-loading-55s.png", os.path.join(L, "screenshots", "14-app-loading-55s.png")),
    ("05-screenshots", "screenshots/15-app-loaded-after-loading.png", os.path.join(L, "screenshots", "15-app-loaded-after-loading.png")),
    # 06 Spatial Editor NVIDIA 证据
    ("06-spatial-editor", "editor-gui7/mcp-probe-result.json", os.path.join(G7, "mcp-probe-result.json")),
    ("06-spatial-editor", "editor-gui7/tools-list.json", os.path.join(G7, "tools-list.json")),
    ("06-spatial-editor", "editor-gui7/mcp-actions-result.json", os.path.join(G7, "mcp-actions-result.json")),
    ("06-spatial-editor", "editor-gui7/editor-viewport-nvidia.png", os.path.join(G7, "editor-viewport-nvidia.png")),
    ("06-spatial-editor", "editor-gui7/editor-window-printwindow.png", os.path.join(G7, "editor-window-printwindow.png")),
    ("06-spatial-editor", "editor-headless/mcp-probe-result.json", os.path.join(E, "mcp-probe-result.json")),
]

# 可选：编辑器会话日志仅保留小体积的 MCP 日志与日志头，避免整包膨胀
OPTIONAL = [
    ("06-spatial-editor", "editor-gui7/editor-mcp.log", os.path.join(G7, "editor-mcp.log")),
    ("06-spatial-editor", "editor-gui7/editor-engine-log.head", "*HEAD*"),
    ("06-spatial-editor", "nvidia-second-run-emulator.log", "*SECOND*"),
]

SECRET_PATTERNS = [
    re.compile(r"(?i)operationToken\s*[:=]\s*[\"']?[A-Za-z0-9\-_.]{8,}"),
    re.compile(r"(?i)api[_-]?key\s*[:=]\s*[\"']?[A-Za-z0-9\-_]{8,}"),
    re.compile(r"(?i)bearer\s+[A-Za-z0-9\-._~+/]{16,}"),
    re.compile(r"-----BEGIN [A-Z ]*PRIVATE KEY-----"),
]
TEXT_EXT = {".md", ".json", ".py", ".ps1", ".kt", ".kts", ".toml", ".xml", ".log", ".txt"}


def sha256_file(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def first_match(pattern):
    import glob
    hits = glob.glob(pattern)
    return hits[0] if hits else None


def main():
    spec = list(SPEC)
    # 解析可选条目中的通配符
    sec_run = first_match(os.path.join(L, "nvidia-second-run", "emulator-nvidia-*.log"))
    ed_mcp = first_match(os.path.join(G7, "*.mcp.log"))
    ed_head = first_match(os.path.join(G7, "*.log.head"))
    if ed_mcp:
        spec.append(("06-spatial-editor", "editor-gui7/editor-mcp.log", ed_mcp))
    if ed_head:
        spec.append(("06-spatial-editor", "editor-gui7/editor-engine-log.head", ed_head))
    if sec_run:
        spec.append(("04-emulator-logs", "nvidia-second-run-emulator.log", sec_run))
    sec_meta = first_match(os.path.join(L, "nvidia-second-run", "emulator-nvidia-*.meta.json"))
    if sec_meta:
        spec.append(("03-env-gpu-evidence", "nvidia-second-run-emulator.meta.json", sec_meta))
    amd_log = first_match(os.path.join(L, "amd-comparison", "emulator-amd-*.log"))
    if amd_log:
        spec.append(("04-emulator-logs", "amd-comparison-emulator.log", amd_log))

    entries = []
    missing = []
    secret_hits = []
    text_scanned = 0

    for cat, arc, src in spec:
        if not src or not os.path.isfile(src):
            missing.append(src or arc)
            continue
        ext = os.path.splitext(arc)[1].lower()
        if ext in TEXT_EXT:
            text_scanned += 1
            with open(src, "r", encoding="utf-8", errors="replace") as f:
                txt = f.read()
            for pat in SECRET_PATTERNS:
                m = pat.search(txt)
                if m:
                    secret_hits.append({"path": arc, "match": m.group(0)[:40]})
                    break
        entries.append({
            "category": cat,
            "path": arc,
            "src": src,
            "sizeBytes": os.path.getsize(src),
            "sha256": sha256_file(src),
        })

    if secret_hits:
        print("SECRET HIT! Aborting:", secret_hits)
        return 2

    file_list_lines = ["# WP-06E-R2 验收包文件清单\n"]
    for e in entries:
        file_list_lines.append(f"- `{e['path']}` ({e['sizeBytes']} B) `sha256:{e['sha256']}`")

    manifest = {
        "bundle": "WP-06E-R2-review-bundle",
        "generatedAt": datetime.now().isoformat(timespec="seconds"),
        "fileCount": len(entries),
        "excluded": [
            "pico-spatial/app/build/outputs/apk/**/*.apk (502 MB 大型 APK)",
            "pico-spatial/app/src/main/assets/models/*.glb (大型 GLB)",
            "E:/XR-Dev/ (PICO SDK、模拟器镜像、Spatial Editor 二进制与 Gradle 缓存)",
            "Spatial Editor 引擎级大日志（仅保留 MCP 日志与日志头）",
            "账号凭据、Token 与 MCP auth_token",
        ],
        "files": [{k: v for k, v in e.items() if k != "src"} for e in entries],
    }

    with zipfile.ZipFile(OUT_ZIP, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as zf:
        for e in entries:
            zf.write(e["src"], f"{ARC_ROOT}/{e['path']}")
        zf.writestr(f"{ARC_ROOT}/FILE-LIST.md", "\n".join(file_list_lines) + "\n")
        zf.writestr(f"{ARC_ROOT}/MANIFEST.json", json.dumps(manifest, ensure_ascii=False, indent=2))

    with zipfile.ZipFile(OUT_ZIP, "r") as zf:
        bad = zf.testzip()
        zcount = len(zf.namelist())

    zsha = sha256_file(OUT_ZIP)
    zbytes = os.path.getsize(OUT_ZIP)
    with open(OUT_SHA, "w", encoding="utf-8") as f:
        f.write(f"{zsha}  WP-06E-R2-review-bundle.zip\n")

    verify = {
        "ok": (bad is None and len(missing) == 0 and len(secret_hits) == 0),
        "testzip": "OK" if bad is None else bad,
        "entriesInZip": zcount,
        "missing": missing,
        "textScanned": text_scanned,
        "secretHits": secret_hits,
        "zipPath": OUT_ZIP,
        "zipBytes": zbytes,
        "zipMB": round(zbytes / (1024 * 1024), 2),
        "zipSha256": zsha,
    }
    with open(OUT_VERIFY, "w", encoding="utf-8") as f:
        json.dump(verify, f, ensure_ascii=False, indent=2)
    print(json.dumps(verify, ensure_ascii=False, indent=2))
    return 0 if verify["ok"] else 1


if __name__ == "__main__":
    sys.exit(main())
