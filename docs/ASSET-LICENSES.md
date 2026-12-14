# Asset licenses / 素材许可

This is the repository-level asset license summary for **Tokyo Platform XR V3.6**. The authoritative full notices are in [`../THIRD_PARTY_NOTICES.md`](../THIRD_PARTY_NOTICES.md); original upstream text is preserved at [`../upstream/tokyo-platform/LICENSE`](../upstream/tokyo-platform/LICENSE).

| Category | Source / author | License | Redistribution in this repo |
|---|---|---|---|
| Original Tokyo Platform code | norio, `77e10dba6e52ea762614c1d0130e032cb2667e5c` | MIT | Source reference in `upstream/tokyo-platform/`; license retained |
| Tokyo Platform XR code/shaders/tools | Pasukalu + AI-assisted development tools | MIT (`../LICENSE`) | Included as source |
| Poly Haven skies/surfaces | Greg Zaal, Jarod Guest, eye-candy.xyz, Dimitrios Savva, Rico Cilliers, Rob Tuytel, Jenelle van Heerden, Amal Kumar | CC0 | Derived/processed sky + surface assets in project assets and release packs |
| Wikimedia Commons photos | Shellparakeet, Douglas Perkins | CC0 | Poster photos in project textures/release assets |
| Puddle footsteps | j1987 / SFX Free (freesound 106395) | CC0 | Derived footstep audio |
| Original procedural audio | project scripts (`tools/gen_station_audio.py`) | CC0 1.0 | WAV assets under `Audio/` |
| Original procedural craft textures | project scripts (`tools/gen_craft_textures.py`) | CC0 1.0, subject to local font terms (below) | PNG assets under `Textures/Craft/` |
| Original screenshots (`docs/media/original/`) | captured from norio/tokyo-platform | MIT project content, attribution retained | Included for comparison |
| V3.6 captures (`docs/media/pico`, `docs/media/vrc/`) | captured from this project’s builds | project content, attribution retained | Included; no real PICO/client capture claimed |
| V4 reference shaders/docs (`docs/v4-reference/`) | authored research for this project; external references listed inside | project content; external references not bundled | Reference only; not in production V3.6 build |

## Fonts

`gen_craft_textures.py` uses local Windows Japanese fonts (Yu Gothic / Yu Mincho) to rasterize signage and prop textures. Font binaries are **not** distributed. Before commercial redistribution of those raster textures, verify your local font license or regenerate with an open-licensed Japanese font. Runtime UI uses Unity OS font fallback and bundles no proprietary font files.

## SDKs / engines (not redistributed)

- PICO Unity Integration SDK 6.3.2 and PICO XR runtime: excluded; obtain under PICO’s license.
- VRChat Worlds SDK 3.10.7, VRChat SDK and UdonSharp: excluded; obtain under VRChat’s SDK terms.
- Unity Editor/runtime: excluded; subject to Unity’s license.
- Large converted mesh/texture assets and APK/VRCW files are distributed separately through GitHub Releases; they are not pre-built into ordinary Git history.

## Original upstream attribution

Original project: <https://github.com/norio/tokyo-platform> — Copyright (c) 2026 norio, MIT.  
Original live demo: <https://norio.github.io/tokyo-platform/>  
Original credits: [`../upstream/tokyo-platform/CREDITS.md`](../upstream/tokyo-platform/CREDITS.md).

No affiliation or endorsement by norio, JR East, PICO or VRChat is claimed.
