> 历史快照，来自 8121ca8。下文的“当前”与“下一步”仅指当时。当前执行顺序见 [路线图](../ROADMAP.md)。

# 路线图（ROADMAP）

现行编号为 **WP-xx**（旧 T00–T09 编号已废弃）。产品定位已正式升级为**精品独立沉浸式小游戏**（仅发行 PICO Space Pro 独立应用与 VRChat PC/PCVR 世界）。继续坚持**单 Agent、低额度、分阶段开发与实际测试验收**，每次只执行用户指定的一个任务编号。

## FAST 快速生产阶段（当前）

| 编号 | 范围 | 状态 |
|---|---|---|
| **FAST-01** | 高级视觉：VRChat 构建修复、Astra02 光场/材质、黄昏天空、水面试片；PICO 常量地面收尾 | **部分完成**：VRChat 候选 `.vrcw` 构建成功并保留产物；PICO 可运行常量包保存；客户端/PCVR/多人未验证 |
| FAST-02 | 电影演出与动态环境 | 规划 |
| FAST-03 | 剧情、探索与小游戏 | 规划 |
| FAST-04 | 完整交互与产品打磨 | 规划 |
| FAST-05 | 性能优化及双平台发行 | 规划；PICO Unity/OpenXR 路线由 Astra Max 验证 |

**FAST-01 证据**：`reports/FAST-01-report.md`、`builds/FAST-01/TokyoPlatform-Astra02-final.vrcw`、`builds/FAST-01/TokyoPlatform-PICO-constant.apk`、`logs/FAST-01/`。PICO Kotlin 暂停新增功能，保留完整可运行版本；正式 VRChat 主场景未替换。

## 已完成 / 阶段性验收

| 编号 | 任务 | 证据 |
|---|---|---|
| WP-00 | 环境、目录、固定上游、构建验证 | `reports/WP-00-report.md` |
| WP-01 | 补齐工具、运行原版、基准截图 | `reports/WP-01-report.md` |
| WP-02S | Spatial Editor / SDK / Stage 验证 | `reports/WP-02S-report.md` |
| WP-03S | 直接加载 GLB、Editor 诊断、C 盘只读分析 | `reports/WP-03S-report.md`、`WP-03S-disk-report.md` |
| WP-04A | 转换、审计、补丁、ADB | `reports/WP-04A-report.md` |
| WP-04B | 合批、Blender、Khronos、Unity 状态 | `reports/WP-04B-report.md` |
| WP-05 | 两时代全量转换、审计、Blender、VRChat SDK 验证 | `reports/WP-05-report.md`、`reports/WP-05-full/` |
| WP-06E | 开发环境迁移（C → `E:\XR-Dev`）、C 盘清理（释放 12.91 GB）、图形驱动根因诊断与 AMD 核显诊断验收 | `reports/WP-06E-migration-report.md`、`WP-06E-handover.md`、`WP-06E-gpu-diagnosis.md`、`WP-06E-review-bundle.zip` |
| WP-06E-R2 | NVIDIA 617.42 驱动下 RTX 5080 原生渲染兼容性复核与修复；PICO 模拟器/Spatial Editor 三维渲染恢复；加载期黑屏定位 | `reports/WP-06E-R2-report.md`、`WP-06E-R2-review-bundle.zip`、`tools/pico/start-emulator-nvidia.ps1`、`start-editor-nvidia.ps1` |

## 当前阶段（待实机多人验证）

