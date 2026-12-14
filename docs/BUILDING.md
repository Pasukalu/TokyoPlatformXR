# Building Tokyo Platform XR

This repository is a **curated source repository**: it contains complete project source, shaders, editor tooling, key materials/scenes, documentation and selected assets. Very large generated binary assets, Unity caches, SDK packages and the final runnable builds are intentionally **not** committed to ordinary Git history. They are distributed through GitHub Releases.

> The current verified release is **V3.6**. See [../docs/V3.6-report.md](V3.6-report.md) and [../docs/VERIFICATION.md](VERIFICATION.md). A clean-clone rebuild from these exact public files has not been independently re-run; the original builds were produced from the full local workspace documented in the report.

## 1. What is in this repository

| Path | Contents |
|---|---|
| `pico-unity/` | PICO Unity 6 project: runtime, editor builders, shaders, materials, Station scene, selected Port/Sky assets, Packages manifest and ProjectSettings |
| `vrc-world-test/` | VRChat candidate project: Astra02 shaders/materials, runtime/Udon scripts, candidate scene, audio, textures, prefabs, project settings |
| `tools/` | Procedural audio/texture generators, V3.x setup scripts, asset conversion utilities and reference helpers |
| `upstream/tokyo-platform/` | Original upstream source + MIT LICENSE/CREDITS for reference and attribution |
| `docs/` | Verification, licenses, architecture/roadmap notes, V4 reference research, showcase screenshots |
| `handover/` | Open graphics issues and progress notes for the next graphics pass |

### Assets intentionally excluded from Git

- PICO: `pico-unity/Assets/StationData/` (~650 MB imported station meshes/textures), `pico-unity/Assets/Koenji/Sections/` (~252 MB generated station section meshes), and the embedded PICO SDK package `pico-unity/Packages/com.bytedance.pico.xr/` (not redistributable).
- VRChat: `vrc-world-test/Assets/TokyoPlatform/Meshes/` (~508 MB imported station meshes) and `vrc-world-test/Assets/TokyoPlatform/WP06O2/` (experimental old-LOD probe assets, not required for V3.6).
- All caches: `Library/`, `Temp/`, `Logs/`, `obj/`, SDK caches (`vrc-sdk-cache`, `vrc-upm-cache`), `backups/`, `logs/`, `builds/`, APK/VRCW files, keystores/credentials.

## 2. Downloads (Release assets)

