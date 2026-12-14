#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""WP-06E 验收资料打包脚本（只读采集，不修改任何原始产物）。

用法：
    python E:\\TokyoPlatformXR\\tools\\wp06e-kit\\build-bundle.py

输出：
    E:\\TokyoPlatformXR\\reports\\WP-06E-review-bundle.zip
    E:\\TokyoPlatformXR\\reports\\WP-06E-review-bundle.zip.sha256
    E:\\TokyoPlatformXR\\reports\\WP-06E-review-bundle.verify.json
"""
import hashlib
import json
import os
import re
import sys
import zipfile
from datetime import datetime

ROOT = "E:\\TokyoPlatformXR"
XRD = "E:\\XR-Dev"
OUT_ZIP = os.path.join(ROOT, "reports", "WP-06E-review-bundle.zip")
OUT_SHA = OUT_ZIP + ".sha256"
OUT_VERIFY = os.path.join(ROOT, "reports", "WP-06E-review-bundle.verify.json")
ARC_ROOT = "WP-06E-review-bundle"

# (分类, 包内相对路径, 源绝对路径, 说明)
SPEC = [
    # ---- 01 规范与设计文档 ----
    ("01-spec-and-docs", "AGENTS.md", os.path.join(ROOT, "AGENTS.md"), "修正后的开发规范（E:\\TokyoPlatformXR）"),
    ("01-spec-and-docs", "AGENTS.tokyo-platform.md", "E:\\Tokyo Platform\\AGENTS.md", "修正后的开发规范（E:\\Tokyo Platform）"),
    ("01-spec-and-docs", "docs/PRODUCT-SPEC.md", os.path.join(ROOT, "docs", "PRODUCT-SPEC.md"), "产品定位"),
    ("01-spec-and-docs", "docs/TECHNICAL-ARCHITECTURE.md", os.path.join(ROOT, "docs", "TECHNICAL-ARCHITECTURE.md"), "技术架构"),
    ("01-spec-and-docs", "docs/INTERACTION-SPEC.md", os.path.join(ROOT, "docs", "INTERACTION-SPEC.md"), "交互规范"),
    ("01-spec-and-docs", "docs/QUALITY-ACCEPTANCE.md", os.path.join(ROOT, "docs", "QUALITY-ACCEPTANCE.md"), "质量验收"),
    ("01-spec-and-docs", "docs/ROADMAP.md", os.path.join(ROOT, "docs", "ROADMAP.md"), "路线图"),
    ("01-spec-and-docs", "docs/ASSET-LICENSES.md", os.path.join(ROOT, "docs", "ASSET-LICENSES.md"), "资产许可"),
    ("01-spec-and-docs", "STATUS.md", os.path.join(ROOT, "STATUS.md"), "项目状态"),
    # ---- 02 报告 ----
    ("02-reports", "reports/WP-06E-migration-report.md", os.path.join(ROOT, "reports", "WP-06E-migration-report.md"), "C 盘开发环境迁移报告"),
    ("02-reports", "reports/WP-06E-emulator-report.md", os.path.join(ROOT, "reports", "WP-06E-emulator-report.md"), "PICO 模拟器恢复报告"),
    ("02-reports", "reports/WP-06E-handover.md", os.path.join(ROOT, "reports", "WP-06E-handover.md"), "迁移收尾与回归测试交接报告"),
    ("02-reports", "reports/WP-06E-gpu-diagnosis.md", os.path.join(ROOT, "reports", "WP-06E-gpu-diagnosis.md"), "图形驱动兼容性诊断与双程序验收报告"),
    # ---- 03 新增源码 ----
    ("03-tools-source", "tools/wp06e-kit/verify-copy.py", os.path.join(ROOT, "tools", "wp06e-kit", "verify-copy.py"), "迁移副本逐文件 SHA256 校验脚本"),
    # ---- 04 迁移统计与配置备份 ----
    ("04-migration-evidence", "XR-Dev/logs/verify-copy.json", os.path.join(XRD, "logs", "verify-copy.json"), "逐文件校验结果"),
    ("04-migration-evidence", "XR-Dev/logs/robocopy-summary.json", os.path.join(XRD, "logs", "robocopy-summary.json"), "robocopy 复制汇总"),
    ("04-migration-evidence", "XR-Dev/logs/robocopy-pico-sdk.log", os.path.join(XRD, "logs", "robocopy-pico-sdk.log"), "robocopy 日志"),
    ("04-migration-evidence", "XR-Dev/logs/robocopy-android.log", os.path.join(XRD, "logs", "robocopy-android.log"), "robocopy 日志"),
    ("04-migration-evidence", "XR-Dev/logs/robocopy-gradle.log", os.path.join(XRD, "logs", "robocopy-gradle.log"), "robocopy 日志"),
    ("04-migration-evidence", "XR-Dev/logs/robocopy-pico-home.log", os.path.join(XRD, "logs", "robocopy-pico-home.log"), "robocopy 日志"),
    ("04-migration-evidence", "XR-Dev/logs/robocopy-pico-cli-cache.log", os.path.join(XRD, "logs", "robocopy-pico-cli-cache.log"), "robocopy 日志"),
    ("04-migration-evidence", "XR-Dev/backup/env-before.json", os.path.join(XRD, "backup", "env-before.json"), "迁移前环境变量快照"),
    ("04-migration-evidence", "XR-Dev/backup/pico-config.json", os.path.join(XRD, "backup", "pico-config.json"), "迁移前 PICO CLI 配置"),
    ("04-migration-evidence", "XR-Dev/backup/pico-env.json", os.path.join(XRD, "backup", "pico-env.json"), "PICO CLI 环境描述（无令牌字段）"),
    ("04-migration-evidence", "XR-Dev/backup/project-local.properties", os.path.join(XRD, "backup", "project-local.properties"), "迁移前 local.properties"),
    ("04-migration-evidence", "XR-Dev/backup/project-gradle.properties", os.path.join(XRD, "backup", "project-gradle.properties"), "迁移前 gradle.properties"),
    ("04-migration-evidence", "pico-spatial/local.properties", os.path.join(ROOT, "pico-spatial", "local.properties"), "迁移后 local.properties（已指向 E 盘）"),
    ("04-migration-evidence", "pico-spatial/gradle.properties", os.path.join(ROOT, "pico-spatial", "gradle.properties"), "Gradle 配置"),
    # ---- 05 关键错误日志 ----
    ("05-error-logs", "logs/WP-06E/WER-Report-qemu.wer", os.path.join(ROOT, "logs", "WP-06E", "WER-Report-qemu.wer"), "Windows 错误报告原文"),
    ("05-error-logs", "logs/WP-06E/windows-eventlog-crashes.json", os.path.join(ROOT, "logs", "WP-06E", "windows-eventlog-crashes.json"), "应用程序事件日志中的崩溃记录"),
    ("05-error-logs", "logs/WP-06E/system-snapshot.json", os.path.join(ROOT, "logs", "WP-06E", "system-snapshot.json"), "崩溃时系统环境快照"),
    ("05-error-logs", "logs/WP-06E/manual-emulator.log", os.path.join(ROOT, "logs", "WP-06E", "manual-emulator.log"), "第 0 次：angle_indirect 首次运行（启动成功）"),
    ("05-error-logs", "logs/WP-06E/manual-emulator-swiftshader.log", os.path.join(ROOT, "logs", "WP-06E", "manual-emulator-swiftshader.log"), "错误方向：-gpu swiftshader_indirect"),
    ("05-error-logs", "logs/WP-06E/manual-emulator-host.log", os.path.join(ROOT, "logs", "WP-06E", "manual-emulator-host.log"), "错误方向：-gpu host（缺 lib64/vulkan）"),
    ("05-error-logs", "logs/WP-06E/run4-angle.log", os.path.join(ROOT, "logs", "WP-06E", "run4-angle.log"), "官方参数重跑（ADB 冲突已修）"),
    ("05-error-logs", "logs/WP-06E/run5-nolayers.log", os.path.join(ROOT, "logs", "WP-06E", "run5-nolayers.log"), "第 1 轮修复：禁用第三方 Vulkan 注入层"),
    ("05-error-logs", "logs/WP-06E/run6-swiftshader-icd.log", os.path.join(ROOT, "logs", "WP-06E", "run6-swiftshader-icd.log"), "第 2 轮修复：ANDROID_EMU_VK_ICD=swiftshader"),
    ("05-error-logs", "logs/WP-06E/qemu-emu-20261214-020654.log", os.path.join(ROOT, "logs", "WP-06E", "qemu-emu-20261214-020654.log"), "qemu 后端日志"),
    ("05-error-logs", "logs/WP-06E/qemu-emu-20261214-020939.log", os.path.join(ROOT, "logs", "WP-06E", "qemu-emu-20261214-020939.log"), "qemu 后端日志"),
    ("05-error-logs", "logs/WP-06E/qemu-emu-20261214-021108.log", os.path.join(ROOT, "logs", "WP-06E", "qemu-emu-20261214-021108.log"), "qemu 后端日志"),
    # ---- 06 低风险图形诊断与验收证据 ----
    ("06-gpu-diagnosis-evidence", "logs/WP-06E/diag-test1-emu-amd-vk.log", os.path.join(ROOT, "logs", "WP-06E", "diag-test1-emu-amd-vk.log"), "诊断测试 1：AMD Vulkan ICD 隔离启动 PICO Emulator 日志"),
    ("06-gpu-diagnosis-evidence", "logs/WP-06E/diag-test2-editor-amd-vk.log", os.path.join(ROOT, "logs", "WP-06E", "diag-test2-editor-amd-vk.log"), "诊断测试 2：AMD Vulkan ICD 隔离启动 Spatial Editor 日志"),
    ("06-gpu-diagnosis-evidence", "logs/WP-06E/diag-test2-editor-amd-vk.log.mcp.log", os.path.join(ROOT, "logs", "WP-06E", "diag-test2-editor-amd-vk.log.mcp.log"), "诊断测试 2：Spatial Editor MCP 启动日志"),
    ("06-gpu-diagnosis-evidence", "logs/WP-06E/apk-verify-wp03s.log", os.path.join(ROOT, "logs", "WP-06E", "apk-verify-wp03s.log"), "现有测试 APK 验收关键 logcat（WP03S_GLB 2026/2126 LOAD_OK 与时代切换）"),
    ("06-gpu-diagnosis-evidence", "logs/WP-06E/unity-regression.log", os.path.join(ROOT, "logs", "WP-06E", "unity-regression.log"), "迁移清理后 Unity/VRChat 批处理回归日志"),
    ("06-gpu-diagnosis-evidence", "logs/WP-06E/screenshots/emu-2026.png", os.path.join(ROOT, "logs", "WP-06E", "screenshots", "emu-2026.png"), "模拟器真实截图：Full Space 2026 样板渲染"),
    ("06-gpu-diagnosis-evidence", "logs/WP-06E/screenshots/emu-2126.png", os.path.join(ROOT, "logs", "WP-06E", "screenshots", "emu-2126.png"), "模拟器真实截图：Full Space 2126 切换后渲染"),
    ("06-gpu-diagnosis-evidence", "logs/WP-06E/screenshots/emu-resumed.png", os.path.join(ROOT, "logs", "WP-06E", "screenshots", "emu-resumed.png"), "模拟器真实截图：Full Space 返回主界面系统确认窗"),
]

EXCLUDED = [
    {"path": "E:\\XR-Dev\\PICO\\sdk\\6.3\\emulator\\system-images", "reason": "模拟器镜像（含虚拟磁盘），体积巨大"},
    {"path": "E:\\XR-Dev\\Android\\Sdk", "reason": "Android SDK 副本"},
    {"path": "E:\\XR-Dev\\gradle", "reason": "Gradle 缓存"},
    {"path": "E:\\XR-Dev\\pico-home\\avd", "reason": "AVD 虚拟磁盘"},
    {"path": "E:\\TokyoPlatformXR\\pico-spatial\\app\\build\\outputs\\apk", "reason": "APK 安装包"},
    {"path": "E:\\TokyoPlatformXR\\pico-spatial\\.pico-env.json", "reason": "含 operationToken 凭据"},
    {"path": "E:\\TokyoPlatformXR\\reports\\WP-05-full\\*\\*-static.glb", "reason": "大型 GLB 模型"},
    {"path": "C:\\Users\\admin\\AppData\\Local\\CrashDumps\\*.dmp", "reason": "大型崩溃转储文件（约 120 MB/份，已提取关键堆栈入报告）"},
    {"path": "E:\\TokyoPlatformXR\\logs\\WP-06E\\apk-verify-logcat.log", "reason": "原始全量系统 logcat（已提取精简验收日志 apk-verify-wp03s.log 入包）"},
]

SECRET_PATTERNS = [
    re.compile(r"(?i)operationToken\s*[:=]\s*[\"']?[A-Za-z0-9\-_.]{8,}"),
    re.compile(r"(?i)api[_-]?key\s*[:=]\s*[\"']?[A-Za-z0-9\-_]{8,}"),
    re.compile(r"(?i)bearer\s+[A-Za-z0-9\-._~+/]{16,}"),
    re.compile(r"-----BEGIN [A-Z ]*PRIVATE KEY-----"),
]

TEXT_EXT = {".md", ".json", ".py", ".log", ".wer", ".txt", ".properties", ".kts", ".kt", ".ts", ".js", ".xml", ".ini", ".yaml", ".yml"}


def sha256_file(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def human(n):
    for unit in ("B", "KiB", "MiB", "GiB"):
        if n < 1024 or unit == "GiB":
            return f"{n:.2f} {unit}" if unit != "B" else f"{n} B"
        n /= 1024.0
    return f"{n}"


def main():
    entries = []
    missing = []
    seen_hash = {}
    duplicates = []

    for cat, arc, src, note in SPEC:
        if not os.path.isfile(src):
            missing.append({"path": src, "arc": arc})
            continue
        size = os.path.getsize(src)
        digest = sha256_file(src)
        if digest in seen_hash:
            duplicates.append({"path": arc, "duplicateOf": seen_hash[digest]})
            continue
        seen_hash[digest] = arc
        entries.append({
            "category": cat,
            "path": arc,
            "src": src,
            "sizeBytes": size,
            "sha256": digest,
            "note": note,
        })

    # ---- 凭据扫描（入包前）----
    blocked = []
    for e in entries:
        ext = os.path.splitext(e["path"])[1].lower()
        if ext not in TEXT_EXT:
            continue
        try:
            with open(e["src"], "r", encoding="utf-8", errors="replace") as f:
                text = f.read()
        except Exception:
            continue
        for pat in SECRET_PATTERNS:
            m = pat.search(text)
            if m:
                blocked.append({"path": e["path"], "match": m.group(0)[:60]})
                break

    entries = [e for e in entries if e["path"] not in {b["path"] for b in blocked}]

    total_bytes = sum(e["sizeBytes"] for e in entries)
    generated_at = datetime.now().isoformat(timespec="seconds")

    # ---- 包内生成文档 ----
    readme = build_readme(entries, generated_at, total_bytes, missing, duplicates, blocked)
    file_list = build_file_list(entries, generated_at)

    generated = [
        ("BUNDLE-README.md", readme, "包内导航与结论摘要"),
        ("FILE-LIST.md", file_list, "文件清单"),
    ]

    manifest = {
        "bundle": "WP-06E-review-bundle",
        "generatedAt": generated_at,
        "roots": {"project": ROOT, "devEnv": XRD},
        "fileCount": len(entries) + len(generated) + 1,
        "totalSourceBytes": total_bytes,
        "files": [
            {"category": e["category"], "path": e["path"], "sizeBytes": e["sizeBytes"],
             "sha256": e["sha256"], "source": e["src"], "note": e["note"]}
            for e in entries
        ],
        "generated": [{"path": a, "note": n} for a, _c, n in generated],
        "missing": missing,
        "duplicatesSkipped": duplicates,
        "secretBlocked": blocked,
        "excluded": EXCLUDED,
    }
    manifest_text = json.dumps(manifest, ensure_ascii=False, indent=2)

    # ---- 写入 ZIP ----
    os.makedirs(os.path.dirname(OUT_ZIP), exist_ok=True)
    if os.path.exists(OUT_ZIP):
        os.remove(OUT_ZIP)

    with zipfile.ZipFile(OUT_ZIP, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for e in entries:
            z.write(e["src"], f"{ARC_ROOT}/{e['path']}")
        for arc, content, _note in generated:
            z.writestr(f"{ARC_ROOT}/{arc}", content)
        z.writestr(f"{ARC_ROOT}/MANIFEST.json", manifest_text)

    # ---- 校验 ----
    verify = verify_zip(OUT_ZIP, manifest, ARC_ROOT)

    zip_sha = sha256_file(OUT_ZIP)
    zip_size = os.path.getsize(OUT_ZIP)
    with open(OUT_SHA, "w", encoding="utf-8") as f:
        f.write(f"{zip_sha}  {os.path.basename(OUT_ZIP)}\n")

    verify["zipPath"] = OUT_ZIP
    verify["zipBytes"] = zip_size
    verify["zipSha256"] = zip_sha
    with open(OUT_VERIFY, "w", encoding="utf-8") as f:
        json.dump(verify, f, ensure_ascii=False, indent=2)

    print(json.dumps({
        "zip": OUT_ZIP,
        "bytes": zip_size,
        "human": human(zip_size),
        "sha256": zip_sha,
        "entries": manifest["fileCount"],
        "missing": len(missing),
        "duplicates": len(duplicates),
        "secretBlocked": len(blocked),
        "verifyOk": verify["ok"],
    }, ensure_ascii=False, indent=2))
    return 0 if verify["ok"] else 1


def verify_zip(zip_path, manifest, arc_root):
    expected = {e["path"]: (e["sha256"], e["sizeBytes"]) for e in manifest["files"]}
    expected.update({g["path"]: (None, None) for g in manifest["generated"]})
    expected["MANIFEST.json"] = (None, None)

    result = {
        "testzip": None,
        "entriesInZip": 0,
        "checked": 0,
        "matched": 0,
        "missingInZip": [],
        "extraInZip": [],
        "sizeMismatch": [],
        "hashMismatch": [],
        "textScanned": 0,
        "secretHits": [],
    }

    with zipfile.ZipFile(zip_path, "r") as z:
        bad = z.testzip()
        result["testzip"] = "OK" if bad is None else f"CORRUPT:{bad}"
        names = z.namelist()
        result["entriesInZip"] = len(names)
        prefix = arc_root + "/"
        rel = [n[len(prefix):] for n in names if n.startswith(prefix)]

        for p in expected:
            if p not in rel:
                result["missingInZip"].append(p)
        for p in rel:
            if p not in expected:
                result["extraInZip"].append(p)

        for p, (h, size) in expected.items():
            if h is None:
                continue
            full = prefix + p
            if full not in names:
                continue
            data = z.read(full)
            result["checked"] += 1
            if len(data) != size:
                result["sizeMismatch"].append(p)
                continue
            if hashlib.sha256(data).hexdigest() == h:
                result["matched"] += 1
            else:
                result["hashMismatch"].append(p)

        # 包内二次凭据扫描
        for n in names:
            ext = os.path.splitext(n)[1].lower()
            if ext not in TEXT_EXT:
                continue
            try:
                data = z.read(n)
            except Exception:
                continue
            if b"\x00" in data[:4096]:
                continue
            text = data.decode("utf-8", "replace")
            result["textScanned"] += 1
            for pat in SECRET_PATTERNS:
                m = pat.search(text)
                if m:
                    result["secretHits"].append({"entry": n, "match": m.group(0)[:60]})
                    break

    result["ok"] = (
        result["testzip"] == "OK"
        and not result["missingInZip"]
        and not result["extraInZip"]
        and not result["sizeMismatch"]
        and not result["hashMismatch"]
        and not result["secretHits"]
        and result["checked"] == result["matched"]
    )
    return result


def build_readme(entries, generated_at, total_bytes, missing, duplicates, blocked):
    by_cat = {}
    for e in entries:
        by_cat.setdefault(e["category"], []).append(e)

    labels = {
        "01-spec-and-docs": "更新后的开发规范与项目设计文档",
        "02-reports": "WP-06E 报告",
        "03-tools-source": "本阶段新增源码",
        "04-migration-evidence": "迁移统计、校验结果与配置备份",
        "05-error-logs": "关键错误日志",
    }

    L = []
    L.append("# WP-06E 验收资料包\n")
    L.append(f"- 生成时间：{generated_at}")
    L.append(f"- 采集根目录：`{ROOT}`（迁移证据另取自 `{XRD}`）")
    L.append(f"- 采集文件数：{len(entries)}（另有包内生成文档 3 份）")
    L.append(f"- 采集原始字节合计：{human(total_bytes)}")
    L.append("")
    L.append("## 建议阅读顺序\n")
    L.append("1. `reports/WP-06E-migration-report.md` — C 盘开发环境迁移：做了什么、校验结果、C 盘残留")
    L.append("2. `reports/WP-06E-emulator-report.md` — PICO 模拟器：两个已解决问题、崩溃根因、两轮修复、验证状态表")
    L.append("3. `05-error-logs/` — 崩溃证据原文（WER 报告、事件日志、qemu 日志、六次运行日志）")
    L.append("4. `04-migration-evidence/` — 逐文件校验结果与配置备份")
    L.append("5. `01-spec-and-docs/` — 本阶段同步修正的开发规范与六份设计文档")
    L.append("")
    L.append("## 结论摘要\n")
    L.append("| 项目 | 状态 |")
    L.append("|---|---|")
    L.append("| C 盘开发环境迁移到 `E:\\XR-Dev` | ✅ 已完成并逐文件校验 |")
    L.append("| 环境变量与 `local.properties` 切换 | ✅ 已完成 |")
    L.append("| `.pico` / `.pico-cli` 目录联接 | ✅ 已完成 |")
    L.append("| C 盘重复副本清理 | ⏸ **未执行**，等待用户确认 |")
    L.append("| `no managed bundle was discovered` | ✅ 已定位并绕过（版本元数据不一致） |")
    L.append("| AVD 创建 | ✅ `Pico_Emulator_6_3`（PICO Emulator 6.3.1） |")
    L.append("| ADB 识别 | ✅ 已解决（adb 版本冲突），曾识别为 `emulator-5554 device` |")
    L.append("| 模拟器稳定运行 | ❌ **未达成**，启动成功后约 2 秒崩溃于 NVIDIA 驱动组件 |")
    L.append("| APK 安装与模拟器内验证 | ❌ **全部未完成**（无运行截图） |")
    L.append("")
    L.append("> 本包**不含任何模拟器运行截图**——模拟器从未进入可交互状态，没有截图可采集。")
    L.append("> 模拟器内的帧率与画面一律不作为真机验收依据。")
    L.append("")
    L.append("## 分类统计\n")
    L.append("| 分类 | 说明 | 文件数 | 字节 |")
    L.append("|---|---|---|---|")
    for cat in sorted(by_cat):
        items = by_cat[cat]
        L.append(f"| `{cat}` | {labels.get(cat, cat)} | {len(items)} | {human(sum(i['sizeBytes'] for i in items))} |")
    L.append("")
    L.append("## 排除项\n")
    for e in EXCLUDED:
        L.append(f"- `{e['path']}` — {e['reason']}")
    L.append("")
    if missing:
        L.append("## 采集时未找到的文件\n")
        for m in missing:
            L.append(f"- `{m['src']}`")
        L.append("")
    if duplicates:
        L.append("## 按内容去重跳过的文件\n")
        for d in duplicates:
            L.append(f"- `{d['path']}` 与 `{d['duplicateOf']}` 内容完全相同")
        L.append("")
    if blocked:
        L.append("## 命中凭据特征而剔除的文件\n")
        for b in blocked:
            L.append(f"- `{b['path']}`")
        L.append("")
    return "\n".join(L) + "\n"


def build_file_list(entries, generated_at):
    by_cat = {}
    for e in entries:
        by_cat.setdefault(e["category"], []).append(e)

    L = ["# 文件清单（FILE-LIST）\n",
         f"生成时间：{generated_at}",
         f"采集根目录：`{ROOT}`、`{XRD}`",
         f"文件总数：{len(entries)} 采集 + 3 包内生成\n"]

    for cat in sorted(by_cat):
        items = by_cat[cat]
        L.append(f"## {cat}（{len(items)} 个）\n")
        L.append("| 包内路径 | 字节 | 说明 |")
        L.append("|---|---|---|")
        for e in items:
            L.append(f"| `{e['path']}` | {e['sizeBytes']} | {e['note']} |")
        L.append("")

    L.append("## 包内生成（3 个）\n")
    L.append("| 包内路径 | 说明 |")
    L.append("|---|---|")
    L.append("| `BUNDLE-README.md` | 包内导航与结论摘要 |")
    L.append("| `FILE-LIST.md` | 本清单 |")
    L.append("| `MANIFEST.json` | 逐文件 SHA256、来源路径、排除与去重记录 |")
    L.append("")
    return "\n".join(L) + "\n"


if __name__ == "__main__":
    sys.exit(main())
