#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""WP-06A-2 验收审查包构建脚本（排除 APK、大型 GLB、模拟器镜像、SDK、缓存与敏感信息）。"""
import hashlib
import json
import os
import re
import sys
import zipfile
from datetime import datetime

ROOT = r"E:\TokyoPlatformXR"
PICO = os.path.join(ROOT, "pico-spatial")
L = os.path.join(ROOT, "logs", "WP-06A-2")
B = os.path.join(L, "bundle")
S = os.path.join(L, "screenshots")
SRC = os.path.join(PICO, "app", "src", "main", "java", "com", "pasukalu", "tokyoplatformxr")

OUT_ZIP = os.path.join(ROOT, "reports", "WP-06A-2-review-bundle.zip")
OUT_SHA = OUT_ZIP + ".sha256"
OUT_VERIFY = os.path.join(ROOT, "reports", "WP-06A-2-review-bundle.verify.json")
ARC_ROOT = "WP-06A-2-review-bundle"

SPEC = [
    # 01 报告与文档
    ("01-docs-reports", "STATUS.md", os.path.join(ROOT, "STATUS.md")),
    ("01-docs-reports", "AGENTS.md", os.path.join(ROOT, "AGENTS.md")),
    ("01-docs-reports", "reports/WP-06A-2-report.md", os.path.join(ROOT, "reports", "WP-06A-2-report.md")),
    ("01-docs-reports", "docs/PICO-INPUT-AND-LOCOMOTION.md", os.path.join(ROOT, "docs", "PICO-INPUT-AND-LOCOMOTION.md")),
    ("01-docs-reports", "docs/PICO-RUNTIME-ARCHITECTURE.md", os.path.join(ROOT, "docs", "PICO-RUNTIME-ARCHITECTURE.md")),
    ("01-docs-reports", "docs/INTERACTION-SPEC.md", os.path.join(ROOT, "docs", "INTERACTION-SPEC.md")),
    ("01-docs-reports", "docs/ROADMAP.md", os.path.join(ROOT, "docs", "ROADMAP.md")),
    # 02 输入系统源码
    ("02-input-src", "pico-spatial/app/src/main/java/.../input/InputTypes.kt", os.path.join(SRC, "input", "InputTypes.kt")),
    ("02-input-src", "pico-spatial/app/src/main/java/.../input/ControllerInput.kt", os.path.join(SRC, "input", "ControllerInput.kt")),
    ("02-input-src", "pico-spatial/app/src/main/java/.../input/HandTrackingInput.kt", os.path.join(SRC, "input", "HandTrackingInput.kt")),
    ("02-input-src", "pico-spatial/app/src/main/java/.../input/HeadPoseProvider.kt", os.path.join(SRC, "input", "HeadPoseProvider.kt")),
    ("02-input-src", "pico-spatial/app/src/main/java/.../input/InteractionRay.kt", os.path.join(SRC, "input", "InteractionRay.kt")),
    ("02-input-src", "pico-spatial/app/src/main/java/.../input/InputActionRouter.kt", os.path.join(SRC, "input", "InputActionRouter.kt")),
    # 03 移动/碰撞源码
    ("03-locomotion-src", "pico-spatial/app/src/main/java/.../locomotion/LocomotionController.kt", os.path.join(SRC, "locomotion", "LocomotionController.kt")),
    ("03-locomotion-src", "pico-spatial/app/src/main/java/.../locomotion/PlayerCollision.kt", os.path.join(SRC, "locomotion", "PlayerCollision.kt")),
    ("03-locomotion-src", "pico-spatial/app/src/main/java/.../locomotion/TeleportController.kt", os.path.join(SRC, "locomotion", "TeleportController.kt")),
    ("03-locomotion-src", "pico-spatial/app/src/main/java/.../locomotion/InteractionButton.kt", os.path.join(SRC, "locomotion", "InteractionButton.kt")),
    ("03-locomotion-src", "pico-spatial/app/src/main/java/.../locomotion/LoadingBackdrop.kt", os.path.join(SRC, "locomotion", "LoadingBackdrop.kt")),
    # 04 运行时/UI 修改源码
    ("04-runtime-ui-src", "pico-spatial/app/src/main/java/.../runtime/WorldSceneController.kt", os.path.join(SRC, "runtime", "WorldSceneController.kt")),
    ("04-runtime-ui-src", "pico-spatial/app/src/main/java/.../runtime/SpawnAndRecovery.kt", os.path.join(SRC, "runtime", "SpawnAndRecovery.kt")),
    ("04-runtime-ui-src", "pico-spatial/app/src/main/java/.../runtime/LocalSettingsStore.kt", os.path.join(SRC, "runtime", "LocalSettingsStore.kt")),
    ("04-runtime-ui-src", "pico-spatial/app/src/main/java/.../ui/StationControlPanel.kt", os.path.join(SRC, "ui", "StationControlPanel.kt")),
    ("04-runtime-ui-src", "pico-spatial/app/src/main/java/.../content/HomeStage.kt", os.path.join(SRC, "content", "HomeStage.kt")),
    ("04-runtime-ui-src", "pico-spatial/app/build.gradle.kts", os.path.join(PICO, "app", "build.gradle.kts")),
    # 05 实测证据日志（已裁剪）
    ("05-evidence-logs", "logs/evidence-real-input.log", os.path.join(B, "evidence-real-input.log")),
    ("05-evidence-logs", "logs/evidence-provider-status.log", os.path.join(B, "evidence-provider-status.log")),
    ("05-evidence-logs", "logs/evidence-2026-load.log", os.path.join(B, "evidence-2026-load.log")),
    ("05-evidence-logs", "logs/evidence-2126-load.log", os.path.join(B, "evidence-2126-load.log")),
    ("05-evidence-logs", "logs/evidence-motion-collision.log", os.path.join(B, "evidence-motion-collision.log")),
    ("05-evidence-logs", "logs/evidence-2126-motion.log", os.path.join(B, "evidence-2126-motion.log")),
    ("05-evidence-logs", "logs/test-results.json", os.path.join(B, "test-results.json")),
    ("05-evidence-logs", "logs/apk-info.txt", os.path.join(L, "apk-info.txt")),
    ("05-evidence-logs", "logs/gradle-build.log", os.path.join(L, "gradle-build.log")),
    # 06 实拍截图
    ("06-screenshots", "screenshots/22-final-loading-2026.png", os.path.join(S, "22-final-loading-2026.png")),
    ("06-screenshots", "screenshots/23-final-loaded-2026.png", os.path.join(S, "23-final-loaded-2026.png")),
    ("06-screenshots", "screenshots/24-final-move-forward.png", os.path.join(S, "24-final-move-forward.png")),
    ("06-screenshots", "screenshots/25-final-loading-2126.png", os.path.join(S, "25-final-loading-2126.png")),
    ("06-screenshots", "screenshots/26-final-loaded-2126.png", os.path.join(S, "26-final-loaded-2126.png")),
    ("06-screenshots", "screenshots/01-loaded-2026-panel.png", os.path.join(S, "01-loaded-2026-panel.png")),
    ("06-screenshots", "screenshots/13-teleport-target.png", os.path.join(S, "13-teleport-target.png")),
    ("06-screenshots", "screenshots/19-snap-turn.png", os.path.join(S, "19-snap-turn.png")),
    ("06-screenshots", "screenshots/06-2126-recheck.png", os.path.join(S, "06-2126-recheck.png")),
    # 07 工具脚本
    ("07-tools", "tools/pico/start-emulator-nvidia.ps1", os.path.join(ROOT, "tools", "pico", "start-emulator-nvidia.ps1")),
    ("07-tools", "tools/pico/build-bundle-wp06a2.py", os.path.join(ROOT, "tools", "pico", "build-bundle-wp06a2.py")),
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
    entries, missing, secret_hits = [], [], []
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

    file_list = ["# WP-06A-2 验收包文件清单\n"]
    for e in entries:
        file_list.append(f"- `{e['path']}` ({e['sizeBytes']} B) `sha256:{e['sha256']}`")

    manifest = {
        "bundle": "WP-06A-2-review-bundle",
        "generatedAt": datetime.now().isoformat(timespec="seconds"),
        "fileCount": len(entries),
        "excluded": [
            "pico-spatial/app/build/outputs/apk/**/*.apk (502.56 MB APK)",
            "pico-spatial/app/src/main/assets/models/*.glb (大型 GLB)",
            "E:/XR-Dev/ (PICO SDK、模拟器镜像、Gradle 缓存)",
            "完整原始 logcat（约 50 MB，仅保留裁剪后的证据日志）",
            "账号凭据、Token 与 MCP auth_token",
        ],
        "files": [{k: v for k, v in e.items() if k != "src"} for e in entries],
    }

    with zipfile.ZipFile(OUT_ZIP, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as zf:
        for e in entries:
            zf.write(e["src"], f"{ARC_ROOT}/{e['path']}")
        zf.writestr(f"{ARC_ROOT}/FILE-LIST.md", "\n".join(file_list) + "\n")
        zf.writestr(f"{ARC_ROOT}/MANIFEST.json", json.dumps(manifest, ensure_ascii=False, indent=2))

    with zipfile.ZipFile(OUT_ZIP, "r") as zf:
        bad = zf.testzip()
        count = len(zf.namelist())
    zsha = sha256_file(OUT_ZIP)
    zbytes = os.path.getsize(OUT_ZIP)
    with open(OUT_SHA, "w", encoding="utf-8") as f:
        f.write(f"{zsha}  WP-06A-2-review-bundle.zip\n")
    verify = {
        "ok": (bad is None and len(missing) == 0 and len(secret_hits) == 0),
        "testzip": "OK" if bad is None else bad,
        "entriesInZip": count,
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
