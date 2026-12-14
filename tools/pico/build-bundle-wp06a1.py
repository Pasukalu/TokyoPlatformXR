#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""WP-06A-1 验收审查包构建脚本（严格排除大型 GLB、APK、模拟器镜像、SDK、缓存与敏感信息）。"""
import hashlib
import json
import os
import re
import sys
import zipfile
from datetime import datetime

ROOT = r"E:\TokyoPlatformXR"
OUT_ZIP = os.path.join(ROOT, "reports", "WP-06A-1-review-bundle.zip")
OUT_SHA = OUT_ZIP + ".sha256"
OUT_VERIFY = os.path.join(ROOT, "reports", "WP-06A-1-review-bundle.verify.json")
ARC_ROOT = "WP-06A-1-review-bundle"

SPEC = [
    # 01 报告与更新后的架构/路线文档
    ("01-docs-reports", "STATUS.md", os.path.join(ROOT, "STATUS.md")),
    ("01-docs-reports", "AGENTS.md", os.path.join(ROOT, "AGENTS.md")),
    ("01-docs-reports", "docs/PICO-RUNTIME-ARCHITECTURE.md", os.path.join(ROOT, "docs", "PICO-RUNTIME-ARCHITECTURE.md")),
    ("01-docs-reports", "docs/TECHNICAL-ARCHITECTURE.md", os.path.join(ROOT, "docs", "TECHNICAL-ARCHITECTURE.md")),
    ("01-docs-reports", "docs/ROADMAP.md", os.path.join(ROOT, "docs", "ROADMAP.md")),
    ("01-docs-reports", "reports/WP-06A-1-report.md", os.path.join(ROOT, "reports", "WP-06A-1-report.md")),
    # 02 PICO Kotlin 新增与修改源码
    ("02-pico-kotlin-src", "pico-spatial/app/src/main/java/com/pasukalu/tokyoplatformxr/Main.kt", os.path.join(ROOT, "pico-spatial", "app", "src", "main", "java", "com", "pasukalu", "tokyoplatformxr", "Main.kt")),
    ("02-pico-kotlin-src", "pico-spatial/app/src/main/java/com/pasukalu/tokyoplatformxr/content/HomeStage.kt", os.path.join(ROOT, "pico-spatial", "app", "src", "main", "java", "com", "pasukalu", "tokyoplatformxr", "content", "HomeStage.kt")),
    ("02-pico-kotlin-src", "pico-spatial/app/src/main/java/com/pasukalu/tokyoplatformxr/runtime/WorldCoordinateSystem.kt", os.path.join(ROOT, "pico-spatial", "app", "src", "main", "java", "com", "pasukalu", "tokyoplatformxr", "runtime", "WorldCoordinateSystem.kt")),
    ("02-pico-kotlin-src", "pico-spatial/app/src/main/java/com/pasukalu/tokyoplatformxr/runtime/EraModels.kt", os.path.join(ROOT, "pico-spatial", "app", "src", "main", "java", "com", "pasukalu", "tokyoplatformxr", "runtime", "EraModels.kt")),
    ("02-pico-kotlin-src", "pico-spatial/app/src/main/java/com/pasukalu/tokyoplatformxr/runtime/LocalSettingsStore.kt", os.path.join(ROOT, "pico-spatial", "app", "src", "main", "java", "com", "pasukalu", "tokyoplatformxr", "runtime", "LocalSettingsStore.kt")),
    ("02-pico-kotlin-src", "pico-spatial/app/src/main/java/com/pasukalu/tokyoplatformxr/runtime/SpawnAndRecovery.kt", os.path.join(ROOT, "pico-spatial", "app", "src", "main", "java", "com", "pasukalu", "tokyoplatformxr", "runtime", "SpawnAndRecovery.kt")),
    ("02-pico-kotlin-src", "pico-spatial/app/src/main/java/com/pasukalu/tokyoplatformxr/runtime/InteractionRegistry.kt", os.path.join(ROOT, "pico-spatial", "app", "src", "main", "java", "com", "pasukalu", "tokyoplatformxr", "runtime", "InteractionRegistry.kt")),
    ("02-pico-kotlin-src", "pico-spatial/app/src/main/java/com/pasukalu/tokyoplatformxr/runtime/PerformanceMonitor.kt", os.path.join(ROOT, "pico-spatial", "app", "src", "main", "java", "com", "pasukalu", "tokyoplatformxr", "runtime", "PerformanceMonitor.kt")),
    ("02-pico-kotlin-src", "pico-spatial/app/src/main/java/com/pasukalu/tokyoplatformxr/runtime/AssetManager.kt", os.path.join(ROOT, "pico-spatial", "app", "src", "main", "java", "com", "pasukalu", "tokyoplatformxr", "runtime", "AssetManager.kt")),
    ("02-pico-kotlin-src", "pico-spatial/app/src/main/java/com/pasukalu/tokyoplatformxr/runtime/WorldSceneController.kt", os.path.join(ROOT, "pico-spatial", "app", "src", "main", "java", "com", "pasukalu", "tokyoplatformxr", "runtime", "WorldSceneController.kt")),
    ("02-pico-kotlin-src", "pico-spatial/app/src/main/java/com/pasukalu/tokyoplatformxr/ui/StationControlPanel.kt", os.path.join(ROOT, "pico-spatial", "app", "src", "main", "java", "com", "pasukalu", "tokyoplatformxr", "ui", "StationControlPanel.kt")),
    # 03 Gradle、Manifest 与测试/打包脚本
    ("03-gradle-and-scripts", "pico-spatial/app/build.gradle.kts", os.path.join(ROOT, "pico-spatial", "app", "build.gradle.kts")),
    ("03-gradle-and-scripts", "pico-spatial/gradle/libs.versions.toml", os.path.join(ROOT, "pico-spatial", "gradle", "libs.versions.toml")),
    ("03-gradle-and-scripts", "pico-spatial/app/src/main/AndroidManifest.xml", os.path.join(ROOT, "pico-spatial", "app", "src", "main", "AndroidManifest.xml")),
    ("03-gradle-and-scripts", "tools/pico/start-emulator-amd.ps1", os.path.join(ROOT, "tools", "pico", "start-emulator-amd.ps1")),
    ("03-gradle-and-scripts", "tools/pico/run-wp06a1-emulator-tests.ps1", os.path.join(ROOT, "tools", "pico", "run-wp06a1-emulator-tests.ps1")),
    ("03-gradle-and-scripts", "tools/pico/build-bundle-wp06a1.py", os.path.join(ROOT, "tools", "pico", "build-bundle-wp06a1.py")),
    # 04 构建日志、资源清单与实测数据
    ("04-logs-and-metrics", "logs/WP-06A-1/gradle-build.log", os.path.join(ROOT, "logs", "WP-06A-1", "gradle-build.log")),
    ("04-logs-and-metrics", "logs/WP-06A-1/apk-assets-manifest.json", os.path.join(ROOT, "logs", "WP-06A-1", "apk-assets-manifest.json")),
    ("04-logs-and-metrics", "logs/WP-06A-1/emulator-metrics-summary.json", os.path.join(ROOT, "logs", "WP-06A-1", "emulator-metrics-summary.json")),
    # 05 官方 PICO 模拟器真实运行截图（7 张）
    ("05-emulator-screenshots", "screenshots/01-sample-regression.png", os.path.join(ROOT, "logs", "WP-06A-1", "screenshots", "01-sample-regression.png")),
    ("05-emulator-screenshots", "screenshots/02-full-2026-with-panel.png", os.path.join(ROOT, "logs", "WP-06A-1", "screenshots", "02-full-2026-with-panel.png")),
    ("05-emulator-screenshots", "screenshots/03-full-2026-clean.png", os.path.join(ROOT, "logs", "WP-06A-1", "screenshots", "03-full-2026-clean.png")),
    ("05-emulator-screenshots", "screenshots/04-full-2126-with-panel.png", os.path.join(ROOT, "logs", "WP-06A-1", "screenshots", "04-full-2126-with-panel.png")),
    ("05-emulator-screenshots", "screenshots/05-full-2126-clean.png", os.path.join(ROOT, "logs", "WP-06A-1", "screenshots", "05-full-2126-clean.png")),
    ("05-emulator-screenshots", "screenshots/06-load-fail-recovery-ui.png", os.path.join(ROOT, "logs", "WP-06A-1", "screenshots", "06-load-fail-recovery-ui.png")),
    ("05-emulator-screenshots", "screenshots/07-sample-fallback-recovered.png", os.path.join(ROOT, "logs", "WP-06A-1", "screenshots", "07-sample-fallback-recovered.png")),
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

    file_list_lines = ["# WP-06A-1 验收包文件清单\n"]
    for e in entries:
        file_list_lines.append(f"- `{e['path']}` ({e['sizeBytes']} B) `sha256:{e['sha256']}`")

    manifest = {
        "bundle": "WP-06A-1-review-bundle",
        "generatedAt": datetime.now().isoformat(timespec="seconds"),
        "fileCount": len(entries),
        "excluded": [
            "reports/WP-05-full/**/*.glb 及 pico-spatial/app/src/main/assets/models/*.glb (大型 GLB)",
            "pico-spatial/app/build/outputs/apk/**/*.apk (大型 APK)",
            "backups/WP-06A-1-pre/apk/*.apk (备份 APK)",
            "E:/XR-Dev/ (PICO SDK、Android SDK、模拟器镜像与 Gradle 缓存)",
            "vrc-world-test/Library/ (Unity 缓存)",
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
        f.write(f"{zsha}  WP-06A-1-review-bundle.zip\n")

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
