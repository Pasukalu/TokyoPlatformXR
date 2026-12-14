# Tokyo Platform XR — 开发交接与执行规范

> 本文件是执行合同。每次只执行用户指定的一个任务编号，先读本文件与 `STATUS.md`。
> 详细规格见 `docs/`，本文件不重复其内容。

## 1. 固定范围与产品定位

本项目已正式定位为**精品独立沉浸式小游戏**（而非单纯静态地图或网页移植），最终仍然只交付两个版本：

1. **PICO Space Pro 独立运行**的旗舰级沉浸式应用，通过 **PICO Vibe Lab** 发行。
2. **VRChat Windows PC 高画质多人世界**，同时支持桌面键盘鼠标与 PCVR。

不开发 WebXR、独立桌面游戏、VRChat Android 版本。

- 完整产品涵盖：故事/自由探索/休闲摄影模式、原版电影式时空穿越演出、完整游戏菜单与独立声音/画质/特效/舒适度设置、统一物品/对象池与生活化设施互动、百年记忆/图鉴/轻度解谜/主题小游戏、天气/昼夜/环境动画与空间音频、个人存档持久化与版本迁移、VRChat 多人同步与社交、PICO 手势/手柄与空间菜单、中英日三语本地化及高质量加载/教程/反馈/错误恢复。
- 坚持**高质量、自然、克制的日式写实美术**，拒绝廉价 UI、无意义互动及与车站主题无关的功能堆砌。
- **所有菜单选项必须具有真实功能；尚未实现的功能不得伪装成可用状态。**
- 参考设计理念（仅借鉴体验设计，绝不复制受版权保护资产）：Japan Street、Rain of you、FISH!、Interactive Cafe Doitsu、ORGANISM、Project Lost Worlds、BRINK Traveler 及优秀原生 MR 应用。

原作：<https://github.com/norio/tokyo-platform>（MIT）。保留署名与实际许可证，见 `docs/ASSET-LICENSES.md`。

用户环境：Windows 11、Ryzen 9800X3D、RTX 5080、32 GB RAM、PICO Space Pro。

## 2. 技术路线（已确定，不再评估替代方案）

| 端 | 路线 |
|---|---|
| PICO | **Spatial SDK 6.3.4 + Stage + Kotlin + 直接 GLB 加载 + PICO CLI**；Full Space。高级渲染能力在 WP-06R 单独验证。 |
| VRChat | **Unity 2022.3.22f1c1（Built-in Render Pipeline）+ VRChat Worlds SDK 3.10.7 + UdonSharp**；运行时不得依赖不受支持的自定义 MonoBehaviour。 |

- 不采用 PICO Unity 6 工程路线（原 AGENTS.md 的该路线已废弃）。
- 不做 Android Spatial WebView 试验。
- PICO CLI 与官方 Agent Skills 优先复用，不自行重造发布脚本。
- 两端共用导出的中立资产（GLB + manifest），不共享 ProjectSettings / Library / SDK 包缓存配置。

## 3. 固定上游

- 固定提交：`77e10dba6e52ea762614c1d0130e032cb2667e5c`
- **不得修改原始上游工作树**（`upstream/tokyo-platform`）。需要改动时在 `research/<任务>-worktree` 中进行，并把改动以补丁形式纳入交付。
- 若上游 SHA 变更，针对性核对 `docs/TECHNICAL-ARCHITECTURE.md` 中的上游事实，不重做全仓库调研。

## 4. 已验证的上游事实（不必重新调研）

