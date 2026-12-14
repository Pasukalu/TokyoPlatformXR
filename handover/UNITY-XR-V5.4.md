# UNITY-XR V5.4 — 《百年の残響》潮汐邮局正式化与双平台构建

Pasukalu · 2026-12-15 · 继承 V5.3 候选章；原作 norio/tokyo-platform 固定 `77e10dba6e52ea762614c1d0130e032cb2667e5c`

## 1. 交付物（独立版本标识，V5.2 保留）

| 交付 | 路径 | 大小 / 哈希 |
|---|---|---|
| PICO V5.4 APK | `builds/UNITY-XR/Koenji-XR-V5.4.apk` | **258,425,139 B** · SHA256 `AAE44D7E343E2075C1B0A3EAA7A864511F0AF81594A9A7584BB57B7EC0402E70` |
| PICO 版本 / 包名 | `com.pasukalu.tokyoplatform.xr` | `versionName=5.4.0` / `versionCode=540`（真机安装复核）；数据 `pm clear` 首启（若在真机试玩后需首启可自行清除） |
| VRChat V5.4 世界 | `builds/V5-VRC/TokyoPlatform-V5.4.vrcw` | **139,920,266 B** · SHA256 `AA236D95CE9E3A8726FB8BB57DB6DF90B1C8D97BDC9B3B917874F348A48A19C1`；由 **`Assets/Tide/TideCandidate.unity`** 构建，35 个 UdonSharp 程序编译通过 |
| 保留 V5.2 稳定版 | `builds/UNITY-XR/Koenji-XR-V5.apk` / `builds/V5-VRC/TokyoPlatform-V5.vrcw` | `CCBBA323…` / `8AF49D3F…` 未覆盖；V4.5/V4/V3.6 保留 |
| 演示视频 | `builds/Tide/Tide-Post.mp4`（34.8s，1728×864，H.264+AAC） | V5.3 候选场景逐帧，同一 `TideCandidate`；非头显/客户端录屏 |
| 截图/联系表 | `builds/V5.4-evidence/{pico-tide-contact,vrc-tide-contact}.png`、`builds/Tide/*.png`、`builds/V5-VRC/v5.4-shots/*.png` | PICO ArtProof 9 图 + VRC 18 机位（12 站台/环境 + 潮汐邮局 6 页） |
| 报告 / 验收包 | `reports/UNITY-XR-V5.4-report.md`、`reports/UNITY-XR-V5.4-FILE-LIST.md`、`reports/UNITY-XR-V5.4-review-bundle.zip` | 见 `.sha256` / `.verify.json` |

## 2. 构建路径与旧脚本隔离

- **PICO**：`Station.unity`（TidePost 由 `Resources/TidePost.prefab` 在残响之环位置运行时实例化）。新增 `Koenji.Editor.KoenjiBuild.ApkV54`：校验 `TidePost.prefab` + `TideGrove.asset`，设 5.4.0/540，输出 `Koenji-XR-V5.4.apk`，不覆盖 V5.2。旧 `Apk()` 仍为 V5.2 身份输出 `Koenji-XR.apk`，**不要用于 V5.4**。
- **VRChat**：新增 `TideBuild.Run`（`Assets/Tide/Editor/TideBuild.cs`）固定打开 **`Assets/Tide/TideCandidate.unity`**，输出 `TokyoPlatform-V5.4.vrcw`（日志确认 `scene=Assets/Tide/TideCandidate.unity`、`SUCCESS`）。旧 `Astra02Build.Run` 仍固定 `Astra02Candidate/Candidate.unity`（V5.2 候选），**不要用于 V5.4**。
- **渲染**：`Astra02Render.Run` 支持 `V54_TIDE=1` → 打开 TideCandidate，输出 `builds/V5-VRC/v5.4-shots`，并渲染 Tide Post 6 页（真实 Udon 场景）；未设置时保持原 12 机位输出，不覆盖旧证据。
- 旧场景/旧构建脚本未删除，保证 V5.2 可复现；V5.4 只走新入口。

## 3. 潮汐邮局完整体验（PICO / VRC 共用脚本逻辑）

