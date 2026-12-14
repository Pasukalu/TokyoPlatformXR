# UNITY-XR V5.1 / V5.2 — 《百年の残響 — Echoes of a Century》/《百年残响》

> **正式名称**：《百年の残響 — Echoes of a Century》；中文名《百年残响》；开发者 **Pasukalu**。
> **核心主题**：时间、记忆、文明、自然、重逢。
> **交付形态**：PICO Space Pro 原生独立应用 + VRChat PC/PCVR 多人世界（本地交付，未上传/未公开发布）。
> **编号**：继续使用 UNITY-XR V5；本次品牌与产品完整性迭代为 **V5.1**。V4.5 / V4 / V3.6 与原始上游保留不动。

## 0. 最终交付快照（2026-12-14）

| 交付物 | 路径 | 大小 / 哈希 |
|---|---|---|
| PICO APK（V5.2 最终） | `builds/UNITY-XR/Koenji-XR-V5.apk` | **215,814,677 B** · SHA256 `CCBBA3233B1C7AB5A917356B2D1736B88630B2DD98D8B3B76F1D89A311C4E873` |
| PICO 版本 / 包名 | `com.pasukalu.tokyoplatform.xr` | `versionName=5.1.0` / `versionCode=510`（真机 `dumpsys package` 已复核；标签 `百年の残響 — Echoes of a Century`） |
| VRChat 世界（V5.1） | `builds/V5-VRC/TokyoPlatform-V5.vrcw` | **116,357,956 B** · SHA256 `8AF49D3F353C4E6E6C7581B82248C7C88D8C18C969C1E70DDC9AE4915A13BFF7` |
| 报告 | `reports/UNITY-XR-V5-report.md` | 本文件 |
| 文件清单 / 验收包 | `reports/UNITY-XR-V5-FILE-LIST.md` / `reports/UNITY-XR-V5-review-bundle.zip` | 大小与 SHA256 见 `.sha256`、`.verify.json` 与 §8（V5.2 重新打包） |
| 发布检查 | `docs/V5-RELEASE-READINESS.md` | 权限、隐私、许可、发布前待办 |
| 品牌资源 / 预览 | `pico-unity/Assets/Resources/Brand/`、`builds/V5-evidence/brand-sheet.png` | 原创 Logo、图标、主题曲 |
| 交接 | `STATUS.md`、`AGENTS.md`、`handover/ASTRA-V4.md` | 已更新到 V5.1 |

**保持不变的稳定身份**：工程路径、包名 `com.pasukalu.tokyoplatform.xr`、APK/VRCW 交付路径、PlayerPrefs 键前缀、V4.5/V4/V3.6 历史包与 VRCW。品牌更名不破坏旧存档；仅新增 `echoRingHeard`、`customFast` 两个默认键。

---

## 0.1 V5.2 真机性能验证与基线（2026-12-15，最新）

> 完整数据、探针、复现命令与 Astra 建议见 [docs/V5.2-PERF-BASELINE.md](</E:/TokyoPlatformXR/docs/V5.2-PERF-BASELINE.md>)。本节仅为结论摘要；V5.2 不新增剧情/场景/临时美术、不降低 High 上限。

