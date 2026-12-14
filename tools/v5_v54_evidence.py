"""V5.4 evidence: Tide contact sheets, artifact hashes, filtered logs, concise summary."""
import shutil, re
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(r"E:\TokyoPlatformXR")
OUT = ROOT / "builds" / "V5.4-evidence"
OUT.mkdir(parents=True, exist_ok=True)
FONTB = r"C:\Windows\Fonts\msyhbd.ttc"; FONT = r"C:\Windows\Fonts\msyh.ttc"

def contact(path, images, labels, title, cols=3, tw=480, th=270, pad=14, head=72):
    rows = (len(images) + cols - 1) // cols
    w = cols * tw + (cols + 1) * pad; h = head + rows * (th + 36) + pad
    im = Image.new("RGB", (w, h), (14, 30, 35)); d = ImageDraw.Draw(im)
    f1 = ImageFont.truetype(FONTB, 30); f2 = ImageFont.truetype(FONT, 18)
    d.text((pad, 18), title, font=f1, fill=(240, 232, 214))
    for i, (p, lb) in enumerate(zip(images, labels)):
        x = pad + (i % cols) * (tw + pad); y = head + (i // cols) * (th + 36)
        if p.exists():
            src = Image.open(p).convert("RGB"); src.thumbnail((tw, th), Image.LANCZOS)
            im.paste(src, (x + (tw - src.width) // 2, y + (th - src.height) // 2))
        else:
            d.text((x + 8, y + 8), f"missing {p.name}", font=f2, fill=(240, 120, 100))
        d.text((x, y + th + 6), lb, font=f2, fill=(228, 220, 200))
    im.save(path)

# PICO Tide plates (Editor ArtProof, 1440x810)
tide = ROOT / "builds" / "Tide"
pico_imgs = [tide / n for n in ["Title.png", "Question.png", "Boat0.png", "Boat1.png", "Welcome0.png", "Welcome1.png", "Home0.png", "Home1.png", "Journal.png"]]
pico_lbs = ["标题界面（潮汐邮局篇）", "潮汐邮局 · 选择潮声/列车", "纸船启航 · 潮声路线", "纸船启航 · 列车路线", "重逢 · 潮声回信", "重逢 · 列车回信", "归档完成 · 潮声", "归档完成 · 列车", "图鉴 · 回信已归档"]
contact(OUT / "pico-tide-contact.png", pico_imgs, pico_lbs, "PICO V5.4 — 潮汐邮局双分支 / 重逢 / 归档（Editor ArtProof）", cols=3)

# VRC candidate plates + station
vrc_dir = ROOT / "builds" / "V5-VRC" / "v5.4-shots"
order = ["vrc-01-2026","vrc-02-2026","vrc-03-2026","vrc-04-2026","vrc-05-2126","vrc-06-2126","vrc-07-train-interior-doors","vrc-08-rain-2026","vrc-09-twilight-2026","vrc-10-eclipse","vrc-11-stamp-desk","vrc-12-time-capsule-2126","tide-01-letter","tide-02-question","tide-03-sea","tide-04-train","tide-05-reunion","tide-06-home"]
vrc_imgs = [vrc_dir / f"{n}.png" for n in order]
vrc_lbs = order
contact(OUT / "vrc-tide-contact.png", vrc_imgs, vrc_lbs, "VRChat V5.4 — TideCandidate.unity 12 机位 + 潮汐邮局 6 页（Editor；客户端/PCVR/多人未测）", cols=4, tw=480, th=270)

# filtered logs
ld = OUT / "logs"; ld.mkdir(exist_ok=True)
pat = re.compile(r"V3 VRC SHOT|V3 VRC RENDER DONE|TIDE |GROVE |V5 ECHO SHOT|V5ECHO|KOENJI V54|KOENJI ANDROID|error CS|Exception|Koenji-XR-V5\.4|TideCandidate|SUCCESS path|COPIED |EXIT 0|materials=|cutout|V5READY|V5PERF|V5TIDETEST|V54_")
for src, dst in [
    ("logs/V5/pico-tide-artproof-v54b.log", "pico-artproof-v54b.log"),
    ("logs/V5/pico-apk-v54c.log", "pico-apk-v54c.log"),
    ("logs/V5/vrc-v54-proof.log", "vrc-v54-proof.log"),
    ("logs/V5/vrc-v54-build.log", "vrc-v54-build.log"),
    ("logs/V5/vrc-v54-render.log", "vrc-v54-render.log"),
    ("logs/V5/pico-v54-apk-hash.txt", "pico-v54-apk-hash.txt"),
    ("logs/V5/vrc-v54-hash.txt", "vrc-v54-hash.txt"),
]:
    p = ROOT / src
    if p.exists():
        if p.suffix == ".log":
            lines = [l for l in p.read_text(encoding="utf-8", errors="ignore").splitlines() if pat.search(l)]
            (ld / dst).write_text("\n".join(lines) + "\n", encoding="utf-8")
        else:
            shutil.copy2(p, ld / dst)

# demo / delivery note
note = """# UNITY-XR V5.4 — 潮汐邮局交付说明

- PICO: `builds/UNITY-XR/Koenji-XR-V5.4.apk` (version 5.4.0 / 540, package unchanged)
- VRChat: `builds/V5-VRC/TokyoPlatform-V5.4.vrcw` (built from `Assets/Tide/TideCandidate.unity`, 35 UdonSharp programs)
- 演示视频（V5.3 候选场景逐帧，同一 TideCandidate 场景；非头显/客户端录屏）: `builds/Tide/Tide-Post.mp4` (34.8s, 1728x864, 24fps, H.264+AAC)
- 截图: `builds/Tide/*.png`（PICO Editor ArtProof）、`builds/V5-VRC/v5.4-shots/*.png`（VRC Editor 12 机位 + 潮汐邮局 6 页）、本目录 contact sheets
- 台本/资产来源: `handover/UNITY-XR-V5.3.md`；本轮未替换 Astra 的原创插画、场景、音乐与模型，仅补充引导与构建/验证代码。
- 保留: V5.2 APK `Koenji-XR-V5.apk` (CCBBA323…) 与 VRCW `TokyoPlatform-V5.vrcw` (8AF49D3F…) 未覆盖。
"""
(OUT / "README.md").write_text(note, encoding="utf-8")
print("WROTE", OUT)
