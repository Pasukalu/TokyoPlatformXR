"""Assemble V5.2 real-device perf evidence + charts."""
import shutil, re
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(r"E:\TokyoPlatformXR")
OUT = ROOT / "builds" / "V5-evidence" / "v52"
OUT.mkdir(parents=True, exist_ok=True)
FS = ROOT / "logs" / "V5" / "final_suite"
CS = ROOT / "logs" / "V5" / "cutout_suite2"
C1 = ROOT / "logs" / "V5" / "cutout_suite"
FONTB = r"C:\Windows\Fonts\msyhbd.ttc"; FONT = r"C:\Windows\Fonts\msyh.ttc"

def chart(path, title, labels, values, colors, note, target=90):
    w, h = 1400, 640
    im = Image.new("RGB", (w, h), (248, 246, 238)); d = ImageDraw.Draw(im)
    f1 = ImageFont.truetype(FONTB, 32); f2 = ImageFont.truetype(FONT, 20); f3 = ImageFont.truetype(FONT, 17)
    d.text((40, 24), title, font=f1, fill=(16, 40, 46))
    left, top, right, bottom = 85, 105, w - 45, h - 130
    mx = 100
    y = lambda v: bottom - (bottom - top) * v / mx
    for tv in (0, 30, 60, 90, 100):
        d.line([(left, y(tv)), (right, y(tv))], fill=(214, 209, 194), width=1)
        d.text((left - 46, y(tv) - 12), str(tv), font=f3, fill=(90, 100, 95))
    d.line([(left, y(target)), (right, y(target))], fill=(200, 70, 30), width=3)
    n = len(labels); slot = (right - left) / n
    for i, (lb, v) in enumerate(zip(labels, values)):
        x0 = left + i * slot + slot * .16; x1 = left + (i + 1) * slot - slot * .16
        d.rounded_rectangle([x0, y(v), x1, bottom], radius=8, fill=colors[i])
        d.text(((x0 + x1) / 2, y(v) - 26), f"{v:.1f}", font=f2, fill=(16, 40, 46), anchor="mm")
        d.text(((x0 + x1) / 2, bottom + 12), lb, font=f3, fill=(40, 55, 55), anchor="ma")
    d.text((40, h - 52), note, font=f3, fill=(100, 105, 100))
    d.text((40, h - 28), "red line = 90 Hz target. PICO Space Pro / Adreno 840 / real-device V5PERF + PxrMetric.", font=f3, fill=(100, 105, 100))
    im.save(path)

GREEN=(64,150,120); ORANGE=(212,130,60); RED=(190,70,55); BLUE=(70,120,180)
chart(OUT / "2126-bottleneck-isolation.png", "2126 — Cutout foliage is the bottleneck (Comfort 0.70, fast material paths)",
      ["Comfort", "water off", "opaque off", "CutoutFast", "cutout off"],
      [44.3, 44.5, 52.0, 68.5, 90.0], [RED, RED, ORANGE, ORANGE, GREEN],
      "Probes on perf3 build 0E37 (opaque-off = PxrMetric FPS; others V5PERF avg). CutoutFast = partial manual window on perf5 CCBBA (66–71 FPS, P95 20–25 ms).")
chart(OUT / "2026-2126-summary.png", "V5.2 verified summary — 2026 at 90; 2126 still below target",
      ["2026 Comfort", "2026 Auto", "2126 Comfort", "2126 CutoutFast", "2126 High", "2126 Auto"],
      [90.0, 88.6, 44.3, 68.5, 18.0, 43.0], [GREEN, GREEN, RED, ORANGE, (120,90,90), RED],
      "2026 Comfort final 90.0 (P95 13.0, GPU 9.60 ms); Auto 87.6–89.5; 2126 CutoutFast pending clean rerun; High unchanged (ceiling preserved).")

# copy logs
ld = OUT / "logs"; ld.mkdir(exist_ok=True)
for src in [FS, C1, CS]:
    if not src.exists(): continue
    for f in src.glob("*.log"):
        if f.name in ("suite.log",) or "longrun" in f.name: continue
        shutil.copy2(f, ld / f"{src.name}__{f.name}")
for f in [CS / "suite.log", C1 / "suite.log", FS / "suite.log"]:
    if f.exists(): shutil.copy2(f, ld / f"{f.parent.name}__suite.log")
for src, dst in [
    (ROOT / "builds/V5-PICO/cutout/2126-cull32-spawn.png", OUT / "2126-cutout-cull32.png"),
    (ROOT / "builds/V5-PICO/cutout/2126-cutout-off-spawn.png", OUT / "2126-cutout-off.png"),
    (ROOT / "builds/V5-PICO/cutout/2126-cull8-spawn.png", OUT / "2126-cutout-cull8.png"),
    (ROOT / "builds/V5-PICO/tutorial/10-echo-reunion.png", OUT / "10-echo-reunion.png"),
    (ROOT / "docs/V5.2-PERF-BASELINE.md", OUT / "V5.2-PERF-BASELINE.md"),
]:
    if src.exists(): shutil.copy2(src, dst)
print("WROTE", OUT)