- **2026 舒适档（perf3 `0E37…`，最终配置）**：**90.0 FPS**，P95 13.0 ms，severe=0；`PxrMetric` CPU 5.69 / **GPU 9.60 ms** / 84% / 51.2℃ → 达标。
- **2026 Auto（perf3，上限 .74）**：87.6–89.5 FPS，P95 13.1–13.8 ms，severe=0；实测恢复 .70→.72→.74、遇 86.3 FPS 回退 .72。最终版上限收紧为 **.72** 以减少 0.72↔0.74 抖动（未再真机计时）。
- **2126 基线（perf3）**：Comfort **43.6–44.5 FPS**，GPU **22.1–22.9 ms**，P95 24.7–31.0 ms，severe=0；Auto 42–44 FPS（已降至 .70/2 束 floor）。逐项探针：`water off` 44.5（水体≈0）、`opaque off` GPU 18.07（Opaque≈4 ms）、**`cutout off` 90.0 FPS / GPU 10.61 ms** → **Cutout 植被是 2126 唯一主瓶颈（≈11.5 ms GPU；91 renderers / 331,716 tris，近处 2 个巨型合并 renderer 覆盖全屏过绘）**。
- **已实现 2126 优化（High/电影材质保持全量）**：新建 `StationCutoutFast`（单次贴图、无 AlphaToMask/PBR/field/patina/风摆，背面剔除、简光照+SH+V4Resolve；仅 Comfort/Auto/Balanced/Custom-fast）；Cutout LOD 32 m；快速水体（跳过 sky 反射/焦散/地面+侧面投影）；快速 patina；Auto 恢复/上限/floor。`cutout off` 画面呈枯枝、不可接受，未采用关闭植被换帧率。
- **CutoutFast 实测（perf5 最终 APK `CCBBA…`，手动窗口受 PICO SeeThrough/Guardian 覆盖层干扰）**：**66.4 / 68.5 / 70.5 / 70.7 FPS**，avg 14.1–15.1 ms，P95 20.0–25.0 ms，severe=0，GPU 15.9–18.3 ms（PxrMetric 混有 14–20 FPS 的覆盖层帧，不作干净读数）→ 相对基线 **+22–27 FPS、GPU −6 ms**，但仍未到 90、P95 偏高；需干净复测。
- **未完成（阻塞）**：2126 最终 Comfort/Auto 干净读数、`v5cut=8`、6 分钟长跑（步行+完整穿越）、开始门/教程/残响之环/存档真机实操。原因：头显多次休眠（`mWakefulness=Asleep`）与 PICO VrGuardian/SeeThrough 抢占；未绕过安全守卫。脚本 `tools/v5_longrun.ps1`、`tools/v5_cutout_suite.ps1` 已增强 Guardian 处理并多次尝试；battery 采样成功（51%，34℃）但 app 未持续前台。**不可宣称 5 分钟长跑/穿越/最终 2126 已通过。**
- **修复的阻塞**：残响之环 collider 名 `V5_EchoRing` 与 `Touch()` case `"EchoRing"` 不匹配会误开菜单 → 已改名；Editor `V5EchoCheck` 通过（`V5ECHO epilogue` → `V5ENDING shown variant=1` → `V5ECHO CHECK OK`，`echoRingHeard=true`/`endingSeen`，截图 `10-echo-reunion.png`）。`PlayCheck`/`TutorialShots` 仍通过。
- **High 上限未降低**：High 仍为 1.0/46 m 软影/10 束/MSAA2/FFR Low/原 `StationCutout`+全量 patina+完整水体；Custom 材质细节=电影同样恢复全量。2126 High 18 FPS / 2026 High 30 FPS 为保留的电影上限，不是默认档。

---

## 1. 品牌与原创世界观（本次核心）

### 1.1 品牌资产
- **原创标志**：日食（时间）× 同心回声弧（记忆/残响）× 中央线朱橙横线（车站/出发）× 四芒星（重逢）。深墨绿/纸白/暮金/朱橙/回声青体系。
- **原创 wordmark**：`百年の残響 / ECHOES OF A CENTURY / A PASUKALU ORIGINAL · KŌENJI 2026 — 2126`；应用图标重绘（768×768，日食+回声环+标题+Pasukalu）。
- **启动演出**：2.5 秒开场——品牌 wordmark、三段原创引子（2026 年三日月澪留下十枚残响 / 2126 年アオイ仍在等待 / 你是「拾响者」）、扩散的三重回声环与进度条，随后进入开始/继续选择。
- **原创主题曲**：`Resources/Brand/theme_echoes.wav`（60 秒、32 kHz 立体声、纯合成；D 小调/都节色彩钟琴动机 + 暖垫 + 低音 + 空气与远车脉冲）。用于启动/开始界面、「残響の輪」与结局；脚本 `tools/make_echo_theme.py`。**未使用任何外部采样或他人创作**。
- **空间 UI**：主菜单标题改为「百年残响 / 百年の残響 / ECHOES OF A CENTURY」，副标 `ECHOES OF A CENTURY · KŌENJI 2026 — 2126`；五 Tab（旅程 / 百年残响 / 图鉴·世界 / 声音·画质 / 舒适·无障碍）；图鉴扩为 5 页，新增「残響 5/5 三日月澪与アオイ」原创角色/故事/主题/署名页。
- **VRChat**：终端候车信息与个人菜单帮助/署名加入《百年の残響 — Echoes of a Century》品牌与原创故事、原作致敬与许可说明。

### 1.2 原创世界观《百年の残響》
> 高円寺站，百年一遇，拾起时间的残响。  
> 2026 年，迎来最后一个夏天的站务员**三日月澪**，在车站留下十枚「残响」。  
> 2126 年，在重归自然的车站里，**アオイ**仍在等待那些声音。  
> 你是「拾响者 / 響き守 / Echo Keeper」——穿越两个时代，拾回失落的残响。  
> 当十枚残响齐聚，2126 北端的**「残響の輪 / Ring of Echoes」**开启，那封跨越百年的回信将回响。  
> **主题句**：「时间流逝，记忆留存。残响，仍记得你。」/「時は流れ、記憶は残る。残響は、あなたを覚えている。」

