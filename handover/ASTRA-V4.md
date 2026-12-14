# ASTRA-V4 — 移交高级图形攻关清单（V3.6 更新）

日期：2026-12-14  
当前交付基线：
- **PICO Unity 6 V3.6 APK**：`builds/UNITY-XR/Koenji-XR-V3.6.apk`（214,228,073 B，SHA256 `0ADD89A7E1DDB1D7EE6CA71959342586E5196554EB16C15F4EF2C71EF877CC1E`）— 官方模拟器运行通过，**XR 仍冻结关闭 Film/Water**。
- **VRChat PC/PCVR V3.6 HDR `.vrcw`**：`builds/V3.6-VRC/TokyoPlatform-V3.6-hdr.vrcw`（103,137,601 B，SHA256 `7A23BA97268014ADF2CD0C4964D14ECE8B296069673CF303E1B9E6F3D6366E4A`）— **HDR 天空构建失败问题已在 V3.6 彻底解决并交付**。
- 详细代码/证据：`reports/UNITY-XR-V3.6-report.md`、`reports/UNITY-XR-V3.6-FILE-LIST.md`、`logs/V3.6/`、`builds/UNITY-XR/V3.6-shots/`、`builds/V3.6-VRC/vrc-shots/`。

---

## A. [V3.6 时点冻结；V4 已用 V4Optics/V4Water 替代] PICO XR 电影后处理与实验水体不兼容

**症状（继承 V3.5）**
- 在 Unity 6 + PICO OpenXR 单通道立体下启用 `TokyoFilm.OnRenderImage` 会导致模拟器全黑；仅禁用 Film 仍会出现 `TokyoWater` GrabPass/SSR 全屏水平串行伪影。
- 失败证据保留：`builds/UNITY-XR/Koenji-XR-V3.5-film.apk`、`builds/UNITY-XR/v35-emulator-stable.png`。
- V3.6 严格保留了 `StationAtmosphere.cs` 中的 `if (!xr)` 禁用保护，未改动 `TokyoFilm` / `TokyoWater` 底层代码。

**源码位置**
- `pico-unity/Assets/Koenji/Runtime/TokyoFilm.cs`（`OnRenderImage` + 5 级 RenderTexture/Graphics.Blit）
- `pico-unity/Assets/Koenji/Shaders/TokyoFilm.shader`
- `pico-unity/Assets/Koenji/Shaders/TokyoWater.shader`（`GrabPass _TPGrab` + SSR + 深度纹理）
- `pico-unity/Assets/Koenji/Runtime/StationAtmosphere.cs`（XR 禁用判断与创建入口）

**需要 Astra 处理**
1. 以 OpenXR 单通道立体安全路径（如兼容 `UNITY_STEREO_INSTANCING_ENABLED` / `UnityStereoTransformScreenSpaceTex` 的后处理或 URP RenderPass，或着色器内建 AgX 色调映射）替代传统 `OnRenderImage`。
2. 以无 GrabPass 的立体安全水体（参考 `research/V4-REFERENCE/shaders/` 的双目解析反射/Cubemap + 预烘焙岸线与法线波纹）替代 `TokyoWater`，并保留可切换开关与桌面/PlayCheck 完整画质。
3. （可选优化）注意模拟器低余量内存下首次 `Loading.Preload` 曾触发 `Standard` 变体反序列化 OOM；可酌情收窄 `Standard` 变体或以自定义轻量 PBR 着色器替代道具材质。

---

## B. [✅ 已在 V3.6 解决] VRChat HDR 天空构建 Failure

**根因结论**
- Unity 2022.3.22f1c1 + VRChat Worlds SDK 3.10.7 在 `ExportCurrentSceneResource` 期间会固定输出一条无害内部日志 `Build Finished, Result: Failure.`（包括已通过的 V3 构建亦存在该行）。
- V3.5 实验调用 `Astra02Build.Run` 时未传入 `-astraLog` / `-astraOut`，真正的 `SUCCESS / EXIT 0` 被写入默认 `logs/V2-VRC/vrc-build.log`，导致查看主日志时误判失败。