The [V3.6 release](https://github.com/Pasukalu/TokyoPlatformXR/releases/tag/v3.6) provides:

- `TokyoPlatformXR-V3.6-PICO-Unity6.apk` — runnable PICO ARM64 APK.
- `TokyoPlatformXR-V3.6-VRChat-HDR.vrcw` — VRChat PC/PCVR world bundle.
- `UNITY-XR-V3.6-review-bundle.zip` — screenshots, source, logs and checksums.
- `TokyoPlatformXR-V3.6-PICO-source-assets.zip`: extract into `pico-unity/Assets/` (provides `StationData/` and `Koenji/Sections/`).
- `TokyoPlatformXR-V3.6-VRC-meshes.zip`: extract into `vrc-world-test/Assets/TokyoPlatform/` (provides `Meshes/`).
- `SHA256SUMS.txt`: checksums for all release assets.

SDK packages (PICO Unity Integration SDK / VRChat SDK) are **not** included.

If the pack is not present in the release, obtain the missing binaries from the full project archive / regenerate them from the upstream repository and conversion tools.

## 3. PICO Unity 6 build

Verified environment: **Unity 6000.3.25f1**, **PICO Unity Integration SDK 6.3.2**, Android ARM64 IL2CPP, target API 36, Linear/Forward, OpenXR PICO.

1. Install Unity 6000.3.25f1 and the PICO Unity Integration SDK (not redistributed).
2. Open `pico-unity/`; install the PICO XR package (`com.bytedance.pico.xr`) from the SDK into `Packages/` or via the PICO package source used by your SDK version.
3. Copy the PICO source asset pack into `pico-unity/Assets/` so that `StationData/` and `Koenji/Sections/` exist.
4. In Unity Editor, run in batch mode (or via the corresponding menu equivalents):
   - `Koenji.Editor.KoenjiBuild.Wire` — rebuild scene wiring, props, audio, materials and legacy V3.5/V3.6 assets.
   - `Koenji.Editor.PlayCheck.Start` — automated PlayMode smoke test and 15 fixed-camera captures; expects `KOENJI PLAY OK`.
   - `Koenji.Editor.KoenjiBuild.Apk` — build the ARM64 APK.
5. The built APK is written under `builds/UNITY-XR/` relative to the workspace root configured in `KoenjiBuild.cs`.

Notes:
- `TokyoFilm` and `TokyoWater` are intentionally **disabled when XR is active** in `StationAtmosphere.cs`; desktop/Editor keeps them. Do not re-enable them in XR without an XR-compatible post-processing/water implementation.
- The PICO V3.6 APK and test evidence are from the full local workspace; see `docs/V3.6-report.md`.

## 4. VRChat build

Verified environment: **Unity 2022.3.22f1c1 (Built-in Render Pipeline)**, **VRChat Worlds SDK 3.10.7**, **UdonSharp**, `Astra02Candidate/Candidate.unity`.

1. Install Unity 2022.3.22f1c1 and VRChat Worlds SDK 3.10.7 through VRChat Creator Companion / official packages (not redistributed).
2. Open `vrc-world-test/`. Its `Packages/manifest.json` points at a local `../../vrc-sdk-cache` path from the development machine; replace the two `file:` VRChat SDK entries with your local SDK installation (usually via VCC) and keep the rest of the packages.
3. Copy the VRChat source asset pack into `vrc-world-test/Assets/TokyoPlatform/` so `Meshes/` exists (the repo already includes Textures, Prefabs, Audio, scripts, materials and scene).
4. Run:
   - `Astra02Upgrade.Run` — upgrade the candidate scene with V3.6 E233 train, PBR props, HDR sky, Sunbeams, foliage and audio references.
   - `Astra02Render.Run` — render the 12 fixed camera views into `logs/FAST-01/vrc/` (path is configured in the editor script).
   - `Astra02Build.Run` — execute the VRChat SDK export and wait for the official callbacks; the successful bundle is copied to `logs/FAST-01/candidate.vrcw` and logged. The helper uses reflection to wait for the SDK’s internal callbacks; it does not modify the SDK.
5. The V3.6 candidate scene is **not** the formal project `Scenes/TokyoPlatformXR.unity`; client/PCVR/multiplayer validation is still required before replacing the production scene.

Notes:
- VRChat’s Editor log may contain the harmless line `Build Finished, Result: Failure.` from the Unity/VRCSDK pipeline even when export succeeds; rely on the callback/`SUCCESS` log and the actual produced `.vrcw` (see `docs/V3.6-report.md`).
- UdonSharp scripts are compiled by the VRChat SDK; do not convert them to unsupported runtime MonoBehaviours.

## 5. Regenerating assets and tools

- `tools/gen_station_audio.py` — deterministic procedural station PA, melody, ambience, footsteps and UI sounds. Outputs are pre-generated under `Audio/`.
- `tools/gen_craft_textures.py` — PIL-generated wood, moss steel, stamp plaque, capsule plaque, washi, tanzaku, golden ticket and contact-shadow textures. Uses local Japanese system fonts; regenerate with your own licensed fonts if required.
- `tools/wp05*`, `tools/wp06*`, `tools/v35_sky_dds.mjs` and related scripts — conversion/audit helpers for the upstream GLB/texture pipeline; see the script headers and `docs/` for usage.
- `upstream/tokyo-platform/src/` is the original MIT Three.js implementation; use commit `77e10dba6e52ea762614c1d0130e032cb2667e5c` for reproducibility.

## 6. Verification limits

- PICO V3.6: compiled, PlayCheck and **official PICO emulator** verified; physical PICO Space Pro not verified.
- VRChat V3.6: Editor 12-camera render and `.vrcw` build verified; VRChat Windows client, PCVR and multiplayer are **not** verified.
- See `docs/VERIFICATION.md` and `docs/V3.6-report.md` for exact commands, hashes and artifacts.
