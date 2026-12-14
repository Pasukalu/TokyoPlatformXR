# Tokyo Platform XR — STATUS

- **UNITY-XR-V5.4 潮汐邮局正式化 · 2026-12-15**：PICO `Koenji-XR-V5.4.apk`（258,425,139 B，`AAE44D7E…`，5.4.0/540，`Station.unity`+TidePost）；VRC `TokyoPlatform-V5.4.vrcw`（139,920,266 B，`AA236D95…`，由 `TideCandidate.unity` 构建，35 Udon 脚本）；V5.2 稳定包保留。PICO ArtProof 双路线/归档/图鉴通过（`TIDE BOTH REPLIES PASS`、`GROVE ready 136`）；VRC Proof `TIDE RELOAD PROOF PASS`，18 机位/邮局 6 页渲染。**真机 V5.4 性能/grove A/B/6 min/`v5tide`/物理输入未采集**（HMD 频繁休眠+Guardian）；`v5grove` 默认仍 0；`v5tide` 设备钩子与 `tools/v5_v54_suite.ps1` 已备。详见 `handover/UNITY-XR-V5.4.md`、`reports/UNITY-XR-V5.4-report.md`。
- **GitHub 同步**：`Pasukalu/TokyoPlatformXR` `main` 已推送 V5.4 源码/资产/文档（commit `fd2a585`；APK/VRCW/视频按 `.gitignore` 不入库，仅本地交付）；`upstream` 未修改。
- **V5.3 候选章**：PICO 原 `Station.unity` 接入 TidePost，VRC `Assets/Tide/TideCandidate.unity`，35 Udon 脚本已编译；角色插画/邮局/折纸船/分支/重逢演出与宣传片由 Astra 提供；见 `handover/UNITY-XR-V5.3.md`。

- **UNITY-XR-V5.3 候选章《潮汐邮局》 · 2026-12-15**。PICO 原场景接入 TidePost，双分支已在 Play Mode 验证。VRChat 35 个 UdonSharp 程序已编译，另存 Assets/Tide/TideCandidate.unity，Editor 重开和实拍通过。两端均未构建新安装包。V5.2 稳定包保留。详见 handover/UNITY-XR-V5.3.md。
- 植被实验 v5grove=1，14 组拆 136 区块，275156 三角面不变，卡片面积减 10.84%，需 DeepSeek 后续真机 A/B。未测新 FPS。新增角色美术、配乐、实体纸剧场与宣传片素材见 shared-assets/Tide、tools/tide、builds/Tide。

- 前期基线：**UNITY-XR V5.2 — 真机性能验证/2126 Cutout 优化与 Astra 基线（2026-12-15）**；继承 V5.1 品牌与功能，不新增剧情/场景/美术、不降 High 上限、不发布。

## V5.2 性能验证快照（详见 `docs/V5.2-PERF-BASELINE.md`）

