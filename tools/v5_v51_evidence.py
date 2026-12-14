"""Assemble V5.1 evidence (brand, real-device perf, tutorial/VRC shots) into builds/V5-evidence/v51."""
import re, shutil, csv
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(r"E:\TokyoPlatformXR")
OUT = ROOT / "builds" / "V5-evidence" / "v51"
OUT.mkdir(parents=True, exist_ok=True)
LOG = ROOT / "logs" / "V5"
FONT = r"C:\Windows\Fonts\msyh.ttc"
FONTB = r"C:\Windows\Fonts\msyhbd.ttc"

# ---- collect perf rows
def rows(dirname):
    res = []
    for f in sorted((LOG / dirname).glob("*.log")):
        txt = f.read_text(encoding="utf-8", errors="ignore")
        for m in re.finditer(r"V5PERF .*", txt):
            line = m.group(0)
            def g(k, d=""):
                mm = re.search(k + r"=([^ ]+)", line)
                return mm.group(1) if mm else d
            res.append(dict(run=f.stem, dir=dirname, quality=g("mode"), fps=float(g("fps", "0")), avg=float(g("avgMs", "0")),
                            p95=float(g("p95Ms", "0")), p99=float(g("p99Ms", "0")), max=float(g("maxMs", "0")),
                            drops=float(g("dropPct", "0").rstrip("%")), severe=g("severe"), scale=g("scale"), ffr=g("ffr"),
                            shadow=g("shadowM"), aa=g("aa")))
    return res

runs26 = rows("ab1") + rows("ab2") + rows("modes1")
runs2126 = rows("modes2")
# group
def group(rs):
    d = {}
    for r in rs:
        d.setdefault(r["run"], []).append(r)
    out = []
    for k, v in d.items():
        out.append(dict(run=k, n=len(v), fps=sum(x["fps"] for x in v) / len(v), fmin=min(x["fps"] for x in v), fmax=max(x["fps"] for x in v),
                        p95=sum(x["p95"] for x in v) / len(v), drops=sum(x["drops"] for x in v) / len(v), quality=v[0]["quality"],
                        scale=v[0]["scale"], ffr=v[0]["ffr"], shadow=v[0]["shadow"], aa=v[0]["aa"], dir=v[0]["dir"]))
    return out

g26, g2126 = group(runs26), group(runs2126)

# ---- PxrMetric
def pxr(dirname):
    out = {}
    for f in sorted((LOG / dirname).glob("*.log")):
        txt = f.read_text(encoding="utf-8", errors="ignore")
        ms = re.findall(r"PxrMetric: (FPS=.*?Pkg=com\.pasukalu[^\n]*)", txt)
        if not ms: continue
        rows_ = []
        for s in ms:
            def g(k):
                m = re.search(k + r"=([^,]+)", s); return m.group(1) if m else ""
            rows_.append(dict(fps=g("FPS"), cpu=g("FrmCpu"), gpu=g("FrmGpu"), gpupct=g("GPU"), temp=g("GPUTemp")))
        # last non-zero GPU sample
        good = [r for r in rows_ if r["gpu"] and not r["gpu"].startswith("0") and r["fps"].split("/")[0] not in ("", "0")]
        if good: out[f.stem] = good[-1]
    return out
pxr26 = pxr("ab1"); pxr26.update(pxr("ab2")); pxr26.update(pxr("modes1"))
pxr2126 = pxr("modes2")
# fast2126 logs only have startup; record note
fast_pxr = pxr("fast2126")

with open(OUT / "perf-2026.csv", "w", newline="", encoding="utf-8-sig") as f:
    w = csv.writer(f); w.writerow(["run", "windows", "quality", "fps_avg", "fps_min", "fps_max", "p95_ms", "dropPct_avg", "scale", "ffr", "shadowM", "aa", "build"])
    for r in g26:
        w.writerow([r["run"], r["n"], r["quality"], f"{r['fps']:.1f}", f"{r['fmin']:.1f}", f"{r['fmax']:.1f}", f"{r['p95']:.2f}", f"{r['drops']:.1f}", r["scale"], r["ffr"], r["shadow"], r["aa"], r["dir"]])
