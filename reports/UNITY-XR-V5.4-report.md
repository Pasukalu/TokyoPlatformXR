# UNITY-XR V5.4 — 《百年の残響》潮汐邮局正式化

> 继承 V5.3「潮汐邮局」候选章；目标：双平台可运行构建、完整体验、真实性能对比、Demo/截图与精简验收包。保留 V5.2 稳定版、原始资产、包名、旧存档与版权声明。未替换 Astra 的原创插画/模型/音乐/演出。

## 1. 最终交付

| 项目 | 结果 |
|---|---|
| PICO V5.4 APK | `builds/UNITY-XR/Koenji-XR-V5.4.apk` · **258,425,139 B** · `AAE44D7E343E2075C1B0A3EAA7A864511F0AF81594A9A7584BB57B7EC0402E70`；`versionName=5.4.0`/`versionCode=540`（真机复核）；包名 `com.pasukalu.tokyoplatform.xr` |
| VRChat V5.4 | `builds/V5-VRC/TokyoPlatform-V5.4.vrcw` · **139,920,266 B** · `AA236D95CE9E3A8726FB8BB57DB6DF90B1C8D97BDC9B3B917874F348A48A19C1`；由 **`Assets/Tide/TideCandidate.unity`** 构建，35 个 UdonSharp 程序 |
| 保留 V5.2 | `Koenji-XR-V5.apk` `CCBBA323…`、`TokyoPlatform-V5.vrcw` `8AF49D3F…` 未覆盖；V4.5/V4/V3.6 保留 |
| 演示 | `builds/Tide/Tide-Post.mp4`（34.8 s，1728×864，24 fps；V5.3/V5.4 同一 TideCandidate 场景逐帧，非头显/客户端录屏） |
| 截图 | `builds/V5.4-evidence/pico-tide-contact.png`、`vrc-tide-contact.png`；`builds/Tide/*.png`；`builds/V5-VRC/v5.4-shots/*.png`（18 图） |
| 交接 / 报告 / 包 | `handover/UNITY-XR-V5.4.md`（构建入口、流程、未验证、复测命令）；本报告；`reports/UNITY-XR-V5.4-review-bundle.zip`（精简）+ `.sha256` + `.verify.json` |
| GitHub 源码同步 | `Pasukalu/TokyoPlatformXR` `main` commit `fd2a585`（源码/资产/V5.4 文档；APK/VRCW/视频不入库；`upstream` 未改） |

## 2. 构建与环境

- **PICO**：`Station.unity`（TidePost 由预烘焙 `Resources/TidePost.prefab` 在残响之环位置实例化）。新增 `Koenji.Editor.KoenjiBuild.ApkV54`：校验 `TidePost.prefab` + `TideGrove.asset`，独立输出 V5.4；日志 `KOENJI V54 build scene=Assets/Station.unity version=5.4.0 tidePost=1 grove=1`、`KOENJI ANDROID Succeeded errors=0`。
- **VRChat**：新增 `TideBuild.Run`（`Assets/Tide/Editor/TideBuild.cs`），固定打开 `Assets/Tide/TideCandidate.unity`，构建日志 `V5.4 Tide build start scene=Assets/Tide/TideCandidate.unity` → `SUCCESS` → `EXIT 0`；旧 `Astra02Build.Run` 固定 `Astra02Candidate/Candidate.unity`（V5.2），**V5.4 不走旧脚本**。
- **渲染**：`Astra02Render` 增加 `V54_TIDE=1` 分支，打开 TideCandidate，输出 `builds/V5-VRC/v5.4-shots`（12 站台/环境 + 潮汐邮局 6 页），未覆盖旧 V5.2 机位。
- 工程/资产：109 MB 增量包中的 `Assets/Tide`（PICO 85 项、VRC 35 Udon 脚本/33 页/媒体/编辑资源）、`shared-assets/Tide`、`tools/tide`、`builds/Tide` 均已落地；`TideAtelier.Proof`、`GrovePress.Bake`、`GROVE ready 136` 成功；未重复导入/覆盖新代码。

## 3. 潮汐邮局完整体验

