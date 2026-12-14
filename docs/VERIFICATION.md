# Verification — UNITY-XR V3.6

Date: 2026-12-14  
Upstream: `77e10dba6e52ea762614c1d0130e032cb2667e5c`  
Full report: [V3.6-report.md](V3.6-report.md)

## Builds

| Platform | Artifact | Size | SHA256 |
|---|---|---:|---|
| PICO Unity 6 | `builds/UNITY-XR/Koenji-XR-V3.6.apk` (release asset: `TokyoPlatformXR-V3.6-PICO-Unity6.apk`) | 214,228,073 B | `0ADD89A7E1DDB1D7EE6CA71959342586E5196554EB16C15F4EF2C71EF877CC1E` |
| VRChat PC/PCVR | `builds/V3.6-VRC/TokyoPlatform-V3.6-hdr.vrcw` (release asset: `TokyoPlatformXR-V3.6-VRChat-HDR.vrcw`) | 103,137,601 B | `7A23BA97268014ADF2CD0C4964D14ECE8B296069673CF303E1B9E6F3D6366E4A` |

Retained fallbacks: PICO V3 (`Koenji-XR-V3.apk`, `CEE7FC41…`), PICO V3.5 (`Koenji-XR-V3.5.apk`, `8E252AD7…`), VRC V3 (`TokyoPlatform-V3-final.vrcw`, `0BC7FD83…`).

## Test matrix

| Check | Result | Evidence |
|---|---|---|
| PICO scene wiring `KoenjiBuild.Wire` | Passed: 4951 renderers, 34 clips, 105 colliders | `logs/V3.6/pico-wire2.log` |
| PICO PlayCheck `PlayCheck.Start` | **KOENJI PLAY OK**, 15 cameras, `pink=0` | `logs/V3.6/pico-playcheck2.log`, `builds/UNITY-XR/V3.6-shots/` |
| PICO ARM64 APK | `KOENJI ANDROID Succeeded errors=0` | `logs/V3.6/pico-apk.log` |
| PICO official emulator | `KOENJI READY`, RTX 5080 / OpenXR / 3D=True, total PSS ≈ 773,880 KB after stable launch; one initial OOM on a low-memory emulator run, resolved by restart | `logs/V3.6/pico-emulator-logcat.txt`, `builds/UNITY-XR/V3.6-shots/00-emulator.png` |
| VRChat `Astra02Upgrade.Run` | Passed: `hdrSky=True foliage=3 train=E233-deep-interior+cab+pantograph props=5-craft sunbeams=10` | `logs/V3.6/vrc-upgrade.log` |
| VRChat 12-camera Editor render | Passed, 12 PNGs; 2026 HDR sunrise, 2126 HDR summer, E233 train, rain/twilight/eclipse/props | `logs/V3.6/vrc-render.log`, `builds/V3.6-VRC/vrc-shots/` |
| VRChat `.vrcw` build | `Astra02Build` SUCCESS, EXIT 0, 103,137,601 B | `logs/V3.6/vrc-build.log`, `logs/V3.6/vrc-build-unity.log` |
| VRChat Windows client | **Not verified** | — |
| VRChat PCVR | **Not verified** | — |
| VRChat multiplayer / late join | **Not verified** | — |
| PICO Space Pro physical device | **Not verified** (hand gestures, performance, thermal, long run) | — |
| PICO XR `TokyoFilm` / `TokyoWater` | **Not enabled in XR** (known single-pass stereo incompatibility); desktop/Editor only | `handover/ASTRA-V4.md` |

## Notes

- V3.6 fixed the V3.5 VRChat HDR build false-negative: Unity 2022/VRCSDK may log `Build Finished, Result: Failure.` internally even on success; the real result is the SDK callback and produced `.vrcw`. V3.6 integrates HDR into the custom `Koenji/Sky` shader (preserving weather/eclipse) and produces a successful `.vrcw`.
- PICO V3.6 keeps the V3.5 XR freeze protection for film post-processing and experimental water; those effects are validated in Editor/desktop only.
- V4 shaders in `docs/v4-reference/` are reference material, not production-verified.
- No physical PICO or VRChat client/PCVR test was performed in the recorded development environment.
