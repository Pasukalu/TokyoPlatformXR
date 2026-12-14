# WP-06O 性能及资源优化实施说明

> 本交付文件由 **WP-06R 收尾阶段** 从 Astra 成稿的 `docs/WP-06O-TASK.md` 原样继承，仅增加交付头，避免重复维护。
> WP-06R 只完成研究、实验与实施书，**未启动 WP-06O**；文中“待执行/建议/未验证”均保持原意，不得视为已实现。
> 依据：`docs/RENDERING-ARCHITECTURE.md`、`docs/PERFORMANCE-BASELINE.md`、`docs/RENDERING-CAPABILITY-MATRIX.md`、`reports/WP-06R-report.md`。

# WP-06O 独立任务书 · 资源、性能与切换就绪

**待执行，WP-06R 未启动本任务。** 根目录 `E:/TokyoPlatformXR`。单 Agent，先读 AGENTS.md、STATUS.md、docs/ROADMAP.md、PERFORMANCE-BASELINE.md、RENDERING-ARCHITECTURE.md。上游固定 `77e10dba6e52ea762614c1d0130e032cb2667e5c`，仅在 `research/WP-06O-worktree/` 改副本。只交付 PICO Spatial SDK 6.3.4 Stage 原生版、VRChat Windows Built-in 2022.3.22f1c1 / Worlds 3.10.7。禁止更换管线、更新驱动、上传、删正式交互、全局降质、启用额外 Agent 或 Computer Use。每项故障限两轮修复。

## 目标和文件

- `pico-spatial/app/src/main/java/com/pasukalu/tokyoplatformxr/` 下 `runtime/AssetManager.kt`、`EraModels.kt`、`InteractionRegistry.kt`、`WorldSceneController.kt`，`items/ItemSystem.kt`、`content/HomeStage.kt`、`audio/AudioBus.kt`、`locomotion/LocomotionController.kt`。新增 `runtime/RegionCache.kt` 和 `runtime/EraReadiness.kt`，只通过已有 Stage 生命周期持有资源。
- `tools/wp05-full-kit/wp05-export.ts` 作为只读基准。新增 `tools/wp06o/` 的分区导出器、实例清单、内容散列与几何回读测试。先做不超过两个相邻区的增量样本，再决定正式生成。复用 `tools/wp06r/audit.py`、`cards.py`、`Meter.kt`、`bench.py`、`series.py`、`summarize.py`、`views.json`，另设本阶段日志目录和包名，勿覆盖 WP-06R。
- `vrc-world-test/Assets/TokyoPlatform/` 下 `Editor/TokyoGlbNativeImporter.cs`、`WP06B2SceneAssembler.cs`、`WP06PSceneAssembler.cs`、`WP06BBuildGate.cs`，`Scripts/PerformanceController.cs`、`TokyoEraController.cs`、`StationItemRegistry.cs`。新建 `Editor/WP06ORegions.cs`，先生成 `WP06O/Probe.unity`。保留组件引用、层、碰撞矩阵、UdonSharp 资产与持久 ID。

## 执行顺序

