"""UNITY-XR V5 evidence: real-device perf table, filtered logs, contact sheets."""
import csv, glob, json, os, re, shutil, sys
from pathlib import Path

ROOT = Path(r"E:\TokyoPlatformXR")
EV = ROOT / "builds" / "V5-evidence"
(EV / "logs").mkdir(parents=True, exist_ok=True)
DEV = ROOT / "logs/V5/device5"
if not DEV.exists():
    DEV = ROOT / "logs/V5/device4"
LOCAL = ROOT / "logs/V5"

def perf_rows(log_path, run):
    rows = []
    pat = re.compile(r"V5PERF n=(\d+) mode=(\d+)\(([^)]*)\)(.*)")
    for line in log_path.read_text(encoding="utf-8", errors="ignore").splitlines():
        m = pat.search(line)
        if not m:
            continue
        r = {"run": run, "n": int(m.group(1)), "quality_mode": int(m.group(2)), "quality": m.group(3), "source": log_path.name}
        for k, v in re.findall(r"(\w+)=([^\s]+)", m.group(4)):
            r[k] = v
        rows.append(r)
    return rows

logs = sorted(DEV.glob("device-*.log")) if DEV.exists() else []
runs = {}
for p in logs:
    name = p.stem.replace("device-", "")
    rows = perf_rows(p, name)
    if rows:
        runs[name] = rows

# CSV
fields = ["run", "n", "quality", "fps", "avgMs", "p95Ms", "maxMs", "frames", "scale", "eye", "ffr", "shadowM", "hand", "gc", "memMB", "beams", "tutorial", "future", "source"]
with open(EV / "perf-device.csv", "w", newline="", encoding="utf-8-sig") as f:
    w = csv.DictWriter(f, fieldnames=fields, extrasaction="ignore")
    w.writeheader()
    for name, rows in runs.items():
        for r in rows:
            w.writerow(r)

