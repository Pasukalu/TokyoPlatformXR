"""Build the compact UNITY-XR V5.4 review bundle, manifest, sha256 and verify JSON."""
import hashlib, json, zipfile
from datetime import datetime
from pathlib import Path

ROOT = Path(r"E:\TokyoPlatformXR")
REP = ROOT / "reports"
NAME = "UNITY-XR-V5.4"
ZIP = REP / f"{NAME}-review-bundle.zip"
FILES = []

def add(rel):
    p = ROOT / rel
    if p.is_file(): FILES.append((rel.replace("\\", "/"), p))
    else: print("MISSING", rel)

def add_dir(rel):
    base = ROOT / rel
    if not base.exists(): print("MISSING DIR", rel); return
    for p in sorted(base.rglob("*")):
        if p.is_file(): FILES.append((str(p.relative_to(ROOT)).replace("\\", "/"), p))

# reports / handover / docs / status
for rel in [
    "reports/UNITY-XR-V5.4-report.md",
    "handover/UNITY-XR-V5.3.md", "handover/UNITY-XR-V5.4.md",
    "docs/V5.2-PERF-BASELINE.md", "docs/V5-RELEASE-READINESS.md",
    "STATUS.md", "AGENTS.md", "README.md",
    "reports/UNITY-XR-V5-report.md",
]:
    add(rel)

# evidence (contacts, filtered logs, README) + selected images
add_dir("builds/V5.4-evidence")
for n in ["Title", "Question", "Boat0", "Boat1", "Welcome0", "Welcome1", "Home0", "Home1", "Journal", "Frame1", "Frame3", "Frame5", "Frame7", "Frame8"]:
    add(f"builds/Tide/{n}.png")

# source (key files; full source/assets are synced to GitHub)
for rel in [
    "pico-unity/Assets/Koenji/Runtime/StationGame.cs",
    "pico-unity/Assets/Koenji/Runtime/StationItems.cs",
    "pico-unity/Assets/Koenji/Runtime/RailBoard.cs",
    "pico-unity/Assets/Koenji/Editor/KoenjiBuild.cs",
    "pico-unity/Assets/Koenji/Editor/V5EchoCheck.cs",
    "pico-unity/Assets/Tide/TidePost.cs",
    "pico-unity/Assets/Tide/GroveRuntime.cs",
    "pico-unity/Assets/Tide/GroveTiles.cs",
    "pico-unity/Assets/Tide/GroveCanopy.shader",
    "pico-unity/Assets/Tide/Tide.shader",
    "pico-unity/Assets/Tide/Editor/TideAtelier.cs",
    "pico-unity/Assets/Tide/Editor/GrovePress.cs",
    "pico-unity/Assets/Resources/Shaders/StationCutoutFast.shader",
    "pico-unity/Assets/StationData/Astra02/Shaders/StationSurface.cginc",
    "pico-unity/Assets/Koenji/Shaders/V4Water.cginc",
    "research/ASTRA-02-worktree/vrc-world-test/Assets/Tide/Editor/TideBuild.cs",
    "research/ASTRA-02-worktree/vrc-world-test/Assets/Tide/TidePost.cs",
    "research/ASTRA-02-worktree/vrc-world-test/Assets/Tide/TideKey.cs",
    "research/ASTRA-02-worktree/vrc-world-test/Assets/Tide/Editor/TideAtelier.cs",
    "research/ASTRA-02-worktree/vrc-world-test/Assets/TokyoPlatform/Astra02/Editor/Astra02Render.cs",
    "research/ASTRA-02-worktree/vrc-world-test/Assets/TokyoPlatform/Astra02/Editor/Astra02Build.cs",
    "research/ASTRA-02-worktree/vrc-world-test/Assets/TokyoPlatform/Scripts/PersonalMenuController.cs",
    "research/ASTRA-02-worktree/vrc-world-test/Assets/TokyoPlatform/Scripts/StationTerminalController.cs",
    "research/ASTRA-02-worktree/vrc-world-test/Assets/TokyoPlatform/Scripts/CenturyMemoryArchive.cs",
    "tools/v5_v54_suite.ps1", "tools/v5_longrun.ps1", "tools/v5_v54_evidence.py",
    "tools/tide/atelier.py", "tools/tide/press.py", "tools/tide/score.py", "tools/tide/link.py",
]:
    add(rel)

# dedupe
seen = set(); uniq = []
for rel, p in FILES:
    if rel not in seen and p.exists(): seen.add(rel); uniq.append((rel, p))
FILES = uniq

def sha(p):
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""): h.update(b)
    return h.hexdigest()