- **最终 APK**：`builds/UNITY-XR/Koenji-XR-V5.apk`（**215,814,677 B**，SHA256 `CCBBA3233B1C7AB5A917356B2D1736B88630B2DD98D8B3B76F1D89A311C4E873`；真机 `versionName=5.1.0`/`versionCode=510`）；含 `StationCutoutFast`、Cutout LOD 32m、快速水体/patina、Auto 恢复+上限 .72、Echo Ring 命名修复、walk/transit/probe 测试钩子。VRCW 仍为 `8AF49D3F…`（未改）。
- **2026 真机 Comfort**：**90.0 FPS**，P95 13.0 ms，severe=0，GPU 9.60 ms/CPU 5.69 ms/84%/51.2℃ → 达标。**2026 Auto**：87.6–89.5 FPS（恢复 .72→.74→.72）；最终上限 .72。
- **2126 基线**：Comfort 43.6–44.5 FPS / GPU 22.1–22.9 ms；探针 `water off` 44.5、`opaque off` GPU 18.07、**`cutout off` 90.0 FPS / GPU 10.61** → **Cutout 植被（91 renderers/331k tris）是唯一主瓶颈**；`cutout off` 画面枯枝不可接受。
- **CutoutFast（最终 APK）**：手动窗口 **66.4–70.7 FPS**，P95 20–25 ms，severe=0，GPU ~15.9–18.3 ms（PxrMetric 混有 SeeThrough 覆盖层帧）；较基线 +22–27 FPS、GPU −6 ms，**仍 <90 且 P95 偏高**；需干净复测。
- **未完成（阻塞）**：6 分钟长跑（步行+完整 2026↔2126 穿越）、`v5cut=8`、最终 Auto/Comfort 2126 干净读数、开始门/教程/残响之环/存档真机实操。原因：头显反复休眠 + PICO VrGuardian/SeeThrough 抢占；未绕过安全守卫；脚本 `tools/v5_longrun.ps1`、`tools/v5_cutout_suite.ps1` 已就绪。battery 采样：51%、34℃；无持续 app 数据。
- **阻塞修复**：残响之环 `V5_EchoRing`→`EchoRing`（原会误开菜单）；`V5EchoCheck` Editor 通过（真结局/`echoRingHeard`/`endingSeen`）；`PlayCheck`/`TutorialShots` 通过；`V5CutoutShot` 记录 Cutout LOD/关闭对比（`builds/V5-PICO/cutout`）。
- **High 未降**：High=1.0/46m 软影/10 束/MSAA2/FFR Low/原 Cutout+全量 patina/完整水体；Custom 电影恢复全量；2126 High 18 FPS / 2026 High 30 FPS 为保留上限。
- **Astra 建议**：优先重制 Cutout 叶片（LOD/图集/减卡/拆分巨型合并 renderer/控过绘，目标 Cutout GPU≤1–2 ms），再谈 2126 90；当前基线 2026=90、2126≈66–71（待复测）。

- 当前阶段：**UNITY-XR V5.1 — 《百年の残響 — Echoes of a Century》/《百年残响》（Pasukalu 原创企划）产品化与品牌升级交付**（V4.5/V4/V3.6 完整保留，本地交付未发布）。

## V5.1 交付产物（2026-12-14）

- **PICO V5.1**：`builds/UNITY-XR/Koenji-XR-V5.apk`（**216,868,752 B**，SHA256 `838CE05F455D386B0B150CC4433FDBF363830F3CFE32202267A269553D118F4D`）；真机安装复核 `versionName=5.1.0` / `versionCode=510`，包名保持 `com.pasukalu.tokyoplatform.xr`；已 `pm clear` 重置为首次启动（待佩戴验收）。
- **VRChat V5.1**：`builds/V5-VRC/TokyoPlatform-V5.vrcw`（**116,357,956 B**，SHA256 `8AF49D3F353C4E6E6C7581B82248C7C88D8C18C969C1E70DDC9AE4915A13BFF7`）；品牌/原创故事/署名更新；12 机位重新渲染；`EXIT 0`。
- **品牌/原创**：正式名《百年の残響 — Echoes of a Century》/《百年残响》，开发者 Pasukalu；原创 Logo/徽记/图标（日食+回声环）、60 s 纯合成主题曲、2.5 s 启动演出、三日月澪/アオイ/响き守/残響の輪世界观、图鉴 5 页三语、残响之环原创场景与真结局（`echoRingHeard`）、中文/日文/英文 UI 品牌化；2026 材质保持全量、High 保留全部电影画质。
- **产品完整性**：手部生命周期/0.22 s 容错/捏合恢复/惯用手/单手回退；自动画质改刷新率+1.6 s 窗+迟滞；性能统计含 ≥500 ms 帧与 p50/p95/p99/max/dropPct/severe；教程虚拟手/目标高亮/zh·en 语音/失败提示/备用操作；开始门/继续/自动存档；安全容错；隐藏诊断；自定义逐项+材质细节；舒适·无障碍五 Tab；VRC 晚加入/owner 迁移/公共穿越多人规则。
- **真机性能证据**（V5.0 中间构建，`logs/V5/ab1|ab2|modes1|modes2`）：2026 High 30.1、Comfort 89.1（旧 2 束）/4 束 89.1、base70_aa4 88.0、Balanced 65.6、shadow14 77.5、sh10 75.2、nearA76 66.0、Auto旧 82.9（缺陷：卡 0.78 不动作）。**2126 快速材质前仅 31–43 FPS（GPU 22 ms）**，是当前最大风险；已加 `_TPFast` patina 快速路径（13+→约 6 采样，High 保留全量），Editor 画面正常，**真机 FPS 待复测**。
- **Editor 验证**：最终代码 `PlayCheck` → `KOENJI PLAY OK`（`pico-playcheck-v51-final.log`）；`TutorialShots` → 10 图含品牌开始门/虚拟手/目标高亮（`pico-tutorial-brand2.log`）；`V5TUTORIAL SHOTS OK`。
- **未验证（不宣称通过）**：2126 快速材质与最终 Auto/Comfort(4 束/水 .55) 真机读数；物理手势/腕部/单手/坐姿/休眠恢复；最终真机教程语音/失败提示/残响之环/结局；长时稳定与功耗；VRChat 客户端/PCVR/多人。HMD 23:33 后休眠，VrGuardian 以 `screenUsable=false/displayInteractive=false` 延迟启动，未绕过安全守卫；最终 `fast2126` 仅启动日志。
- **证据**：`reports/UNITY-XR-V5-report.md`、`reports/UNITY-XR-V5-FILE-LIST.md`、`reports/UNITY-XR-V5-review-bundle.zip`、`builds/V5-evidence/v51/`、`builds/V5-PICO/tutorial/`、`builds/V5-VRC/vrc-shots/`、`logs/V5/`、`docs/V5-RELEASE-READINESS.md`。
- **下一步（最高优先）**：佩戴 PICO 复测 2126 fast/Auto/Comfort → 若 <90 缩减 Cutout/水体/远裁剪；真机首启/教程/残响之环/输入/坐姿/休眠；`tools/v5_longrun.ps1 -Minutes 5`；VRC 客户端/PCVR/多人；再进入原创第二章「澪的十封信」/回响模式。