- `package.json`：three 0.187.0、TypeScript 5.9.3、Vite 8.4.1；脚本 build / typecheck / capture / profile / bake / textures。
- `src/model.ts`：`buildModel()` 生成 2026 场景；`futureModel(raw)` **原地修改** raw 后生成 2126 场景。不可对已变异的 raw 再导出 2026；`Object3D.clone` 不是几何与材质的深拷贝。
- `src/main.ts`：2026 走 `batchScene(raw)`；2126 另有 pondPlants、riverGrass、shoals、windfall；列车、光照、灰尘、悬浮碎片与转场在主入口独立组装。**单独导出 buildModel 不等于完整移植**。
- `src/batch.ts`：部分合并网格用 UV 存粗糙度/金属度、颜色用顶点色，不是常规纹理 UV。WP-05 导出器已展开实例并按分区合批，但未保留该 UV 语义。
- `src/ktx.ts`：纹理为 Zstd 包装的 BC5/BC6H/BC7 桌面压缩块，不是通用 Basis。需转码并正确区分 sRGB 与线性数据。
- `src/materials.ts`：自定义 GLSL 与 `daylight.bin` / `afterlight.bin` 三维间接光场参与视觉表现，glTF 不保留。首版用 Unity 标准材质 + 探针近似。
- `CREDITS.md`：Poly Haven、Wikimedia Commons、freesound 的 CC0 资源；逐项再分发资格见 `docs/ASSET-LICENSES.md`。

## 5. 执行合同