artifacts = {}
for rel in [
    "builds/UNITY-XR/Koenji-XR-V5.4.apk", "builds/V5-VRC/TokyoPlatform-V5.4.vrcw",
    "builds/UNITY-XR/Koenji-XR-V5.apk", "builds/V5-VRC/TokyoPlatform-V5.vrcw",
    "builds/UNITY-XR/Koenji-XR-V4.5.apk", "builds/V4.5-VRC/TokyoPlatform-V4.5.vrcw",
    "builds/Tide/Tide-Post.mp4",
]:
    p = ROOT / rel
    if p.exists(): artifacts[rel] = {"bytes": p.stat().st_size, "sha256": sha(p)}

entries = []
for rel, p in FILES:
    if rel.startswith("reports/UNITY-XR-V5.4-"): continue
    entries.append({"path": rel, "bytes": p.stat().st_size, "sha256": sha(p)})

manifest = {
    "task": NAME,
    "generated": datetime.now().astimezone().isoformat(timespec="seconds"),
    "base": "UNITY-XR-V5.2 / V5.3 Tide candidate",
    "device": "PICO Space Pro B3110 PB3110MGLC070182B / Adreno 840 / Android 16",
    "artifacts_external": artifacts,
    "files": entries,
    "notes": "Compact V5.4 bundle: reports, handover, evidence contacts/logs, key source and tools. APK/VRCW/Movie/Unity Library are external (hashes above; large source/assets synced to GitHub Pasukalu/TokyoPlatformXR). V5.4 real-device performance/Grove A/B/longrun/self-test were blocked by HMD sleep + PICO VrGuardian and remain unverified; V5.2 real-device baseline is included in the report.",
}
(REP / f"{NAME}-MANIFEST.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding="utf-8")

lines = [f"# {NAME} — 精简验收包文件清单", "",
         f"生成：{manifest['generated']}；包内文件 {len(entries) + 2} 个（不含 APK/VRCW/视频/大型资产）。", "",
         "## 外部交付二进制（未入包，哈希见 MANIFEST.json）", ""]
for rel, a in artifacts.items():
    lines.append(f"- `{rel}` — {a['bytes']:,} B · `{a['sha256']}`")
lines += ["", "## 说明", "",
          "- PICO V5.4：`5.4.0/540`，`Station.unity` + TidePost；VRC V5.4：`TideCandidate.unity`，35 Udon 脚本；V5.2 稳定版保留未覆盖。",
          "- 潮汐邮局双分支/归档/图鉴/重玩：PICO Editor ArtProof 通过（`TIDE BOTH REPLIES PASS`）；VRC Editor Proof/18 图通过；**VRC 客户端/PCVR/多人未测**。",
          "- 真机：V5.4 性能、`v5grove=0/1` A/B、6 min 长跑、`v5tide` 落盘、物理输入 **未采集**（HMD 休眠/Guardian；不以 Editor/模拟器冒充）；已附 V5.2 真机基线（2026 Comfort 90.0 FPS、2126 CutoutFast 66–71 FPS、High 未降）。",
          "- 演示视频 `builds/Tide/Tide-Post.mp4` 为 V5.3/V5.4 同一 TideCandidate 场景 Editor 逐帧宣传片（非头显/客户端录屏），未入包；截图见 `builds/V5.4-evidence/*contact.png` 与 `builds/Tide`、`builds/V5-VRC/v5.4-shots`。",
          "- 复测：`tools/v5_v54_suite.ps1 -WaitMinutes 15 -LongRunMinutes 6`；细节见 `handover/UNITY-XR-V5.4.md`，未完成项见报告 §5–§6。", ""]
(REP / f"{NAME}-FILE-LIST.md").write_text("\n".join(lines) + "\n", encoding="utf-8")

for extra in [f"reports/{NAME}-FILE-LIST.md"]:
    p = ROOT / extra
    if p.exists(): FILES.append((extra, p))

with zipfile.ZipFile(ZIP, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as z:
    for rel, p in FILES: z.write(p, f"{NAME}/{rel}")
    z.write(REP / f"{NAME}-MANIFEST.json", f"{NAME}/reports/{NAME}-MANIFEST.json")

zsize = ZIP.stat().st_size; zhash = sha(ZIP)
(REP / f"{NAME}-review-bundle.zip.sha256").write_text(f"{zhash}  {ZIP.name}\n", encoding="ascii")
with zipfile.ZipFile(ZIP) as z:
    bad = z.testzip(); names = z.namelist()
verify = {"task": NAME, "bundle": ZIP.name, "bytes": zsize, "sha256": zhash, "entries": len(names),
          "testzip_bad": bad, "verified": bad is None, "artifacts_external": artifacts,
          "generated": manifest["generated"]}
(REP / f"{NAME}-review-bundle.zip.verify.json").write_text(json.dumps(verify, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps(verify, ensure_ascii=False, indent=2))