**V3.6 恢复方案与验证证据**
- 在 `vrc-world-test/Assets/TokyoPlatform/Astra02/Shaders/Sky.shader` 与 `RailSky.cginc` 中通过 `#define VRC_HDR_SKY` 直接采样 2048px `FAST01_sunrise.hdr`（2026）与 `FAST01_summer.hdr`（2126），替代静态 `Skybox/Panoramic`，同时完整保留动态雨天/薄雾/黄昏/星空与 14.65 s 日食奇点。
- `Astra02Build.cs` 已补充同步输出 `[Astra02Build] SUCCESS ...` 到 Unity 主日志。
- 构建验证：`logs/V3.6/vrc-build.log`（`EXIT 0`）、`logs/V3.6/vrc-build-unity.log`（确认 2 张 HDR 纹理与 12 张 Craft 纹理及 `Sunbeams.shader` 均已打入 `.vrcw`）、`builds/V3.6-VRC/vrc-shots/`（12 机位全部复核通过）。
- **后续事项**：仅待 VRChat Windows 客户端 / PCVR / 多人实机验收通过后，再将候选场景合并替换正式主场景。

---

## C. [V3.6 时点待接入；V4 已接入，见 E] V4-REFERENCE 高级渲染模块

`research/V4-REFERENCE/shaders/` 中的 AgX、Microsurface、Water Stereo、Foliage Wind A2C、Singularity 目前仍为参考源码（注：V3.6 已率先独立实现并双端验证了立体安全解析体积光束 `Koenji/Sunbeams`）。其余模块请按单模块独立编译 → 截图 → 双端构建流程逐步接入。

---

## D. 尚未验证项（需真机/客户端环境）

- PICO Space Pro 真机纯手势、帧率、功耗与发热。
- VRChat Windows 客户端进入、PCVR 双眼渲染、UdonSharp 多人同步与后加入玩家测试。


---

## E. UNITY-XR-V4 实施结果（2026-12-14，当前）

**V4 双平台构建已完成，V3.6 稳定包完整保留：**

- PICO Unity 6 V4 APK：`builds/UNITY-XR/Koenji-XR-V4.apk`（212,350,527 B，SHA256 `09D3F3DD44383260327D9EB9CBF834E922CB1EEAD2A12A799DD4E0B9DB03F788`）。V4 烘焙未重跑（沿用已通过结果）；V4 APK 构建成功，`KOENJI PLAY OK`（15 机位），官方模拟器 `KOENJI READY / XR=PICO Display / RTX 5080 / 3D=True / clips=34`。
- VRChat V4：`builds/V4-VRC/TokyoPlatform-V4.vrcw`（115,366,395 B，SHA256 `68AE4D91C2BB25716095D747ACFB61C41CDCDA985FF37EB63C92FA30DE098056`）。八层 V4 图集烘焙通过，`BOUND Koenji_Rain.mat 4096 BC7`，12 环境机位 + 8 V4 机位通过，`.vrcw` 构建 `SUCCESS / EXIT 0`。仍为候选场景构建，未替换正式主场景。
- **第 5 层 NaN 根因**：`V4Probe` 证明仅 3 个坏像素，全部来自 `EdoGlassDome` 的 Unity `Standard` 透明玻璃。`BuildFurinBellMesh()` 将正反三角形写入共享顶点，`RecalculateNormals()` 正负抵消产生零法线；Standard 归一化零法线 → NaN。不是 V4 HDR/微表面/水体/植被数学错误。
- **修复**：VRC `Astra02Upgrade.cs` 与 PICO `StoryPropsBuilder.cs` 的风铃网格改为正/背面独立顶点（294 顶点、480 三角形），保留双面中空玻璃并校验零/非有限法线；`VRC_FurinBell.asset` 原地修复；未删除 V4Baker 的 NaN/洋红检查，未用黑色覆盖。修复后只重跑 `Optics.ps1 -Target VRC`；PICO 烘焙未重跑。
- **V4 模块**：V4Optics（AgX 风格色调/肩部/线性合成）、V4Material（几何 SpecularAA、Lagarde AO、叶片风摆、覆盖率抗闪）、V4Water（无 GrabPass 的站点空间反射/折射/波纹/焦散/吸收）、V4Singularity/RailSky（吸积盘与日食）、解析 Sunbeams、HDR 天空已在双端接入或适配；PICO XR 路径使用 V4Optics 内联合成与 V4 水体，不再依赖 `OnRenderImage`/GrabPass。
- **剩余**：PICO Space Pro 真机手势/帧率/发热；VRChat Windows 客户端/PCVR/多人/后加入；V4 正式 VRC 主场景合并；PICO 现有 `Craft_FurinBell.asset` 为 V3.6 资产，本次未重跑 PICO 烘焙，源生成器已修复，下一次 PICO 重建生效。
- 详细报告与证据：`reports/UNITY-XR-V4-report.md`、`reports/UNITY-XR-V4-FILE-LIST.md`、`reports/UNITY-XR-V4-review-bundle.zip`、`logs/ASTRA-V4/`、`builds/ASTRA-V4/`、`builds/V4-VRC/`。