- 每次只执行用户指定的一个任务编号；不主动扩大范围。
- 允许：PowerShell、官方 CLI、Python、Unity Batch Mode、Blender Python、ADB 等确定性脚本。
- **执行主体**：当前用户指定 **Antigravity** 为主开发 Agent，允许当前单 Agent 执行开发任务。
- **禁止**：自行启动子 Agent、Orchestrator、额外付费模型、Computer Use、自动付费、公开发布、上传世界、修改 NVIDIA 驱动、绕过账户安全或版本校验。
- **同一故障最多两轮针对性修复**；仍失败则保留最小复现、详细日志与下一步建议，结束本次任务，不阻塞后续任务。
- 不重复安装已有工具；不无故更新依赖。
- 不同时运行 Unity、PICO 模拟器与重负载 Blender 渲染（32 GB RAM）。
- 长日志写本地；不把整份日志、二进制、纹理、Library、Temp、缓存送入上下文。用搜索、过滤与尾部输出。
- 大型资源与新增缓存优先存放 **E 盘**（开发环境根 `E:\XR-Dev\`）。
- 未通过不得伪造通过；不绕过任何授权、安全守卫或版本校验。

## 6. 验证层级（报告必须严格区分）

`已实现` / `已编译` / `已在 Editor 测试` / `已在模拟器测试` / `已在 ClientSim 测试` / `已在 VRChat 客户端测试` / `已在 PCVR 测试` / `已在 PICO 真机测试` / `尚未验证`。

模拟器不能替代真机性能与舒适度验收。没有设备时不得宣称 PCVR 或真机通过。

## 7. 任务编号与阶段

现行编号为 **WP-xx**（旧 T00–T09 编号已废弃）。阶段定义与验收证据见 `docs/ROADMAP.md`。

| 编号 | 任务 | 状态 |
|---|---|---|
| WP-00 ～ WP-05 | 环境、上游锁定、原版运行、资产转换与验证 | 已完成 |
| WP-06E | 开发环境迁移与 PICO 官方模拟器恢复 | 已完成阶段性验收 |
| WP-06B | VRChat 核心可交互世界 | WP-06B-1 / WP-06B-2 已完成编码与 Editor/构建验证（待实机多人测试） |
| WP-06UI | 完整游戏菜单、个人设置与 `PlayerData` 持久化（VRChat 侧 + 平台中立规范） | 已完成编码、回归修复、幂等审计、三语/效果截图复核与 `.vrcw` 构建（待实机验证；PICO 原生空间菜单后续复用规范） |
| WP-06P | 统一物品交互系统、有限对象池、物理互动与生活化设施（VRChat 侧 + 平台中立物品规范） | 已完成编码、5 项 WP-06UI 遗留修复、幂等审计、6 张实拍截图复核与 `.vrcw` 构建（待实机验证；PICO 后续复用 `ITEM-CATALOG.json`） |
| WP-06A-1 | PICO 完整 2026/2126 车站独立运行、正式空间架构与双向切换 | 已完成编码、独立离线 APK 构建（502.39 MB）与官方 AMD 核显模拟器 7 阶段实测（含 5 次连续完整切换与 7 张实拍复核；待 PICO Space Pro 真机验证） |
| WP-06A-2 | PICO 统一输入架构、连续/传送移动、分段/平滑转向、玩家碰撞、安全恢复、加载反馈与真实射线交互修复 | 已完成编码、APK 构建（502.56 MB，`0.6.2-wp06a2`）、NVIDIA RTX 5080 模拟器实测（真实 eye-hand 点击/移动/碰撞/边界/传送/2126 回归；待真机验证） |
| WP-06A-3 | PICO 正式空间菜单、设置持久化、统一三维交互、座椅、物品/设施闭环、空间音频架构、视觉与性能收敛 | 已完成编码、APK 构建（502.93 MB，`0.6.3-wp06a3`）与 NVIDIA RTX 5080 模拟器实测（菜单真实点击/设置重启保留/售货机-拾取-回收闭环/座椅/2126/release 隔离；真机待验证） |
| WP-06R | 双平台高级渲染能力验证、间接光场研究、VRChat 光场构建、更新率/渲染基线、WP-06A-3 性能回归定位与视觉规范 | 已完成研究/实验/构建与报告（模拟器 + Unity Editor；PICO 真机、VRChat 客户端/PCVR 未验证）；停止，未进入 WP-06O |
| WP-06O-1 | PICO ITEM 实体性能回归定位与修复 | 已完成模拟器定位/修复/回归（60.00 Hz；真机/GPU 逐帧未验证）；停止，未进入 WP-06O-2 |
| WP-06O-2 | 双平台盲道 GPU 实例化、距离 LOD、空间分区样板 | ⚠️ 实验/样板完成；PICO 实例层移动 3.29 Hz 未达生产条件，正式未集成；VRChat Editor 探针构建通过；停止，未进入 WP-06O-3 |
| **ASTRA-02-V** | Astra 候选代码恢复、CPU/状态机/APK/移动 A-B/VRChat Editor 验证 | ⚠️ 部分验证；移动补丁无收益撤回，VRChat 最终构建 Failure，PICO 光照设备/客户端未验证；正式未集成 |
| **UNITY-XR-V3.5** | PICO Unity 6 V3.5 接管、XR 稳定化；VRChat HDR 实验 | ⚠️ PICO APK/PlayCheck 通过；XR Film/Water 禁用；VRC 保持 V3，HDR 失败回滚 |
| **UNITY-XR-V4** | PICO Unity 6 V4 与 VRChat V4 图形落地、VRChat 烘焙修复 | ✅ V4 双端构建：PICO V4 APK/PlayCheck/模拟器通过；VRChat V4 图集/水体/渲染/`.vrcw` 通过（候选场景；真机/客户端未验证） |
| **UNITY-XR-V4.5** | 视觉品质/公共界面重做、VRC 电影级档位、连续游玩与时空穿越证据 | ✅ 双端 V4.5 构建：PICO APK/PlayCheck/模拟器、VRC 8 层烘焙/A-B/12 机位/序列/`.vrcw` 通过；真机/客户端未验证 |
| **UNITY-XR-V5 / V5.1 / V5.2 / V5.3 / V5.4** | 《百年の残響 — Echoes of a Century》/《百年残响》(Pasukalu) 品牌与 V5 产品化；V5.3 潮汐邮局候选章（Astra 原创角色/机械邮局/双分支）；V5.4 双平台正式构建（TideCandidate + TidePost） | ⚠️ V5.4 APK（5.4.0/540，`AAE44D7E…`，Station.unity+TidePost）与 VRCW（`AA236D95…`，TideCandidate，35 Udon）已构建；V5.2（`CCBBA323…`/`8AF49D3F…`）保留；PICO ArtProof 双路线/归档/图鉴通过，VRC Proof/18 图通过；**V5.4 真机 2026/2126/潮汐邮局/穿越/6 min、v5grove A/B、v5tide 落盘、物理输入、VRC 客户端/PCVR/多人/晚加入未验证**；V5.2 真机基线 2026=90、2126 CutoutFast 66–71（Cutout 过绘为瓶颈）；High 未降；详见 handover/UNITY-XR-V5.4.md 与 reports/UNITY-XR-V5.4-report.md |
| **FAST-01** | VRChat 构建修复/高级视觉；PICO Kotlin 暂停、保存常量地面可运行包 | ⚠️ VRChat 候选 `.vrcw` 构建成功；客户端/PCVR/多人未验证；正式场景未替换 |
| WP-06O-3 | 资源结构、区域合批静态网格、加载释放优化 | ⚠️ 部分完成（样片/审计/编译/GateTest）；运行加载/内存/正式替换未完成，未生产集成 |
| WP-07A ～ 07D | 电影式转场、环境动态/天气昼夜、空间音频、生活化设施与列车互动 | 规划 |
| WP-07G / 07S | 百年记忆/图鉴/小游戏、个人存档/成就/进度持久化 | 规划（新增） |
| WP-08 / 08C / 09 / 10 | 高级光照与艺术校正、整体美术与 UX 审查、多端验收、发行准备 | 规划 |

> **PICO 图形路径当前状态（WP-06E-R2 已验证）**：
> - NVIDIA 驱动已由用户升级/更换为 **617.42（`32.0.16.1742`）**，原 621.47 的 `nvgpucomp64.dll+0x61ef90 / 0xc0000409` 崩溃未再出现；不得擅自修改 NVIDIA 驱动。
> - **NVIDIA RTX 5080 原生路径已恢复**：官方模拟器 6.3.1（`-gpu angle_indirect`）主页三维、完整 2026/2126 车站、连续 5+ 次双向切换与 ≥10 分钟稳定运行均通过；Spatial Editor 6.3.8 三维视口、GLB 导入、材质光照与 XBird-MCP 2.13.1（86 工具）均通过。可复用 `tools/pico/start-emulator-nvidia.ps1` 与 `tools/pico/start-editor-nvidia.ps1`。
> - 进程级 `VK_DRIVER_FILES` 隔离至 AMD 核显仍作为低负载备用路径保留（`tools/pico/start-emulator-amd.ps1` / `start-editor-amd.ps1`）；**AMD 核显不代表正式画质与性能通过**。
> - "UI 正常、三维黑屏"须先区分加载态与渲染故障：应用面板在启动即显示，三维资产在 `LOAD_START→LOAD_OK`（模拟器约 90～140 s）之间尚未创建（见 `reports/WP-06E-R2-report.md`）。
> - 已知遗留：`usdconvert.exe` 偶发 `spatial.engine.dll` 访问违例（非 NVIDIA 着色器编译器）、控制器射线点击原生面板未触发（WP-06A-2）、模拟器 PSS 缓升（WP-06O-2）。
> - **WP-06A-2 已交付**：统一输入（`input/`）、移动/转向（`locomotion/`）、玩家碰撞与安全恢复、加载期低成本天空背景；真实 eye-hand 面板点击已验证；模拟器不暴露手柄/手势 Provider（真机待验证）；模拟器移动时 `worldRoot` 变换存在原生卡顿（真机待测）。详见 `docs/PICO-INPUT-AND-LOCOMOTION.md`。
- **WP-06A-3 已交付**：正式空间菜单（9 分类）+ 独立开发者诊断页、设置持久化（SharedPreferences v2）、统一三维交互注册表、6 座座椅、售货机/回收箱/验票机与 8 类物品闭环、程序化音频；release 构建不注册测试广播。模拟器实测 FPS 曾低于 WP-06A-2；该回归已由 WP-06O-1 修复（3×30 s 静止 60.00 Hz），真机/GPU 逐帧仍待验收。详见 `reports/WP-06A-3-report.md` 与 `docs/PICO-INTERACTION-ARCHITECTURE.md`。
- **WP-06R 已交付**：原版渲染剖面与六机位基线、PICO 材质/实例/黑地面定位、VRChat 3D 光场真实构建、应用更新率与真实帧率区分、WP-06A-3 回归定位到 ITEM 实体集合；五份渲染文档 + WP-06O/07A/08 实施说明。PICO 真机/VRChat 客户端/PCVR 未验证。详见 `reports/WP-06R-report.md`、`reports/WP-06R-handover.md`、`docs/RENDERING-ARCHITECTURE.md`。
- **WP-06O-1 已交付**：PICO WP-06A-3 性能回归根因为物品实体未挂接 `worldRoot` 且同时带 Collision/Interactable，修复后 3×30 s 静止 60.00 Hz、P95≤18.17 ms、移动 55.88 Hz、2126 60.00 Hz，核心互动回归通过；真机/GPU 逐帧未验证。详见 `reports/WP-06O-1-report.md`、`reports/WP-06O-1-FILE-LIST.md`。
- **WP-06O-2 已交付（实验/样板，未生产集成）**：18,300 盲道实例精确提取；PICO 两区域样板静止 60.00 Hz、移动 3.29 Hz 负结果；VRChat 28 区×3 LOD 探针与本地世界构建通过；物品父节点加固已编译；长几何正式分区未实施。详见 `reports/WP-06O-2-report.md`、`reports/WP-06O-2-FILE-LIST.md`。
- **ASTRA-02-V / WP-06O-3 部分完成**：Astra 恢复与 CPU/Gate/APK/移动 A-B/VRChat Editor 迁移已验证；移动补丁无收益撤回；VRChat 最终构建 Failure、PICO 光照设备与 RegionStore 运行未验证；正式未集成。详见 `reports/ASTRA-02-V-report.md`、`reports/WP-06O-3-report.md`。

## 8. 强制交互与多设备适配要求

本项目是**精品独立沉浸式小游戏**，不是静态模型展示器或网页移植。完整规定见 `docs/PRODUCT-SPEC.md` 与 `docs/INTERACTION-SPEC.md`，要点：

- 支持**故事模式 / 自由探索 / 休闲与摄影模式**。
- 保留 2026 与 2126 两个时代；原版约 **14.65 秒**的时空事件是核心叙事功能。
- 所有核心互动必须同时适配：PICO 手柄、PICO 手势与空间菜单、VRChat 桌面键鼠、VRChat PCVR 手柄。不得设计只能用手柄触发的必要功能。
- 完整支持**中英日三语本地化**、**完整游戏菜单**（所有选项必须有真实功能，未实现项不得伪装为可用）、**统一物品系统与有限对象池/重置机制**、**个人存档持久化与版本迁移**。
- VR 不强制转动头部，不震动玩家摄像机，不强制眼高。
- VRChat 优先使用原生玩家移动、交互、拾取、座椅与摄影能力；用 UdonSharp 实现世界交互、共同演出与多人同步。
- 本地设置（画质、独立音量、特效、舒适度、摄影、语言、存档）与多人同步状态分离，个人设置不得同步给所有人。
- 正确处理后加入玩家、网络所有权变化与共享世界状态。
- 继续坚持单 Agent、低额度、分阶段开发与实际测试验收；不得把静态 GLB 导出、模型导入或 APK/`.vrcw` 编译成功视为项目完成。

## 9. 状态与交接

- `STATUS.md` 保持简短：当前 SHA、任务编号、已完成、实际验证命令与结果、阻碍、下一步（建议 1 页内）。
- 新会话读 `STATUS.md` + `AGENTS.md` + `docs/ROADMAP.md` 即可接手，无需粘贴历史。
- **默认单包交付规范**：每个任务编号完成后，默认将本次全部交付物（报告、更新文档、源码、Editor/工具脚本、审计与构建日志、实拍截图、`FILE-LIST.md` 及 `MANIFEST.json`，严格排除大型 GLB、Unity `Library/`、APK、模拟器镜像、缓存与敏感信息）统一打包为单一 `reports/<任务编号>-review-bundle.zip`（附 `.sha256` 与 `.verify.json` 校验），并在最终回复顶部提供直达链接。
- 未来规划独立的共享工具、PICO 应用与 VRC 工程 Git 仓库；**本次不公开创建远程仓库，不提交审核**。

## 10. 官方链接

- Vibe Lab 要求：<https://developer.picoxr.com/document/distribute/pico-vibelab-requirements>
- Vibe Lab 上传：<https://developer.picoxr.com/zh/document/distribute/upload-to-vibelab>
- PICO CLI 快速开始：<https://developer.picoxr.com/document/pico-cli/quickstart-unity>
- PICO CLI 命令参考：<https://developer.picoxr.com/zh/document/pico-cli/command-reference>
- VRChat 当前 Unity 版本：<https://creators.vrchat.com/sdk/upgrade/current-unity-version>
- VRChat AI 使用披露：<https://creators.vrchat.com/worlds/ai-usage-disclosure>
