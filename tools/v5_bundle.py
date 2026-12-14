"""Build the UNITY-XR V5 review bundle (excludes APK/VRCW binaries), manifest, sha256 and verify JSON."""
import hashlib, json, os, zipfile
from datetime import datetime
from pathlib import Path

ROOT = Path(r"E:\TokyoPlatformXR")
REP = ROOT / "reports"
NAME = "UNITY-XR-V5"
ZIP = REP / f"{NAME}-review-bundle.zip"
FILES = []

def add(rel):
    p = ROOT / rel
    if p.is_file():
        FILES.append((rel.replace("\\", "/"), p))
    else:
        print("MISSING", rel)

def add_dir(rel):
    base = ROOT / rel
    if not base.exists():
        print("MISSING DIR", rel); return
    for p in sorted(base.rglob("*")):
        if p.is_file():
            FILES.append((str(p.relative_to(ROOT)).replace("\\", "/"), p))

# Evidence, tutorials, VRC cameras
add_dir("builds/V5-evidence")
add_dir("builds/V5-PICO/tutorial")
add_dir("builds/V5-PICO/cutout")
add_dir("builds/V5-VRC/vrc-shots")

# PICO source
for f in ["RailInput.cs", "HandVisuals.cs", "RailBoard.cs", "StationGame.cs", "StationItems.cs", "StationAtmosphere.cs"]:
    add(f"pico-unity/Assets/Koenji/Runtime/{f}")
for f in ["KoenjiBuild.cs", "PlayCheck.cs", "V45PicoSequence.cs", "V5TutorialShots.cs", "V5PerfAudit.cs", "V5EchoCheck.cs", "V5CutoutShot.cs"]:
    add(f"pico-unity/Assets/Koenji/Editor/{f}")
add("pico-unity/Assets/Resources/PXR_ProjectSetting.asset")
add_dir("pico-unity/Assets/Resources/Brand")
add_dir("pico-unity/Assets/Resources/Tutorial")
add("pico-unity/Assets/Koenji/Textures/AppIcon.png")
add("pico-unity/Assets/StationData/Astra02/Shaders/StationSurface.cginc")
add("pico-unity/Assets/Resources/Shaders/StationCutoutFast.shader")

# VRC source + render
for f in ["PersonalMenuController.cs", "StationTerminalController.cs"]:
    add(f"research/ASTRA-02-worktree/vrc-world-test/Assets/TokyoPlatform/Scripts/{f}")
add("research/ASTRA-02-worktree/vrc-world-test/Assets/TokyoPlatform/Astra02/Editor/Astra02Render.cs")

# Tools / docs
for f in ["tools/v5_evidence.py", "tools/v5_v51_evidence.py", "tools/v5_v52_evidence.py", "tools/v5_bundle.py", "tools/v5_device_perf.ps1", "tools/v5_longrun.ps1", "tools/v5_final_perf_suite.ps1", "tools/v5_cutout_suite.ps1", "tools/make_echo_brand.py", "tools/make_echo_theme.py", "docs/V5-RELEASE-READINESS.md", "docs/V5.2-PERF-BASELINE.md", "STATUS.md", "AGENTS.md", "handover/ASTRA-V4.md"]:
    add(f)

# Reports (written before bundle call)
for f in ["UNITY-XR-V5-report.md", "UNITY-XR-V5-FILE-LIST.md", "UNITY-XR-V5-MANIFEST.json"]:
    add(f"reports/{f}")

# dedupe preserve order
seen = set(); uniq = []
for rel, p in FILES:
    if rel not in seen:
        seen.add(rel); uniq.append((rel, p))
FILES = uniq

def sha(p):
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""):
            h.update(b)
    return h.hexdigest()

# External binary artifacts (not in bundle)
artifacts = {}
for rel in ["builds/UNITY-XR/Koenji-XR-V5.apk", "builds/V5-VRC/TokyoPlatform-V5.vrcw"]:
    p = ROOT / rel
    if p.exists():
        artifacts[rel] = {"bytes": p.stat().st_size, "sha256": sha(p)}
for rel in ["builds/UNITY-XR/Koenji-XR-V4.5.apk", "builds/V4.5-VRC/TokyoPlatform-V4.5.vrcw"]:
    p = ROOT / rel
    if p.exists():
        artifacts[rel] = {"bytes": p.stat().st_size, "sha256": sha(p)}

# Manifest + file list
entries = []
for rel, p in FILES:
    if rel in ("reports/UNITY-XR-V5-FILE-LIST.md", "reports/UNITY-XR-V5-MANIFEST.json"):
        continue
    entries.append({"path": rel, "bytes": p.stat().st_size, "sha256": sha(p)})