---

## F. UNITY-XR-V4.5 视觉/体验升级（2026-12-14，当前）

- **PICO**：`builds/UNITY-XR/Koenji-XR-V4.5.apk`（214,014,633 B，SHA256 `B4AC33F9935EE8B8E522DC9279EB689247AF54423BD4069E1274708AFFAD9D35`）。`KOENJI PLAY OK`；官方模拟器 `KOENJI READY / RTX 5080 / 3D=True / clips=34`。
- **VRChat**：`builds/V4.5-VRC/TokyoPlatform-V4.5.vrcw`（116,360,823 B，SHA256 `1984E6398D0E2D7CD4B7C6CFF977DAB0E6169A55E5194819D5EB37833EB8507F`）。12 电影级 + 12 标准机位；四段连续序列；`.vrcw` `SUCCESS / EXIT 0`。
- **明确修复**：PICO `Craft_FurinBell.asset` 零法线原地修复（294 normals zero=0）；`V4Baker` 全 RGBA NaN/Inf 检查并同步 `Optics.ps1` 嵌入源码；PICO/VRC V4.5 烘焙 8 层均 `nonFinite=0`。
- **公共界面**：重绘 JR 风格终端/导览板贴图（zh/ja/en）；终端/导览板/个人菜单/场景序列化文本移除 WP-xx、未开放、LOCAL/SYNC/ERA、开发者、仅本地可见等调试字样；PICO 站台终端改为米白/墨绿 JR 风格。
- **VRC 电影级档位**：`_UdonTPCine` + `PerformanceController`（默认 Cinematic；Balanced/Performance 降档）；V4Optics 胶片 halation/对比/分离色调、V4Water 焦散反射、湿表面、V4Singularity 引力弯曲/吸积盘/光子环、RailSky/Sunbeams 增强；无 Bloom/饱和度/锐化作弊。A/B 平均差 6.4–7.4 RGB（同机位/天气）。
- **连续证据**：`V45PicoSequence` / `V45Sequence` 捕获 walk 12、train 9、rain 10、eclipse 99 帧；GIF 在 `builds/V4.5-*/sequence-gif`；原版/当前对照与电影级 A/B 在 `builds/V4.5-evidence/`。
- **保留**：V4、V3.6 构建与全部既有功能；未重写底层架构。
- **剩余**：PICO 真机手势/头显/性能/发热；VRChat 客户端、PCVR、多人；电影级档位 GPU 帧率；V4.5 VRC 仍为候选场景，未替换正式主场景。连续序列为 Editor 逐帧捕获，非 HMD/客户端实时录屏。
- **交付**：`reports/UNITY-XR-V4.5-report.md`、`reports/UNITY-XR-V4.5-FILE-LIST.md`、`reports/UNITY-XR-V4.5-review-bundle.zip`。

---

## G. UNITY-XR-V5 真机可玩性与性能（2026-12-14，当前）

