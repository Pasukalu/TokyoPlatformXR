#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""WP-06B-2 验收审查包构建脚本（排除大型 GLB、Unity Library、缓存、APK、模拟器镜像及敏感信息）。"""
import hashlib
import json
import os
import re
import sys
import zipfile
from datetime import datetime

ROOT = r"E:\TokyoPlatformXR"
OUT_ZIP = os.path.join(ROOT, "reports", "WP-06B-2-review-bundle.zip")
OUT_SHA = OUT_ZIP + ".sha256"
OUT_VERIFY = os.path.join(ROOT, "reports", "WP-06B-2-review-bundle.verify.json")
ARC_ROOT = "WP-06B-2-review-bundle"

SPEC = [
    # 01 报告与更新文档
    ("01-docs-reports", "STATUS.md", os.path.join(ROOT, "STATUS.md")),
    ("01-docs-reports", "AGENTS.md", os.path.join(ROOT, "AGENTS.md")),
    ("01-docs-reports", "docs/INTERACTION-SPEC.md", os.path.join(ROOT, "docs", "INTERACTION-SPEC.md")),
    ("01-docs-reports", "docs/TECHNICAL-ARCHITECTURE.md", os.path.join(ROOT, "docs", "TECHNICAL-ARCHITECTURE.md")),
    ("01-docs-reports", "reports/WP-06B-2-report.md", os.path.join(ROOT, "reports", "WP-06B-2-report.md")),
    # 02 安全修正后的 PICO AMD 启动脚本
    ("02-pico-scripts", "tools/pico/start-emulator-amd.ps1", os.path.join(ROOT, "tools", "pico", "start-emulator-amd.ps1")),
    ("02-pico-scripts", "tools/pico/start-editor-amd.ps1", os.path.join(ROOT, "tools", "pico", "start-editor-amd.ps1")),
    # 03 UdonSharp 源码（WP-06B-2 全套）
    ("03-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/TokyoEraController.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "TokyoEraController.cs")),
    ("03-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/EraSwitchInteractable.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "EraSwitchInteractable.cs")),
    ("03-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/CinematicTimelineStub.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "CinematicTimelineStub.cs")),
    ("03-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/SpawnRecoveryController.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "SpawnRecoveryController.cs")),
    ("03-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/LocalSettingsController.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "LocalSettingsController.cs")),
    ("03-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/StationTerminalController.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "StationTerminalController.cs")),
    ("03-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/TerminalActionButton.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "TerminalActionButton.cs")),
    ("03-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/StationSeatController.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "StationSeatController.cs")),
    ("03-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/VendingMachineController.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "VendingMachineController.cs")),
    ("03-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/VendingSelectButton.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "VendingSelectButton.cs")),
    ("03-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/VendingDrinkItem.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "VendingDrinkItem.cs")),
    ("03-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/BrokenVendingInteractable.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "BrokenVendingInteractable.cs")),
    # 04 Editor 场景增量装配脚本与修正后的 3 个 PBR Shader
    ("04-editor-and-shaders", "Assets/TokyoPlatform/Editor/WP06B2SceneAssembler.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Editor", "WP06B2SceneAssembler.cs")),
    ("04-editor-and-shaders", "Assets/TokyoPlatform/Materials/TokyoPlatformStandardOpaque.shader", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Materials", "TokyoPlatformStandardOpaque.shader")),
    ("04-editor-and-shaders", "Assets/TokyoPlatform/Materials/TokyoPlatformStandardCutout.shader", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Materials", "TokyoPlatformStandardCutout.shader")),
    ("04-editor-and-shaders", "Assets/TokyoPlatform/Materials/TokyoPlatformStandardTransparent.shader", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Materials", "TokyoPlatformStandardTransparent.shader")),
    # 05 静态审计与 SDK 构建日志
    ("05-audit-build-logs", "logs/WP-06B-2/wp06b2-static-audit.json", os.path.join(ROOT, "logs", "WP-06B-2", "wp06b2-static-audit.json")),
    ("05-audit-build-logs", "logs/WP-06B-2/build-wp06b2-world.log", os.path.join(ROOT, "logs", "WP-06B-2", "build-wp06b2-world.log")),
    # 06 设施特写与自然合影机位截图（8 张）
    ("06-screenshots", "screenshots/terminal-kiosk-2026.png", os.path.join(ROOT, "logs", "WP-06B-2", "screenshots", "terminal-kiosk-2026.png")),
    ("06-screenshots", "screenshots/vending-machine-2026.png", os.path.join(ROOT, "logs", "WP-06B-2", "screenshots", "vending-machine-2026.png")),
    ("06-screenshots", "screenshots/vending-damaged-2126.png", os.path.join(ROOT, "logs", "WP-06B-2", "screenshots", "vending-damaged-2126.png")),
    ("06-screenshots", "screenshots/benches-seats-2026.png", os.path.join(ROOT, "logs", "WP-06B-2", "screenshots", "benches-seats-2026.png")),
    ("06-screenshots", "screenshots/photo-spot-2026-A.png", os.path.join(ROOT, "logs", "WP-06B-2", "screenshots", "photo-spot-2026-A.png")),
    ("06-screenshots", "screenshots/photo-spot-2026-B.png", os.path.join(ROOT, "logs", "WP-06B-2", "screenshots", "photo-spot-2026-B.png")),
    ("06-screenshots", "screenshots/photo-spot-2126-A.png", os.path.join(ROOT, "logs", "WP-06B-2", "screenshots", "photo-spot-2126-A.png")),
    ("06-screenshots", "screenshots/photo-spot-2126-B.png", os.path.join(ROOT, "logs", "WP-06B-2", "screenshots", "photo-spot-2126-B.png")),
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

    file_list_lines = ["# WP-06B-2 验收包文件清单\n"]
    for e in entries:
        file_list_lines.append(f"- `{e['path']}` ({e['sizeBytes']} B) `sha256:{e['sha256']}`")

    manifest = {
        "bundle": "WP-06B-2-review-bundle",
        "generatedAt": datetime.now().isoformat(timespec="seconds"),
        "fileCount": len(entries),
        "excluded": [
            "reports/WP-05-full/**/*.glb (大型 GLB)",
            "vrc-world-test/Library/ (Unity 缓存)",
            "vrc-world-test/Assets/TokyoPlatform/Meshes|Textures/ (大型二进制资产)",
            "E:/XR-Dev/ (模拟器镜像、SDK 与缓存)",
            "pico-spatial/app/build/outputs/apk/ (APK)",
            "账号凭据与 Token 文件",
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
        f.write(f"{zsha}  WP-06B-2-review-bundle.zip\n")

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