def stats(rows):
    fps = [float(r["fps"]) for r in rows if "fps" in r]
    avg = [float(r["avgMs"]) for r in rows if "avgMs" in r]
    p95 = [float(r["p95Ms"]) for r in rows if "p95Ms" in r]
    return {
        "n": len(fps),
        "fps_median": sorted(fps)[len(fps)//2] if fps else 0,
        "fps_min": min(fps) if fps else 0,
        "fps_max": max(fps) if fps else 0,
        "avg_ms": sum(avg)/len(avg) if avg else 0,
        "p95_ms": sum(p95)/len(p95) if p95 else 0,
        "eye": rows[0].get("eye", "?"),
        "ffr": rows[0].get("ffr", "?"),
        "shadow": rows[0].get("shadowM", "?"),
        "beams": rows[0].get("beams", "?"),
        "hand": rows[-1].get("hand", "?"),
        "gc_first": rows[0].get("gc", "?"),
        "gc_last": rows[-1].get("gc", "?"),
    }

# Filtered logs (keep raw in logs/V5/device4, copy light lines to evidence)
keep = re.compile(r"V5READY|V5QUALITY|V5PERF|V5AUTO|V5TUTORIAL|V5ENDING|V5RESET|KOENJI READY|FATAL EXCEPTION|V5 TUTORIAL")
for p in logs:
    lines = [ln for ln in p.read_text(encoding="utf-8", errors="ignore").splitlines() if keep.search(ln)]
    (EV / "logs" / f"{p.stem}-v5lines.log").write_text("\n".join(lines) + "\n", encoding="utf-8")

summary = {name: stats(rows) for name, rows in runs.items() if rows}

# Contact sheets
def contact(images, out, title, cols, thumb=(480, 270), label_fs=18):
    from PIL import Image, ImageDraw, ImageFont
    font = None
    for fp in [r"C:\Windows\Fonts\msyh.ttc", r"C:\Windows\Fonts\msyhbd.ttc", r"C:\Windows\Fonts\segoeui.ttf"]:
        if os.path.exists(fp):
            try:
                font = ImageFont.truetype(fp, label_fs); break
            except Exception:
                pass
    if font is None:
        font = ImageFont.load_default()
    rows = (len(images) + cols - 1) // cols
    pad, label_h, top = 12, 30, 54
    W = cols * thumb[0] + (cols + 1) * pad
    H = top + rows * (thumb[1] + label_h + pad) + pad
    sheet = Image.new("RGB", (W, H), (17, 27, 31))
    d = ImageDraw.Draw(sheet)
    d.text((pad, 14), title, font=font, fill=(250, 245, 232))
    for i, (path, label) in enumerate(images):
        im = Image.open(path).convert("RGB")
        im.thumbnail(thumb)
        x = pad + (i % cols) * (thumb[0] + pad)
        y = top + (i // cols) * (thumb[1] + label_h + pad)
        sheet.paste(im, (x, y))
        d.text((x + 2, y + thumb[1] + 4), label, font=font, fill=(226, 232, 220))
    sheet.save(out, quality=92)
    print("SHEET", out, sheet.size)

tut = sorted((ROOT / "builds/V5-PICO/tutorial").glob("*.png"))
if tut:
    names = {
        "01-welcome.png": "01 欢迎 / 捏合开始",
        "02-menu-open.png": "02 真实打开菜单（教学步骤推进）",
        "03-teleport-beacon.png": "03 地面光环 · 传送教学",
        "04-turn.png": "04 转头 / 腕部转向",
        "05-grab-umbrella.png": "05 售货机取咖啡（教学拾取）",
        "06-drop-pill.png": "06 腕边「放下」指引",
        "07-transit-prompt.png": "07 时空穿越 2126 指引",
        "08-journey-begins.png": "08 旅程开始 / 10 枚记忆",
        "09-hud-objective.png": "09 常驻目标 HUD + 菜单键",
    }
    contact([(p, names.get(p.name, p.name)) for p in tut], EV / "tutorial-contact.png", "UNITY-XR V5 · PICO 首次新手引导（Editor PlayMode 实拍）", 3)

vrc = sorted((ROOT / "builds/V5-VRC/vrc-shots").glob("vrc-*.png"))
if vrc:
    contact([(p, p.stem) for p in vrc], EV / "vrc-contact.png", "UNITY-XR V5 · VRChat 12 机位（Editor Cinematic）", 3)

# Simple real-device perf bars
try:
    from PIL import Image, ImageDraw, ImageFont
    font = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 22)
    big = ImageFont.truetype(r"C:\Windows\Fonts\msyhbd.ttc", 30)
    W, H = 1100, 520
    im = Image.new("RGB", (W, H), (245, 241, 232))
    d = ImageDraw.Draw(im)
    d.text((40, 24), "PICO B3110 真机 · V5 画质档位实测 FPS（Adreno 840，2026 站台）", font=big, fill=(16, 38, 44))
    labels = [("High（V4.5 等效全特效）", summary.get("high", {}).get("fps_median", 0), (228, 87, 20)),
              ("Comfort·流畅（默认）", summary.get("comfort", {}).get("fps_median", 0), (13, 110, 96)),
              ("Auto（若已采集）", summary.get("auto", {}).get("fps_median", 0), (184, 126, 30))]
    maxfps = max(90, max(v for _, v, _ in labels) * 1.15)
    y = 110
    for name, val, col in labels:
        d.text((40, y), name, font=font, fill=(16, 38, 44))
        x0 = 390
        d.rectangle([x0, y + 4, x0 + 560, y + 36], fill=(226, 222, 210))
        if val:
            d.rectangle([x0, y + 4, x0 + int(560 * val / maxfps), y + 36], fill=col)
            d.text((x0 + int(560 * val / maxfps) + 10, y + 2), f"{val:.1f} FPS", font=font, fill=col)
        y += 80
    d.text((40, 380), "数据来源：真机 logcat V5PERF（5 秒窗口，fps=frames/elapsed）；非模拟器、非 Editor。", font=font, fill=(70, 88, 82))
    d.text((40, 422), "High：2592×2400、46m 柔影、10/10 光束、FFR Low；Comfort：1824×1680、无实时阴影、2/10 光束、FFR High。", font=font, fill=(70, 88, 82))
    d.text((40, 464), "V4.5 未内置运行时遥测；High 即 V4.5 等效全特效档，在同一真机同场景测得。", font=font, fill=(70, 88, 82))
    im.save(EV / "perf-device.png")
    print("CHART", EV / "perf-device.png")
except Exception as e:
    print("chart skipped", e)

# Markdown table
md = ["# UNITY-XR V5 · 真机性能采集（PICO B3110 / PB3110MGLC070182B）", ""]
md.append("| 运行 | 档位 | 采样窗口 | FPS 中位 | 平均帧 ms | P95 帧 ms | 渲染分辨率 | 阴影 | 光束 | FFR | 手部 | GC(首→末) |")
md.append("|---|---|---|---|---|---|---|---|---|---|---|---|")
labelmap = {"high": "高画质（V4.5 等效）", "comfort": "流畅·舒适（默认）", "auto": "自动", "tutorial": "新手引导首启", "balanced": "均衡", "custom": "自定义"}
for name, s in summary.items():
    md.append(f"| {name} | {labelmap.get(name, name)} | {s['n']}×5s | {s['fps_median']:.1f} | {s['avg_ms']:.2f} | {s['p95_ms']:.2f} | {s['eye']} | {s['shadow']} | {s['beams']} | {s['ffr']} | {s['hand']} | {s['gc_first']}→{s['gc_last']} |")
md += ["", "原始日志：" + str(DEV) + "；过滤日志见 `logs/*-v5lines.log`；逐窗数据见 `perf-device.csv`。", ""]
(EV / "perf-comparison.md").write_text("\n".join(md) + "\n", encoding="utf-8")
(EV / "perf-summary.json").write_text(json.dumps(summary, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps(summary, ensure_ascii=False, indent=2))