manifest = {
    "task": NAME,
    "generated": datetime.now().astimezone().isoformat(timespec="seconds"),
    "base": "UNITY-XR-V4.5",
    "device": "PICO B3110 PB3110MGLC070182B / Adreno 840 / Android 16 / hand tracking on",
    "artifacts_external": artifacts,
    "files": entries,
    "notes": "UNITY-XR V5.1/V5.2 — 《百年の残響 — Echoes of a Century》/《百年残响》 (Pasukalu). APK and VRCW are intentionally excluded from the bundle; hashes above identify the delivered binaries. V5.2: 2126 Cutout foliage isolated as the GPU bottleneck; CutoutFast improved 44 -> 66-71 FPS but still below 90; 6-min longrun / continuous walk+transit / final clean 2126 capture blocked by HMD sleep + PICO VrGuardian. See docs/V5.2-PERF-BASELINE.md.",
}
(REP / f"{NAME}-MANIFEST.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding="utf-8")

lines = [f"# {NAME} — 验收包文件清单", "",
         f"生成：{manifest['generated']}；包内文件 {len(entries) + 2} 个（不含 APK/VRCW 二进制）。", "",
         "## 外部交付二进制（未放入包内，哈希见 MANIFEST.json）", ""]
for rel, a in artifacts.items():
    lines.append(f"- `{rel}` — {a['bytes']:,} B · `{a['sha256']}`")
lines += ["", "## 包内主要文件", ""]
for e in entries:
    lines.append(f"- `{e['path']}` — {e['bytes']:,} B · `{e['sha256'][:16]}…`")
lines += ["", "## 真机证据说明", "",
          "- V5.2 证据：`builds/V5-evidence/v52/`（真机 2026/2126 日志、Cutout 探针与 `2126-bottleneck-isolation.png`、`2026-2126-summary.png`、Cutout LOD 对比、`10-echo-reunion.png`）；`docs/V5.2-PERF-BASELINE.md`。V5.1 证据在 `builds/V5-evidence/v51/`；旧 V5.0 基线保留在 `builds/V5-evidence/` 根目录。",
          "- 真机性能原始完整 logcat 位于 `logs/V5/ab1|ab2|modes1|modes2|fast2126`（体积较大，未全部入包；过滤摘录在 v51/logs）。",
          "- 画面证据：`builds/V5-PICO/tutorial/*.png` 与 `builds/V5-VRC/vrc-shots/*.png` 为 Editor 实际渲染；PICO VR 层不能 `screencap`，未将 Editor 画面冒充真机截图。",
          "- V5.2 未完成项：2126 最终干净读数、6 min 长跑（步行+完整穿越）、最终 Auto 2126、物理手势/单手/坐姿/休眠、真机开始门/教程/残响之环、VRChat 客户端/PCVR/多人。原因与步骤见 `docs/V5.2-PERF-BASELINE.md` 与报告 §0.1。High 上限未降低（2126 High 18 FPS / 2026 High 30 FPS）。", ""]
(REP / f"{NAME}-FILE-LIST.md").write_text("\n".join(lines) + "\n", encoding="utf-8")

# Add FILE-LIST to zip if it exists (MANIFEST stays external + optional)
for extra in [f"reports/{NAME}-FILE-LIST.md"]:
    p = ROOT / extra
    if p.exists() and extra not in [r for r, _ in FILES]:
        FILES.append((extra, p))

with zipfile.ZipFile(ZIP, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as z:
    for rel, p in FILES:
        z.write(p, f"{NAME}/{rel}")
    # include manifest too
    z.write(REP / f"{NAME}-MANIFEST.json", f"{NAME}/reports/{NAME}-MANIFEST.json")

zsize = ZIP.stat().st_size
zhash = sha(ZIP)
(REP / f"{NAME}-review-bundle.zip.sha256").write_text(f"{zhash}  {ZIP.name}\n", encoding="ascii")
with zipfile.ZipFile(ZIP) as z:
    bad = z.testzip()
    names = z.namelist()
verify = {
    "task": NAME,
    "bundle": ZIP.name,
    "bytes": zsize,
    "sha256": zhash,
    "entries": len(names),
    "testzip_bad": bad,
    "verified": bad is None,
    "artifacts_external": artifacts,
    "generated": manifest["generated"],
}
(REP / f"{NAME}-review-bundle.zip.verify.json").write_text(json.dumps(verify, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps(verify, ensure_ascii=False, indent=2))