- 十枚残响（改札刻印、日食夕刊、百年反响、锈光、百年回信、遗落纸鹤、车站印章、黄昏候车、雨后风铃、百年胶囊）沿用既有内容，但被重新编排为三日月澪留给百年后的十段「残响」；2126 的再野化不是末日，而是文明与自然和解后的重逢。
- 高円寺站是故事的**起点**，而非作品边界；作品名、角色、时间装置、残响之环、主题音乐与叙事均为原创，避免成为“高円寺车站移植版”或复制其他创作者的剧情。
- 上游 `norio/tokyo-platform`（MIT）署名与许可证、CC0 素材出处完整保留；未使用其他 VRChat 创作者的原创内容。

### 1.3 原创场景与互动：残響の輪（Ring of Echoes）
- 位于站台北端（x≈-1.9m，z≈4.6m，高 2.35m）的原创世界装置：三重旋转发光圆环、光柱、品牌徽记 + 世界空间标题牌（`残響の輪 · RING OF ECHOES`）与随时代变化的原创短句；2026 年微光/预兆，2126 年明亮/倾听。
- 可捏合/伸手互动：
  - 十枚残响未集齐：显示「残响之环」世界观卡（提示尚余枚数；2026 提示需去 2126 北端）；
  - 十枚集齐后在 2126 互动：进入**真结局**「百年残响 — 重逢」——残响之环开启百年的夜，三日月澪的十枚残响回到アオイ的夏天，两个时代的高円寺重叠；播放主题曲；`echoRingHeard` 存档；
  - 自动结局「百年残响 — 回响」→ 目标指引前往残响之环；聆听后目标变为「自由探索 / 摄影 / 重听残响」，可反复重听；形成**可重玩的真结局层**。
- 残响之环成为摄影点、目标光环锚点、品牌符号与结局载体；2026/2126 的待机目光/距离提示均更新。

### 1.4 中英日三语与品牌一致性
- 启动、开始/继续、HUD、菜单、教程、图鉴 5 页、结局、残响之环、目标、开发者署名均已三语化；中文使用《百年残响》与「残响之环」等中文品牌词；日文保留《百年の残響》与「残響の輪」；英文 `Echoes of a Century` / `Ring of Echoes`。
- 角色名保留日文原名（三日月澪 / アオイ），中文文案不音译以保持原创标识。
- 已知：日语教程语音仍回退英文旁白（构建机无 ja-JP SAPI），屏幕文字/字幕为日语。

---

## 2. V5 产品完整性整改（已完成编码/Editor 验证）

### 2.1 手部生命周期与输入（`RailInput` / `HandVisuals`）
- 修复 `hand=false` 时 0.22 s 容错永不触发：改为 `wasHand` + `lastHandRay`，短暂丢失仍保留射线与捏合；`handLost` 遥测可见。
- 捏合 22 ms 稳定去抖；`pinchNeedsRelease` 恢复保护（追踪丢失/手柄↔手势交接后必须完全松开，避免幽灵捏合）；右键/左键小指均可开菜单。
- 惯用手：射线优先惯用手；腕部条锚定非惯用手、由惯用手食指触发；单手时靠右上/终端/小指菜单；保留 7.5 cm 球射线、34 cm 直接抓取、多指捷径。
- 输入模式 `hand/controller/gaze` 自动切换 + `V5INPUT` 日志；注视菜单/跳过在无手时仍可用。
- 安全：NaN/眼高越界/出平台自动 Home；卡住 2.6 s 提示；手持物品异常自动归位（`V5ITEMRECOVER`）；`OnApplicationPause/Focus/Quit` 保存、20 s 自动存档、恢复提示。
- **未验证**：物理手势、腕部按钮、单手实际通关、手柄/手势实际交接、坐姿/身高校准、休眠恢复——需真机佩戴操作；代理无法伪造。

