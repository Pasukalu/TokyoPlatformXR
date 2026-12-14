# Tokyo Platform XR — PICO Space Pro 运行时架构规范（PICO-RUNTIME-ARCHITECTURE）

> 适用平台：PICO Space Pro（Full Space 独立应用）  
> SDK 基线：PICO Spatial SDK `6.3.4` + Kotlin `2.1.20` + Jetpack Compose + Stage（`pico.spatial.stage.style = 3 / StageStyle.Full`）  
> 工程路径：`E:\TokyoPlatformXR\pico-spatial`  
> 版本里程碑：WP-06A-1（完整 2026 / 2126 车站运行基线与双向时代切换）→ **WP-06A-2（统一输入、连续/传送移动、转向、玩家碰撞与安全恢复）**

---

## 1. 架构总览与模块职责

WP-06A-1 正式取代了 WP-03S 的单文件定时样板结构，建立职责清晰的 8 大运行时模块（包名 `com.pasukalu.tokyoplatformxr.runtime` 与 `ui`）：

| 模块 | 文件 | 核心职责 |
|---|---|---|
| **世界生命周期总控** | `WorldSceneController.kt` | 拥有单一持久化 `SpatialView` 内的 `stageRoot / worldRoot / controlPanelEntity`；串行化时代与资源层级切换（防并发/防重入）、响应暂停/恢复/销毁生命周期，并兼容原生面板点击与 ADB 自动化测试命令 |
| **时代与氛围模型** | `EraModels.kt` | 定义 `Era (2026 / 2126)`、`AssetTier (FULL_STATION / SAMPLE_FALLBACK)`、`SceneLoadState`、`EraAtmospherePresets` 与未来 **WP-07A 14.65s 电影式演出回调接口 `CinematicTransitionHooks`** |
| **资源生命周期管理** | `AssetManager.kt` | 严格**单时代独占**加载：切换前先在 `@MainThread` 调用 `Entity.destroy(true)` 并逐一 `close()` 关联的 `MeshResource / UnlitMaterial / TextureResource (SkyDome & IBL)`，再通过 `Entity.loadSuspend` 后台解码新 GLB，杜绝双巨型 GLB 同时常驻 |
| **统一世界坐标系** | `WorldCoordinateSystem.kt` | 显式区分 4 种空间（HMD 跟踪空间、glTF 虚拟车站空间、玩家虚拟锚点、跨端道具坐标），提供无 X 轴取反的右手系变换及 `ITEM-CATALOG.json` Unity→glTF 转换函数 |
| **出生点与安全恢复** | `SpawnAndRecovery.kt` | 解析 WP-05 `2026/2126-full-manifest.json` 障碍物列表，维护 4 处双时代开阔安全点与边界校验，供时代切换与未来 WP-06A-2 移动/跌落恢复调用 |
| **本地个人设置** | `LocalSettingsStore.kt` | 对齐 `docs/SETTINGS-SCHEMA.md`（三语索引、资产模式、面板显隐、舒适度偏好），预留 WP-06A-3 持久化接入 |
| **交互锚点注册表** | `InteractionRegistry.kt` | 预留对接平台中立 `docs/ITEM-CATALOG.json`，供 WP-06A-3 挂接原生手势抓取与生活化站台设施 |
| **性能与内存监测** | `PerformanceMonitor.kt` | 采集真实 Android `Debug.MemoryInfo`（Total PSS、Native Heap、Dalvik Heap、Graphics）与加载耗时/切换次数，输出结构化 `WP06A1` 日志 |
| **临时原生空间控制面板** | `ui/StationControlPanel.kt` | 遵循 `docs/UI-DESIGN-SYSTEM.md` 的 `AttachmentPanel` (`960×780`)，提供双向时代切换、完整/样板模式切换、回出生点、三语切换及加载失败显式恢复按钮 |

### WP-06A-2 新增模块（输入与移动层，详见 `docs/PICO-INPUT-AND-LOCOMOTION.md`）

| 模块 | 文件 | 核心职责 |
|---|---|---|
| 手柄/手势/头显输入 | `input/ControllerInput.kt`、`HandTrackingInput.kt`、`HeadPoseProvider.kt` | 官方 `ControllerTrackingProvider` / `HandTrackingProvider` / `HMDTrackingProvider` 生命周期与数据，如实记录 SupportState（模拟器：手柄 `DEVICE_NOT_SUPPORTED`、手势 `WITHOUT_PERMISSION`、头显 `SUPPORTED`） |
| 交互射线 | `input/InteractionRay.kt` | 手柄/手势/头显射线构建、地面平面求交、Stage↔World 方向换算、来源标注（CONTROLLER/HAND/HEAD_FALLBACK/TEST_HOOK） |
| 输入动作路由 | `input/InputActionRouter.kt` | 摇杆死区、按键/扳机/握持/捏合按下沿与冷却、连续移动意图、TEST_HOOK 注入 |
| 玩家移动 | `locomotion/LocomotionController.kt` | `PlayerAnchorPose` 权威状态、1.5m/s 连续移动、分段/平滑转向、传送提交、低帧率 dt 钳制、UI 状态 2s 节流发布 |
| 玩家碰撞 | `locomotion/PlayerCollision.kt` | 0.28m 水平圆胶囊 vs manifest 31 个原始障碍盒 + 站台边界；轴分离滑动 + 0.25m 子步防穿透 |
| 传送与交互探针 | `locomotion/TeleportController.kt`、`InteractionButton.kt` | 传送落点圆盘（有效绿/无效红）、可被真实射线命中的 3D 测试球（`RAY_HIT→BUTTON_PRESSED→ACTION_EXECUTED`） |
| 加载期背景 | `locomotion/LoadingBackdrop.kt` | 320m 低成本天空穹顶，释放旧模型前建立，加载完成/失败界面避免纯黑虚空 |
| 帧驱动 | `content/HomeStage.kt` (`withFrameNanos`) | `SpatialView.update` 实测非逐帧稳定触发，改用 Compose 官方帧时钟驱动 `WorldSceneController.onFrameTick()` |

