#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
WP-06P 原创物品贴图与程序化 CC0 音效生成器（零第三方受版权保护素材）。
输出：
- vrc-world-test/Assets/TokyoPlatform/Audio/sfx_*.wav (8 个原创 CC0 音效)
- vrc-world-test/Assets/TokyoPlatform/Textures/Items/*.png (13 张原创日式克制写实贴图)
"""
import math
import os
import random
import struct
import wave
from PIL import Image, ImageDraw, ImageFont

ROOT = r"E:\TokyoPlatformXR"
AUDIO_DIR = os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Audio")
TEX_DIR = os.path.join(ROOT, "vrc-world-test", "Assets", "TokyoPlatform", "Textures", "Items")

os.makedirs(AUDIO_DIR, exist_ok=True)
os.makedirs(TEX_DIR, exist_ok=True)

SR = 22050


def write_wav(path, samples):
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        frames = bytearray()
        for s in samples:
            v = max(-1.0, min(1.0, s))
            frames.extend(struct.pack("<h", int(v * 32767)))
        wf.writeframes(bytes(frames))


def gen_audio_assets():
    rng = random.Random(202606)

    # 1. sfx_can_open.wav: crisp metallic snap + carbonated hiss
    n = int(SR * 0.42)
    s = []
    lp = 0.0
    for i in range(n):
        t = i / SR
        snap = 0.0
        if t < 0.045:
            snap = math.sin(2 * math.pi * (1900 - 9000 * t) * t) * math.exp(-t * 95) * 0.65
            snap += math.sin(2 * math.pi * 4300 * t) * math.exp(-t * 140) * 0.35
        hiss = 0.0
        if t >= 0.03:
            dt = t - 0.03
            noise = rng.uniform(-1.0, 1.0)
            lp = lp * 0.45 + noise * 0.55
            hp = noise - lp
            env = math.exp(-dt * 8.5) * min(1.0, dt * 60.0)
            hiss = hp * env * 0.42
        s.append(snap + hiss)
    write_wav(os.path.join(AUDIO_DIR, "sfx_can_open.wav"), s)

    # 2. sfx_bottle_cap.wav: 3 tiny plastic clicks + soft air release
    n = int(SR * 0.36)
    s = []
    for i in range(n):
        t = i / SR
        v = 0.0
        for ct in (0.02, 0.075, 0.13):
            if ct <= t < ct + 0.02:
                dt = t - ct
                v += math.sin(2 * math.pi * 1450 * dt) * math.exp(-dt * 180) * 0.55
        if t >= 0.14:
            dt = t - 0.14
            v += rng.uniform(-1, 1) * math.exp(-dt * 14) * 0.16
        s.append(v)
    write_wav(os.path.join(AUDIO_DIR, "sfx_bottle_cap.wav"), s)

    # 3. sfx_drink_sip.wav: gentle two-beat liquid sip
    n = int(SR * 0.40)
    s = []
    lp = 0.0
    for i in range(n):
        t = i / SR
        v = 0.0
        for st in (0.04, 0.20):
            dt = t - st
            if 0 <= dt < 0.13:
                env = math.sin(math.pi * dt / 0.13)
                freq = 320 + 240 * (dt / 0.13)
                v += math.sin(2 * math.pi * freq * dt) * env * 0.24
                n0 = rng.uniform(-1, 1)
                lp = lp * 0.85 + n0 * 0.15
                v += lp * env * 0.18
        s.append(v)
    write_wav(os.path.join(AUDIO_DIR, "sfx_drink_sip.wav"), s)

    # 4. sfx_paper_rustle.wav: crisp dry paper fold/flip
    n = int(SR * 0.28)
    s = []
    lp1, lp2 = 0.0, 0.0
    for i in range(n):
        t = i / SR
        env = math.sin(math.pi * min(1.0, t / 0.28)) ** 1.3 * (0.7 + 0.3 * math.sin(2 * math.pi * 16 * t))
        noise = rng.uniform(-1, 1)
        lp1 = lp1 * 0.65 + noise * 0.35
        lp2 = lp2 * 0.90 + noise * 0.10
        bp = lp1 - lp2
        s.append(bp * env * 0.75)
    write_wav(os.path.join(AUDIO_DIR, "sfx_paper_rustle.wav"), s)

    # 5. sfx_flashlight_click.wav: tactile double mechanical switch click
    n = int(SR * 0.14)
    s = []
    for i in range(n):
        t = i / SR
        v = 0.0
        for ct, f, amp in ((0.008, 2200, 0.6), (0.032, 3100, 0.75)):
            dt = t - ct
            if 0 <= dt < 0.025:
                v += (math.sin(2 * math.pi * f * dt) + 0.4 * rng.uniform(-1, 1)) * math.exp(-dt * 260) * amp
        s.append(v)
    write_wav(os.path.join(AUDIO_DIR, "sfx_flashlight_click.wav"), s)

    # 6. sfx_ic_card_beep.wav: crisp original Japanese IC gate double chirp ("ピッ")
    n = int(SR * 0.24)
    s = []
    for i in range(n):
        t = i / SR
        v = 0.0
        if 0.005 <= t < 0.075:
            dt = t - 0.005
            env = min(1.0, dt * 150) * min(1.0, (0.075 - t) * 120)
            v = (0.7 * math.sin(2 * math.pi * 2349 * dt) + 0.22 * math.sin(2 * math.pi * 4698 * dt)) * env * 0.55
        elif 0.095 <= t < 0.195:
            dt = t - 0.095
            env = min(1.0, dt * 150) * math.exp(-dt * 12)
            v = (0.72 * math.sin(2 * math.pi * 3136 * dt) + 0.18 * math.sin(2 * math.pi * 6272 * dt)) * env * 0.58
        s.append(v)
    write_wav(os.path.join(AUDIO_DIR, "sfx_ic_card_beep.wav"), s)

    # 7. sfx_ticket_punch.wav: crisp mechanical stamp clack
    n = int(SR * 0.20)
    s = []
    for i in range(n):
        t = i / SR
        v = 0.0
        if t < 0.06:
            v += (math.sin(2 * math.pi * 520 * t) * 0.5 + rng.uniform(-1, 1) * 0.35) * math.exp(-t * 90)
        if 0.06 <= t < 0.14:
            dt = t - 0.06
            v += math.sin(2 * math.pi * 1680 * dt) * math.exp(-dt * 85) * 0.42
        s.append(v)
    write_wav(os.path.join(AUDIO_DIR, "sfx_ticket_punch.wav"), s)

    # 8. sfx_recycle_chime.wav: light hollow can drop + soft pleasant major-third confirmation
    n = int(SR * 0.55)
    s = []
    for i in range(n):
        t = i / SR
        v = 0.0
        if t < 0.12:
            v += math.sin(2 * math.pi * 410 * t) * math.exp(-t * 35) * 0.35
            v += math.sin(2 * math.pi * 920 * t) * math.exp(-t * 48) * 0.20
        if t >= 0.10:
            dt = t - 0.10
            v += math.sin(2 * math.pi * 659.25 * dt) * math.exp(-dt * 7.5) * 0.32
        if t >= 0.19:
            dt = t - 0.19
            v += math.sin(2 * math.pi * 880.0 * dt) * math.exp(-dt * 6.5) * 0.34
        s.append(v)
    write_wav(os.path.join(AUDIO_DIR, "sfx_recycle_chime.wav"), s)


def load_font(size):
    candidates = [
        r"C:\Windows\Fonts\msyhbd.ttc",
        r"C:\Windows\Fonts\msyh.ttc",
        r"C:\Windows\Fonts\YuGothB.ttc",
        r"C:\Windows\Fonts\meiryo.ttc",
        r"C:\Windows\Fonts\segoeui.ttf",
    ]
    for c in candidates:
        if os.path.isfile(c):
            try:
                return ImageFont.truetype(c, size)
            except Exception:
                pass
    return ImageFont.load_default()


def gen_can_label(path, base_col, accent_col, text_col, jp_title, sub_title, detail):
    img = Image.new("RGB", (512, 512), base_col)
    d = ImageDraw.Draw(img)
    # Top & bottom metallic aluminum rim strips (UV y top/bottom)
    d.rectangle([0, 0, 512, 42], fill=(188, 194, 198))
    d.rectangle([0, 42, 512, 48], fill=(120, 126, 130))
    d.rectangle([0, 472, 512, 512], fill=(176, 182, 188))
    # Subtle accent stripes
    d.rectangle([0, 68, 512, 92], fill=accent_col)
    d.rectangle([0, 418, 512, 434], fill=accent_col)
    # Front panel card (centered on wrap)
    d.rectangle([48, 120, 464, 390], fill=base_col, outline=accent_col, width=3)
    f_big = load_font(54)
    f_med = load_font(26)
    f_sm = load_font(18)
    d.text((256, 185), jp_title, fill=text_col, font=f_big, anchor="mm")
    d.text((256, 260), sub_title, fill=accent_col, font=f_med, anchor="mm")
    d.line([110, 294, 402, 294], fill=accent_col, width=2)
    d.text((256, 330), detail, fill=text_col, font=f_sm, anchor="mm")
    d.text((256, 452), "350ml  ORIGINAL STATION EDITION", fill=text_col, font=f_sm, anchor="mm")
    img.save(path)


def gen_textures():
    # 1-3: Beverage Cans
    gen_can_label(
        os.path.join(TEX_DIR, "can_greentea.png"),
        (34, 86, 54), (218, 224, 196), (242, 240, 230),
        "高円寺 煎茶", "KOENJI GREEN TEA", "国産茶葉 100% ・ 無香料"
    )
    gen_can_label(
        os.path.join(TEX_DIR, "can_coffee.png"),
        (32, 26, 24), (196, 132, 74), (242, 236, 228),
        "深煎り珈琲", "BLACK UNSWEETENED", "直火焙煎 ・ 無糖ブラック"
    )
    gen_can_label(
        os.path.join(TEX_DIR, "can_cider.png"),
        (34, 96, 132), (222, 238, 246), (244, 248, 252),
        "東京サイダー", "TOKYO CRAFT CIDER", "微炭酸 ・ すっきり爽快"
    )

    # 4: Mineral Water PET Bottle wrap
    img = Image.new("RGB", (512, 512), (210, 228, 238))
    d = ImageDraw.Draw(img)
    # Subtle translucent-look bottle plastic upper/lower
    d.rectangle([0, 0, 512, 135], fill=(220, 236, 245))
    d.rectangle([0, 385, 512, 512], fill=(205, 224, 236))
    # Crisp clean middle water label
    d.rectangle([0, 145, 512, 375], fill=(246, 250, 252))
    d.rectangle([0, 145, 512, 165], fill=(48, 128, 178))
    d.rectangle([0, 355, 512, 375], fill=(48, 128, 178))
    # Minimal mountain silhouette
    d.polygon([(70, 345), (170, 245), (256, 315), (340, 230), (445, 345)], fill=(214, 232, 242))
    d.text((256, 218), "奥多摩 天然水", fill=(26, 68, 102), font=load_font(48), anchor="mm")
    d.text((256, 276), "OKUTAMA NATURAL WATER", fill=(48, 114, 156), font=load_font(22), anchor="mm")
    d.text((256, 322), "500ml  軟水 / MINERAL WATER", fill=(68, 92, 110), font=load_font(18), anchor="mm")
    img.save(os.path.join(TEX_DIR, "bottle_water.png"))

    # 5-6: Original Japanese Commuter Ticket (Front & Back)
    tf = Image.new("RGB", (512, 320), (226, 238, 232))
    d = ImageDraw.Draw(tf)
    # Restrained pale teal border & micro pattern
    d.rectangle([12, 12, 500, 308], outline=(68, 136, 112), width=4)
    for x in range(24, 496, 24):
        d.line([x, 18, x, 302], fill=(212, 228, 220), width=1)
    d.rectangle([20, 20, 492, 74], fill=(44, 112, 86))
    d.text((256, 47), "東京高円寺鉄道  普通乗車券", fill=(244, 246, 242), font=load_font(26), anchor="mm")
    d.text((130, 145), "高円寺", fill=(26, 34, 38), font=load_font(46), anchor="mm")
    d.text((256, 145), "→", fill=(44, 112, 86), font=load_font(42), anchor="mm")
    d.text((384, 145), "170円区間", fill=(26, 34, 38), font=load_font(34), anchor="mm")
    d.line([36, 200, 476, 200], fill=(80, 132, 112), width=2)
    d.text((256, 232), "2026.-10.-14   当日限り有効  (体験用オリジナル)", fill=(44, 54, 58), font=load_font(19), anchor="mm")
    d.text((256, 276), "NO. 07-2026-1014   KOENJI PLATFORM XR", fill=(78, 96, 92), font=load_font(17), anchor="mm")
    tf.save(os.path.join(TEX_DIR, "ticket_front.png"))

    tb = Image.new("RGB", (512, 320), (74, 58, 52))
    d = ImageDraw.Draw(tb)
    d.rectangle([16, 16, 496, 304], outline=(112, 92, 82), width=3)
    d.text((256, 86), "磁気乗車券（裏面）", fill=(224, 212, 200), font=load_font(28), anchor="mm")
    d.text((256, 152), "高円寺駅ホーム 2026 体験アイテム", fill=(208, 194, 182), font=load_font(20), anchor="mm")
    d.text((256, 198), "柱リーダー機に近づけると検札できます", fill=(192, 180, 168), font=load_font(18), anchor="mm")
    d.text((256, 254), "ARCHIVE HOOK RESERVED · WP-07G", fill=(168, 156, 146), font=load_font(16), anchor="mm")
    tb.save(os.path.join(TEX_DIR, "ticket_back.png"))

    # 7-8: Original KOENJI PASS IC Card (Front & Back)
    cf = Image.new("RGB", (512, 320), (236, 240, 238))
    d = ImageDraw.Draw(cf)
    d.rectangle([0, 0, 512, 86], fill=(38, 110, 78))
    d.rectangle([0, 86, 512, 98], fill=(196, 128, 56))
    d.text((34, 44), "KOENJI PASS", fill=(246, 248, 244), font=load_font(34), anchor="lm")
    d.text((478, 44), "IC", fill=(214, 242, 224), font=load_font(32), anchor="rm")
    # Stylized IC contact pad
    d.rounded_rectangle([42, 134, 128, 200], radius=10, fill=(210, 180, 108), outline=(146, 118, 60), width=3)
    d.line([42, 167, 128, 167], fill=(146, 118, 60), width=2)
    d.line([85, 134, 85, 200], fill=(146, 118, 60), width=2)
    d.text((160, 154), "高円寺 交通体験ICカード", fill=(32, 42, 46), font=load_font(24), anchor="lm")
    d.text((160, 192), "JC-07  CROSS-ERA TRANSIT PASS", fill=(78, 92, 96), font=load_font(17), anchor="lm")
    d.text((34, 272), "ORIGINAL EXPERIENCE CARD · NO REAL PAYMENT", fill=(92, 106, 110), font=load_font(16), anchor="lm")
    cf.save(os.path.join(TEX_DIR, "ic_card_front.png"))

    cb = Image.new("RGB", (512, 320), (218, 224, 222))
    d = ImageDraw.Draw(cb)
    d.rectangle([0, 36, 512, 84], fill=(42, 48, 54))
    d.text((256, 134), "KOENJI PASS ご利用案内", fill=(32, 40, 44), font=load_font(24), anchor="mm")
    d.text((256, 182), "• 2026年 柱のICリーダー機でタッチ体験可能", fill=(54, 64, 68), font=load_font(18), anchor="mm")
    d.text((256, 216), "• 2026 ↔ 2126 跨时代随身携带 / Cross-Era Tool", fill=(54, 64, 68), font=load_font(18), anchor="mm")
    d.text((256, 266), "ID: KP-0000-2026  (FICTIONAL / NO PII)", fill=(96, 106, 110), font=load_font(16), anchor="mm")
    cb.save(os.path.join(TEX_DIR, "ic_card_back.png"))

    # 9: 2026 Japanese Evening Newspaper
    np_img = Image.new("RGB", (1024, 768), (235, 230, 218))
    d = ImageDraw.Draw(np_img)
    d.rectangle([24, 24, 1000, 744], outline=(58, 56, 52), width=3)
    d.line([512, 24, 512, 744], fill=(168, 162, 148), width=4)  # center fold crease
    # Right half (front page when folded)
    d.rectangle([538, 44, 976, 132], fill=(40, 42, 46))
    d.text((757, 88), "高円寺 夕刊", fill=(242, 238, 228), font=load_font(48), anchor="mm")
    d.text((757, 158), "2026年 10月 14日（水）  第1008号  ・  杉並・高円寺版", fill=(52, 50, 46), font=load_font(18), anchor="mm")
    d.line([538, 178, 976, 178], fill=(58, 56, 52), width=2)
    d.text((757, 226), "秋の夕暮れ、中央線高架ホーム", fill=(28, 28, 28), font=load_font(28), anchor="mm")
    d.text((757, 266), "「百年後もこの景色は残るのか」", fill=(72, 48, 38), font=load_font(24), anchor="mm")
    # Stylized monochrome dusk platform illustration box
    d.rectangle([552, 298, 962, 476], fill=(176, 172, 162), outline=(64, 62, 58), width=2)
    d.rectangle([552, 412, 962, 476], fill=(92, 90, 86))
    d.rectangle([610, 326, 904, 378], fill=(224, 222, 216), outline=(54, 54, 54), width=2)
    d.text((757, 352), "JC 07  高円寺  Kōenji", fill=(42, 48, 44), font=load_font(24), anchor="mm")
    body_r = [
        "通勤客で賑わう夕方の高円寺駅ホーム。",
        "オレンジ色の帯を巻いた電車が滑り込み、",
        "自動販売機の柔らかな灯りが足元を照らす。",
        "「百年後の東京はどんな風景だろう」——",
        "ベンチに残された一冊のメモが、静かな",
        "問いを投げかけている。（百年記憶特集）",
    ]
    y = 502
    f_body = load_font(20)
    for line in body_r:
        d.text((552, y), line, fill=(44, 42, 40), font=f_body)
        y += 34

    # Left half (visible when unfolded)
    d.text((268, 72), "特集：東京プラットフォーム 百年アーカイブ", fill=(36, 42, 40), font=load_font(24), anchor="mm")
    d.line([48, 102, 488, 102], fill=(58, 56, 52), width=2)
    body_l = [
        "【2026年 現代ホームの記録】",
        "• 2026年：秩序ある高架ホームと夕暮れの日常。",
        "• 2126年：静寂と植物に包まれた百年後の姿。",
        "",
        "【站台探索便签 / Platform Notes】",
        "• 站台公共终端可发起全体同步的时代切换。",
        "• 2026 售货机提供 4 款饮品，空罐可投入身旁回收箱。",
        "• KOENJI PASS 交通卡与手电筒可跨时代随身携带。",
        "• 更多百年记忆图鉴线索将于 WP-07G 陆续开放。",
        "",
        "WEATHER 2026-10-14: 晴時々曇  19°C / 夕焼け",
        "TOKYO PLATFORM XR — ORIGINAL FICTIONAL PRESS",
    ]
    y = 134
    f_l = load_font(19)
    for line in body_l:
        d.text((52, y), line, fill=(48, 46, 42), font=f_l)
        y += 42
    np_img.save(os.path.join(TEX_DIR, "newspaper_2026.png"))

    # 10-11: 2126 Old Weathered Photograph (Front & Back)
    pf = Image.new("RGB", (512, 360), (224, 214, 192))
    d = ImageDraw.Draw(pf)
    # Sepia sunset photo inside cream aged border
    d.rectangle([22, 22, 490, 326], fill=(148, 118, 86))
    d.rectangle([22, 22, 490, 170], fill=(186, 148, 106))
    d.rectangle([22, 224, 490, 326], fill=(82, 66, 52))
    # Canopy & sign silhouette
    d.rectangle([22, 22, 490, 62], fill=(64, 52, 42))
    d.rectangle([168, 82, 344, 134], fill=(214, 202, 178), outline=(74, 58, 44), width=3)
    d.text((256, 108), "高円寺  JC07", fill=(62, 48, 36), font=load_font(24), anchor="mm")
    d.line([22, 224, 490, 224], fill=(198, 168, 116), width=5)  # yellow tactile line faded
    d.text((468, 304), "2026.10.14", fill=(218, 176, 112), font=load_font(20), anchor="rm")
    pf.save(os.path.join(TEX_DIR, "old_photo_front.png"))

    pb = Image.new("RGB", (512, 360), (214, 204, 184))
    d = ImageDraw.Draw(pb)
    d.rectangle([16, 16, 496, 344], outline=(168, 156, 136), width=2)
    d.text((256, 92), "2026年10月14日  高円寺駅ホームにて", fill=(68, 58, 48), font=load_font(24), anchor="mm")
    d.text((256, 156), "「百年前、ここには夕暮れの電車と", fill=(78, 66, 56), font=load_font(22), anchor="mm")
    d.text((256, 194), "  冷たい緑茶の自販機があった。」", fill=(78, 66, 56), font=load_font(22), anchor="mm")
    d.text((256, 256), "2126 遗留旧照 · 百年记忆线索 #01 (WP-07G)", fill=(112, 98, 84), font=load_font(18), anchor="mm")
    pb.save(os.path.join(TEX_DIR, "old_photo_back.png"))

    # 12: Upgraded 4-drink vending strip
    vs = Image.new("RGB", (768, 256), (26, 34, 40))
    d = ImageDraw.Draw(vs)
    d.rectangle([0, 0, 768, 26], fill=(47, 125, 87))
    d.text((384, 62), "高円寺ホーム 自動販売機  2026  (4 DRINKS · POOL MAX 4)", fill=(242, 239, 233), font=load_font(24), anchor="mm")
    cols = [
        (96,  (46, 126, 74),  "煎茶",    "GREEN TEA"),
        (288, (76, 52, 38),   "珈琲",    "COFFEE"),
        (480, (48, 126, 168), "サイダー", "CIDER"),
        (672, (74, 148, 186), "天然水",  "WATER"),
    ]
    for cx, col, t1, t2 in cols:
        d.rounded_rectangle([cx - 82, 102, cx + 82, 228], radius=8, fill=col, outline=(210, 218, 222), width=2)
        d.text((cx, 148), t1, fill=(246, 246, 244), font=load_font(28), anchor="mm")
        d.text((cx, 196), t2, fill=(224, 234, 238), font=load_font(18), anchor="mm")
    vs.save(os.path.join(TEX_DIR, "vending_signage_2026_v2.png"))

    # 13: IC Card & Ticket Reader Pad Graphic
    rp = Image.new("RGB", (512, 512), (28, 34, 40))
    d = ImageDraw.Draw(rp)
    d.rectangle([0, 0, 512, 42], fill=(47, 125, 87))
    d.text((256, 21), "JC 07  IC / 乗車券 簡易リーダー", fill=(242, 244, 240), font=load_font(20), anchor="mm")
    # Sensor target ring
    d.rounded_rectangle([56, 76, 456, 386], radius=24, fill=(38, 48, 56), outline=(146, 196, 168), width=4)
    d.ellipse([156, 126, 356, 326], outline=(104, 186, 142), width=6)
    d.ellipse([196, 166, 316, 286], outline=(168, 214, 188), width=4)
    d.text((256, 226), "IC", fill=(238, 244, 240), font=load_font(64), anchor="mm")
    d.text((256, 434), "KOENJI PASS / 乗車券をタッチ", fill=(214, 222, 226), font=load_font(24), anchor="mm")
    d.text((256, 474), "TAP CARD OR TICKET (EXPERIENCE ONLY)", fill=(142, 156, 164), font=load_font(17), anchor="mm")
    rp.save(os.path.join(TEX_DIR, "ic_reader_panel.png"))


if __name__ == "__main__":
    gen_audio_assets()
    gen_textures()
    print("[WP06P-Assets] Generated 8 procedural CC0 WAVs and 13 original item/facility textures.")