- 当前阶段：**UNITY-XR-V5 真机可玩性、手势/菜单/新手教程与独立头显性能升级完成**（V4.5/V4/V3.6 完整保留，本地交付未发布）。

## V5 交付产物（2026-12-14）

- **PICO V5**：`builds/UNITY-XR/Koenji-XR-V5.apk`（214,038,577 B，SHA256 `804100583604C7368CDFC3BE3239F9ED25792F680D6576C1EA8E2FB78191D2D8`）；`KOENJI PLAY OK`；`V5 TUTORIAL SHOTS OK`（9 卡）。
- **真机实测**（PICO B3110 / `PB3110MGLC070182B` / Adreno 840 / Android 16）：V4.5 等效 High 全特效 **30.0 FPS** → V5 默认流畅·舒适 **90.0 FPS**（1824×1680、无实时阴影、2/10 光束、FFR High、手部追踪 on）；Auto **79.6 FPS**（0.84→0.92）；均衡 **59.3 FPS**；自定义 **45.0 FPS**；High **30.0 FPS**。数据来自真机 logcat `V5PERF`，非模拟器/Editor。
- **手势/菜单**：官方 Aim/关节 + 食指捏合迟滞（0.55/0.30）+ 0.22 s 丢失缓存；34 cm 抓取、7.5 cm 球射线；左手腕常显菜单/←/→/放下；右上「菜单」、右下「跳过引导」视线停留 0.6 s；终端/左掌/小指保留；多指组合仅可选。
- **教程/目标/结局**：首次进入 8 步教程（可视线跳过、可菜单「教学」重玩）；左上常驻目标 HUD；10/10 结局卡；菜单「重置」二次确认清空记忆/教程（照片保留）；`qualityMode`/`tutorialDone`/`endingSeen` 入档。
- **真实画质档位**：自动 / 流畅·舒适（默认）/ 均衡 / 高画质 / 自定义（柔影组合），真实控制分辨率、FFR、阴影、MSAA、光束、水体。
- **VRChat V5**：`builds/V5-VRC/TokyoPlatform-V5.vrcw`（116,394,538 B，SHA256 `099AA6E536508258069042101F2516305E3FA979F324FCE45A9170FF53F0AA53`）；终端/个人菜单探索页/系统帮助补充新玩家目标与三步上手；12 机位渲染通过；`SUCCESS / EXIT 0`。
- **证据**：`reports/UNITY-XR-V5-report.md`、`reports/UNITY-XR-V5-FILE-LIST.md`、`reports/UNITY-XR-V5-review-bundle.zip`、`builds/V5-evidence/`、`builds/V5-PICO/tutorial/`、`builds/V5-VRC/vrc-shots/`、`logs/V5/`。
- **未验证**：真机物理手势/腕部按钮/抓取/穿越/结局/重置确认未由代理实际操作；VRChat 客户端/PCVR/多人未实测；High/自定义非流畅档；GC 未归零；V5 未上传 GitHub。

