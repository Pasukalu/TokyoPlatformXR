# -*- coding: utf-8 -*-
"""WP-06A-3 验收审查包构建：排除 APK/GLB/SDK/缓存/全量 logcat/敏感信息；截图压缩为 JPEG 证据。"""
import hashlib, json, os, re, sys, zipfile, glob
from datetime import datetime
from PIL import Image

ROOT = r"E:\TokyoPlatformXR"
PICO = os.path.join(ROOT, "pico-spatial")
L = os.path.join(ROOT, "logs", "WP-06A-3")
B = os.path.join(L, "bundle")
S = os.path.join(L, "screenshots")
SRC = os.path.join(PICO, "app", "src", "main", "java", "com", "pasukalu", "tokyoplatformxr")

OUT_ZIP = os.path.join(ROOT, "reports", "WP-06A-3-review-bundle.zip")
OUT_SHA = OUT_ZIP + ".sha256"
OUT_VERIFY = os.path.join(ROOT, "reports", "WP-06A-3-review-bundle.verify.json")
ARC = "WP-06A-3-review-bundle"

# 关键截图 → 压缩 JPEG 证据
SHOTS = {
 "01-startup.png": "01-startup-2026.jpg",
 "07-menu-real-open-en.png": "02-real-menu-open-en.jpg",
 "25-menu-zh.png": "03-menu-zh.jpg",
 "26-menu-ja.png": "04-menu-ja.jpg",
 "27-menu-en.png": "05-menu-en.jpg",
 "20-loaded-2026.png": "06-loaded-2026.jpg",
 "21-held-can-opened.png": "07-held-can-opened.jpg",
 "22-held-can-empty.png": "08-held-can-empty.jpg",
 "32-seated-2026-fixed.png": "09-seated-2026-fixed.jpg",
 "34-dev-panel.png": "10-devtools.jpg",
 "35-near-vending.png": "11-near-vending.jpg",
 "36-held-drink-empty2.png": "12-drink-empty.jpg",
 "28-2126-loaded.png": "13-loaded-2126.jpg",
 "29-seated-2126.png": "14-seated-2126.jpg",
 "30-photo-mode-2126.png": "15-photo-mode-2126.jpg",
 "24-photo-mode.png": "16-photo-mode-2026.jpg",
}
SHOT_DIR = os.path.join(B, "screenshots")
os.makedirs(SHOT_DIR, exist_ok=True)
shot_entries = []
for src_name, dst_name in SHOTS.items():
    src = os.path.join(S, src_name)
    if not os.path.isfile(src):
        continue
    dst = os.path.join(SHOT_DIR, dst_name)
    im = Image.open(src).convert("RGB")
    im.thumbnail((1600, 1600), Image.LANCZOS)
    im.save(dst, "JPEG", quality=84, optimize=True)

SPEC = [
 ("01-docs-reports", "STATUS.md", os.path.join(ROOT, "STATUS.md")),
 ("01-docs-reports", "AGENTS.md", os.path.join(ROOT, "AGENTS.md")),
 ("01-docs-reports", "reports/WP-06A-3-report.md", os.path.join(ROOT, "reports", "WP-06A-3-report.md")),
 ("01-docs-reports", "docs/PICO-INTERACTION-ARCHITECTURE.md", os.path.join(ROOT, "docs", "PICO-INTERACTION-ARCHITECTURE.md")),
 ("01-docs-reports", "docs/INTERACTION-SPEC.md", os.path.join(ROOT, "docs", "INTERACTION-SPEC.md")),
 ("01-docs-reports", "docs/SETTINGS-SCHEMA.md", os.path.join(ROOT, "docs", "SETTINGS-SCHEMA.md")),
 ("01-docs-reports", "docs/ROADMAP.md", os.path.join(ROOT, "docs", "ROADMAP.md")),
 ("01-docs-reports", "docs/PICO-INPUT-AND-LOCOMOTION.md", os.path.join(ROOT, "docs", "PICO-INPUT-AND-LOCOMOTION.md")),
 ("01-docs-reports", "docs/PICO-RUNTIME-ARCHITECTURE.md", os.path.join(ROOT, "docs", "PICO-RUNTIME-ARCHITECTURE.md")),
 ("02-src", "pico-spatial/app/src/main/AndroidManifest.xml", os.path.join(PICO, "app", "src", "main", "AndroidManifest.xml")),
 ("02-src", "pico-spatial/app/build.gradle.kts", os.path.join(PICO, "app", "build.gradle.kts")),
 ("02-src", "pico-spatial/app/src/main/assets/config/item-catalog.json", os.path.join(PICO, "app", "src", "main", "assets", "config", "item-catalog.json")),
 ("03-tools", "tools/pico/build-bundle-wp06a3.py", os.path.join(ROOT, "tools", "pico", "build-bundle-wp06a3.py")),
 ("03-tools", "tools/pico/start-emulator-nvidia.ps1", os.path.join(ROOT, "tools", "pico", "start-emulator-nvidia.ps1")),
 ("04-evidence", "logs/test-results.json", os.path.join(B, "test-results.json")),
 ("04-evidence", "logs/apk-info.txt", os.path.join(L, "apk-info.txt")),
 ("04-evidence", "logs/release-sign-info.txt", os.path.join(L, "release-sign-info.txt")),
 ("04-evidence", "logs/evidence-menu-real-input.log", os.path.join(B, "evidence-menu-real-input.log")),
 ("04-evidence", "logs/evidence-settings-persistence.log", os.path.join(B, "evidence-settings-persistence.log")),
 ("04-evidence", "logs/evidence-items-facilities.log", os.path.join(B, "evidence-items-facilities.log")),
 ("04-evidence", "logs/evidence-seat-era.log", os.path.join(B, "evidence-seat-era.log")),
 ("04-evidence", "logs/evidence-performance.log", os.path.join(B, "evidence-performance.log")),
 ("04-evidence", "logs/evidence-release-isolation.log", os.path.join(B, "evidence-release-isolation.log")),
 ("04-evidence", "logs/evidence-hand-permission.log", os.path.join(B, "evidence-hand-permission.log")),
]
# 全部 Kotlin 源码
for kt in sorted(glob.glob(os.path.join(SRC, "**", "*.kt"), recursive=True)):
    rel = os.path.relpath(kt, PICO).replace("\\", "/")
    SPEC.append(("02-src", f"pico-spatial/{rel}", kt))