### 2.2 教程、目标与结局
- 新增**虚拟手示范**（两指环+手腕+连线+捏合光环动画，底部右侧）；目标高亮（菜单、售货机、放下、终端、地面光环）；离线语音（zh/en，9 步+失败重播）；失败提示（步骤 0/1/2/4/5/6 超时→`V5TUTORIAL assist`）；教程文字精简；步骤 0 注视推进 6 s。
- 修复**跳过教程导致结局永不触发**：`SkipTutorial(bool forTest)` 仅测试钩子置 `suppressEnding`，玩家跳过不再抑制结局。
- 修复**步骤 4 无法完成**（伞不可拿）：改为售货机咖啡；步骤 5 放下空罐；步骤 6 2126 终端。
- 目标 HUD 两行（主目标 + 动作/距离/附近），世界橙色光环 + 目标高亮；时代/物品/天气目标动态；`guidanceMode`（强/标准/关）；观察模式隐藏 HUD/手/准星。
- 新增：残响之环目标/真结局/重听；结局文本按变体；`endingSeen`、`echoRingHeard`、照片数保存。
- 新增：开始门（品牌海报/加载/继续/首次/跳过/重玩），恢复上次时代/位置/朝向；教程重玩/重置入口；`v5autostart`/`v5skipstart`/`v5resettutorial` 测试钩子。
- **未验证**：真机教程语音/失败提示/开始门正常流程（Editor TutorialShots 已生成 00-start 及 10 张截图；PICO 真机在 V5.0 曾测过开始/教程旧版）。

### 2.3 自动画质
- 以 `Screen.currentResolution.refreshRateRatio` 为目标（回退 90，`v5refresh` 可覆盖），1.6 s 窗口；记录 fps/avg/p50/p95/p99/max/dropPct/severe；好/坏窗口连续 2 次迟滞。
- **旧 V5.0 Auto 缺陷**：目标固定 90 且滞回区间过宽，在 82.8 FPS 卡在 scale 0.78 不动作。
- **V5.1 策略**：Auto 起点 scale 0.72 / 4 束 / 水 0.55 / FFR TopHigh / 无实时阴影；未达「≥97% 刷新率、avg≤1.03×预算、severe=0、dropPct<2%」连续 2 窗则先降 scale→0.70，仍不足则降至 2 束；达标记为 hold；任何不达标窗口都算 bad，避免死区。
- **状态**：V5.2 已真机验证 2026 Auto（87.6–89.5 FPS，恢复 .72→.74→.72，severe=0）；最终版上限收紧 .72；2126 Auto 正确降至 .70/2 束 floor（42–44 FPS，受 Cutout 瓶颈）；V5.2 最终 Auto 上限 .72 未再单独计时。详见 §0.1。

### 2.4 性能统计与遥测（修复“忽略 >500ms 卡顿”）
- 所有帧进入窗口统计（不再丢弃 >500 ms 帧）：`V5PERF` 输出 fps/refresh/budgetMs/avgMs/p50Ms/p95Ms/p99Ms/maxMs/frames/drops/late/hitch/severe/dropPct/CPU/GPU/main/render/scale/eye/ffr/shadowM/aa/hand/handLost/beams/water/tutorial/era/gate/pos。
- `drops` 以错过的 vsync 计（High 30 FPS 时 dropPct 可 >100%，真实反映每帧错过多次刷新）；`severe` 为 ≥500 ms 帧。
- Unity `FrameTiming` 在 PICO 上全为 0（**不支持**）；真机 CPU/GPU/GPU%/温度采用系统 `PxrMetric`（`FrmCpu/FrmGpu/FPS/GPU/GPUTemp`），由 `tools/v5_device_perf.ps1` 汇总；`V5DIAG` 隐藏诊断面板（默认关，Tab 5/`v5diag=1`）显示输入/眼高/姿态/惯用手/阴影优化/目标/帧数据。
- 证据：`logs/V5/ab1`、`ab2`、`modes1`、`modes2`、`fast2126` 原始 logcat；`tools/v5_device_perf.ps1`。

