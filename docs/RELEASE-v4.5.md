# UNITY-XR V4.5 — Tokyo Platform XR

**Visual polish, finished public signage, VRChat cinematic tier, and continuous-play evidence**

V4.5 builds on V4 and keeps V4/V3.6 fallbacks intact. No architecture rewrite; focus is art direction, finished public interfaces, a real VRChat cinematic quality tier, and the explicit PICO wind-chime / bake-validation fixes.

## Highlights / 主要更新

- **PICO `Craft_FurinBell.asset` zero-normal repair** — rebuilt in place with separate front/back vertices (`normals=294 zero=0`); PICO V4.5 bake/PlayCheck/emulator all pass.
- **Bake validation hardened** — `V4Baker` now checks **all R/G/B/A channels** for `NaN` and `Infinity`, logs per-channel counts and fails on any non-finite pixel; old pink/luminance checks retained. Synced into embedded `Optics.ps1` source. Both V4.5 bakes: 8 plates, `nonFinite=0`.
- **Finished JR public interfaces** — new 1024px terminal plaque and station guide-board artwork (zh/ja/en), with JC 07 emblem, Chūō orange/green livery, line diagram and natural guidance. Terminal/guide/personal-menu/scene text no longer shows `WP-xx`, `未开放`, `LOCAL | PHOTO…`, `SYNC #`, `ERA:`, `开发者` or dev instructions.
- **PICO podium terminal** — restyled as a warm ivory / ink JR board with orange/green livery and natural train/safety-line copy.
- **VRChat Cinematic tier** — `PerformanceController` sets `_UdonTPCine`; Cinematic (default) enables restrained film halation, contrast/split-tone, richer water caustics/reflections, wet-surface gloss, stronger gravitational lensing/accretion disk/photon ring and denser sunbeams. Standard/Balanced/Performance disable the extra grade. No Bloom, saturation or sharpening boost.
  - Same-camera A/B mean absolute RGB delta: 2026 station 6.76; 2126 station 6.42; rain 7.10; eclipse 7.37. Max eclipse delta 240 on the photon ring/disk.
- **Continuous-play evidence** — Editor-scripted 12-frame platform walk, 9-frame Chūō Rapid arrival/door opening, 10-frame rain/puddle and 99-frame full 14.65 s transit for PICO and VRChat; playable GIFs and original/current comparison boards included in the release and review bundle.
- **Preserved** — all V4 water/eclipse/rain/props/audio/XR/VRChat interactions; V4 and V3.6 APK/`.vrcw` unchanged.

## Assets

| Asset | Description |
|---|---|
| `TokyoPlatformXR-V4.5-PICO-Unity6.apk` | PICO Space Pro V4.5 build (214 MB) |
| `TokyoPlatformXR-V4.5-VRChat-HDR.vrcw` | VRChat V4.5 candidate world (116 MB) |
| `UNITY-XR-V4.5-review-bundle.zip` | Stills, comparison/A-B boards, all 8 sequence GIFs, source, sanitized logs |
| `TokyoPlatformXR-V4.5-PICO-source-assets.zip` | PICO large assets incl. repaired `Craft_FurinBell.asset` |
| `TokyoPlatformXR-V4.5-VRC-meshes.zip` | VRChat large mesh assets |
| `SHA256SUMS.txt` | Checksums |

## Verification

- PICO V4.5: APK build pass; `KOENJI PLAY OK` (15 cameras); official PICO emulator `KOENJI READY` (RTX 5080 / 3D=True / clips=34); 8+15 stills + sequence GIFs.
- VRChat V4.5: 8-layer bake pass (`nonFinite=0`), 12 cinematic + 12 standard Editor renders, walk/train/rain/eclipse sequences, `.vrcw` `SUCCESS / EXIT 0`.
- **Not verified:** PICO Space Pro physical hardware (gestures/head tracking/frame rate/thermal), VRChat Windows client, PCVR, multiplayer/late join; VRChat cinematic GPU cost; V4.5 VRC remains candidate-scene build. Sequences are Editor frame captures, not HMD/client screen recordings.

## Attribution

Original **Tokyo Platform** by norio — MIT, commit `77e10dba6e52ea762614c1d0130e032cb2667e5c`: <https://github.com/norio/tokyo-platform>. Original LICENSE/CREDITS preserved; CC0 assets listed in `THIRD_PARTY_NOTICES.md` / `docs/ASSET-LICENSES.md`. SDKs and system fonts are not redistributed. Fan project; not affiliated with or endorsed by norio, JR East, PICO or VRChat.