- **自然发现**：2126 北端（−1.90, 0.04, 4.60）23 m 内出现机械邮局；未集齐时锁闭。PICO 新增分阶段提示（锁闭 / 按车票 / 左潮声右列车 / 按纸船 / 重逢合照 / 归档重听），VRC 通过柜面三语文字、`InteractionText`、终端/个人菜单/图鉴页脚与帮助文案引导。
- **双分支**：车票 → 读信 → 车票 → 左潮声/右列车 → 折纸船 → 按纸船启航 → 6.8 s 启航、13.6 s 重逢、21 s 归档页 → 按邮资机归档；离开 6 m 或跨时代中止并复位；无强制相机运动。
- **存档/重玩/恢复**：PICO 新键 `tideReply`（1 潮声/2 列车）与既有 `echoRingHeard`/`endingSeen` 同存；旧键与 `saveVer=5` 不变、默认 0；图鉴第 5 页显示回信；归档后可重听/重选；重置清空；退出/暂停保存。VRC 写个人 `PlayerData("tp_tide_reply")`，`OnPlayerRestored` 晚加入恢复，其他玩家不接收个人答案；`CenturyMemoryArchive` 页脚显示。
- **三语/声音**：33 张信件页（3 语言×11 页）、三语提示/帮助/图鉴；`score[0..6]` 与 `duet/mio/aoi/rail/shore/fold/return/punch` 原创音乐/拟音；PICO 用 Master/音效、VRC 用 Master/Cinematic/SFX 混合；High 保留全量画质。
- **艺术与探索**：保留 Astra 原创角色插画、潮汐邮局柜体/机械怀表/纸船/信件/印章/铁桥/电车/相纸、海面/天空与重逢演出；ArtProof 与 VRC 18 图未见明显占位资产或破面，未替换/重做现有优秀美术。Arc 剧情由「观看」变为玩家选择声音并亲手寄出/归档；双分支与图鉴回信提供重玩价值。

## 4. 真机性能与 Grove A/B

**V5.2 真机基线（已实测，仍有效）**
- 2026 Comfort：**90.0 FPS**，P95 13.0 ms，severe=0，GPU 9.60 ms/CPU 5.69 ms；2026 Auto 87.6–89.5，恢复逻辑有效。
- 2126 基线：43.6–44.5 FPS，GPU 22.1–22.9 ms；探针 `cutout off` → **90.0 FPS/GPU 10.61 ms**、`water off` 44.5、`opaque off` GPU 18.07 → Cutout 叶片为唯一主瓶颈（91 renderers/331,716 tris）。
- CutoutFast（V5.2 最终 APK）：66.4–70.7 FPS，P95 20–25 ms，GPU ~15.9–18.3 ms（SeeThrough 覆盖层干扰）；High 保留 2026 30 / 2126 18 FPS 电影上限。

**V5.4 真机（本轮）**
- 最终 APK 已安装真机（5.4.0/540）；01:58 启动至 `V5READY`（Comfort、手部 on、eye 2592×2400）后被 SeeThrough/Guardian 覆盖；01:53–02:10 多次尝试（唤醒、清 SeeThrough、等待安全区）均因 HMD 反复休眠（`mWakefulness=Asleep`）、`screenUsable=false/displayInteractive=false`、Guardian 抢占而未获得连续 app 帧窗口。**V5.4 的 2026/2126/潮汐邮局/完整穿越/6 min 长跑、`v5grove=0/1` A/B、真实 GPU/内存/draw call/抗闪烁均未采集**；不以 Editor/模拟器数据冒充。
- **`v5grove` 决策**：默认保持 **0**（未启用）。静态：14 组→136 区块（潜在 draw call +122）、三角面不变 275,156、alpha 卡片面积 −10.84%、`TideGrove.asset` 18.2 MB；面积减少不等于 FPS 提升，需真机同路线 A/B（`--ei v5grove 0|1`）后再决定。已加入 `V5PERF draw/tris/verts/grove` 与 `GroveShown`，脚本 `tools/v5_v54_suite.ps1` 可在佩戴后一次跑完：2026、2126 grove0/1、`v5tide` 潮声流程、Auto、步行+穿越、6 min 长跑。
- `v5tide` 设备钩子（V5.4）：自动执行车票→潮声/列车→纸船→重逢→归档，并校验 `V5TIDETEST PASS ... reply=1 saved=True`；Editor `V5EchoCheck.ArtProof` 已分别跑通潮声/列车两条路线+归档+图鉴（`TIDE BOTH REPLIES PASS`）。