- **PICO V5**：`builds/UNITY-XR/Koenji-XR-V5.apk`（214,038,577 B，SHA256 `804100583604C7368CDFC3BE3239F9ED25792F680D6576C1EA8E2FB78191D2D8`）。`KOENJI PLAY OK`；`V5 TUTORIAL SHOTS OK`。
- **真机实测**（PICO B3110 `PB3110MGLC070182B` / Adreno 840 / Android 16 / hand tracking on）：High（V4.5 等效全特效）**30.0 FPS**；默认舒适 **90.0 FPS**（1824×1680、无实时阴影、2/10 光束、FFR High、P95 11.96 ms）；Auto **79.6 FPS**（自适 0.84→0.92）；均衡 **59.3 FPS**；自定义（柔影组合）**45.0 FPS**。真机数据来自 logcat `V5PERF`；V4.5 APK 无运行时遥测，High 为同机同场景等效基线。PICO VR 层不支持 `screencap`；画面证据为 Editor 实拍。
- **输入**：官方 `PXR_HandTracking` Aim/关节 + `AimIndexPinching`/`touchStrengthRay` 迟滞 0.55/0.30 + 0.22 s 丢失缓存；食指捏合完成必需操作；左手腕常显菜单/←/→/放下；右上菜单、右下跳过引导视线 0.6 s；终端/左掌/小指保留；34 cm 抓取、7.5 cm 球射线。`highFrequencyHand` 因 90 FPS 关闭（标准官方频率）。
- **教程/目标/结局**：8 步首启教程（步骤 4 为售货机取咖啡，避免不可拾取的雨伞误导）；可视线跳过、菜单「教学」重玩；左上目标 HUD；10/10 结局卡；菜单「重置」二次确认；新增存档键 `qualityMode`/`tutorialDone`/`endingSeen`。
- **画质**：自动 / 流畅·舒适（默认）/ 均衡 / 高画质 / 自定义（柔影+74%）；真实控制 `eyeTextureResolutionScale`、FFR、阴影、MSAA、光束、水体；High 保留 V4.5 全特效。
- **VRChat V5**：`builds/V5-VRC/TokyoPlatform-V5.vrcw`（116,394,538 B，SHA256 `099AA6E536508258069042101F2516305E3FA979F324FCE45A9170FF53F0AA53`）；终端/探索页/系统帮助写入新玩家目标与三步上手；12 机位通过；`SUCCESS / EXIT 0`。
- **未验证/风险**：真机物理捏合、腕部胶囊命中、取咖啡、放下、穿越、结局、重置确认未由代理操作，需用户佩戴完成一次；欢迎卡在无手部追踪时约 2.2 s 经视线备用自动进入菜单步；VRChat 客户端/PCVR/多人未测；VRC 无分步教程/重置；自定义档为固定柔影预设；GC 约 1.7 次/s（Comfort）未归零；High/自定义非流畅档。
- **交付**：`reports/UNITY-XR-V5-report.md`、`reports/UNITY-XR-V5-FILE-LIST.md`、`reports/UNITY-XR-V5-review-bundle.zip`、`builds/V5-evidence/`、`logs/V5/`。

---

## H. UNITY-XR V5.1 — 《百年の残響 — Echoes of a Century》/《百年残响》（2026-12-14，当前）

- **品牌/原创**：正式名《百年の残響 — Echoes of a Century》/《百年残响》，开发者 Pasukalu；原创日食+回声环 Logo/图标、60 s 纯合成主题曲 `Resources/Brand/theme_echoes.wav`、2.5 s 启动演出、三日月澪/アオイ/响き守/残響の輪世界观、图鉴 5 页三语、原创场景「残響の輪」与真结局（`echoRingHeard`）。高円寺是故事起点而非作品边界；上游 norio/tokyo-platform (MIT) 与 CC0 来源保留；未使用其他创作者原创内容。`tools/make_echo_brand.py`、`tools/make_echo_theme.py` 可复现。
- **兼容性**：工程路径、包名 `com.pasukalu.tokyoplatform.xr`、APK/VRCW 路径、PlayerPrefs 键前缀、V4.5/V4/V3.6 均保持；版本升至 5.1.0/510；旧 V5.0 存档可读；仅新增 `echoRingHeard`/`customFast`。
- **最终二进制**：APK `builds/UNITY-XR/Koenji-XR-V5.apk`（216,868,752 B，`838CE05F455D386B0B150CC4433FDBF363830F3CFE32202267A269553D118F4D`；真机安装复核 5.1.0/510，已 `pm clear` 首启）；VRCW `builds/V5-VRC/TokyoPlatform-V5.vrcw`（116,357,956 B，`8AF49D3F353C4E6E6C7581B82248C7C88D8C18C969C1E70DDC9AE4915A13BFF7`）；12 机位重渲染。
- **验证**：最终源码 `PlayCheck` → `KOENJI PLAY OK`（`logs/V5/pico-playcheck-v51-final.log`）；`TutorialShots` → 10 图含品牌开始门/虚拟手/目标高亮；真机 2026 数据见 `builds/V5-evidence/v51/V5.1-EVIDENCE.md`（High 30.1、Comfort 89.1@2束/4束 90.0、Balanced 65.6、shadow14 77.5、sh10 75.2、nearA 66.0、Auto旧 82.9 缺陷）；**2126 快速材质前仅 31–43 FPS（GPU 22 ms）**。
- **未验证/风险（交接重点）**：2126 `_TPFast` patina 快速路径与最终 Auto/Comfort(4 束/水 .55) 的真机 FPS；最终真机开始门/教程语音/失败提示/残响之环/结局；物理手势/腕部/单手/坐姿/休眠；长时稳定/功耗；VRChat 客户端/PCVR/多人。23:33 后 HMD 休眠，VrGuardian `screenUsable=false/displayInteractive=false` 延迟启动，未绕过安全守卫；`fast2126` 仅启动日志，不作性能结论。
- **下一步**：佩戴 PICO 跑 `tools/v5_longrun.ps1 -Minutes 5` 与 2126/Auto 命令（报告 §7）；若 2126 仍 <90，优先缩减 Cutout 植被/水体/远裁剪，不降高画质；VRC 本地多人测试；随后进入原创第二章「澪的十封信」/回响模式。
- **交付**：`reports/UNITY-XR-V5-report.md`、`reports/UNITY-XR-V5-FILE-LIST.md`、`reports/UNITY-XR-V5-review-bundle.zip`（167 项）、`builds/V5-evidence/v51/`、`docs/V5-RELEASE-READINESS.md`。