| 编号 | 任务 | 状态与交付 |
|---|---|---|
| WP-06B-1 | VRChat 工具链硬门槛、Unity 原生 GLB 导入、核心场景建立 | 已完成编码、Editor 静态检查、截图与 `.vrcw` 构建（`reports/WP-06B-1-report.md`） |
| WP-06B-2 | VRChat 核心互动、多人手动同步状态机、日式信息终端、座椅、售货机、本地设置与摄影模式 | 已完成编码、幂等静态审计、截图与 `.vrcw` 构建；**待用户实机验证 ClientSim 与单/双客户端**（`reports/WP-06B-2-report.md`） |
| **WP-06UI** | 统一游戏菜单（公共终端 + 便携空间菜单）、中英日三语、真实音频/画质/舒适度/摄影设置、VRChat `PlayerData` v1 持久化、平台中立规范及 5 项 WP-06B-2 回归修复 | **VRChat 侧已完成编码、两轮幂等审计、7 张三语/效果截图复核与 `.vrcw` 构建（88.7 MB）；待用户执行 ClientSim 与双客户端实机测试**（`reports/WP-06UI-report.md`、`docs/UI-DESIGN-SYSTEM.md`、`docs/SETTINGS-SCHEMA.md`；PICO 原生空间菜单后续复用同规范） |
| **WP-06P** | 统一物品交互系统、代次保护有限对象池、6 大代表性物品（3 款饮料罐 + 矿泉水瓶 + 车票 + 交通卡 + 报纸/旧照 + 手电筒）、3 处生活化设施、平台中立物品目录及 5 项 WP-06UI 遗留修复 | **VRChat 侧已完成编码、两轮幂等审计、6 张实拍截图复核与 `.vrcw` 构建（89.2 MB）；待用户执行 ClientSim 与双客户端实机测试**（`reports/WP-06P-report.md`、`docs/ITEM-SYSTEM-SPEC.md`、`docs/ITEM-CATALOG.json`；PICO 原生交互后续复用同目录） |
| **WP-06A-1** | PICO Space Pro 完整 2026/2126 车站原生运行、正式模块化空间架构、天空/IBL、交互式双向切换与官方模拟器 7 阶段实测 | **已完成编码、独立离线 APK 构建（502.39 MB）与 AMD 核显官方模拟器全流程实测（样板回归 + 完整 2026/2126 加载 + 5 次连续完整切换 + 失败降级恢复 + 冷重启 + 7 张实拍复核）；待 PICO Space Pro 真机验证**（`reports/WP-06A-1-report.md`、`docs/PICO-RUNTIME-ARCHITECTURE.md`） |
| **WP-06A-2** | PICO 统一输入架构、连续/传送移动、分段/平滑转向、玩家水平碰撞、安全恢复、加载体验改善与真实射线交互修复 | **已完成编码、APK 构建（502.56 MB，`0.6.2-wp06a2`）与 NVIDIA RTX 5080 官方模拟器实测（真实 eye-hand 点击触发 Compose 按钮；移动/碰撞/边界/传送/双向转向/加载背景/2126 回归通过）；待 PICO Space Pro 真机验证**（`reports/WP-06A-2-report.md`、`docs/PICO-INPUT-AND-LOCOMOTION.md`） |
| **WP-06A-3** | PICO 正式空间菜单、设置持久化、统一三维交互、座椅、物品/设施闭环与空间音频架构 | **已完成编码、APK 构建（502.93 MB，`0.6.3-wp06a3`）与 NVIDIA RTX 5080 官方模拟器实测（真实 eye-hand 菜单点击/设置重启保留/售货机-拾取-开罐饮用-回收闭环/验票机/座椅与就座切时代安全退出/2026 与 2126/release 隔离）；模拟器 FPS 回归已由 WP-06O-1 修复（60.00 Hz）；待 PICO Space Pro 真机验证**（`reports/WP-06A-3-report.md`、`docs/PICO-INTERACTION-ARCHITECTURE.md`） |
| **WP-06R** | PICO / VRChat 双平台高级渲染能力验证、间接光场研究、VRChat 光场构建、更新率/渲染基线、WP-06A-3 性能回归定位与视觉验收规范 | **已完成研究/实验/构建与五份渲染文档（模拟器 + Unity Editor；PICO 真机与 VRChat 客户端/PCVR 未验证）**（`reports/WP-06R-report.md`、`reports/WP-06R-handover.md`、`docs/RENDERING-ARCHITECTURE.md`、`docs/PERFORMANCE-BASELINE.md`、`docs/VISUAL-QUALITY-STANDARD.md`、`reports/WP-06R-review-bundle.zip`） |
| **WP-06O-1** | PICO WP-06A-3 严重运行性能回归的定位与修复 | **已完成**：根因是物品实体创建后未挂接 worldRoot，且同时带 CollisionComponent/InteractableComponent；修复后 3×30 s 静止 **60.00 Hz**、P95 16.92～18.17 ms，移动 55.88 Hz，2126 60.00 Hz；核心互动回归通过。**模拟器层级完成；真机/GPU 逐帧未验证**（`reports/WP-06O-1-report.md`、`WP-06O-1-review-bundle.zip`、`logs/WP-06O-1/`） |
| **WP-06O-2** | 双平台盲道 GPU 实例化、距离 LOD 与空间分区样板 | **实验/样板完成，未生产集成**：18,300 实例精确提取；PICO 两区域样板静止 60.00 Hz、移动 **3.29 Hz 不可生产**；VRChat 28 区×3 LOD 探针与本地世界构建通过（Draw Calls 未获得）；物品父节点加固已编译；长铁轨/地面/雨棚正式分区未实施（`reports/WP-06O-2-report.md`、`WP-06O-2-review-bundle.zip`） |
| **ASTRA-02-V** | Astra 候选代码验证（CPU/状态机/APK/移动 A-B/VRChat Editor） | **部分完成**：恢复 38 文件、CPU 全通过、GateTest GATE_OK、APK 哈希差异已解释、移动补丁无收益撤回、VRChat ASTRA02 VERIFIED 但最终构建 Failure；PICO 光照设备/VRChat 客户端未验证；正式未集成 |

