"""Generate original brand assets for 《百年の残響 — Echoes of a Century》 (Pasukalu).
Emblem: eclipse (time) + concentric echo arcs (memory/resonance) + rail-coloured signal.
Outputs: Resources/Brand/emblem.png, Resources/Brand/logo_start.png, Textures/AppIcon.png, builds/V5-evidence/brand-sheet.png
"""
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import math, os
from pathlib import Path

ROOT = Path(r"E:\TokyoPlatformXR")
BRAND = ROOT / "pico-unity" / "Assets" / "Resources" / "Brand"
BRAND.mkdir(parents=True, exist_ok=True)
(ROOT / "builds" / "V5-evidence").mkdir(parents=True, exist_ok=True)

INK = (10, 25, 30)
INK2 = (16, 38, 44)
PAPER = (250, 245, 232)
GOLD = (232, 194, 122)
VERM = (228, 87, 20)
CYAN = (111, 227, 208)
MIST = (184, 212, 202)
F_KANJI = r"C:\Windows\Fonts\msyhbd.ttc"
F_LATIN = r"C:\Windows\Fonts\segoeuib.ttf"
F_LATIN_L = r"C:\Windows\Fonts\segoeui.ttf"

def emblem(size=512, transparent=True):
    S = size * 2
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    c = S // 2
    # glow
    glow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse([c - 300, c - 300, c + 300, c + 300], fill=(232, 194, 122, 48))
    glow = glow.filter(ImageFilter.GaussianBlur(58))
    im.alpha_composite(glow)
    d = ImageDraw.Draw(im)
    # dark disc
    r = int(S * 0.40)
    d.ellipse([c - r, c - r, c + r, c + r], fill=INK + (255,))
    # echo arcs (left / right), sweeping outward
    for side in (-1, 1):
        for k, (rr, col, w) in enumerate([(0.305, CYAN, 10), (0.345, GOLD, 12), (0.385, VERM, 9)]):
            rad = int(S * rr)
            for a0 in (-42, 138):
                bbox = [c - rad, c - rad, c + rad, c + rad]
                start = (a0 if side > 0 else a0 + 30) * 1.0
                end = (a0 + 28 if side > 0 else a0 + 58) * 1.0
                # PIL angles are clockwise from +x in image coords; mirrored is fine visually
                d.arc(bbox, start=start, end=end, fill=col + (235,), width=w)
    # outer fine ring
    d.ellipse([c - int(S * .435), c - int(S * .435), c + int(S * .435), c + int(S * .435)], outline=GOLD + (200,), width=5)
    # eclipse: gold sun behind, dark moon in front
    er = int(S * 0.245)
    d.ellipse([c - er - 10, c - er - 10, c + er + 10, c + er + 10], fill=GOLD + (255,))
    d.ellipse([c - er + 4, c - er + 4, c + er + 4, c + er + 4], fill=(255, 226, 168, 255))
    mr = int(S * 0.225)
    d.ellipse([c - mr - 26, c - mr - 16, c + mr - 26, c + mr - 16], fill=INK + (255,))
    # thin horizon / rail line through eclipse
    d.rectangle([c - int(S * .31), c + int(S * .055), c + int(S * .31), c + int(S * .065)], fill=VERM + (235,))
    # four-point echo star above
    sx, sy = c, c - int(S * .285)
    s = int(S * .030)
    d.polygon([(sx, sy - s * 2), (sx + s * .42, sy - s * .42), (sx + s * 2, sy), (sx + s * .42, sy + s * .42), (sx, sy + s * 2), (sx - s * .42, sy + s * .42), (sx - s * 2, sy), (sx - s * .42, sy - s * .42)], fill=PAPER + (245,))
    # small echo dots below
    for i, dx in enumerate((-28, 0, 28)):
        d.ellipse([c + dx - 6, c + int(S * .315) - 6, c + dx + 6, c + int(S * .315) + 6], fill=(CYAN if i == 1 else GOLD) + (220,))
    im = im.resize((size, size), Image.LANCZOS)
    return im

def wordmark(width=1400, height=480):
    im = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    emb = emblem(360, True)
    im.alpha_composite(emb, (26, (height - 360) // 2))
    d = ImageDraw.Draw(im)
    x = 420
    f1 = ImageFont.truetype(F_KANJI, 136)
    f2 = ImageFont.truetype(F_LATIN, 46)
    f3 = ImageFont.truetype(F_LATIN_L, 28)
    d.text((x, 58), "百年の残響", font=f1, fill=PAPER + (255,))
    d.text((x + 4, 236), "E C H O E S   O F   A   C E N T U R Y", font=f2, fill=GOLD + (255,))
    d.line([(x + 4, 318), (x + 760, 318)], fill=VERM + (235,), width=6)
    d.text((x + 4, 344), "A  P A S U K A L U  O R I G I N A L   ·   K Ō E N J I  2 0 2 6  —  2 1 2 6", font=f3, fill=MIST + (245,))
    return im

def icon(size=768):
    S = size * 2
    base = Image.new("RGB", (S, S), INK)
    d = ImageDraw.Draw(base)
    for y in range(S):
        t = y / (S - 1)
        d.line([(0, y), (S, y)], fill=(int(10 + 28 * t), int(24 + 26 * t), int(30 + 12 * t)))
    emb = emblem(int(S * 0.58), True)
    base.paste(emb, ((S - emb.width) // 2, int(S * 0.045)), emb)
    d = ImageDraw.Draw(base)
    f1 = ImageFont.truetype(F_KANJI, int(S * 0.140))
    f2 = ImageFont.truetype(F_LATIN, int(S * 0.047))
    f3 = ImageFont.truetype(F_LATIN_L, int(S * 0.032))
    d.text((S // 2, int(S * 0.700)), "百年の残響", font=f1, fill=PAPER, anchor="mm")
    d.text((S // 2, int(S * 0.800)), "E C H O E S  O F  A  C E N T U R Y", font=f2, fill=GOLD, anchor="mm")
    d.rectangle([int(S * .22), int(S * .848), int(S * .78), int(S * .855)], fill=VERM)
    d.text((S // 2, int(S * .900)), "P A S U K A L U   ·   2 0 2 6  —  2 1 2 6", font=f3, fill=MIST, anchor="mm")
    # vignette
    vig = Image.new("L", (S, S), 0)
    vd = ImageDraw.Draw(vig)
    vd.ellipse([-S * .25, -S * .25, S * 1.25, S * 1.25], fill=255)
    vig = vig.filter(ImageFilter.GaussianBlur(120))
    base = Image.composite(base, Image.new("RGB", (S, S), (0, 0, 0)), vig)
    return base.resize((size, size), Image.LANCZOS)

emb = emblem(512, True); emb.save(BRAND / "emblem.png")
logo = wordmark(); logo.save(BRAND / "logo_start.png")
ic = icon(); ic.save(ROOT / "pico-unity" / "Assets" / "Koenji" / "Textures" / "AppIcon.png")
# preview sheet on ink background
sheet = Image.new("RGB", (1400, 900), INK)
sheet.paste(logo, (0, 20), logo)
prev = icon(360); sheet.paste(prev, (60, 500))
sheet.save(ROOT / "builds" / "V5-evidence" / "brand-sheet.png")
for p in [BRAND / "emblem.png", BRAND / "logo_start.png", ROOT / "pico-unity/Assets/Koenji/Textures/AppIcon.png", ROOT / "builds/V5-evidence/brand-sheet.png"]:
    print(p, p.stat().st_size)
