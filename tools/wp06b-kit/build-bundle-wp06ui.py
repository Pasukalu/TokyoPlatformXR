#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""WP-06UI 验收审查包构建脚本（排除大型 GLB、Unity Library、缓存、APK、模拟器镜像及敏感信息）。"""
import hashlib
import json
import os
import re
import sys
import zipfile
from datetime import datetime

ROOT = r"E:\TokyoPlatformXR"
OUT_ZIP = os.path.join(ROOT, "reports", "WP-06UI-review-bundle.zip")
OUT_SHA = OUT_ZIP + ".sha256"
OUT_VERIFY = os.path.join(ROOT, "reports", "WP-06UI-review-bundle.verify.json")
ARC_ROOT = "WP-06UI-review-bundle"

SPEC = [
    # 01 报告与长期规范文档
    ("01-docs-reports", "STATUS.md", os.path.join(ROOT, "STATUS.md")),
    ("01-docs-reports", "AGENTS.md", os.path.join(ROOT, "AGENTS.md")),
    ("01-docs-reports", "docs/UI-DESIGN-SYSTEM.md", os.path.join(ROOT, "docs", "UI-DESIGN-SYSTEM.md")),
    ("01-docs-reports", "docs/SETTINGS-SCHEMA.md", os.path.join(ROOT, "docs", "SETTINGS-SCHEMA.md")),
    ("01-docs-reports", "docs/PRODUCT-SPEC.md", os.path.join(ROOT, "docs", "PRODUCT-SPEC.md")),
    ("01-docs-reports", "docs/INTERACTION-SPEC.md", os.path.join(ROOT, "docs", "INTERACTION-SPEC.md")),
    ("01-docs-reports", "docs/ROADMAP.md", os.path.join(ROOT, "docs", "ROADMAP.md")),
    ("01-docs-reports", "reports/WP-06UI-report.md", os.path.join(ROOT, "reports", "WP-06UI-report.md")),
    # 02 UdonSharp 源码（WP-06UI 全部新增与回归修复脚本）
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/LocalizationManager.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "LocalizationManager.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/LocalAudioSettings.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "LocalAudioSettings.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/PerformanceController.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "PerformanceController.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/LocalSettingsController.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "LocalSettingsController.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/PersonalMenuController.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "PersonalMenuController.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/StationTerminalController.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "StationTerminalController.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/TerminalActionButton.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "TerminalActionButton.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/TokyoEraController.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "TokyoEraController.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/SpawnRecoveryController.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "SpawnRecoveryController.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/StationSeatController.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "StationSeatController.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/VendingMachineController.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "VendingMachineController.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/VendingDrinkItem.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "VendingDrinkItem.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/VendingSelectButton.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "VendingSelectButton.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/BrokenVendingInteractable.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "BrokenVendingInteractable.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/CinematicTimelineStub.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "CinematicTimelineStub.cs")),
    # 03 Editor 增量装配脚本与字体配置
    ("03-editor-and-tools", "Assets/TokyoPlatform/Editor/WP06UISceneAssembler.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Editor", "WP06UISceneAssembler.cs")),
    ("03-editor-and-tools", "Assets/TokyoPlatform/Editor/WP06B2SceneAssembler.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Editor", "WP06B2SceneAssembler.cs")),
    ("03-editor-and-tools", "Assets/TokyoPlatform/Materials/TokyoUiOsFont.fontsettings", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Materials", "TokyoUiOsFont.fontsettings")),
    ("03-editor-and-tools", "tools/wp06b-kit/build-bundle-wp06ui.py", os.path.join(ROOT, "tools", "wp06b-kit", "build-bundle-wp06ui.py")),
    # 04 静态审计与完整编译/构建日志
    ("04-audit-build-logs", "logs/WP-06UI/wp06ui-static-audit.json", os.path.join(ROOT, "logs", "WP-06UI", "wp06ui-static-audit.json")),
    ("04-audit-build-logs", "logs/WP-06UI/build-wp06ui-world.log", os.path.join(ROOT, "logs", "WP-06UI", "build-wp06ui-world.log")),
    ("04-audit-build-logs", "logs/WP-06UI/unity-prep.log", os.path.join(ROOT, "logs", "WP-06UI", "unity-prep.log")),
    ("04-audit-build-logs", "logs/WP-06UI/unity-audit.log", os.path.join(ROOT, "logs", "WP-06UI", "unity-audit.log")),
    ("04-audit-build-logs", "logs/WP-06UI/unity-build-vrcw.log", os.path.join(ROOT, "logs", "WP-06UI", "unity-build-vrcw.log")),
    # 05 三语菜单截图与实际设置效果截图（7 张）
    ("05-screenshots", "screenshots/menu-zh-explore.png", os.path.join(ROOT, "logs", "WP-06UI", "screenshots", "menu-zh-explore.png")),
    ("05-screenshots", "screenshots/menu-ja-audio.png", os.path.join(ROOT, "logs", "WP-06UI", "screenshots", "menu-ja-audio.png")),
    ("05-screenshots", "screenshots/menu-en-graphics.png", os.path.join(ROOT, "logs", "WP-06UI", "screenshots", "menu-en-graphics.png")),
    ("05-screenshots", "screenshots/menu-zh-system.png", os.path.join(ROOT, "logs", "WP-06UI", "screenshots", "menu-zh-system.png")),
    ("05-screenshots", "screenshots/terminal-ja-localized.png", os.path.join(ROOT, "logs", "WP-06UI", "screenshots", "terminal-ja-localized.png")),
    ("05-screenshots", "screenshots/effect-photomode-hidden-guide.png", os.path.join(ROOT, "logs", "WP-06UI", "screenshots", "effect-photomode-hidden-guide.png")),
    ("05-screenshots", "screenshots/effect-quality-performance.png", os.path.join(ROOT, "logs", "WP-06UI", "screenshots", "effect-quality-performance.png")),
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

    file_list_lines = ["# WP-06UI 验收包文件清单\n"]
    for e in entries:
        file_list_lines.append(f"- `{e['path']}` ({e['sizeBytes']} B) `sha256:{e['sha256']}`")

    manifest = {
        "bundle": "WP-06UI-review-bundle",
        "generatedAt": datetime.now().isoformat(timespec="seconds"),
        "fileCount": len(entries),
        "excluded": [
            "reports/WP-05-full/**/*.glb (大型 GLB)",
            "vrc-world-test/Library/ (Unity 缓存)",
            "vrc-world-test/Assets/TokyoPlatform/Meshes|Textures|Audio/ (大型二进制与媒体资产)",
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
        f.write(f"{zsha}  WP-06UI-review-bundle.zip\n")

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