- **发现**：2126 站台北端（−1.90, 0.04, 4.60）自动出现潮汐邮局（23 m 内可见）；未集齐十枚时为暗/锁闭状态；PICO 新增分阶段 HUD 提示（锁闭→按车票→左潮声/右列车→按纸船→重逢合照→归档/重听）；VRC 由柜面三语文字、`InteractionText`、终端/个人菜单/图鉴页脚与帮助文案指引。
- **流程**：集齐 10 枚 → 按中央车票读澪的信 → 按车票继续 → 选**左侧潮声**或**右侧列车** → 折纸船 → 按纸船启航 → 6.8 s 折纸/启航、13.6 s 重逢、21 s 自动到归档页 → 按邮资机/中央键归档 → 可重听/重选；离开 6 m 或跨时代中止并回到第 1 页（无强制相机运动）。
- **双分支**：PICO `tideReply=1/2` 与 `echoRingHeard/endingSeen` 入 `PlayerPrefs`（键前缀不变，新键有默认值/夹取；旧 V5.2 存档可读）；图鉴第 5 页显示已回信内容；VRC 写个人 `PlayerData("tp_tide_reply")`，晚加入经 `OnPlayerRestored` 恢复，图鉴页脚显示；其他玩家不接收个人答案。
- **中断/异常**：PICO `TidePost.Cancel()` 处理距离>6 m、跨时代、菜单/暂停；传送/异常位置由既有安全恢复处理；退出/回前台保存；`v5tide` 设备测试钩子可自动走完潮声路线并校验 `V5TIDETEST PASS ... saved=True`（待真机佩戴执行）。
- **重玩/归档**：归档后回到第 1 页可重新选择；PICO 菜单重置清空 `tideReply` 并取消邮局；VRC 可再次互动重演，个人回信保留/更新。
- **三语/声音**：33 张信件页（3 语言 × 11 页）；中文/日文/英文的柜面文案、帮助、提示、图鉴回信；`duet/portraits/mio/aoi/rail/shore/fold/return/punch` 原创音乐与拟音经空间/电影音量混合；High/品质档保留完整 Cutout、patina、水体、阴影/光束/AA。

## 4. 本轮实际改动（不替换 Astra 美术）

- 新增 `KoenjiBuild.ApkV54`、`TideBuild`、`Astra02Render` V54 分支、`Astra02Render` Tide 6 页机位。
- PICO `StationGame`：Tide Post 分阶段引导提示；`v5tide` 设备自动流程/存档校验；`V5PERF` 增加 `draw/tris/verts/grove`（`ProfilerRecorder`，不可用则 0）；保留 V5.2 的 CutoutFast/LOD、快速水体/patina、Auto 恢复与上限 .72；High 上限未降。
- VRC `PersonalMenuController`、`StationTerminalController`、`CenturyMemoryArchive`：潮汐邮局目标与双分支步骤、个人回信说明、AI 辅助美术披露；`TidePost/TideKey` 逻辑保留（V5.3）。
- 视觉/审美：保留 V5.3 原创角色插画、潮汐邮局机械柜体、折纸船、信件、机械怀表、铁桥/电车、相纸、海面/天空与双分支重逢演出；检查 ArtProof/VRC 18 图未发现明显占位资产；未新增/替换美术素材。
- 资产来源与许可见 `handover/UNITY-XR-V5.3.md`：duet/portraits/tide/mark/lacquer 为 OpenAI 图像生成（按账户条款用于本项目，发布时标注 AI 辅助美术）；上游 MIT 与 CC0 来源保留。

## 5. 已验证 / 未验证（严格区分）