---

## 2. 四种坐标空间与虚拟锚点设计

PICO Spatial SDK `Stage` 与原版 Three.js / WP-05 glTF **同为右手系、Y 向上、米制**（+X 向右、+Y 向上、+Z 朝向用户），**绝不照搬 Unity 的 X 轴取反转换**：

| 坐标空间 | 原点与朝向 | 说明 |
|---|---|---|
| **1. HMD 跟踪空间 (`Stage`)** | `(0, 0, 0)` 在用户双脚地面，用户初始面朝 `-Z` | 由 PICO OS 硬件追踪决定，应用绝不强制旋转头部或强设眼高 |
| **2. 虚拟车站空间 (`WorldSpace / glTF`)** | `Y=0` 为站台地面，出生点 `(+2.36, 0, +10.26)`，移动范围 `x∈[-3.433, 3.433]`、`z∈[-53.34, 53.34]` | 直接 1:1 匹配 `2026-static.glb` 与 `2126-static.glb` |
| **3. 玩家虚拟锚点 (`PlayerAnchorPose`)** | 默认 `(worldPosition=(2.36, 0, 10.26), worldYawDegrees=0)` | 通过反向平移/旋转 `worldRoot` 实现移动：`stagePos = rotateY(-yaw) * (-anchorPos)`；WP-06A-2 手柄行走、传送与分段转向只需更新此锚点 |
| **4. 平台中立物品坐标 (`ITEM-CATALOG.json`)** | 目录中记录了 Unity 左手系坐标 | 通过 `WorldCoordinateSystem.unityToWorld(ux, uy, uz) = Vector3(-ux, uy, uz)` 精确无损映射至 PICO `WorldSpace` |

---

## 3. PICO Spatial SDK 6.3.4 实测能力验证矩阵

基于本机 `core-6.3.4.aar` / `foundation-6.3.4.aar` / `tracking-6.3.4.aar` 反编译签名核实与官方 PICO Emulator 6.3.1 实际运行验证：

| SDK 能力 | 6.3.4 API / 机制 | WP-06A-1 验证状态 | 实测结论与限制说明 |
|---|---|---|---|
| **直接 GLB 异步加载** | `Entity.loadSuspend("asset://models/...")` | **模拟器实测通过** | 完整 2026 (`198.6 MB`, 149 万面) ~106s、完整 2126 (`263.3 MB`, 235 万面) ~150s（AMD 核显模拟器数据，非真机基准）；支持 `File` 与 `AssetFileDescriptor` 重载 |
| **大型未压缩资源映射** | `androidResources.noCompress.add(".glb")` | **APK 实测通过** | 4 个 GLB 均以 `STORE` 存储，零解压堆开销 |
| **PBR 基础材质 / 招牌 / 法线 / 双面植被 / 透明玻璃 / 自发光 / 顶点色** | glTF 内建 PBR 导入 + `ModelComponent` | **模拟器实测通过（含视觉限制记录）** | 日文站牌、售货机、透明屏蔽门玻璃、2126 破损与树木植被均正确显示；但站台深色柏油地面与雨棚底面偏暗（因原版依赖自定义 GLSL 与 `daylight/afterlight.bin` 三维间接光场），留待 **WP-06R / WP-08** 通过 Spatial Editor 材质/光照方案校准 |
| **方向光与天空/IBL** | `DirectionalLightComponent` + `MeshResource.createSphere(320f)` + `UnlitMaterial(MaterialCullingMode.FRONT)` + `StageEnvironmentLightingComponent(ImageBasedLightSource.Single(...))` + `EnvironmentLightingSettingsComponent` | **模拟器实测通过** | `skyDome=true` 与 `stageIbl=true` 在双时代全部生效，彻底消除黑色虚空背景 |
| **实体销毁与显式资源释放** | `Entity.destroy(true)` + `AutoCloseable.close()` (`MeshResource / UnlitMaterial / TextureResource`) | **模拟器连续 5 次切换实测通过（附内存基线观察）** | 每次 `2126 -> 2026` 释放均显著回落 PSS（如 `825.8 -> 612.9 MB`），但 5 次巨型 GLB 连续重载后存在缓步基线上升（`596.9 -> 821.3 MB`），建议 WP-06O 评估 Spatial Editor `AssetBundle.releaseModel(...)` 与空间分块流式策略 |
| **原生空间 Compose UI** | `SpatialView(attachments = { AttachmentPanel(id, IntSize(960, 780), ...) })` | **模拟器实测通过** | 在 Full Space 内稳定渲染中/日/英三语面板并支持动态显隐与加载失败恢复栏 |
| **碰撞与物理 (`CollisionComponent`)** | `CollisionComponent` + `RigidBodyComponent` + `scene.rayCast` | **API 签名与官方文档核实** | 详见第 4 节：**`CollisionComponent` 仅负责实体碰撞检测与射线查询，Full Space 不自带游戏式玩家身体移动系统** |
| **手柄/手势/头显追踪** | `ControllerTrackingProvider` (`ThumbstickValue` / `ControllerAction`)、`HandTrackingProvider` (`HandPinch` / `HandAim`)、`HMDTrackingProvider` | **WP-06A-2 已实装并在 NVIDIA 模拟器运行** | 三个 Provider 在 `tracking-6.3.4.aar` 均存在；模拟器仅暴露头显（`SUPPORTED`），手柄 `DEVICE_NOT_SUPPORTED`、手势 `WITHOUT_PERMISSION`（真机待验证） |