## 5. 验证矩阵

| 项目 | 状态 |
|---|---|
| PICO V5.4 APK 构建/安装 | ✅ 已构建（errors=0）· 真机 5.4.0/540 复核 |
| PICO Tide 双分支/归档/图鉴/重玩 | ✅ Editor ArtProof（`TIDE BOTH REPLIES PASS`、`GROVE ready 136`） |
| PICO 真机运行/`v5tide` 落盘/物理输入 | ❌ 未验证（HMD 休眠/Guardian；待佩戴） |
| V5.4 真机 2026/2126/潮汐邮局/穿越/6 min | ❌ 未采集（同上；V5.2 基线已测） |
| `v5grove=0` vs `1` 真机 A/B | ❌ 未采集；默认 0；静态指标已列 |
| VRC V5.4 构建（TideCandidate） | ✅ `SUCCESS`、`EXIT 0`、35 Udon 脚本 |
| VRC Tide 链接/33 页/关键交互对象 | ✅ `TIDE RELOAD PROOF PASS EchoRing` |
| VRC 18 机位（含邮局 6 页） | ✅ Editor 实际渲染 |
| VRC 客户端/PCVR/桌面/多人/晚加入/PlayerData | ❌ 未验证；代码审计：个人 `tp_tide_reply`、`OnPlayerRestored`、本地演出；多人同时操作同一邮局观感待客户端验证 |
| 旧 V5.2 / V4.5 保留 | ✅ APK/VRCW 未覆盖；V5.2 存档键兼容 |

## 6. 剩余问题

1. **真机验收缺口**：V5.4 性能/A/B/6 min/`v5tide`/物理输入需佩戴完成；这是发布前唯一硬阻塞。脚本与日志字段已就绪。
2. **2126 90 FPS**：仍受 Cutout 叶片过绘限制（V5.2 定位，CutoutFast 66–71）；需 Astra 重制叶片 LOD/图集/减卡，或实测 Grove 后决定；不以降低 High 换帧率。
3. **VRC 多人**：个人回信与 PlayerData 已分离，但同一邮局页面为本地状态；多人同时操作时可能出现页面观感互相推进，需客户端验证；必要时加本地交互锁/每玩家代理。
4. **Grove 视觉**：远景轮廓增厚、13–15 m 切换滞回与 draw call/内存成本需真机抗闪烁与 A/B；未验证前不启用默认。
5. 视频为 Editor 逐帧宣传片，非头显/客户端实时录屏；真机画面因 PICO VR 层不能 `screencap`，以 Editor ArtProof 图与真机日志为证。

## 7. 复测命令

```powershell
powershell -File E:\TokyoPlatformXR\tools\v5_v54_suite.ps1 -WaitMinutes 15 -LongRunMinutes 6
```
或单测：`--ei v5quality 1 --ei v5era 2126 --ei v5grove 0|1`；`--ei v5tide 1`（潮声）/`2`（列车）；`--ei v5testwalk 1 --ei v5testtransit 1`；`--ei v5diag 1`；长跑 `tools/v5_longrun.ps1 -Minutes 6`。查看 `V5PERF`/`PxrMetric`/`V5TIDETEST`/`GROVE`。

## 8. 结论

V5.4 把 V5.3 候选章推进为双平台可运行构建：PICO 5.4.0/540 与 VRChat TideCandidate 世界均成功构建，潮汐邮局双分支、归档、图鉴、重玩与存档逻辑在 Editor 完整通过，原创美术与演出完整保留并补充了发现/操作引导、三语提示与 VRC 菜单/终端/帮助衔接。未完成的是佩戴状态下的真机性能/Grove A/B/6 min 与 VRC 客户端多人验收；在补齐前不应宣称 2126 90 FPS 或多人完全通过。本轮未新增无依据美术、未降 High、未覆盖 V5.2，可继续由 Astra 在已验证的 Tide 章节上做原创深化。