### 2.5 画面优化：静态阴影、AA、光束、水体、植被、Shader
- 静态投射体优化：按包围盒/类型剔除 1079 个（小物件、Cutout、透明等），阈值 1.8 m；阴影距离 14 m→10 m 硬影；High 保留 46 m 软影+10 束+MSAA2+全屏 1.0。
- A/B（2026 站台，真机，旧全量 Shader）：base70 无影 **90.0 FPS**（PxrMetric GPU 10.0 ms/CPU 4.1 ms/86%/46.5℃）；硬影 14 m **77.5 FPS**（GPU 12.6–13.0/CPU 6.3–6.8，+2.6 ms GPU）；硬影 10 m 优化后 **75.2 FPS**；近高画质 0.74+硬影 14 m+AA2+4 束+水 0.55 **66–67 FPS**；无影 0.74+AA2+4 束+水 0.55 **80.9→84.2 FPS**；无影 0.78+4 束 **80.5→82.1 FPS**。
- **结论**：Adreno 840 上 1.49 M 三角/1965 Opaque draw + 3 MP 双眼填充下，全量实时阴影约 +2.2–2.6 ms，**无法同时保持 90 FPS**；默认舒适档采用接触/AO 阴影 + 4 束 + 水 0.55 + FFR TopHigh，实测（旧 2 束 89.1；4 束 90.0）达 90；均衡档（10 m 硬影）约 66 FPS；高画质 30 FPS（保留电影上限）。这是实测取舍，不宣称“阴影下稳定 90”。
- AA：测试 MSAA2 在 0.70 无影下 87.7 FPS（单窗），在 0.70+硬影下 70.8–72.1；近高画质 AA2+4 束+水 0.55 0.70 达 86.1–89.4（P95 11.9–13.6，dropPct 0.9–2.0）。默认 90 档关闭 MSAA 以保稳定；AA2 可在自定义/均衡/高画质开启。
- 光束：2→4 束几乎不增 GPU（90.0 FPS）；默认舒适/Auto 提升至 4 束；High 10 束。
- 水体：0.55 水 vs 1.0 电影水在 2126 测得 39.2 vs 41.7 FPS（当时受 patina 主导）；默认舒适水 0.55，High 1.0。
- **2126 专项（最大未解风险）**：2126 场景 2690 renderers / 2.405 M tris（Opaque 2.018 M、Cutout 91/331 k、Transparent 235）；全量 patina 像素着色 13+ 次采样，真机无影 0.70 仅 **37.4 FPS（31–43）**，PxrMetric GPU 22.0–22.4 ms/CPU 7.4–8.0/49.6℃，高画质 2126 仅 **18.0 FPS**（GPU 53–55 ms）。
  - V5.1 新增**快速材质路径** `_TPFast`：2126 patina 由 13+ 采样缩至约 6 采样并跳过轨道微细节/梯度浮雕；保留锈/苔/褪色/水洼/轨道基底；**高画质保持全量**；舒适/Auto/均衡/自定义默认使用快速路径，自定义可切「电影（全程序化细节）」；2026 材质不变（保持原版视觉）。
  - 视觉验证：Editor PlayCheck/TutorialShots 的 2126 截图（`05-leaves`、`06-water`、`15-time-capsule`）保留丰富植被、苔藓、锈蚀与水景；未见破图。
  - **未验证**：快速路径与 2126 最终 FPS 尚未在真机复测。23:33 后头显显示进入休眠，PICO VrGuardian 以 `screenUsable=false/displayInteractive=false` 延迟启动，ADB 无法唤醒（不绕过安全守卫）；因此 2126 快速路径收益、最终 Auto/舒适（4 束/水 0.55）、开始门/教程语音/残响之环/改名后中文文案的真机运行均标记为**待真机复测**。这是当前 V5.1 交付的最大已知缺口，不应视为已通过。
  - 若复测仍不足 90：下一步优先降低 2126 Cutout 植被/水面与远裁剪，或只在 2126 采用更低 scale；不改高画质上限。

### 2.6 画质/自定义/无障碍
- 五档：流畅·舒适（0.70/无实时影/4 束/水 .55/FFR TopHigh/快速材质）、均衡（0.74/10 m 硬影/3 束/.55/FFR High/快速）、高画质（1.0/46 m 软影/10 束/MSAA2/FFR Low/全量材质）、自定义（逐项）、自动（刷新率驱动）。
- 自定义逐项：渲染比例 70–100%、阴影（关/10 m 硬/18 m 软/46 m 软）、MSAA（关/2x）、体积光束 0–10、水体光学 4 档、固定注视点 5 档、材质细节（性能/电影）、恢复默认；实时 `ApplyQuality` + `V5CUSTOM` 日志 + 存档；默认 0.74/10 m 硬影/4 束/.55/FFR High/快速材质。
- 舒适·无障碍：惯用手、坐/站姿（+0.35 m）、身高校准/微调、字幕反馈、大字号、任务引导强度（强/标准/关）、语言、隐藏诊断、重玩教程、继续；`v5left`/`v5seated`/`v5diag` 测试钩子。
- 隐藏诊断面板默认关；`V5DIAG` 每 5 s 记录输入、眼高、姿态、引导、位置、阴影优化；`V5INPUT` 输入模式切换。
- 旧 V5 `PlayCheck` 回归：`KOENJI PLAY OK`、`memories 10/10`；V5.1 品牌版 `PlayCheck` 于最终代码再次通过（见 §5）。