---

## 4. 为 WP-06A-2 交互开发明确的关键技术边界

1. **Full Space 不自带游戏式玩家移动系统**：
   - `Stage` 默认只提供 6DoF 真实头显物理空间追踪（用户可在真实房间走动，原点随房间定标）。
   - 要实现 106 米长高圆寺站台的手柄连续移动、传送、平滑/分段转向与坐/站姿切换，**WP-06A-2 必须在应用侧驱动 `WorldCoordinateSystem.PlayerAnchorPose`**（反向平移/旋转 `worldRoot`），并结合 `HMDTrackingProvider` 实时读取用户当前头部水平朝向作为前进方向参考（**绝不旋转头部、绝不施加相机震动**）。
2. **`CollisionComponent` 的真实职责边界**：
   - `CollisionComponent`（配合 `ShapeResource` 与 `PhysicsWorldComponent`）负责**场景静态障碍物/道具的刚体碰撞与 `scene.rayCast(...)` / `scene.convexCast(...)` 射线查询**，不会自动阻止真实 HMD 穿墙或自动驱动玩家胶囊体。
   - 因此 WP-06A-2 需实现**轻量级应用侧玩家水平胶囊碰撞解算**（复用 `SpawnAndRecovery` 已解析的 31×2 站台障碍物盒 + 站台边界 `[-3.433, 3.433] × [-53.34, 53.34]`，并在需要高精度地面/传送落点检测时叠加 `CollisionComponent` + `scene.rayCast`）。
3. **无手柄纯手势操作（Hand Tracking）**：
   - 使用 `HandTrackingProvider` 的 `HandAim` / `HandPinch` 实现射线传送选点、捏合触发空间面板与点击时代切换，确保绝不依赖物理手柄作为唯一入口。
4. **WP-06A-3 复用契约**：
   - 直接复用 `docs/UI-DESIGN-SYSTEM.md`、`docs/SETTINGS-SCHEMA.md` 与 `docs/ITEM-CATALOG.json`，通过 `WorldCoordinateSystem.unityToWorld()` 落位道具与设施，使用原生 `CollisionComponent + InteractableComponent` 响应抓取与使用。

---

## 5. Vibe Lab 云端构建与打包架构评估

| 检查项 | 当前状态（WP-06A-1） | 对后续 Vibe Lab 发布的潜在限制与应对 |
|---|---|---|
| 独立离线 APK 体积 | **502.39 MB (`479.11 MiB`)**（含两时代完整 GLB 440.5 MiB + 样板 5.2 MiB + SDK/Compose ~33 MiB） | 单 APK 在 Android 规范（2 GB/4 GB）内完全合规；但若 Vibe Lab 云端构建或商店审核存在单包体积/Git 仓库上限（如 500 MB 阈值或大文件 Git LFS 限制），WP-06O 需将两时代共享纹理去重、压缩为 ASTC/KTX2、按空间分区拆包或移入 Spatial Editor `.bundle`，预计可将总资产体积压缩 50%～70% |
| 离线独立运行 | **100% 支持**（零联网、零外部下载依赖） | 符合独立应用要求 |
| 实验性 API 风险 | **未使用任何 `@Experimental*` API**（Manifest 未开启 `use_experimental_api`） | 零商店上架合规风险 |
| 构建可重复性 | 复用 `E:\XR-Dev` 固定 JDK 21 / Gradle / AGP 8.13.2 / Spatial BOM 6.3.4 | `./gradlew.bat :app:assembleDebug --no-daemon` 17s 稳定复现 |