**已验证**
- PICO V5.4 APK 构建（`errors=0`）；版本 5.4.0/540 安装复核；`V5EchoCheck.ArtProof`（TideAtelier.Proof + GrovePress.Bake + 潮声/列车双路线 + 归档 + 图鉴）通过，`TIDE BOTH REPLIES PASS`；`GROVE ready 136`。
- VRC `TideAtelier.Proof`：`TIDE RELOAD PROOF PASS EchoRing`（33 页、Udon 引用、TideKey）；V5.4 构建 `SUCCESS`（TideCandidate，35 Udon 脚本）；`Astra02Render` V54 18 图完成。
- V5.2 真机基线仍在：2026 Comfort 90.0 FPS（P95 13.0、GPU 9.60 ms、severe 0）；2126 CutoutFast 66.4–70.7 FPS（P95 20–25 ms，受 SeeThrough 覆盖层干扰）；High 保留 30/18 FPS 上限；`v5grove` 旧默认 0。

**未完成（阻塞，不宣称通过）**
- V5.4 真机性能：`v5grove=0/1` 2126 A/B、2026/2126/潮汐邮局/完整穿越/≥6 min 长跑、真实 GPU/内存/draw call/抗闪烁对比。多次尝试（01:53–02:10）HMD 反复休眠/`screenUsable=false`/VrGuardian–SeeThrough 抢占；最终 APK 已安装，未获得连续 app 帧窗口；**未以 Editor/模拟器冒充真机**。
- PICO 真机 `v5tide` 自动流程/存档落盘、物理手势/手柄/视线/单手/坐姿/休眠；VRChat 客户端/PCVR/桌面/多人/晚加入/PlayerData 恢复。VRC 多人同时操作同一邮局时的本页观感未实测（个人回信与 PlayerData 已分离；建议一次一位旅人操作）。
- `v5grove=1` 决策：**未启用为默认**，因缺真机 A/B；静态指标：14 组→136 区块（潜在 draw call +122、资产 18.2 MB、三角面不变 275,156、alpha 卡片面积 −10.84%），**不能等同 FPS +10.84%**；需真机测 GPU/内存/抗闪烁后再决定。

## 6. 真机复测命令（佩戴头显、保持唤醒）

```powershell
powershell -File E:\TokyoPlatformXR\tools\v5_v54_suite.ps1 -WaitMinutes 15 -LongRunMinutes 6
```
单测：`--ei v5quality 1 --ei v5era 2126 --ei v5grove 0|1`；`--ei v5tide 1|2`；`--ei v5testwalk 1 --ei v5testtransit 1`；`--ei v5diag 1`。对比 `V5PERF` 的 fps/p95/severe/draw/tris/memMB/grove 与 `PxrMetric` 的 FrmCpu/FrmGpu/GPU%/GPUTemp；长跑用 `tools/v5_longrun.ps1 -Minutes 6`。`v5grove=1` 若出现远景轮廓增厚/闪烁或 GPU 无收益，保持 0。

## 7. 给 Astra 的下一轮清单

1. 真机补齐 V5.4 A/B + 6 min 长跑 + `v5tide` + 物理输入；据数据决定 grove 默认与是否保留。
2. VRChat 客户端/PCVR/多人/晚加入/PlayerData 实测；多人同时操作邮局如需隔离，可改为每玩家本地代理或交互锁。
3. 潮汐邮局已是完整可玩章节；若继续原创，优先「潮汐邮局第二章：十封回信」与 VRC 双人共写/合影仪式，而非增加新场景。
4. 2126 90 FPS 仍受 Cutout 叶片过绘限制（V5.2 已定位）；Astra 重制叶片 LOD/图集/减卡后再冲 90。

## 8. GitHub 同步

- `Pasukalu/TokyoPlatformXR` `main` 已同步 V5.4 源码/资产/文档（commit `fd2a585`，含 `pico-unity/Assets/Tide`、`Resources/TidePost.prefab`、`Resources/TideGrove.asset`、`shared-assets/Tide`、`vrc-world-test/Assets/Tide/TideCandidate.unity`、`TideBuild`、README V5.4 段、V5.4 报告/交接/联系表）。
- APK / VRCW / 74 MB 演示视频按 `.gitignore` 未入库（本地 `builds/` 交付；哈希见本文件 §1）；`upstream/tokyo-platform` 未修改。
- 同步时 V5.3 增量包中 `Assets/Tide`（含 33 页材质、媒体、编辑资源、TideCandidate）已完整落地；未重复导入、未覆盖 Astra 新代码。