## 规划阶段（按序分批开发，不提前扩大当前阶段范围）

### 阶段 6：双端核心架构、优化与基础交互框架

| 编号 | 任务 | 关键交付与验收重点 |
|---|---|---|
| ~~WP-06A-3~~ | ~~PICO 原生空间菜单、座椅与设施互动~~ | ✅ 已交付（`reports/WP-06A-3-report.md`）；范围包含菜单、持久化、统一三维交互、座椅、物品/设施闭环与音频架构 |
| ~~WP-06R~~ | ~~高级渲染能力验证~~ | ✅ 已交付（研究/实验/构建层级）；实现与真机/客户端验收顺延 WP-06O、WP-08、WP-09 |
| ~~WP-06O-1~~ | ~~ITEM 实体性能回归定位与修复~~ | ✅ 已交付（`reports/WP-06O-1-report.md`）；修复后 60.00 Hz 应用更新，真机/GPU 逐帧未验证 |
| WP-06O-2 | 双平台 GPU 实例化、距离 LOD、空间分区样板 | ⚠️ 样板/实验完成，生产集成未通过（PICO 移动 3.29 Hz）；已停止，未进入 WP-06O-3 |
| **UNITY-XR-V3.5** | PICO Unity 6 V3.5 高级光照/后处理/水面/步态接管与稳定化；VRChat HDR 天空实验 | ⚠️ PICO V3.5 APK/模拟器/PlayCheck 15 图通过；XR Film/Water 禁用；VRC 保持 V3 稳定，HDR 构建失败回滚 |
| WP-06O-3 | 资源结构、合批/静态网格与加载释放优化 | 规划；先处理 PICO 移动原生开销、区域合批静态网格、长铁轨/地面/雨棚裁切与资源释放 |
| **WP-06UI（PICO 视图层）** | **PICO 原生空间菜单适配** | ✅ WP-06A-3 已实现基础版 9 分类菜单、三语、设置持久化与诊断页；后续扩展留 WP-06A-4/后续迭代 |
| **WP-06P（PICO 交互层与扩容）** | **PICO 原生空间物品交互与物品扩容** | ✅ WP-06A-3 已解析 `ITEM-CATALOG.json` 实现 8 类物品/4 类设施基础闭环；扩展至 15～25 种物品与 10 种以上设施留后续 |

### 阶段 7：电影式演出、动态环境、音频、玩法与存档

| 编号 | 任务 | 关键交付与验收重点 |
|---|---|---|
| WP-07A | 电影式时空穿越 | 完整还原并升级原版 **14.65 秒**时空穿越演出、双端视听节奏与 VRChat 多人共同演出同步 |
| WP-07B | 环境动态、天气与昼夜 | **4～6 种天气预设**、昼夜光影循环、动态列车、鱼群、落叶、风摆植被、池塘植物/河草与水体 |
| WP-07C | 空间音频 | 程序化/环境声景还原、8～10 项独立音轨接入空间音频、合法来源站台日语广播与设施反馈音 |
| WP-07D | 列车与生活化深度设施互动 | 进站列车体验、车门/站台门联动、进阶售货机/座椅/站台日常互动打磨 |
| **WP-07G**（新增） | **百年记忆、图鉴及小游戏** | **12～20 组**跨百年（2026↔2126）记忆收集与三语图鉴、轻度环境解谜、**3～5 种**高圆寺车站主题小游戏 |
| **WP-07S**（新增） | **存档、成就及进度** | 个人收集/成就/偏好设置持久化存储（VRChat Persistence / PICO 本地存档）、存档版本校验与平滑迁移、错误恢复 |

### 阶段 8～10：艺术打磨、UX 审查、多端验收与发行

