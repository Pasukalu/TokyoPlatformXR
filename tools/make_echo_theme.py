"""Original theme for 《百年の残響 — Echoes of a Century》 (Pasukalu).
Pure Python synthesis (no external samples): D minor / Japanese In-flavoured bell motif, warm pad, sub bass, air and distant rail pulse.
60 s stereo 32 kHz loop written to Assets/Resources/Brand/theme_echoes.wav.
"""
import math, random, struct, wave, os
from pathlib import Path

SR = 32000
DUR = 60.0
N = int(SR * DUR)
random.seed(707)
ROOT = Path(r"E:\TokyoPlatformXR")
OUT = ROOT / "pico-unity" / "Assets" / "Resources" / "Brand" / "theme_echoes.wav"
OUT.parent.mkdir(parents=True, exist_ok=True)

def hz(midi): return 440.0 * (2 ** ((midi - 69) / 12.0))
D3, F3, G3, A3, Bb3, C4, D4, E4, F4, G4, A4, Bb4, C5, D5, E5, F5, G5, A5, C6, D6, F6 = [hz(m) for m in (50,53,55,57,58,60,62,64,65,67,69,70,72,74,76,77,79,81,84,86,89)]
D2, Bb2, F2, C3, G2 = [hz(m) for m in (38,46,41,48,43)]

# 8 x 7.5 s progression: Dm(add9) - Bbmaj7 - F(add9) - C(add9) - Dm9 - Gm7 - Bb - F/C
chords = [
    (D3, F3, A3, E4), (Bb2, D3, F3, A3), (F3, A3, C4, G4), (C3, E4, G4, D5),
    (D3, F3, A3, C4), (G2, Bb3, D4, F4), (Bb2, D3, F3, A3), (F3, A3, C4, E4),
]
# Original motif (MIDI, beat offset within 7.5 s window, velocity)
motif_a = [(74, 0.0, .9), (77, 0.9, .75), (79, 1.8, .85), (81, 2.7, .9), (84, 3.8, .8), (81, 4.8, .6), (79, 5.7, .65), (77, 6.5, .55)]
motif_b = [(81, 0.0, .85), (84, 0.9, .8), (86, 1.9, .7), (84, 2.9, .65), (81, 3.9, .7), (79, 4.9, .6), (77, 5.8, .65), (74, 6.6, .6)]
motifs = [motif_a, motif_b, motif_a, motif_b, motif_a, motif_b, motif_a, motif_b]

# buffers
L = [0.0] * N
R = [0.0] * N

def add(t0, dur, fn, pan=0.0, gain=1.0):
    i0 = max(0, int(t0 * SR)); i1 = min(N, int((t0 + dur) * SR))
    gl = gain * math.sqrt(0.5 * (1 - pan)); gr = gain * math.sqrt(0.5 * (1 + pan))
    for i in range(i0, i1):
        t = (i - i0) / SR
        v = fn(t) * gl
        L[i] += v
        R[i] += fn(t) * gr

# pads
for ci, (root, third, fifth, color) in enumerate(chords):
    t0 = ci * 7.5
    for k, f in enumerate((root, third, fifth, color)):
        det = 1.0 + (k - 1.5) * 0.0016
        pan = (k - 1.5) * 0.24
        def pad(t, f=f, det=det, k=k):
            env = min(1.0, t / 2.2) * min(1.0, max(0.0, (7.5 - t) / 2.0))
            lfo = 0.82 + 0.18 * math.sin(2 * math.pi * (0.07 + 0.013 * k) * t + ci)
            return (math.sin(2 * math.pi * f * det * t) + 0.32 * math.sin(2 * math.pi * 2 * f * det * t + 0.4) + 0.12 * math.sin(2 * math.pi * 3 * f * t)) * env * lfo * 0.072
        add(t0, 7.7, pad, pan, 1.0)
    # sub bass
    def bass(t, root=root):
        env = min(1.0, t / 0.5) * min(1.0, max(0.0, (7.5 - t) / 1.0))
        return (math.sin(2 * math.pi * root * 0.5 * t) + 0.25 * math.sin(2 * math.pi * root * t)) * env * 0.11
    add(t0, 7.6, bass, 0.0, 1.0)

