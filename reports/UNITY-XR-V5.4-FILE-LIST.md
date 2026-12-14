# UNITY-XR-V5.4 — 精简验收包文件清单

生成：2026-12-15T02:07:08+08:00；包内文件 64 个（不含 APK/VRCW/视频/大型资产）。

## 外部交付二进制（未入包，哈希见 MANIFEST.json）

- `builds/UNITY-XR/Koenji-XR-V5.4.apk` — 258,425,139 B · `aae44d7e343e2075c1b0a3eaa7a864511f0af81594a9a7584bb57b7ec0402e70`
- `builds/V5-VRC/TokyoPlatform-V5.4.vrcw` — 139,920,266 B · `aa236d95ce9e3a8726fb8bb57db6df90b1c8d97bdc9b3b917874f348a48a19c1`
- `builds/UNITY-XR/Koenji-XR-V5.apk` — 215,814,677 B · `ccbba3233b1c7ab5a917356b2d1736b88630b2dd98d8b3b76f1d89a311c4e873`
- `builds/V5-VRC/TokyoPlatform-V5.vrcw` — 116,357,956 B · `8af49d3f353c4e6e6c7581b82248c7c88d8c18c969c1e70ddc9ae4915a13bff7`
- `builds/UNITY-XR/Koenji-XR-V4.5.apk` — 214,014,633 B · `b4ac33f9935ee8b8e522dc9279eb689247af54423bd4069e1274708affad9d35`
- `builds/V4.5-VRC/TokyoPlatform-V4.5.vrcw` — 116,360,823 B · `1984e6398d0e2d7cd4b7c6cff977dab0e6169a55e5194819d5eb37833eb8507f`
- `builds/Tide/Tide-Post.mp4` — 74,518,308 B · `2f05ed65eada21d01a3b30232788a6e63805e42467ed21e5c68df0a6bc4b53f0`

## 说明

- PICO V5.4：`5.4.0/540`，`Station.unity` + TidePost；VRC V5.4：`TideCandidate.unity`，35 Udon 脚本；V5.2 稳定版保留未覆盖。
- 潮汐邮局双分支/归档/图鉴/重玩：PICO Editor ArtProof 通过（`TIDE BOTH REPLIES PASS`）；VRC Editor Proof/18 图通过；**VRC 客户端/PCVR/多人未测**。
- 真机：V5.4 性能、`v5grove=0/1` A/B、6 min 长跑、`v5tide` 落盘、物理输入 **未采集**（HMD 休眠/Guardian；不以 Editor/模拟器冒充）；已附 V5.2 真机基线（2026 Comfort 90.0 FPS、2126 CutoutFast 66–71 FPS、High 未降）。
- 演示视频 `builds/Tide/Tide-Post.mp4` 为 V5.3/V5.4 同一 TideCandidate 场景 Editor 逐帧宣传片（非头显/客户端录屏），未入包；截图见 `builds/V5.4-evidence/*contact.png` 与 `builds/Tide`、`builds/V5-VRC/v5.4-shots`。
- 复测：`tools/v5_v54_suite.ps1 -WaitMinutes 15 -LongRunMinutes 6`；细节见 `handover/UNITY-XR-V5.4.md`，未完成项见报告 §5–§6。

