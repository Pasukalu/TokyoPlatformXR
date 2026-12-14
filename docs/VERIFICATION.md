# Verification — UNITY-XR V4

Date: 2026-12-14  
Baseline: UNITY-XR V3.6 (preserved)  
Detailed report: [V4-report.md](V4-report.md)

## Builds

| Platform | Artifact | Size | SHA256 |
|---|---|---:|---|
| PICO Unity 6 | `builds/UNITY-XR/Koenji-XR-V4.apk` | 212,350,527 B | `09D3F3DD44383260327D9EB9CBF834E922CB1EEAD2A12A799DD4E0B9DB03F788` |
| VRChat PC/PCVR | `builds/V4-VRC/TokyoPlatform-V4.vrcw` | 115,366,395 B | `68AE4D91C2BB25716095D747ACFB61C41CDCDA985FF37EB63C92FA30DE098056` |

Retained fallbacks (hashes unchanged): PICO V3.6 (`0ADD89A7…`), VRChat V3.6 (`7A23BA97…`).

## Test matrix

| Check | Result | Evidence |
|---|---|---|
| VRChat plate-5 root-cause probe (before fix) | `FULL bad=3`, `EDO_CLOSE bad=87`; 3 NaN pixels on `EdoGlassDome` Standard glass | `logs/ASTRA-V4/V4Probe-20261214-205312.log` |
| Furin mesh repair | `normals=294 zero=0 verts=294 tris=480` | `logs/ASTRA-V4/V4FurinRepair-20261214-205426.log` |
| VRChat probe after fix | `FULL bad=0`, `EDO_CLOSE bad=0` | `logs/ASTRA-V4/V4Probe-20261214-205440.log` |
| VRChat `Optics.ps1 -Target VRC` | 8 plates finite; `BOUND Koenji_Rain.mat 4096 BC7`; `PASS editor D3D11` | `logs/ASTRA-V4/VRC-20261214-205500.log` |
| PICO V4 bake (completed before fix; not rerun) | 8 plates finite; `BOUND Water.mat 2048 ASTC_6x6`; `PASS` | `logs/ASTRA-V4/PICO-20261214-204617.log` |
| PICO V4 APK | `KOENJI ANDROID Succeeded errors=0` | `logs/ASTRA-V4/pico-apk-v4.log` |
| PICO V4 PlayCheck | `KOENJI PLAY OK` (15 cameras) | `logs/ASTRA-V4/pico-playcheck-v4.log` |
| PICO V4 official emulator | `KOENJI READY`, RTX 5080, PICO Display, 3D=True, clips=34 | `logs/ASTRA-V4/pico-v4-logcat.txt`, `builds/ASTRA-V4/PICO/00-emulator.png` |
| VRChat V4 rendering | 8 V4 cameras + 12 environment cameras; black-hole eclipse, rain, water, train, props | `logs/ASTRA-V4/vrc-render-v4.log`, `builds/V4-VRC/vrc-shots/` |
| VRChat V4 `.vrcw` | `SUCCESS / EXIT 0`, 115,366,395 B | `logs/ASTRA-V4/vrc-build-v4.log` |
| VRChat Windows client / PCVR / multiplayer | **Not verified** | — |
| PICO Space Pro physical device | **Not verified** | — |

## Notes

- V4 does not fake the bake: `V4Baker` keeps luminance/pink/NaN checks. The real defect was an invalid mesh normal on the furin glass; it was repaired geometrically, not by black fill or disabling checks.
- PICO `Craft_FurinBell.asset` remains the V3.6 serialized asset; the PICO generator is fixed in source for the next PICO rebuild. PICO V4 PlayCheck and emulator showed no NaN.
- V4 VRChat remains a candidate-scene build; formal scene replacement awaits client/PCVR/multiplayer validation.
- V4 water and optics are implemented without screen grabs or `TokyoFilm` in PICO XR; see [ASTRA-V4.md](../handover/ASTRA-V4.md).