# bell motif with echoes
def bell(t, f, vel=1.0):
    if t < 0: return 0.0
    env = min(1.0, t / 0.006) * math.exp(-t * 2.05)
    mod = 1.1 * math.exp(-t * 3.4) * math.sin(2 * math.pi * f * 2.01 * t)
    return (math.sin(2 * math.pi * f * t + mod) + 0.38 * math.sin(2 * math.pi * f * 2.0 * t) * math.exp(-t * 4.2) + 0.16 * math.sin(2 * math.pi * f * 3.01 * t) * math.exp(-t * 6.0)) * env * vel * 0.24

for ci, motif in enumerate(motifs):
    t0 = ci * 7.5
    for (m, beat, vel) in motif:
        f = hz(m)
        t = t0 + beat
        pan = 0.16 * math.sin(ci * 1.7 + beat)
        add(t, 4.6, lambda tt, f=f, vel=vel: bell(tt, f, vel), pan, 1.0)
        add(t + 0.42, 4.2, lambda tt, f=f, vel=vel: bell(tt, f, vel * 0.34), -pan, 1.0)
        add(t + 0.84, 3.8, lambda tt, f=f, vel=vel: bell(tt, f, vel * 0.15), pan, 1.0)

# high "echo" arpeggio in the last third (hope)
for ci in range(4, 8):
    t0 = ci * 7.5
    for j, (m, beat) in enumerate([(86, .0), (89, .55), (84, 1.1), (86, 1.65), (81, 2.2), (84, 2.75)]):
        f = hz(m)
        add(t0 + beat, 2.6, lambda tt, f=f: bell(tt, f, .34), 0.3 * math.sin(j * 2.0), 1.0)

# soft filtered air + distant rail pulse
lp = 0.0; lp2 = 0.0
for i in range(N):
    t = i / SR
    n = random.uniform(-1.0, 1.0)
    lp = lp * 0.992 + n * 0.008
    lp2 = lp2 * 0.86 + lp * 0.14
    env = 0.55 + 0.45 * math.sin(2 * math.pi * 0.043 * t - 1.2)
    ramp = min(1.0, t / 3.0) * min(1.0, (DUR - t) / 4.0)
    air = lp2 * 0.09 * env * ramp
    L[i] += air * 0.85; R[i] += air * 1.15

# distant train pulse (soft, every 3.75 s)
for k in range(16):
    t0 = k * 3.75 + 0.35
    def pulse(tt):
        if tt < 0 or tt > 1.7: return 0.0
        env = math.sin(math.pi * tt / 1.7) ** 2
        return (math.sin(2 * math.pi * 46 * tt) + 0.35 * math.sin(2 * math.pi * 92 * tt) + 0.12 * math.sin(2 * math.pi * 23 * tt)) * env * 0.05
    add(t0, 1.7, pulse, -0.18 if k % 2 else 0.18, 1.0)

# global fades and gentle saturation
peak = 0.0
for i in range(N):
    t = i / SR
    env = min(1.0, t / 1.8) * min(1.0, (DUR - t) / 3.2)
    L[i] = math.tanh(L[i] * env * 1.25)
    R[i] = math.tanh(R[i] * env * 1.25)
    peak = max(peak, abs(L[i]), abs(R[i]))
norm = 0.86 / max(peak, 1e-6)
with wave.open(str(OUT), "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
    buf = bytearray()
    for i in range(N):
        l = int(max(-1, min(1, L[i] * norm)) * 32767)
        r = int(max(-1, min(1, R[i] * norm)) * 32767)
        buf += struct.pack("<hh", l, r)
    w.writeframes(bytes(buf))
print("WROTE", OUT, OUT.stat().st_size, "peak", round(peak, 3))
