# Tokyo Platform XR · 开发约定

每轮先读本文件与 [STATUS.md](STATUS.md)。只做用户指定的一个目标，沿用用户给出的任务编号。按需读[路线图](docs/ROADMAP.md)和当前交接，避免重读历史报告。当前进度只更新 STATUS，历史报告按当时版本保留。

## 工程入口

- 开发目录 E:/TokyoPlatformXR 没有根 Git 仓库。版本镜像在 E:/TokyoPlatformXR-git。先核对分支、工作区和两份文件的差异。只按本轮清单同步，逐项审查差异。Git 干净不能证明开发目录一致。
- PICO Space Pro 旗舰版使用 pico-unity 的 Unity 6、PICO XR 和 Station.unity。以无手柄单手完成核心流程为验收前提，保留手柄与头向备用入口。Spatial SDK/Kotlin 是历史研究。发行目标为 PICO Vibe Lab。
- VRChat Windows PC 使用 research/ASTRA-02-worktree/vrc-world-test，镜像相对路径为 vrc-world-test。不要误开根目录下的同名目录。使用 Unity 2022 Built-in、Worlds SDK 和 UdonSharp，同时支持桌面键鼠和 PCVR。运行时不得使用平台不支持的自定义 MonoBehaviour。
- 两端只共享中立资源和设计规范。隔离 ProjectSettings、Library、包缓存和平台脚本。不开发 WebXR、独立桌面游戏或 VRChat Android。历史生成器不能直接回灌现有运行时代码。

## 产品约束

《百年の残響》由 Pasukalu 开发，保留日式写实车站、墨绿与纸白视觉体系、2026/2126 两时代及约 14.65 秒穿越演出。范围和交互细则见[产品规格](docs/PRODUCT-SPEC.md)与[交互规范](docs/INTERACTION-SPEC.md)。

- 保留故事、自由探索、休闲摄影、三语、教程、空间声音、画质与舒适度设置、有限物品池、剧情及存档迁移。只显示实际可用的菜单选项。
- VR 不强转视角、不震动相机、不强制眼高。VRChat 优先使用原生交互、拾取、座椅、移动与摄影。个人进度、语言、声音和画质不得同步给其他玩家，检查晚加入与网络所有权变化。
- 原作 [norio/tokyo-platform](https://github.com/norio/tokyo-platform) 采用 MIT。保留署名并逐项遵守[资源许可](docs/ASSET-LICENSES.md)。只借鉴体验，不复制受保护内容。

## 执行和证据

- 单 Agent。禁止自行启动子 Agent、Orchestrator、额外付费模型、Computer Use、自动付费、修改显卡驱动、绕过账户安全或版本校验。无明确授权不得向外推送、公开发布、上传世界或提交审核。
- 使用 PowerShell 7、官方 CLI、Unity Batch Mode、Python、Blender Python、ADB 等确定性工具。不重复安装或无故升级依赖。同一故障最多两轮针对性修复，仍失败则保留最小复现、日志和下一步，结束本次任务。
- 不同时运行 Unity、模拟器与重负载 Blender 渲染。只读检查可并行，两套 Unity 串行。大型缓存优先 E:/XR-Dev。长日志、二进制、Library 与缓存留在本地，只取必要摘录。
- 保护包名、现有存档、稳定 APK 和 VRCW。禁止卸载或清数据。设备测试仅用隔离 QA 槽，启动、切换、退出均核对真实设备和进程。启动出现警告先查证，禁止直接跳过保护。
- 分开记录已实现、已编译、Editor、模拟器、ClientSim、VRChat 客户端、PCVR、PICO 真机和未验证。中断保留最后有效证据。构建或模拟通过不能替代真人通关与真机性能。
- 交接时简记源码 SHA、实际命令、验证结果、阻塞与下一步。默认在 reports 下生成任务编号对应的 review-bundle.zip，附 .sha256、.verify.json，含 FILE-LIST.md、MANIFEST.json、源码增量、文档与脱敏证据。排除安装包、世界包、大型 GLB、用户存档、密钥、原始日志、Library、模拟器镜像和缓存。

## 上游锁定

只读 upstream/tokyo-platform，固定 77e10dba6e52ea762614c1d0130e032cb2667e5c。上游实验使用独立研究副本并以补丁交付。仅在上游变更后复核[资产与早期架构](docs/TECHNICAL-ARCHITECTURE.md)对应事实。

### 已验证的导出约束

- `package.json`：three 0.187.0、TypeScript 5.9.3、Vite 8.4.1；脚本 build / typecheck / capture / profile / bake / textures。
- `src/model.ts`：`buildModel()` 生成 2026 场景；`futureModel(raw)` **原地修改** raw 后生成 2126 场景。不可对已变异的 raw 再导出 2026；`Object3D.clone` 不是几何与材质的深拷贝。
- `src/main.ts`：2026 走 `batchScene(raw)`；2126 另有 pondPlants、riverGrass、shoals、windfall；列车、光照、灰尘、悬浮碎片与转场在主入口独立组装。**单独导出 buildModel 不等于完整移植**。
- `src/batch.ts`：部分合并网格用 UV 存粗糙度/金属度、颜色用顶点色，不是常规纹理 UV。WP-05 导出器已展开实例并按分区合批，但未保留该 UV 语义。
- `src/ktx.ts`：纹理为 Zstd 包装的 BC5/BC6H/BC7 桌面压缩块，不是通用 Basis。需转码并正确区分 sRGB 与线性数据。
- `src/materials.ts`：自定义 GLSL 与 `daylight.bin` / `afterlight.bin` 三维间接光场参与视觉表现，glTF 不保留。首版用 Unity 标准材质 + 探针近似。
- `CREDITS.md`：Poly Haven、Wikimedia Commons、freesound 的 CC0 资源；逐项再分发资格见 `docs/ASSET-LICENSES.md`。