with open(OUT / "perf-2126-prefast.csv", "w", newline="", encoding="utf-8-sig") as f:
    w = csv.writer(f); w.writerow(["run", "windows", "quality", "fps_avg", "fps_min", "fps_max", "p95_ms", "dropPct_avg", "scale", "ffr", "shadowM", "aa", "build"])
    for r in g2126:
        w.writerow([r["run"], r["n"], r["quality"], f"{r['fps']:.1f}", f"{r['fmin']:.1f}", f"{r['fmax']:.1f}", f"{r['p95']:.2f}", f"{r['drops']:.1f}", r["scale"], r["ffr"], r["shadow"], r["aa"], r["dir"]])

# ---- charts
def chart(path, title, labels, values, target=90, color=(64, 150, 120), w=1300, h=620):
    im = Image.new("RGB", (w, h), (248, 246, 238)); d = ImageDraw.Draw(im)
    f1 = ImageFont.truetype(FONTB, 30); f2 = ImageFont.truetype(FONT, 19); f3 = ImageFont.truetype(FONT, 17)
    d.text((40, 24), title, font=f1, fill=(16, 40, 46))
    left, top, right, bottom = 80, 100, w - 50, h - 110
    mx = 100
    def y(v): return bottom - (bottom - top) * v / mx
    for tv in (0, 30, 60, 90, 100):
        d.line([(left, y(tv)), (right, y(tv))], fill=(214, 209, 194), width=1)
        d.text((left - 46, y(tv) - 12), str(tv), font=f3, fill=(90, 100, 95))
    d.line([(left, y(target)), (right, y(target))], fill=(200, 70, 30), width=3)
    n = len(labels); slot = (right - left) / max(1, n)
    for i, (lb, v) in enumerate(zip(labels, values)):
        x0 = left + i * slot + slot * .18; x1 = left + (i + 1) * slot - slot * .18
        col = color if v >= target * .97 else (212, 130, 60) if v >= 55 else (190, 70, 55)
        d.rounded_rectangle([x0, y(v), x1, bottom], radius=8, fill=col)
        d.text(((x0 + x1) / 2, y(v) - 26), f"{v:.1f}", font=f2, fill=(16, 40, 46), anchor="mm")
        d.text(((x0 + x1) / 2, bottom + 10), lb, font=f3, fill=(40, 55, 55), anchor="ma")
    d.text((40, h - 42), "PICO Space Pro (Adreno 840) real-device V5PERF; red line = 90 Hz target. Source: logs/V5 (ab1/ab2/modes1/modes2).", font=f3, fill=(100, 105, 100))
    im.save(path)

key26_names = ["base70", "beams4", "base70_aa4", "shadow14", "sh10_70", "base78_4", "base74_aa4", "nearA76", "auto", "balanced", "comfort", "high"]
key26_labels = ["base70", "4beams", "AA2+4b", "sh14m", "sh10m", "0.78+4b", "0.74+AA2", "nearA", "Auto(old)", "Balanced", "Comfort2b", "High"]
key26 = [next(r for r in g26 if r["run"] == n) for n in key26_names]
chart(OUT / "perf-2026.png", "V5 2026 — real-device FPS (pre-brand measurements)", key26_labels, [r["fps"] for r in key26])
chart(OUT / "perf-2126-prefast.png", "V5 2126 — before fast material path (GPU 22–55 ms; blocker)", ["Comfort", "Custom4b", "CineWater", "High"], [r["fps"] for r in g2126], color=(190, 70, 55))

# ---- pxr table markdown
def pxr_md(pxr):
    lines = ["| run | FPS | CPU | GPU | GPU% | temp |", "|---|---|---|---|---|---|"]
    for k, v in pxr.items():
        lines.append(f"| {k} | {v['fps']} | {v['cpu']} | {v['gpu']} | {v['gpupct']} | {v['temp']} |")
    return "\n".join(lines)

