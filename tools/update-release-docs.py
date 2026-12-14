from pathlib import Path
p=Path(r"E:\TokyoPlatformXR-release\README.md");s=p.read_text("utf-8")
old="""3. 从 [Releases](https://github.com/Pasukalu/TokyoPlatformXR/releases/tag/v3.6) 下载：
   - **PICO Unity 6 APK**（V3.6，214 MB，ARM64）
   - **VRChat V3.6 HDR `.vrcw`**（103 MB）
   - 大型源资产包（PICO StationData/Sections、VRChat Meshes）；解压覆盖到同路径即可继续构建
   - V3.6 精简验收包与校验清单
4. 原生运行/构建产物不提交普通 Git 历史，避免仓库膨胀和二进制污染。"""
new="""3. 从 [Releases](https://github.com/Pasukalu/TokyoPlatformXR/releases/tag/v3.6) 下载：
   - `TokyoPlatformXR-V3.6-PICO-Unity6.apk` — PICO Unity 6 APK（214 MB，ARM64）
   - `TokyoPlatformXR-V3.6-VRChat-HDR.vrcw` — VRChat V3.6 HDR world（103 MB）
   - `TokyoPlatformXR-V3.6-PICO-source-assets.zip` — PICO 源资产（`StationData/` + `Koenji/Sections/`，解压到 `pico-unity/Assets/`）
   - `TokyoPlatformXR-V3.6-VRC-meshes.zip` — VRChat 源网格（`Meshes/`，解压到 `vrc-world-test/Assets/TokyoPlatform/`）
   - `UNITY-XR-V3.6-review-bundle.zip`、`SHA256SUMS.txt`
4. 原生运行/构建产物不提交普通 Git 历史，避免仓库膨胀和二进制污染。SDK 包（PICO XR / VRChat SDK）仍需按官方渠道安装，未随附。"""
assert old in s
s=s.replace(old,new)
s=s.replace("**Build:** see [docs/BUILDING.md](docs/BUILDING.md). **Downloads:** [Releases](https://github.com/Pasukalu/TokyoPlatformXR/releases/tag/v3.6). Large binary assets are shipped as release assets, not committed to ordinary Git history.","**Build:** see [docs/BUILDING.md](docs/BUILDING.md). **Downloads:** [Releases](https://github.com/Pasukalu/TokyoPlatformXR/releases/tag/v3.6) — runnable APK / `.vrcw`, source asset packs, review bundle and SHA-256 checksums. Large binary assets are shipped as release assets, not committed to ordinary Git history.")
p.write_text(s,"utf-8")
p=Path(r"E:\TokyoPlatformXR-release\docs\BUILDING.md");s=p.read_text("utf-8")
s=s.replace("- Source asset packs (where uploaded): PICO StationData/Sections and VRChat Meshes. Copy them into the matching paths of a clone. SDK packages are **not** included.","- `TokyoPlatformXR-V3.6-PICO-source-assets.zip`: extract into `pico-unity/Assets/` (provides `StationData/` and `Koenji/Sections/`).\n- `TokyoPlatformXR-V3.6-VRC-meshes.zip`: extract into `vrc-world-test/Assets/TokyoPlatform/` (provides `Meshes/`).\n- `SHA256SUMS.txt`: checksums for all release assets.\n\nSDK packages (PICO Unity Integration SDK / VRChat SDK) are **not** included.")
p.write_text(s,"utf-8")
print("docs updated")