- 当前阶段：**UNITY-XR-V4.5 视觉品质、公共界面与连续游玩升级完成**（V4/V3.6 完整保留）。PICO V4.5 APK 已构建、PlayCheck 通过、官方模拟器 `KOENJI READY`；VRChat V4.5 已构建 `.vrcw`、电影级/标准 A/B 与四段连续序列通过。

## V4.5 交付产物

- **PICO V4.5**：`builds/UNITY-XR/Koenji-XR-V4.5.apk`（214,014,633 B，SHA256 `B4AC33F9935EE8B8E522DC9279EB689247AF54423BD4069E1274708AFFAD9D35`）；`KOENJI PLAY OK`；`KOENJI READY` / RTX 5080 / 3D=True / clips=34。
- **VRChat V4.5**：`builds/V4.5-VRC/TokyoPlatform-V4.5.vrcw`（116,360,823 B，SHA256 `1984E6398D0E2D7CD4B7C6CFF977DAB0E6169A55E5194819D5EB37833EB8507F`）；8 层 `nonFinite=0`；12 电影级 + 12 标准机位；`.vrcw` `SUCCESS / EXIT 0`。
- **修复/打磨**：PICO `Craft_FurinBell.asset` 零法线修复；V4Baker 全 RGBA NaN/Inf 检查；JR 终端/导览板/个人菜单重绘与调试字样清理；VRC 电影级档位（无 Bloom/饱和度/锐化）与 PICO 米白 JR 终端；连续 walk/train/rain/14.65s eclipse 序列 GIF 与原版对照。
- **证据**：`reports/UNITY-XR-V4.5-report.md`、`reports/UNITY-XR-V4.5-FILE-LIST.md`、`reports/UNITY-XR-V4.5-review-bundle.zip`、`builds/V4.5-PICO/`、`builds/V4.5-VRC/`、`builds/V4.5-evidence/`。
- 未验证：PICO 真机、VRChat 客户端/PCVR/多人、电影级档位 GPU 帧率；V4.5 VRC 仍为候选场景。

- 当前阶段：**UNITY-XR-V4 双平台图形落地完成**（V3.6 稳定版完整保留）。PICO V4 APK 已构建、PlayCheck 15 机位通过、官方模拟器 `KOENJI READY`；VRChat V4 八层图集/水体绑定/12+8 机位通过并成功构建 `.vrcw`。

## V4 交付产物

- **PICO V4**：`builds/UNITY-XR/Koenji-XR-V4.apk`（212,350,527 B，SHA256 `09D3F3DD44383260327D9EB9CBF834E922CB1EEAD2A12A799DD4E0B9DB03F788`）；PlayCheck `KOENJI PLAY OK`，模拟器 `KOENJI READY` / RTX 5080 / 3D=True / clips=34；V4 烘焙沿用已通过结果，未重跑。
- **VRChat V4**：`builds/V4-VRC/TokyoPlatform-V4.vrcw`（115,366,395 B，SHA256 `68AE4D91C2BB25716095D747ACFB61C41CDCDA985FF37EB63C92FA30DE098056`）；八层图集、`Koenji_Rain.mat 4096 BC7` 水体绑定、12 环境机位 + 8 V4 机位通过，构建 `SUCCESS / EXIT 0`；仍为候选场景。
- **VRC 第 5 层 NaN 根因**：`EdoGlassDome` 风铃网格正反三角共享顶点导致零法线，Standard 归一化产生 NaN（仅 3 像素）；已将正/背面顶点分离并原地修复 `VRC_FurinBell.asset`，同步修复 PICO/ VRC 生成器；未删检查、未伪造黑色。修复后只重跑 `Optics.ps1 -Target VRC`。
- 详细证据：`reports/UNITY-XR-V4-report.md`、`reports/UNITY-XR-V4-FILE-LIST.md`、`reports/UNITY-XR-V4-review-bundle.zip`、`logs/ASTRA-V4/`、`builds/ASTRA-V4/`、`builds/V4-VRC/`。
- 未验证：PICO 真机、VRChat 客户端/PCVR/多人、V4 正式 VRC 主场景替换。

