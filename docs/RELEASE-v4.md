# UNITY-XR V4 — Tokyo Platform XR

**PICO Space Pro (Unity 6) + VRChat PC/PCVR cinematic graphics release**

This release lands the V4 graphics stack on both platforms, fixes the VRChat plate-5 NaN at its root, and preserves the V3.6 stable builds.

## Highlights / 主要更新

- **V4 Water** — screen-read-free, stereo-safe water: pre-baked station radiance atlas (2048 ASTC 6×6 on PICO, 4096 BC7 on VRChat), analytic reflections/refractions, shore mask, ripples, caustics and absorption. V4 water is bound and rendered in both builds.
- **V4 Optics** — AgX-inspired neutral-axis tone fit, filmic shoulder, local display-linear composite; no bloom/saturation/sharpening crutches. PICO XR no longer depends on `OnRenderImage`/GrabPass.
- **V4 Material** — geometric SpecularAA, Lagarde specular AO, alpha-coverage anti-flicker, foliage wind and translucency.
- **V4 Singularity / RailSky** — black-hole accretion disk, photon ring, gravitational-lens distortion, stars, rain/twilight/eclipse coexisting with 2048px HDR skies.
- **E233-0 train, handcrafted PBR props, 35mm camera, 10 century memories, Japanese PA / spatial audio, 4-surface footsteps, PICO hand tracking and VRChat interactions** all preserved from V3.6.
- **VRChat plate-5 NaN fix** — root cause was zero normals in the Edo glass wind-chime mesh (front/back triangles sharing vertices, `RecalculateNormals` cancelling to zero; Unity `Standard` normalized zero to NaN in 3 pixels on the upward plate). Fixed with separate front/back vertices, repaired serialized asset, and synced generator validation for both engines. `V4Baker` retains all NaN/magenta checks.
- **PICO V4** — APK built; `KOENJI PLAY OK` (15 camera checks); official PICO emulator `KOENJI READY` / RTX 5080 / 3D=True.
- **VRChat V4** — eight-layer bake, 4096 BC7 atlas bound to `Koenji_Rain.mat`, 8 V4 + 12 environment renders, `.vrcw` build `SUCCESS / EXIT 0`.

## Assets / 资产

| Asset | Description |
|---|---|
| `TokyoPlatformXR-V4-PICO-Unity6.apk` | PICO Space Pro V4 build (ARM64) |
| `TokyoPlatformXR-V4-VRChat-HDR.vrcw` | VRChat V4 candidate world |
| `UNITY-XR-V4-review-bundle.zip` | Screenshots, source, sanitized evidence logs, checksums |
| `TokyoPlatformXR-V4-PICO-source-assets.zip` | PICO large source assets (`StationData/`, `Koenji/Sections/`) |
| `TokyoPlatformXR-V4-VRC-meshes.zip` | VRChat large source meshes (`Meshes/`) |
| `SHA256SUMS.txt` | SHA-256 checksums |

## Verification / 验证

- PICO V4: bake pass, APK build pass, PlayCheck `KOENJI PLAY OK`, official emulator `KOENJI READY` (RTX 5080, 3D=True), 24 V4 captures.
- VRChat V4: bake pass with all 8 plates finite, water atlas bound, 20 V4 captures, `.vrcw` build pass.
- **Not verified:** PICO Space Pro physical hardware, VRChat Windows client, PCVR, multiplayer/late join. VRChat V4 remains a candidate-scene build; the formal scene is not replaced.
- V3.6 fallbacks remain intact (`Koenji-XR-V3.6.apk`, `TokyoPlatform-V3.6-hdr.vrcw`).

## Attribution / 授权

Original **Tokyo Platform** by norio — MIT, commit `77e10dba6e52ea762614c1d0130e032cb2667e5c`: <https://github.com/norio/tokyo-platform>. Original LICENSE/CREDITS are preserved in the repository; third-party CC0 assets are listed in `THIRD_PARTY_NOTICES.md` / `docs/ASSET-LICENSES.md`. SDKs and system fonts are not redistributed. Fan project; not affiliated with norio, JR East, PICO or VRChat.