1. 快照正式 .unity、材质、导出目录和 Kotlin，记录文件散列。先以当前功能全开复跑 01/03/05，记录外部进程、冷启动与热启动、UI 是否打开、内部像素和刷新率。A2 与 A3 的复测在修复前基准上进行。现有 8.30→60 Hz 只发生在停用 ITEM 后，运行时仍约 8 FPS。用固定物品池分别改变 0、1、2、全部活动实例，再单独禁渲染、碰撞、运动/物理、输入目标、悬停和逐帧变换。每轮只变一项，正反顺序，记录实体层级及开关实际读回。先隔离原因再实现按需唤醒、静置休眠或复用组件，保留交互距离和可见物。
2. 使用 `tools/pico/start-emulator-nvidia.ps1` 或复用已运行的目标模拟器。优先用 Spatial Profiler 的 CPU、GPU、提交和逐帧资源记录。保留 logcat PxrMetric、xrtruntime、meminfo、nvidia-smi 作为独立旁证。标注进程和时基。量出移动时世界根写入及随后渲染开销，合并重复恢复路径，每帧仅提交一次有效变化。诊断值按可见性与变化频率更新。若音频压力可复现，再引入有界工作线程及音轨复用。禁止用隐藏真实点击入口换取结果。
3. 从 `src/deck.ts`、`visibility.ts` 的矩阵生成 18,300 个实例记录，键含 side、plate、row、column，导出时排除原展开几何，核对一一对应。10/6/4 边圆台移除不可见底面，按投影尺度 0.23 与 0.077 和建议 10% 滞回按块切换，双眼取高等级。PICO 先放大已运行的 MeshInstancesResource 样本并记录批次数，超限分批。Unity 共享可实例化材质与网格，在 Editor 生成分区和 LODGroup，检查静态批处理是否抵消实例化。若实际合批失败，回退到每区聚合几何，禁止 18,300 个运行时 Udon 对象。
4. 纵向从 4 m 基格做多种分组成本比较。长轨道和地板按边界裁三角形，插值并归一法线、切线、颜色和 UV，维持接缝、材质槽、背面与连续碰撞。区间包围盒记录透明与跨区例外。双眼视锥并集外加转头余量、邻区预取，反射单独可见集。按遮挡测试结果启用静态遮挡。先测 Renderer 增长能否被减少的可见面数抵消。
5. 以内容 + 色彩空间 + 采样约定去重。61 个跨时代相同图片涉及约 86.38 MB 嵌入数据，先验证是否物理共享。统一模型散列，差异材质独立。PICO 保留直载分块 GLB 路径，Editor 包仅在非空几何、内含材质、Kotlin 载入、卸载和二次加载均通过后参与。原生 preloadModel 不等同异步上传。分辨解压、解析、GPU 上传、挂接、首个稳定帧阶段。PC 使用导入期 GUID 共享，关闭 Renderer 后仍需实测内存。禁止假设 ASTC、KTX2 或关闭节点自动节省显存。
6. `EraReadiness` 对外报告代次、目标时代、可站立区域、近景、可见远景代理、碰撞、关键材质和音频预热。所有必要项完成才允许 WP-07A 起表。工作线程读文件，按 SDK 线程约束挂接。异步结果核对代次，迟到即释放。按引用计数保留共享核心，旧时代退出时注销交互、分离实体、释放未用模型和贴图、最后关闭 bundle。预算不足淘汰最远未引用区，优先保留当前脚下和目标近区。失败继续探索原时代。

## 通过条件与回滚

以下是建议验收门槛，不代表已达到。每组至少三次 30 秒稳态、三次冷启动、十次双向加载，保留每次原始窗口及 P50/95/99。功能全开同条件应用更新达到 A2 的 90% 以上且 P95≤25 ms，另报真实提交与呈现，未获得单应用数据必须列缺口。目标硬件按所选刷新率取帧预算 1000/Hz，CPU、GPU 各自 P95 不超预算。Unity 使用 Profiler、Frame Debugger 和双眼画面验批次及 LOD，不把 Editor 用时当客户端验收。

- 全量实例数、源变换和材质对应一致，近景无双层凸点、接缝、阴影或碰撞缺口。六机位分别对照，禁止统一缩纹理。两时代资源、每区三角数、实际 draw、上传峰值、PSS 与显存形成前后表。
- 第 3 到第 10 次切换回同一站点后等时稳态内存建议漂移≤5%，无旧代次残留或重复监听。目标区预就绪后做 14.65 秒定时模拟，结束后额外等待为零。未就绪不开始。保留菜单、摄影退出、放下、座椅、售货、回收、重置及 VRChat 对象池、所有权迁移和后加入回归。
- 将诊断与新加载器分别开关，回滚顺序为停止新请求、撤销试验挂载、恢复原清单和 glbUri、还原旧场景和导入配置、复核哈希。新资源独立目录，禁止覆盖旧导出。交付 `reports/WP-06O-report.md`、原始数据、复现脚本和审查包及校验。更新 STATUS 与 ROADMAP 后停止。
