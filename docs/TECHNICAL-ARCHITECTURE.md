# 技术架构（TECHNICAL-ARCHITECTURE）

> 本文记录 WP 阶段的导出管线、Spatial 实验与早期 VRChat 架构。现行 Unity 工程位置和验证入口见[路线图](ROADMAP.md)及[开发约定](../AGENTS.md)。旧版路径和存档字段只用于历史对照。

## 1. 目录结构

```
E:\TokyoPlatformXR\
  upstream/tokyo-platform/      上游原始仓库（固定提交，只读，不得修改）
  research/<任务>-worktree/     上游工作树（允许改动，交付时以补丁纳入）
  tools/                        转换、审计、渲染、打包脚本
  reports/                      各阶段报告、GLB、审计、压缩包
  logs/                         运行日志
  pico-spatial/                 PICO 工程（Kotlin + Gradle）
  vrc-world-test/               VRChat 世界工程（Unity 2022.3.22f1c1）
  vrc-sdk-cache/                官方 SDK 3.10.7 本地包（SHA256 已校验）
  docs/                         本目录
E:\XR-Dev\                      开发环境根（PICO SDK / Android SDK / Gradle / PICO CLI 状态）
```

## 2. 坐标与单位

- 右手系、米制，**Y=0 为地面**（glTF 约定）。
- Unity 导入后为左手系、Y 向上（WP-06B-1 已验证标准 glTF → Unity 变换：`x_unity = -x_gltf`、`v_unity = 1 - v_gltf`、三角形绕序反转 `(i0, i2, i1)`）。
- 原版出生点（glTF 空间）：`x=2.36, z=10.26` → **Unity 空间：`(-2.36, 0.05, 10.26)`**（不强制 VRChat 眼高）。
- 原版移动范围（glTF / Unity 同范围）：`x∈[-3.433, 3.433]`，`z∈[-53.34, 53.34]`。

## 3. 资产管线

```
上游 TypeScript/Three.js
  └─ tools/wp05-full-kit/wp05-export.ts  （唯一改动点：bumpMap 记录到 notes）
       └─ reports/WP-05-full/<era>/<era>-static.glb + <era>-manifest.json
            ├─ audit-full.py            结构审计
            ├─ Khronos glTF Validator   独立验证
            ├─ Blender 5.3              导入与渲染
            ├─ PICO：Entity.loadSuspend 直接加载 GLB
            └─ Unity：编辑器期导入为原生 Mesh/Material/Texture/Prefab/Scene
```

- 三角形验收口径：转换器展开后的 `sourceTriangles == outputTriangles`。
- **运行时不得依赖外部 GLB 加载器**（VRChat 侧）。GLB 只在编辑器期使用。
- 保留原始 GLB 不变。

## 4. 已知资产状态（WP-05 实测）

| 项 | 2026 | 2126 |
|---|---|---|
| GLB 字节 | 198,581,596 | 263,295,084 |
| 三角形 / 顶点 | 1,492,113 / 2,590,858 | 2,351,363 / 4,080,764 |
| 输出图元 | 4,595 | 7,074 |
| 材质 / 图像 | 208 / 82 | 235 / 78 |
| 源网格 / 实例 | 39,876 / 18,300 | 81,699 / 18,300 |
| 跨区网格 | 2,905 | 5,073 |
| 含 COLOR_0 图元 | 0 | 1,559 |
| Khronos 错误 / 警告 | 0 / 198 | 0 / 143 |

已知问题：

- 2126 的 **1,366 个三角形绕序与法线不一致**（0.058%）：WP-06B-1 已精准定位至 25 个网格（`logs/WP-06B/winding-audit-Era2126.json`，主要位于 `wp05_mat_23/24/25` 各占 ~3% 及双面 `wp05_mat_220`），保留原几何不盲目反转。
- 453,120 顶点植被网格拆为 15 个 ≤59,999 顶点分块；未做 LOD。
- 缺 TANGENT 的法线贴图图元 198 / 128；NPOT 纹理 50 / 45。
- 未导出：池塘植物、河草、动态列车、鱼群、落叶、粒子、水体、天空、自定义光照、着色器注入。
- 跨区网格占比过高（长轨道、站台地面、道床），WP-06O 处理。

## 5. PICO 端（WP-06A-1 已升级至完整 2026/2126 正式运行时架构）