# ---- copy images & contact sheets
def contact(path, images, cols, labels, title, tw=480, th=270, pad=14, head=70):
    rows = (len(images) + cols - 1) // cols
    w = cols * tw + (cols + 1) * pad; h = head + rows * (th + 40) + pad
    im = Image.new("RGB", (w, h), (14, 30, 35)); d = ImageDraw.Draw(im)
    f1 = ImageFont.truetype(FONTB, 34); f2 = ImageFont.truetype(FONT, 19)
    d.text((pad, 18), title, font=f1, fill=(240, 232, 214))
    for i, (p, lb) in enumerate(zip(images, labels)):
        x = pad + (i % cols) * (tw + pad); y = head + (i // cols) * (th + 40)
        try:
            im_ = Image.open(p).convert("RGB"); im_.thumbnail((tw, th), Image.LANCZOS)
            im.paste(im_, (x + (tw - im_.width) // 2, y + (th - im_.height) // 2))
        except Exception as e:
            d.text((x + 8, y + 8), f"missing {p.name}", font=f2, fill=(240, 120, 100))
        d.text((x, y + th + 6), lb, font=f2, fill=(228, 220, 200))
    im.save(path)

# VRC contact
vrc = sorted((ROOT / "builds/V5-VRC/vrc-shots").glob("*.png"))
contact(OUT / "vrc-contact.png", vrc, 4, [p.stem for p in vrc], "VRChat V5.1 — 12 camera renders (Editor; client/PCVR unverified)")

# tutorial contact
tut_dir = ROOT / "builds/V5-PICO/tutorial"
tut = [tut_dir / n for n in ["00-start.png", "01-welcome.png", "02-menu-open.png", "03-teleport-beacon.png", "04-turn.png", "05-grab-umbrella.png", "06-drop-pill.png", "07-transit-prompt.png", "08-journey-begins.png", "09-hud-objective.png"]]
labels = ["00 品牌开始门", "01 欢迎/虚拟手", "02 五 Tab 菜单", "03 目标光环", "04 转向", "05 咖啡/目标高亮", "06 放下", "07 穿越", "08 拾起十枚残响", "09 HUD 目标"]
contact(OUT / "tutorial-contact.png", tut, 5, labels, "PICO V5.1 — start gate, tutorial ghost hand, highlight & brand UI (Editor)")

# copy selected screenshots & brand
for src, dst in [
    (ROOT / "builds/V5-evidence/brand-sheet.png", OUT / "brand-sheet.png"),
    (tut_dir / "00-start.png", OUT / "00-start-brand.png"),
    (tut_dir / "02-menu-open.png", OUT / "02-menu-brand.png"),
    (ROOT / "builds/UNITY-XR/01-station.png", OUT / "01-station-echo-ring-2026.png"),
    (ROOT / "builds/UNITY-XR/05-leaves.png", OUT / "05-2126-fast-material.png"),
    (ROOT / "builds/UNITY-XR/06-water.png", OUT / "06-2126-water-fast.png"),
    (ROOT / "builds/UNITY-XR/12-memories.png", OUT / "12-menu-echoes.png"),
    (ROOT / "builds/UNITY-XR/13-codex.png", OUT / "13-codex.png"),
]:
    if src.exists(): shutil.copy2(src, dst)

# ---- filtered logs
fdir = OUT / "logs"; fdir.mkdir(exist_ok=True)
pat = re.compile(r"V5READY|V5PERF|V5AUTO|V5CUSTOM|V5START|V5VOICE|V5TUTORIAL|V5ECHO|V5ENDING|V5SHADOW|V5DIAG|V5RESUME|V5AUTOSAVE|PxrMetric|KOENJI READY|KOENJI PLAY OK|KOENJI PASS|V5 TUTORIAL|error CS|KOENJI ANDROID|V3 VRC SHOT|V3 VRC RENDER DONE|EXIT 0|SUCCESS path")
for d in ["ab1", "ab2", "modes1", "modes2", "fast2126"]:
    for f in sorted((LOG / d).glob("*.log")):
        lines = [l for l in f.read_text(encoding="utf-8", errors="ignore").splitlines() if pat.search(l)]
        if lines: (fdir / f"{d}__{f.stem}.log").write_text("\n".join(lines) + "\n", encoding="utf-8")
for f in ["pico-apk-v51-brand2.log", "pico-playcheck-v51-final.log", "pico-tutorial-brand2.log", "vrc-build-v51-brand.log", "vrc-render-v51-brand.log", "perf-audit-2126.log", "perf-audit2.log"]:
    p = LOG / f
    if p.exists():
        lines = [l for l in p.read_text(encoding="utf-8", errors="ignore").splitlines() if pat.search(l)]
        (fdir / f.replace(".log", "-lines.log")).write_text("\n".join(lines) + "\n", encoding="utf-8")

# ---- summary
md = f"""# V5.1 证据摘要（《百年の残響 — Echoes of a Century》）

生成：2026-12-14；原始 logcat 位于 `logs/V5/`（本目录为过滤摘录）。

## 1. 2026 站台真机（V5.0 中间构建；品牌/快速材质前）
| run | windows | quality | FPS avg | min–max | P95 ms | dropPct | scale | FFR | shadow | AA |
|---|---|---|---|---|---|---|---|---|---|---|
"""
for r in g26:
    md += f"| {r['run']} | {r['n']} | {r['quality']} | {r['fps']:.1f} | {r['fmin']:.1f}–{r['fmax']:.1f} | {r['p95']:.2f} | {r['drops']:.1f} | {r['scale']} | {r['ffr']} | {r['shadow']} | {r['aa']} |\n"
md += "\n## 2. 2126 站台真机（快速材质前，暴露主要问题）\n| run | windows | quality | FPS avg | min–max | P95 ms | dropPct | scale | FFR | shadow | AA |\n|---|---|---|---|---|---|---|---|---|---|---|\n"
for r in g2126:
    md += f"| {r['run']} | {r['n']} | {r['quality']} | {r['fps']:.1f} | {r['fmin']:.1f}–{r['fmax']:.1f} | {r['p95']:.2f} | {r['drops']:.1f} | {r['scale']} | {r['ffr']} | {r['shadow']} | {r['aa']} |\n"
md += "\n> 2126 快速材质路径、最终 Auto/舒适（4 束/水 .55）、开始门/教程/残响之环/品牌中文文案 **尚未在真机复测**：23:33 后头显显示休眠，PICO VrGuardian 以 `screenUsable=false/displayInteractive=false` 延迟启动；最终 APK 已安装并 `pm clear`。\n"
md += "\n## 3. PxrMetric（系统 CPU/GPU/温度；2026）\n" + pxr_md(pxr26) + "\n\n## 4. PxrMetric（2126，快速材质前）\n" + pxr_md(pxr2126) + "\n\n> 2126 fast2126 采集仅含启动日志（未进入稳定帧）；不作为性能结论。\n"
md += "\n## 5. 关键结论\n- 2026：90 FPS 需无实时阴影；4 束不影响；硬影 10–14 m 约 75–78 FPS；近高（0.74+AA2+4 束+水 .55+无影）约 84 FPS；0.70+AA2+4 束+水 .55 约 86–89 FPS；高画质 30 FPS。\n- 2126：快速材质前无影 0.70 仅 31–43 FPS（GPU 22 ms）；已新增 `_TPFast` patina 快速路径并保留 High 全量，**待真机确认收益**。\n- `FrameTiming` 在 PICO 全 0；CPU/GPU/温度来自 `PxrMetric`。\n"
md += "\n## 6. 图像说明\n- `00-start-brand.png` / `02-menu-brand.png`：Editor（TutorialShots）实际渲染的新品牌开始门与菜单。\n- `05-2126-fast-material.png` / `06-2126-water-fast.png`：Editor PlayCheck 的 2126 快速材质画面。\n- `vrc-contact.png`：VRChat Editor 12 机位；客户端/PCVR/多人未验证。\n- PICO VR 层不能 `screencap`；以上 Editor 图不冒充真机截图。\n"
(OUT / "V5.1-EVIDENCE.md").write_text(md, encoding="utf-8")
print("WROTE", OUT)
print("2026 runs:", [(r["run"], round(r["fps"], 1)) for r in g26])
print("2126 runs:", [(r["run"], round(r["fps"], 1)) for r in g2126])
print("pxr 2026:", list(pxr26.keys()), "pxr 2126:", list(pxr2126.keys()))