# 截图证据
for dst_name in sorted(os.listdir(SHOT_DIR)):
    SPEC.append(("05-screenshots", f"screenshots/{dst_name}", os.path.join(SHOT_DIR, dst_name)))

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

entries, missing, secret_hits = [], [], []
text_scanned = 0
for cat, arc, src in SPEC:
    if not os.path.isfile(src):
        missing.append(src); continue
    ext = os.path.splitext(src)[1].lower()
    if ext in TEXT_EXT:
        text_scanned += 1
        try:
            txt = open(src, encoding="utf-8", errors="replace").read()
        except Exception:
            txt = ""
        for pat in SECRET_PATTERNS:
            if pat.search(txt):
                secret_hits.append({"path": arc}); break
    entries.append({"category": cat, "path": arc, "src": src,
                    "sizeBytes": os.path.getsize(src), "sha256": sha256_file(src)})

if secret_hits:
    print("SECRET HIT", secret_hits); sys.exit(2)

file_list = ["# WP-06A-3 审查包文件清单\n"]
for e in entries:
    file_list.append(f"- `{e['path']}` ({e['sizeBytes']} B) `sha256:{e['sha256']}`")

manifest = {
    "bundle": ARC,
    "generatedAt": datetime.now().isoformat(timespec="seconds"),
    "fileCount": len(entries),
    "excluded": [
        "APK（debug 502.93 MB / release unsigned 495.72 MB）",
        "pico-spatial/app/src/main/assets/models/*.glb（大型 GLB）",
        "E:/XR-Dev/ PICO SDK、模拟器镜像、Gradle 缓存",
        "完整原始 logcat（仅保留裁剪证据日志）",
        "账号凭据、Token 与 MCP auth_token",
    ],
    "files": [{k: v for k, v in e.items() if k != "src"} for e in entries],
}
with zipfile.ZipFile(OUT_ZIP, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as zf:
    for e in entries:
        zf.write(e["src"], f"{ARC}/{e['path']}")
    zf.writestr(f"{ARC}/FILE-LIST.md", "\n".join(file_list) + "\n")
    zf.writestr(f"{ARC}/MANIFEST.json", json.dumps(manifest, ensure_ascii=False, indent=2))
with zipfile.ZipFile(OUT_ZIP, "r") as zf:
    bad = zf.testzip(); count = len(zf.namelist())
zsha = sha256_file(OUT_ZIP); zbytes = os.path.getsize(OUT_ZIP)
with open(OUT_SHA, "w", encoding="utf-8") as f:
    f.write(f"{zsha}  WP-06A-3-review-bundle.zip\n")
verify = {
    "ok": bad is None and len(missing) == 0 and len(secret_hits) == 0,
    "testzip": "OK" if bad is None else bad,
    "entriesInZip": count, "missing": missing, "textScanned": text_scanned,
    "secretHits": secret_hits, "zipPath": OUT_ZIP, "zipBytes": zbytes,
    "zipMB": round(zbytes / (1024 * 1024), 2), "zipSha256": zsha,
}
with open(OUT_VERIFY, "w", encoding="utf-8") as f:
    json.dump(verify, f, ensure_ascii=False, indent=2)
print(json.dumps(verify, ensure_ascii=False, indent=2))
sys.exit(0 if verify["ok"] else 1)