### 2.7 VRChat（PC / PCVR 多人）
- 审计 `TokyoEraController`：owner 仲裁公共穿越、18 s 冷却、晚加入 `OnDeserialization`、owner 转移中段续接、房主离开自动移交、个人 PlayerData 与公共世界状态分离、公共列车/合影同步；菜单/终端加入多人规则、晚加入同步、个人记忆可见性说明与三步上手。
- V5.1 品牌更新：终端候车信息冠以 `百年の残響 — Echoes of a Century`；个人菜单帮助/署名加入原创故事、角色、残響の輪、Pasukalu 原创与上游许可；已重建 `.vrcw`（hash 见 §0）并重新渲染 12 机位（`builds/V5-VRC/vrc-shots`）。
- **未验证**：VRChat 客户端/PCVR/多人实机（受本机约束与不发布要求）；仅 Editor 构建 + 机位渲染 + 代码审计。ClientSim/多人测试步骤见 §7。

---

## 3. 真机与 Editor 验证矩阵（严格区分）

| 项目 | 状态 | 证据/说明 |
|---|---|---|
| PICO V5.2 最终 APK 构建 | ✅ 已构建 | `CCBBA323…`（215,814,677 B）；真机安装复核 5.1.0/510；含 CutoutFast、Echo Ring 修复、Auto .72 上限 |
| PICO 2026 真机性能（V5.0 中间构建） | ✅ 已真机测试 | `modes1`、`ab1`、`ab2`：High 30、Comfort(旧 2 束) 89.1、4 束 90.0、Auto 旧 82.8、Balanced 65.6、base70_aa4 88.0、shadow14 77.5、sh10 75.2、near 66/65.3；PxrMetric 已采 |
| PICO 2126 真机性能（快速材质前） | ✅ 已真机测试（暴露问题） | Comfort 37.4（31–43）、Custom 4 束 39.2、电影水 41.7、High 18.0；GPU 22–55 ms |
| 2126 快速材质/CutoutFast | ✅ 已真机实测（部分）；⚠️ 需干净复测 | 基线 44.3 FPS → CutoutFast 66.4–70.7 FPS（GPU 22→~16 ms，P95 20–25 ms，受 SeeThrough 覆盖层干扰）；探针定位 Cutout=唯一主瓶颈；仍 <90 |
| 2026 Comfort / Auto / 2126 probe | ✅ 真机已测 | 2026 Comfort **90.0**（GPU 9.60/P95 13.0）；Auto 87.6–89.5；2126 cutout-off 90.0/GPU 10.61、water-off 44.5、opaque-off 18.07 ms |
| 2026 高画质/均衡/自定义（最终版） | ❌ 未在最终版真机复测 | High 保留全量；旧版 High 30.1/均衡 65.6 等见 §2；最终版包已装真机 |
| 开始门/教程语音/失败提示/虚拟手/目标高亮 | ✅ Editor TutorialShots 10 图通过；❌ 最终真机未测 | `pico-tutorial-brand2.log`、`builds/V5-PICO/tutorial/`（含 `00-start`、`02-menu-open`） |
| 残响之环/真结局/重听/目标指引 | ✅ Editor 已验证（V5EchoCheck 通过）；❌ 真机未走完整结局 | 修复 `V5_EchoRing`→`EchoRing` 命名阻塞；`V5ECHO epilogue`/`V5ENDING variant=1`/`V5ECHO CHECK OK`；截图 `10-echo-reunion.png`；真机物理触摸仍待测 |
| 物理手势/腕部按钮/单手/坐姿/身高/休眠恢复 | ❌ 未验证 | 需佩戴 PICO 实操；提供脚本与步骤 |
| 长时稳定/发热/功耗（≥3–5 min） | ❌ 未完成（HMD 反复休眠/Guardian 抢占） | 脚本 `tools/v5_longrun.ps1` 已增强；多次尝试仅得 battery 采样（51%/34℃）；app 未持续前台；**不得宣称通过** |
| 中英日三语 | ✅ 已编码/Editor 中文与日文卡面检查；❌ 日语音频缺失（回退英文） | 图鉴 5 页三语；训练语音 zh/en 9 步 |
| PICO 真机首次启动（清数据后） | ❌ 已清数据/待佩戴验证 | 最终 APK 已安装并 `pm clear`，首启将显示新品牌开始门+教程 |
| VRChat `.vrcw` 构建 | ✅ 已构建 | `EXIT 0`；116,357,956 B；`8AF49D3F…` |
| VRChat 12 机位渲染 | ✅ Editor 渲染 | 最新图见 `builds/V5-VRC/vrc-shots` |
| VRChat 客户端/PCVR/多人 | ❌ 未验证 | 不发布/不上传；需人工建房间测试 |
| PlayCheck（最终代码） | ✅ Editor 通过 | `KOENJI PLAY OK`、`memories 10/10`（见 §5 日志） |
| V4.5/V4/V3.6 保留 | ✅ 未改动 | V4.5 APK `B4AC33F9…`、VRCW `1984E639…` 保留 |

---