---

## I. UNITY-XR V5.2 — 真机性能验证与 Astra 基线（2026-12-15，当前）

- **范围**：继承 V5.1；不新增剧情/场景/美术、不降 High、不发布。最终 APK `builds/UNITY-XR/Koenji-XR-V5.apk`（215,814,677 B，`CCBBA3233B1C7AB5A917356B2D1736B88630B2DD98D8B3B76F1D89A311C4E873`；5.1.0/510）；VRCW 未改（`8AF49D3F…`）。
- **已测**：2026 Comfort **90.0 FPS**（P95 13.0、GPU 9.60 ms、CPU 5.69 ms、severe=0）；2026 Auto 87.6–89.5（恢复 .72→.74→.72）；2126 Comfort 基线 43.6–44.5（GPU 22.1–22.9）；2126 Auto 42–44（floor .70/2 束）；2126 探针 water-off 44.5、opaque-off GPU 18.07、**cutout-off 90.0/GPU 10.61** → Cutout 植被=唯一主瓶颈（≈11.5 ms；91 renderers/331k tris；2 个巨型近景合并 renderer 全屏过绘）。
- **优化**：`StationCutoutFast`（Comfort/Auto/Balanced/Custom-fast；单贴图、无 AlphaToMask/PBR/field/patina/风摆、背面剔除、简单光照+V4Resolve；High/电影材质恢复原 `StationCutout`+双面+全量）；Cutout LOD 32m；快速水体；快速 patina；Auto 上限 .72/12 s 冷却/3 好窗恢复/floor 只记一次。
- **CutoutFast 结果**：手动窗口 **66.4–70.7 FPS**、P95 20–25 ms、GPU ~15.9–18.3 ms（SeeThrough 覆盖层干扰，PxrMetric 混有 14–20 FPS 帧）；较基线 +22–27 FPS、GPU −6 ms，**仍不到 90**；需干净复测。`cutout off` 画面变枯枝，不可用。
- **阻塞修复**：`V5_EchoRing`→`EchoRing`（`Touch` 按 collider 名分发，原会误开菜单）；`V5EchoCheck` 通过（真结局/`echoRingHeard`/`endingSeen`）；`PlayCheck`/`TutorialShots` 通过；`V5CutoutShot` 生成 LOD 对比 `builds/V5-PICO/cutout`。
- **未完成**：2126 最终干净读数、`v5cut=8`、6 min 长跑（步行+完整穿越）、真机开始门/教程/残响之环/存档。原因：头显反复休眠/Guardian+SeeThrough 抢占；脚本已增强并多次尝试；battery 51%/34℃ 无持续 app 数据。**不得宣称长跑/穿越/最终 2126 通过。**
- **Astra 重制建议**：以 Cutout 叶片为第一优先（LOD 数量、图集、减卡、拆分巨型合并 renderer、控过绘，目标 ≤1–2 ms）；保留 `_TPFast` 体系作为低档，High 全量；当前基线 2026=90、2126≈66–71。
- **交付**：`docs/V5.2-PERF-BASELINE.md`、`builds/V5-evidence/v52/`、`reports/UNITY-XR-V5-report.md` §0.1、`logs/V5/final_suite/`、`logs/V5/cutout_suite*/`。
