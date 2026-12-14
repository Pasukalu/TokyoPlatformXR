# Verification — UNITY-XR V4.5

Date: 2026-12-14  
Baseline: V4 (preserved) · V3.6 (preserved)  
Detailed report: [V4.5-report.md](V4.5-report.md)

## Builds

| Platform | Artifact | Size | SHA256 |
|---|---|---:|---|
| PICO Unity 6 | `builds/UNITY-XR/Koenji-XR-V4.5.apk` | 214,014,633 B | `B4AC33F9935EE8B8E522DC9279EB689247AF54423BD4069E1274708AFFAD9D35` |
| VRChat PC/PCVR | `builds/V4.5-VRC/TokyoPlatform-V4.5.vrcw` | 116,360,823 B | `1984E6398D0E2D7CD4B7C6CFF977DAB0E6169A55E5194819D5EB37833EB8507F` |

Retained: V4 PICO `09D3F3DD…`, V4 VRC `68AE4D91…`, V3.6 PICO `0ADD89A7…`, V3.6 VRC `7A23BA97…` (all unchanged).

## Test matrix

| Check | Result | Evidence |
|---|---|---|
| PICO furin asset repair | `normals=294 zero=0 verts=294 tris=480` | `logs/ASTRA-V4/pico-furin-repair-v45.log` |
| PICO V4.5 bake + all-RGBA finite check | 8 plates `nonFinite=0`; `BOUND Water.mat 2048 ASTC_6x6`; `PASS` | `logs/ASTRA-V4/PICO-20261214-212508.log` |
| VRC V4.5 bake + all-RGBA finite check | 8 plates `nonFinite=0`; `BOUND Koenji_Rain.mat 4096 BC7`; `PASS` | `logs/ASTRA-V4/VRC-20261214-212435.log` |
| PICO V4.5 APK | `KOENJI ANDROID Succeeded errors=0` | `logs/ASTRA-V4/pico-apk-v45b.log` |
| PICO V4.5 PlayCheck | `KOENJI PLAY OK` (15 cameras) | `logs/ASTRA-V4/pico-playcheck-v45b.log` |
| PICO V4.5 official emulator | `KOENJI READY`, RTX 5080, 3D=True, clips=34 | `logs/ASTRA-V4/pico-v45-logcat-final.txt`, `builds/V4.5-PICO/00-emulator.png` |
| VRC V4.5 cinematic render | 12 cameras, `_UdonTPCine=1` | `logs/ASTRA-V4/vrc-render-v45-cine4.log`, `builds/V4.5-VRC/vrc-shots/` |
| VRC V4.5 standard render | 12 cameras, `_UdonTPCine=0` | `logs/ASTRA-V4/vrc-render-v45-standard3.log`, `builds/V4.5-VRC/vrc-shots-standard/` |
| VRC V4.5 A/B delta | mean RGB: station 6.76 / 2126 6.42 / rain 7.10 / eclipse 7.37 | `builds/V4.5-evidence/cinematic-ab.jpg` |
| VRC V4.5 continuous sequence | walk 12 / train 9 / rain 10 / eclipse 99 | `logs/ASTRA-V4/vrc-sequence-v45c.log` |
| PICO V4.5 continuous sequence | walk 12 / train 9 / rain 10 / eclipse 99 | `logs/ASTRA-V4/pico-sequence-v45.log` |
| VRC V4.5 `.vrcw` | `SUCCESS / EXIT 0`, 116,360,823 B | `logs/ASTRA-V4/vrc-build-v45d.log` |
| VRChat Windows client / PCVR / multiplayer | **Not verified** | — |
| PICO Space Pro physical hardware | **Not verified** | — |

## Notes

- Sequences are deterministic Editor frame captures at 960×540 (not HMD or VRChat-client screen recordings); they validate the full 14.65 s state envelope, train timeline and rain/puddle visuals, not real-time GPU frame rate.
- PICO V4.5 APK was rebuilt after the final shader sync and verified with PlayCheck + official emulator.
- VRChat V4.5 remains a candidate-scene build; formal scene replacement awaits client/PCVR/multiplayer validation.