## 4. 本轮修复/新增清单（按文件）
- `RailInput.cs`：手部容错、捏合去抖/恢复、惯用手、光标/输入模式、单手回退。
- `HandVisuals.cs`：教程虚拟手示范（两指环、腕、连线、捏合光环）。
- `RailBoard.cs`：五 Tab、品牌 wordmark/徽记、开始门（品牌海报/加载/继续/首次/跳过/重玩）、目标两行、目标信标/教程卡/跳过、隐藏诊断、无障碍字号、`StartCardWorld`。
- `StationGame.cs`：开始/加载/继续与存档恢复；残响之环场景+互动+真结局；原创品牌启动/主题曲/结局/图鉴 5 页；自动画质新策略；性能统计修复；自定义逐项+材质细节；舒适/无障碍/惯用手/坐高/诊断；教程语音/失败提示/目标高亮；安全容错；大段 UI/文案三语化；版本 5.1 品牌。
- `StationItems.cs`：物品归位保护；残响之环交互入口。
- `StationSurface.cginc`：`_TPFast` 快速 patina（高画质全量保留）；2026 材质不变。
- `KoenjiBuild.cs`：productName `百年の残響 — Echoes of a Century`、5.1.0/510、icon。
- `AppIcon.png`、`Resources/Brand/{emblem,logo_start,theme_echoes}`、`Resources/Tutorial/voice_*.wav`。
- `Editor/V5TutorialShots.cs`、`PlayCheck.cs`、`V45PicoSequence.cs`、`V5PerfAudit.cs`。
- VRC：`PersonalMenuController.cs`、`StationTerminalController.cs`（品牌/原创故事/署名）+ 重建。
- 工具：`tools/make_echo_brand.py`、`make_echo_theme.py`、`v5_device_perf.ps1`、`v5_longrun.ps1`、`v5_evidence.py`、`v5_bundle.py`。
- 文档：`docs/V5-RELEASE-READINESS.md`、报告、STATUS/AGENTS/handover。

---

## 5. 关键日志/证据索引
- 构建：`logs/V5/pico-apk-v51-brand2.log`、`logs/V5/vrc-build-v51-brand.log`、`logs/V5/vrc-render-v51-brand.log`、`logs/V5/pico-v5-apk-hash.txt`、`logs/V5/vrc-v5-hash.txt`。
- Editor 回归：`logs/V5/pico-playcheck-v51-final.log`、`logs/V5/pico-tutorial-brand2.log`、`logs/V5/perf-audit-2126.log`。
- 真机：`logs/V5/ab1`、`ab2`、`modes1`、`modes2`、`fast2126`（仅启动日志，HMD 休眠）；`tools/v5_device_perf.ps1` 汇总。
- 图：`builds/V5-PICO/tutorial/*.png`（00-start、01–09、05-grab-umbrella 等）、`builds/UNITY-XR/*.png`（PlayCheck 15 图）、`builds/V5-VRC/vrc-shots/*.png`（12 机位）、`builds/V5-evidence/brand-sheet.png`。
- 验收包：`reports/UNITY-XR-V5-review-bundle.zip` + `.sha256` + `.verify.json` + `MANIFEST.json` + `UNITY-XR-V5-FILE-LIST.md`。

---

## 6. 原创扩展方向（最高价值优先，不在本轮堆功能）

1. **《百年の残響》第二章：澪的十封信（Mio's Ten Letters）**——每枚残响解锁一封可阅读/可听的短笺（2026 的三日月澪 → 2126 的アオイ），把现有 10 枚残响从“收集物”升级为“叙事章节”；复用现有存档、图鉴、语音管线与场景，情感与重玩价值最高、系统成本最低。
2. **回响模式 / New Game+「百年後から」**——真结局后以アオイ视角从 2126 重走站台，2026 由她的记忆/回声旁白呈现；保留金徽与已听残响，解锁不同结局文本与站台对白；同一资产、全新视角，显著提升重玩价值。
3. **原创声音品牌与「Radio Kōenji 100.0」**——围绕主题曲做 3–4 个变奏（标题、残响之环、黄昏、雨、2126、结局），加入可收集的黑胶/磁带与可重播的空间声景；建立可识别的声音 IP，避免依赖通用素材。
4. **原创季节事件「高円寺・残響祭 / Echoes Night」**——以阿波舞祭、灯笼、纸笺与百年时钟为题的限时夜场：同一站台换灯光/装饰/音头/纸灯互动，不新增地图；适合 VRChat 社交与 PICO 回访。
5. **VRChat 双人仪式「百年の残響を聴く会」**——在残响之环同步聆听、共同合影、互寄/共写回信板；用现有 owner/同步/合影/PlayerData 即可实现，形成其他站台世界难以替代的社交仪式。
6. **记忆回响（Memory Echo）与摄影明信片**——每枚残响在原地点重播 20–30 s 空间音画短章；观景模式串成“百年回声”散步；照片生成带品牌/日期的明信片并做站台相册。
7. **品牌周边与视觉规范**——残响守护照/车站印章册、JC 07 × 残响之环明信片、标题/商店 Key Art、字体与色彩规范；保持日式浪漫主义 × 科幻电影 × 末世自然美学。

