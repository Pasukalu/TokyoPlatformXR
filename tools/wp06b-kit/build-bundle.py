#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""WP-06B-1 验收审查包构建脚本（排除大型 GLB、Library、模拟器镜像、APK、缓存与账号凭据）。"""
import hashlib
import json
import os
import re
import sys
import zipfile
from datetime import datetime

ROOT = r"E:\TokyoPlatformXR"
OUT_ZIP = os.path.join(ROOT, "reports", "WP-06B-1-review-bundle.zip")
OUT_SHA = OUT_ZIP + ".sha256"
OUT_VERIFY = os.path.join(ROOT, "reports", "WP-06B-1-review-bundle.verify.json")
ARC_ROOT = "WP-06B-1-review-bundle"

SPEC = [
    # 01 规范与报告
    ("01-docs-reports", "STATUS.md", os.path.join(ROOT, "STATUS.md")),
    ("01-docs-reports", "AGENTS.md", os.path.join(ROOT, "AGENTS.md")),
    ("01-docs-reports", "docs/TECHNICAL-ARCHITECTURE.md", os.path.join(ROOT, "docs", "TECHNICAL-ARCHITECTURE.md")),
    ("01-docs-reports", "reports/WP-06B-1-report.md", os.path.join(ROOT, "reports", "WP-06B-1-report.md")),
    # 02 PICO AMD 启动脚本
    ("02-pico-scripts", "tools/pico/start-emulator-amd.ps1", os.path.join(ROOT, "tools", "pico", "start-emulator-amd.ps1")),
    ("02-pico-scripts", "tools/pico/start-editor-amd.ps1", os.path.join(ROOT, "tools", "pico", "start-editor-amd.ps1")),
    # 03 Unity Editor C# 导入与场景生成脚本 + 着色器 + UdonSharp 样板代码
    ("03-unity-code", "Assets/TokyoPlatform/Editor/WP06BBuildGate.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Editor", "WP06BBuildGate.cs")),
    ("03-unity-code", "Assets/TokyoPlatform/Editor/TokyoGlbNativeImporter.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Editor", "TokyoGlbNativeImporter.cs")),
    ("03-unity-code", "Assets/TokyoPlatform/Editor/TokyoPlatformSceneBuilder.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Editor", "TokyoPlatformSceneBuilder.cs")),
    ("03-unity-code", "Assets/TokyoPlatform/Materials/TokyoPlatformStandardOpaque.shader", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Materials", "TokyoPlatformStandardOpaque.shader")),
    ("03-unity-code", "Assets/TokyoPlatform/Materials/TokyoPlatformStandardCutout.shader", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Materials", "TokyoPlatformStandardCutout.shader")),
    ("03-unity-code", "Assets/TokyoPlatform/Materials/TokyoPlatformStandardTransparent.shader", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Materials", "TokyoPlatformStandardTransparent.shader")),
    ("03-unity-code", "Assets/TokyoPlatform/Scripts/MinimalInteractButton.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "MinimalInteractButton.cs")),
    ("03-unity-code", "Assets/TokyoPlatform/Scripts/TokyoEraController.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "TokyoEraController.cs")),
    ("03-unity-code", "Assets/TokyoPlatform/Scripts/EraSwitchInteractable.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "EraSwitchInteractable.cs")),
    ("03-unity-code", "Assets/TokyoPlatform/Scripts/SpawnRecoveryController.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "SpawnRecoveryController.cs")),
    # 04 导入、统计、审计与构建日志
    ("04-logs-stats", "logs/WP-06B/build-gate.log", os.path.join(ROOT, "logs", "WP-06B", "build-gate.log")),
    ("04-logs-stats", "logs/WP-06B/build-tokyo-world.log", os.path.join(ROOT, "logs", "WP-06B", "build-tokyo-world.log")),
    ("04-logs-stats", "logs/WP-06B/probe-verification.txt", os.path.join(ROOT, "logs", "WP-06B", "probe-verification.txt")),
    ("04-logs-stats", "logs/WP-06B/import-Probe2026.json", os.path.join(ROOT, "logs", "WP-06B", "import-Probe2026.json")),
    ("04-logs-stats", "logs/WP-06B/import-Probe2126.json", os.path.join(ROOT, "logs", "WP-06B", "import-Probe2126.json")),
    ("04-logs-stats", "logs/WP-06B/import-ProbeFeatures.json", os.path.join(ROOT, "logs", "WP-06B", "import-ProbeFeatures.json")),
    ("04-logs-stats", "logs/WP-06B/import-Era2026.json", os.path.join(ROOT, "logs", "WP-06B", "import-Era2026.json")),
    ("04-logs-stats", "logs/WP-06B/import-Era2126.json", os.path.join(ROOT, "logs", "WP-06B", "import-Era2126.json")),
    ("04-logs-stats", "logs/WP-06B/winding-audit-Era2126.json", os.path.join(ROOT, "logs", "WP-06B", "winding-audit-Era2126.json")),
    ("04-logs-stats", "logs/WP-06B/scene-stats.json", os.path.join(ROOT, "logs", "WP-06B", "scene-stats.json")),
    # 05 实际场景固定机位截图（8 张）
    ("05-screenshots", "screenshots/2026-01-spawn-initial.png", os.path.join(ROOT, "logs", "WP-06B", "screenshots", "2026-01-spawn-initial.png")),
    ("05-screenshots", "screenshots/2026-02-signs-detail.png", os.path.join(ROOT, "logs", "WP-06B", "screenshots", "2026-02-signs-detail.png")),
    ("05-screenshots", "screenshots/2026-03-platform-long.png", os.path.join(ROOT, "logs", "WP-06B", "screenshots", "2026-03-platform-long.png")),
    ("05-screenshots", "screenshots/2026-04-aerial-overview.png", os.path.join(ROOT, "logs", "WP-06B", "screenshots", "2026-04-aerial-overview.png")),
    ("05-screenshots", "screenshots/2126-01-spawn-initial.png", os.path.join(ROOT, "logs", "WP-06B", "screenshots", "2126-01-spawn-initial.png")),
    ("05-screenshots", "screenshots/2126-02-platform-long.png", os.path.join(ROOT, "logs", "WP-06B", "screenshots", "2126-02-platform-long.png")),
    ("05-screenshots", "screenshots/2126-03-canopy-overgrown.png", os.path.join(ROOT, "logs", "WP-06B", "screenshots", "2126-03-canopy-overgrown.png")),
    ("05-screenshots", "screenshots/2126-04-aerial-overview.png", os.path.join(ROOT, "logs", "WP-06B", "screenshots", "2126-04-aerial-overview.png")),
]

SECRET_PATTERNS = [
    re.compile(r"(?i)operationToken\s*[:=]\s*[\"']?[A-Za-z0-9\-_.]{8,}"),
    re.compile(r"(?i)api[_-]?key\s*[:=]\s*[\"']?[A-Za-z0-9\-_]{8,}"),
    re.compile(r"(?i)bearer\s+[A-Za-z0-9\-._~+/]{16,}"),
    re.compile(r"-----BEGIN [A-Z ]*PRIVATE KEY-----"),
]
TEXT_EXT = {".md", ".json", ".py", ".ps1", ".cs", ".shader", ".log", ".txt"}


def sha256_file(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def main():
    entries = []
    missing = []
    secret_hits = []
    text_scanned = 0

    for cat, arc, src in SPEC:
        if not os.path.isfile(src):
            missing.append(src)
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

    manifest = {
        "bundle": "WP-06B-1-review-bundle",
        "generatedAt": datetime.now().isoformat(timespec="seconds"),
        "fileCount": len(entries),
        "excluded": [
            "reports/WP-05-full/**/*.glb (大型 GLB)",
            "vrc-world-test/Library/ (Unity 缓存)",
            "vrc-world-test/Assets/TokyoPlatform/Meshes|Textures/ (大型二进制资产，详见 scene-stats.json)",
            "E:/XR-Dev/ (模拟器镜像、SDK 与缓存)",
            "pico-spatial/app/build/outputs/apk/ (APK)",
            "账号凭据与 Token 文件",
        ],
        "files": [{k: v for k, v in e.items() if k != "src"} for e in entries],
    }

    with zipfile.ZipFile(OUT_ZIP, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as zf:
        for e in entries:
            zf.write(e["src"], f"{ARC_ROOT}/{e['path']}")
        zf.writestr(f"{ARC_ROOT}/MANIFEST.json", json.dumps(manifest, ensure_ascii=False, indent=2))

    # 校验 zip
    with zipfile.ZipFile(OUT_ZIP, "r") as zf:
        bad = zf.testzip()
        zcount = len(zf.namelist())

    zsha = sha256_file(OUT_ZIP)
    zbytes = os.path.getsize(OUT_ZIP)
    with open(OUT_SHA, "w", encoding="utf-8") as f:
        f.write(f"{zsha}  WP-06B-1-review-bundle.zip\n")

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
