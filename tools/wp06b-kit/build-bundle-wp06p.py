#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""WP-06P 验收审查包构建脚本（排除大型 GLB、Unity Library、缓存、APK、模拟器镜像及敏感信息）。"""
import hashlib
import json
import os
import re
import sys
import zipfile
from datetime import datetime

ROOT = r"E:\TokyoPlatformXR"
OUT_ZIP = os.path.join(ROOT, "reports", "WP-06P-review-bundle.zip")
OUT_SHA = OUT_ZIP + ".sha256"
OUT_VERIFY = os.path.join(ROOT, "reports", "WP-06P-review-bundle.verify.json")
ARC_ROOT = "WP-06P-review-bundle"

SPEC = [
    # 01 报告与更新后的长期规范
    ("01-docs-reports", "STATUS.md", os.path.join(ROOT, "STATUS.md")),
    ("01-docs-reports", "AGENTS.md", os.path.join(ROOT, "AGENTS.md")),
    ("01-docs-reports", "docs/ITEM-SYSTEM-SPEC.md", os.path.join(ROOT, "docs", "ITEM-SYSTEM-SPEC.md")),
    ("01-docs-reports", "docs/ITEM-CATALOG.json", os.path.join(ROOT, "docs", "ITEM-CATALOG.json")),
    ("01-docs-reports", "docs/PRODUCT-SPEC.md", os.path.join(ROOT, "docs", "PRODUCT-SPEC.md")),
    ("01-docs-reports", "docs/INTERACTION-SPEC.md", os.path.join(ROOT, "docs", "INTERACTION-SPEC.md")),
    ("01-docs-reports", "docs/ROADMAP.md", os.path.join(ROOT, "docs", "ROADMAP.md")),
    ("01-docs-reports", "docs/ASSET-LICENSES.md", os.path.join(ROOT, "docs", "ASSET-LICENSES.md")),
    ("01-docs-reports", "reports/WP-06P-report.md", os.path.join(ROOT, "reports", "WP-06P-report.md")),
    # 02 新增与修改的 UdonSharp 运行时源码
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/StationInteractableItem.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "StationInteractableItem.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/StationRecycleBin.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "StationRecycleBin.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/StationCardReaderFacility.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "StationCardReaderFacility.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/StationItemRegistry.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "StationItemRegistry.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/VendingMachineController.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "VendingMachineController.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/VendingDrinkItem.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "VendingDrinkItem.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/VendingSelectButton.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "VendingSelectButton.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/SpawnRecoveryController.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "SpawnRecoveryController.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/LocalSettingsController.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "LocalSettingsController.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/LocalAudioSettings.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "LocalAudioSettings.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/TokyoEraController.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "TokyoEraController.cs")),
    ("02-udonsharp-scripts", "Assets/TokyoPlatform/Scripts/PersonalMenuController.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Scripts", "PersonalMenuController.cs")),
    # 03 Editor 增量装配与资产生成工具
    ("03-editor-and-tools", "Assets/TokyoPlatform/Editor/WP06PSceneAssembler.cs", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Editor", "WP06PSceneAssembler.cs")),
    ("03-editor-and-tools", "Assets/TokyoPlatform/Materials/TokyoUiOsFont.fontsettings", os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Materials", "TokyoUiOsFont.fontsettings")),
    ("03-editor-and-tools", "tools/wp06b-kit/generate-wp06p-assets.py", os.path.join(ROOT, "tools", "wp06b-kit", "generate-wp06p-assets.py")),
    ("03-editor-and-tools", "tools/wp06b-kit/build-bundle-wp06p.py", os.path.join(ROOT, "tools", "wp06b-kit", "build-bundle-wp06p.py")),
    # 04 静态审计与编译/构建日志
    ("04-audit-build-logs", "logs/WP-06P/wp06p-static-audit.json", os.path.join(ROOT, "logs", "WP-06P", "wp06p-static-audit.json")),
    ("04-audit-build-logs", "logs/WP-06P/build-wp06p-world.log", os.path.join(ROOT, "logs", "WP-06P", "build-wp06p-world.log")),
    ("04-audit-build-logs", "logs/WP-06P/unity-prep.log", os.path.join(ROOT, "logs", "WP-06P", "unity-prep.log")),
    ("04-audit-build-logs", "logs/WP-06P/unity-audit.log", os.path.join(ROOT, "logs", "WP-06P", "unity-audit.log")),
    ("04-audit-build-logs", "logs/WP-06P/unity-build-vrcw.log", os.path.join(ROOT, "logs", "WP-06P", "unity-build-vrcw.log")),
    # 05 物品、生活化设施与菜单接入实拍截图（6 张）
    ("05-screenshots", "screenshots/props-tray-2026.png", os.path.join(ROOT, "logs", "WP-06P", "screenshots", "props-tray-2026.png")),
    ("05-screenshots", "screenshots/vending-recycle-2026.png", os.path.join(ROOT, "logs", "WP-06P", "screenshots", "vending-recycle-2026.png")),
    ("05-screenshots", "screenshots/card-reader-pillar-2026.png", os.path.join(ROOT, "logs", "WP-06P", "screenshots", "card-reader-pillar-2026.png")),
    ("05-screenshots", "screenshots/newspaper-bench-2026.png", os.path.join(ROOT, "logs", "WP-06P", "screenshots", "newspaper-bench-2026.png")),
    ("05-screenshots", "screenshots/era2126-photo-flashlight.png", os.path.join(ROOT, "logs", "WP-06P", "screenshots", "era2126-photo-flashlight.png")),
    ("05-screenshots", "screenshots/menu-multiplayer-wp06p-preview.png", os.path.join(ROOT, "logs", "WP-06P", "screenshots", "menu-multiplayer-wp06p-preview.png")),
]

SECRET_PATTERNS = [
    re.compile(r"(?i)operationToken\s*[:=]\s*[\"']?[A-Za-z0-9\-_.]{8,}"),
    re.compile(r"(?i)api[_-]?key\s*[:=]\s*[\"']?[A-Za-z0-9\-_]{8,}"),
    re.compile(r"(?i)bearer\s+[A-Za-z0-9\-._~+/]{16,}"),
    re.compile(r"-----BEGIN [A-Z ]*PRIVATE KEY-----"),
]
TEXT_EXT = {".md", ".json", ".py", ".ps1", ".cs", ".shader", ".log", ".txt", ".fontsettings"}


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

    file_list_lines = ["# WP-06P 验收包文件清单\n"]
    for e in entries:
        file_list_lines.append(f"- `{e['path']}` ({e['sizeBytes']} B) `sha256:{e['sha256']}`")

    manifest = {
        "bundle": "WP-06P-review-bundle",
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
        f.write(f"{zsha}  WP-06P-review-bundle.zip\n")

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