**取舍原则**：先让 V5.1 的 2126 真机性能、Auto/Comfort 最终读数、真机教程/残响之环、VRC 多人验收闭环，再进入第二章/回响模式；不以功能数量抢先，不以复制他人内容求差异。

---

## 7. 待真机/多人验收的明确步骤
1. **2126 性能与 Auto（最高优先）**：佩戴头显，确认显示唤醒；安装 `Koenji-XR-V5.apk`。
   - `adb shell am start -n com.pasukalu.tokyoplatform.xr/com.unity3d.player.UnityPlayerActivity --ei v5skipstart 1 --ei v5skiptutorial 1 --ei v5quality 1 --ei v5era 2126` → 25 s → `adb logcat -d | Select-String 'V5PERF|V5READY'`；`tools/v5_device_perf.ps1` 读取 PxrMetric。
   - 同上 `--ei v5quality 0` 运行 45 s，观察 `V5AUTO` 与 scale/beams 是否降至 0.70 并稳定 90。
   - 若 2126 舒适仍 <90：记录 GPU/CPU/温度与 `V5PERF`，按 §2.5 下一步缩减 Cutout/水体/远裁剪；不降高画质。
2. **开始门/教程/残响之环**：最终 APK 已 `pm clear`；首次启动不跳过，验证品牌开场 2.5 s→开始门→教程语音/虚拟手/失败提示→目标；集齐 10 枚后到 2126 北端触摸/捏合残响之环→真结局→重听；检查 `V5START`、`V5VOICE`、`V5TUTORIAL assist`、`V5ECHO`、`V5ENDING variant`。
3. **输入/舒适**：`--ei v5left 1`、`--ei v5seated 1`、`--ei v5diag 1`；实测右手/左手、单手、手柄↔手势、坐姿/身高、遮挡 0.22 s、休眠/唤醒；检查 `V5INPUT`、`V5DIAG`、`V5RESUME`、`V5AUTOSAVE`。
4. **长时**：`powershell -File tools\v5_longrun.ps1 -Minutes 5`（佩戴头显；自动采样 V5PERF/PxrMetric/电池）。
5. **VRChat**：VRChat 客户端创建本地测试房间，PC 桌面 + PCVR + 2 人；验证晚加入、owner 移交、公共穿越冷却、个人记忆独立、合影/列车同步、残响之环/新品牌 UI。
6. **复用旧存档**：保留旧 V5.0 数据升级安装，确认记忆/照片/设置/画质/位置恢复。

---

## 8. 验收包与哈希
- 验收包：`reports/UNITY-XR-V5-review-bundle.zip`（167 项；大小与 SHA256 以 `.sha256` / `.verify.json` 为准）；清单 `reports/UNITY-XR-V5-FILE-LIST.md`；校验 `reports/UNITY-XR-V5-review-bundle.zip.sha256`、`.verify.json`、`reports/UNITY-XR-V5-MANIFEST.json`；`testzip_bad=null`，`verified=true`。
- 验收包严格排除 APK、`.vrcw`、Library/Temp、缓存、原始大资产；源码、工具、日志、截图、报告、文档、品牌资源与许可证纳入。
- 旧 V5 报告/验收包已由本 V5.1 交付更新；V4.5 Release 保持不动。

---

## 9. 结论
V5.1 在保持工程路径、包名、存档与上游许可的前提下，完成了从“高円寺站移植”到原创作品《百年の残響 — Echoes of a Century》的品牌与叙事升级：原创 Logo/图标/主题曲/启动演出、三日月澪与アオイ的百年故事、残响之环与真结局、五页世界观图鉴与三语 UI；同时落地了手部生命周期、自动画质、性能统计、教程/目标/安全、自定义画质与 2126 快速材质等产品完整性修复。  
**仍不能宣称已通过的部分**：2126 快速材质与最终 Auto/舒适的真机 FPS、物理手势/单手/坐姿/休眠、最终真机教程/残响之环、长时稳定、VRChat 客户端/PCVR/多人。上述已逐项标注并提供可执行验收步骤；在这些闭环前，不应对外发布或宣称性能/体验完全达标。