| 项 | 内容 |
|---|---|
| SDK | Spatial SDK 6.3.4（BOM 6.3.4，Kotlin 2.1.20，AGP 8.13.2，Full Space `StageStyle.Full`） |
| 工程与架构 | `pico-spatial`；详细模块与坐标/能力矩阵见 `docs/PICO-RUNTIME-ARCHITECTURE.md` |
| 入口与核心模块 | `Main.kt` → `content/HomeStage.kt`（单一持久化 `SpatialView` + `AttachmentPanel 960×780`）→ `runtime/WorldSceneController`、`AssetManager`、`WorldCoordinateSystem`、`SpawnAndRecovery`、`EraModels`、`LocalSettingsStore`、`InteractionRegistry`、`PerformanceMonitor` |
| 资产与加载 | 完整 `2026-static.glb` (198.6 MB) 与 `2126-static.glb` (263.3 MB) + 样板降级兜底，全部 `STORE` 未压缩；`Entity.loadSuspend` 严格**单时代独占**异步加载 |
| 时代切换与释放 | 切换前先 `Entity.destroy(true)` + `AutoCloseable.close()` 显式释放旧实体、SkyDome 网格/材质/纹理与 Stage IBL，绝不同时常驻双完整 GLB；支持防重入与失败降级恢复 |
| 氛围与天空 | 360° 原创渐变天空穹顶 (`MeshResource.createSphere(320f)` + `UnlitMaterial FRONT`) + `StageEnvironmentLightingComponent` IBL + 双方向光（两时代独立预设） |
| 日志与验证 | `WP06A1` 结构化日志（`LOAD_START` / `LOAD_OK` / `LOAD_FAIL` / `RELEASE_OLD_MODEL` / `MEM_SAMPLE`）；完整 APK `502.39 MB` 已通过官方模拟器 5 次连续完整切换与 7 张实拍复核（待真机验收） |
| 环境变量 | `PICO_HOME`、`ANDROID_HOME`、`ANDROID_SDK_ROOT`、`ANDROID_AVD_HOME`、`GRADLE_USER_HOME`（集中于 `E:\XR-Dev`） |

## 6. VRChat 端

| 项 | 内容 |
|---|---|
| Unity | 2022.3.22f1c1（中国版 c1），Built-in Render Pipeline |
| SDK | Worlds SDK 3.10.7（`com.vrchat.base` + `com.vrchat.worlds`，本地 `file:` 包） |
| 工程 | `vrc-world-test`（VCC 官方 World 模板） |
| 脚本 | UdonSharp |
| 批处理 | **不可加 `-nographics`**（中国版 Sentinel LDK 会弹窗阻塞） |
| 本地包路径 | `file:` 相对路径以 `Packages/` 为基准，须写 `../../` |

场景根结构（`Assets/TokyoPlatform/Scenes/TokyoPlatformXR.unity`）：

```
WorldRoot
  WorldController        时代状态机（不随时代禁用）
  SpawnAndRecovery       出生点、跌落与卡入恢复
  Era2026                2026 渲染与碰撞
  Era2126                2126 渲染与碰撞
  SharedInteraction      时代切换装置、座椅、售货机等
  LocalSettings          个人设置（不同步）
  AudioSystem            环境音接口
  CinematicController    电影式转场接口（WP-07A 实现）
  PerformanceController  性能与资源统计
```

- 默认进入 2026；只激活当前时代的主要渲染与碰撞对象。
- 逻辑控制器独立于时代根对象，切换时代时**不能被禁用**。
- `GameObject.SetActive(false)` **不等于** Unity 已释放纹理与网格内存，必须记录实际运行时资源占用。
- 不得假定 VRChat 支持普通 Unity 游戏的任意运行时场景流式加载。

## 7. 同步状态（UdonSharp，WP-06B-2 已实现）

共享状态采用单一权威 Owner + `BehaviourSyncMode.Manual` 手动同步（`TokyoEraController.cs`），包含：
`syncedCurrentEra`、`syncedTargetEra`、`syncedTransitionState`、`syncedSequenceId`、`syncedServerTimeBase`、`syncedCooldownUntil`（默认 5s 冷却）、`syncedTransitionDuration`（WP-07A 14.65s 演出经 `CinematicTimelineStub.cs` 预留）。

- 所有玩家请求经 `SendCustomNetworkEvent(NetworkEventTarget.Owner, ...)` 交由当前所有者权威裁决，避免抢夺所有权。
- 正确处理并发点击、快速连点、后加入玩家、`OnOwnershipTransferred` 所有者离开恢复与过期序号过滤。
- 避免逐帧广播网络数据；`LocalSettingsController` 严格为 `BehaviourSyncMode.None`（本地设置绝不同步）。
- 转场期间绝不强制控制 VR 玩家头部或摄像机；切换前先调用 `StationSeatController.ForceSafeExitLocalPlayer()` 脱离即将禁用的座椅，切换后经 `SpawnRecoveryController.EnsureLocalPlayerSafeAfterEraSwitch()` 仅在不安全时局部恢复。
- 2026 自动售货机采用有限 `VRCObjectPool`（上限 4 罐）+ `VRCPickup` + `VRCObjectSync`，离开 2026 或跌落地图自动回收；2126 售货机为断电损毁反馈。

## 8. 存储与版本

- 大型资源与新增缓存放 E 盘。
- 官方包必须校验官方 SHA256。
- VRChat 包元数据端点若不可用，改用官方索引发布包并校验 SHA256（已采用）。
- 未来规划独立的共享工具、PICO 应用、VRC 工程 Git 仓库；本次不公开创建远程仓库。