- 当前阶段：**UNITY-XR-V3.6 双平台精品化升级与 VRChat HDR 恢复完成**。PICO V3.6 APK 已构建并通过 PlayCheck 15 机位与官方模拟器实测；VRChat V3.6 HDR 构建失败根因已解决，已输出带 2048px 双时代摄影 HDR 天空的 `.vrcw` 并通过 12 机位实拍复核。
- 固定上游：`77e10dba6e52ea762614c1d0130e032cb2667e5c`；未改驱动、未公开发布、未使用 Computer Use/子 Agent；PICO XR Film/Water 维持 V3.5 冻结保护留交 Astra。

## V3.6 交付产物

- **PICO Unity 6**：`builds/UNITY-XR/Koenji-XR-V3.6.apk`（214,228,073 B，SHA256 `0ADD89A7E1DDB1D7EE6CA71959342586E5196554EB16C15F4EF2C71EF877CC1E`）
  - 接线 `KoenjiBuild.Wire` 通过（4951 renderers, 34 clips, 105 colliders）；PlayCheck **KOENJI PLAY OK**（15 张 1440×810，`pink=0`）。
  - PICO 官方模拟器（RTX 5080 / OpenXR）：`KOENJI READY`，`TOTAL PSS: 773,880 KB`，零报错，实拍 `builds/UNITY-XR/V3.6-shots/00-emulator.png`。
- **VRChat PC/PCVR（HDR 恢复）**：`builds/V3.6-VRC/TokyoPlatform-V3.6-hdr.vrcw`（103,137,601 B，SHA256 `7A23BA97268014ADF2CD0C4964D14ECE8B296069673CF303E1B9E6F3D6366E4A`）
  - `Astra02Upgrade.Run` 通过（`hdrSky=True`）；`Astra02Render.Run` 12 机位实拍通过（`builds/V3.6-VRC/vrc-shots/`）；`Astra02Build.Run` `SUCCESS / EXIT 0`。
- **保留回退版本**：`Koenji-XR-V3.apk`、`Koenji-XR-V3.5.apk`、`TokyoPlatform-V3-final.vrcw` 完整保留未覆盖。

## 本轮实际完成

1. **列车内外饰与材质**：12 节 E233-0 深度内凹车门玄关、门楣双 LCD、中吊广告、吊环、扶手、座椅、前脸与受电弓；双端 `Car.shader` 修复白爆与 Z 轴 NaN 噪点并新增拉丝不锈钢各向异性高光。
2. **手工 PBR 道具与体积光束**：双端 12 张真实日文字体/法线工艺纹理，重构折纸鹤、桧木高円寺印章台（盖章红印翻显）、木柄雨伞、江户玻璃风铃与苔藓铜牌百年时间胶囊 + 底部接触阴影 + 10 道立体安全 `Koenji/Sunbeams` 体积光柱。
3. **音频与交互打磨**：连续协同发音日语 PA、4 材质脚步声（混凝土/盲道/积水/落叶）、35mm 自拍倒计时、PICO 9-slice 圆角 JR 空间 UI、贝塞尔弧形手势射线、30 cm 直接捏合抓取与微震动。
4. **VRChat HDR 根因定位与恢复**：确认 V3.5 误判源于未传 `-astraLog`/`-astraOut` 与 Unity 2022/VRCSDK 无害 `Build Finished, Result: Failure.` 日志；将 2048px `FAST01_sunrise/summer.hdr` 原生集成入 `Koenji/Sky`（保留雨/雾/黄昏/14.65s 日食）并成功构建 `.vrcw`。

## 未验证与留交 Astra

- **未验证**：PICO Space Pro 真机纯手势/性能/发热；VRChat 客户端/PCVR/多人实机测试。
- **留交 Astra（`handover/ASTRA-V4.md`）**：PICO XR 单通道立体兼容 Film 后处理与无 GrabPass 水体；`research/V4-REFERENCE/shaders/` 高级着色器逐项接入。

## 交付与审查包

- `reports/UNITY-XR-V3.6-report.md`、`reports/UNITY-XR-V3.6-FILE-LIST.md`
- `reports/UNITY-XR-V3.6-review-bundle.zip`（附 `.sha256` 与 `.verify.json`）
- `handover/ASTRA-V4.md`、`logs/V3.6/`、`builds/UNITY-XR/V3.6-shots/`、`builds/V3.6-VRC/vrc-shots/`