| 编号 | 任务 | 关键交付与验收重点 |
|---|---|---|
| WP-08 | 高级光照与艺术校正 | 三维间接光场还原、天空与水面反射、材质/锈蚀/透光写实校准，杜绝廉价光效 |
| **WP-08C**（新增） | **整体美术及用户体验审查** | 全场景日式写实美术一致性审查、UI 信息层级/可读性/三语排版审查、教程/加载/反馈/错误恢复端到端体验走查，剔除无意义交互与功能堆砌 |
| WP-09 | 多端验收 | PICO Space Pro 真机、VRChat 桌面与 PCVR、多人长时间压测、性能与舒适度达标 |
| WP-10 | 发行准备 | 资产许可证核对、原作署名、VRChat AI 使用披露、PICO Vibe Lab 上架清单与最终发布包 |

## 跨阶段已知技术待办

- 2126 的 1,366 个绕序与法线不一致三角形：WP-06B-1 已定位至 25 个网格（`logs/WP-06B/winding-audit-Era2126.json`），留待 WP-08 精细检视。
- 跨区网格占比过高（长轨道、站台地面、道床）、VRChat 472 MB 双时代未压缩资产与 PICO 单体大 GLB 502 MB APK / 连续重载缓步 PSS 爬升：留待 WP-06O 通过共享纹理去重、ASTC/KTX2 压缩、空间分块与 Spatial Editor `AssetBundle.releaseModel` 优化。
- PICO 直载 GLB 下站台深色柏油地面与雨棚底面偏暗：WP-06R 已完成定位（源材质正常、ROI 近黑 91.25% vs 原版 0%，指向位置相关间接光/方向照明缺口），整站实现与根因闭环留 **WP-08**。
- **VRChat 侧 WP-06P 后续回归待办**（WP-06A-1 严守边界未改 VRChat 工程，登记留待下一轮 VRChat 迭代）：
  1. 回收箱请求与持有状态在极端网络延迟下的重新校验；
  2. 被拒绝回收请求的安全重试策略；
  3. 对象池所有者变化与生成代次 `syncedGenerationCounter` 连续性验证；
  4. 公共物品重置状态完整性（消耗阶段与独立道具视觉状态全复位）；
  5. 跨时代物品（手电筒、交通卡）跌落与切时代后的安全归位校验；
  6. 三语交互提示文本统一化；
  7. 跨设备/跨语言 Windows 与 Proton 字体兼容性复核；
  8. ClientSim、VRChat 双客户端及 PCVR 真机实际验收。
- ~~RTX 5080 在 NVIDIA 621.47 驱动下的 PICO Vulkan `nvgpucomp64.dll+0x61ef90` 兼容性问题~~：WP-06E-R2 已验证用户换装 NVIDIA **617.42** 后崩溃消失，NVIDIA 原生路径恢复（模拟器与 Spatial Editor 均通过）；AMD 核显脚本保留为备用。
- **WP-06A-3 回归已修复**：WP-06R 定位到 ITEM 实体集合；WP-06O-1 证实根因为物品实体未挂接 `worldRoot` 且同时带 Collision/Interactable 组件，修复后 3×30 s 静止 **60.00 Hz**、P95≤18.17 ms，移动 55.88 Hz、2126 60.00 Hz；核心互动回归通过。真机/GPU 逐帧仍待验收；物品与设施为几何占位美术。
- **WP-06A-2 遗留**：模拟器不向应用暴露手柄/手势 Provider（`DEVICE_NOT_SUPPORTED` / `WITHOUT_PERMISSION`），真机手柄/手势与舒适度需 Space Pro 验证；模拟器移动时 `worldRoot` 变换更新存在 0.2～0.5s 原生卡顿（真机待测）；全屏舒适遮罩因缺少官方 Overlay 入口未实现；`usdconvert.exe` 偶发访问违例（WP-06E-R2 记录，与 NVIDIA 无关）。
- 未导出动态资产：池塘植物、河草、动态列车、鱼群、落叶、粒子、水体、高级天空、自定义光照与着色器注入（WP-07B / WP-08）。
- **WP-06O-2 负结果**：PICO MeshInstancesResource 在静止时 60 Hz，但挂到每帧移动的 worldRoot 后，1,335 实例即降至 3.29 Hz；正式生产未集成实例层，保留 WP-06O-1 基线。VRChat 探针完成 Editor 构建但缺客户端 Draw Call/PCVR；长几何分区未实施。

## 仓库规划

未来规划独立的共享工具、PICO 应用与 VRC 工程 Git 仓库。
**未获用户明确授权前不公开创建远程仓库，不提交审核，不公开上传世界。**
