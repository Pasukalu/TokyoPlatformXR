# Tokyo Platform XR — PICO 原生交互架构规范（PICO-INTERACTION-ARCHITECTURE）

> 适用平台：PICO Space Pro（Full Space 独立应用）
> SDK 基线：PICO Spatial SDK `6.3.4` + Kotlin `2.1.20` + Jetpack Compose + Stage（`StageStyle.Full`）
> 工程路径：`E:\TokyoPlatformXR\pico-spatial`
> 版本里程碑：**WP-06A-3**（正式空间菜单、设置持久化、统一三维交互、座椅、物品与生活化设施）
> 前置规范：`docs/PICO-RUNTIME-ARCHITECTURE.md`、`docs/PICO-INPUT-AND-LOCOMOTION.md`、`docs/UI-DESIGN-SYSTEM.md`、`docs/SETTINGS-SCHEMA.md`、`docs/ITEM-SYSTEM-SPEC.md`、`docs/ITEM-CATALOG.json`

---

## 1. 总体目标与边界

WP-06A-3 将 PICO 端从“可移动的完整车站”推进到“可实际游玩的原生空间应用”：

1. **正式空间菜单**（9 分类）替换诊断面板；诊断信息迁入独立开发者页（默认隐藏）。
2. **设置持久化**（SharedPreferences v2，防抖写入、范围钳制、版本迁移、恢复默认不触碰存档）。
3. **统一三维交互**：`CollisionComponent + InteractableComponent + HoverEffectComponent + ShapeResource + Scene.rayCast` 统一注册、命中、悬停与分发。
4. **座椅、物品与设施闭环**：6 座长椅、售货机→拾取→开封/饮用→回收、验票机、报纸/照片观察、手电筒开关。
5. **输入优先级与单次动作**：菜单 > 手持物品使用 > 设施 > 传送；同一次按下只执行一个动作。
6. **发行构建隔离**：ADB 测试广播仅在 debug 构建注册，release 构建不接受外部测试控制。

不改动：VRChat 工程、NVIDIA 驱动、模拟器安装、完整车站 GLB 资产、PICO 系统全局菜单。

---

## 2. SDK 事实（AAR javap 核实 + 模拟器实测）

| 能力 | API | 本机验证 |
|---|---|---|
| 碰撞命中体 | `CollisionComponent(listOf(ShapeResource.createBox(Vector3 全尺寸)), PhysicsMaterialResource())`、`CollisionResponseMode.TRIGGER_FULL` | 编译通过；16 个设施/物品命中体创建成功 |
| 用户交互标记 | `InteractableComponent()` | 编译通过并挂载 |
| 悬停反馈 | `HoverEffectComponent()` | 编译通过；系统日志出现 `HOVER_ENTERED … LaunchActivity` |
| 程序化射线 | `Scene.rayCast(origin, dir, maxDistance, CollisionCastHitMode.NEAREST, CollisionGroup(...), referenceEntity)` | 编译通过；命中结果按 `entity.id` 映射；未命中时退化为解析几何并记录 `RAY_FALLBACK_GEOMETRIC` |
| 手部追踪 | `HandTrackingProvider` | 模拟器 `WITHOUT_PERMISSION`；已声明 `com.picovr.permission.HAND_TRACKING` 并通过 `pm grant` 授权（真机流程待验证） |
| 空间 UI | `AttachmentPanel` + Compose | 菜单/备用入口/HUD 三个原生面板 |
| 音频 | Android `AudioTrack` 程序化合成 | 按钮/拾取/开罐/回收/验票/座椅/传送音效按 master×分类音量播放 |

> 说明：模拟器不向应用暴露手柄/手势 Provider（`DEVICE_NOT_SUPPORTED` / `WITHOUT_PERMISSION`），真机手柄与手势验收仍需 PICO Space Pro。

---

## 3. 模块结构

包：`com.pasukalu.tokyoplatformxr`。

| 模块 | 文件 | 职责 |
|---|---|---|
| 设置 | `runtime/LocalSettingsStore.kt` | SharedPreferences v2、防抖保存、钳位、迁移、恢复默认（不触 `tp_save_*`） |
| 音频 | `audio/AudioBus.kt` | 程序化短音效、master×分类音量、失败不影响交互 |
| 统一交互 | `runtime/InteractionRegistry.kt` | 官方组件挂载、官方 rayCast 优先、解析几何兜底、hover 状态、按 entity.id 分发 |
| 设施 | `runtime/Facilities.kt` | 售货机/回收箱/验票机/菜单终端/置物托盘/6 座椅标记，按时代分组启用 |
| 物品 | `items/ItemSystem.kt` | 解析 `assets/config/item-catalog.json`；spawn/拾取/使用/放下/回收/重置/时代处理；饮品池上限 4 |
| 座椅 | `locomotion/SeatController.kt` | 6 座坐标（VRChat→PICO 转换）、入座/离座、时代切换强制退出、本地开关 |
| 输入路由 | `input/InputActionRouter.kt` | 主导手感知的摇杆/扳机/握持/捏合映射；单次动作去重；菜单优先 |
| 世界总控 | `runtime/WorldSceneController.kt` | 生命周期、帧循环、输入优先级、菜单/HUD 位姿、加载、时代同步、测试入口（debug） |
| 正式菜单 | `ui/SpatialMenu.kt` | 9 分类 + 独立开发者诊断页 + 常驻菜单备用胶囊 |
| 舞台入口 | `content/HomeStage.kt` | 三个 AttachmentPanel（菜单/备用入口/性能 HUD）+ `withFrameNanos` 帧驱动 |

---

## 4. 输入优先级与竞争消除

`InputActionRouter` 在每次按下沿只调用一次 `sink.onPrimaryAction(ray)`；`WorldSceneController` 按以下顺序决策并 **return**：

1. **菜单打开** → 主交互交给 Compose 指针，应用级射线不再执行任何设施/物品动作（避免双重触发）。
2. **就座中** → 主交互 = 站起。
3. **射线命中设施/物品** → 执行该对象唯一 `onActivate()`（售货机/回收箱/验票机/座椅/拾取）。
4. **手持物品** → 使用（状态机循环）。
5. **传送模式且有待确认落点** → 传送。
6. 否则记录 `PRIMARY_NO_TARGET`，不执行任何行为。

同一按下不会同时触发“菜单 + 设施 + 传送”；按钮/捏合共享 `primary` 去重键，菜单键独立 `menu` 键。

---

## 5. 菜单信息架构（9 分类）

| 分类 | 已实现真实功能 | 明确未开放 |
|---|---|---|
| 探索 | 时代切换、返回出生点、连续/传送、速度、平滑/分段、分段角 | 14.65s 演出 → WP-07A |
| 声音 | 主 / 交互音效 / 环境 / 演出音量（实际作用于合成音源） | BGM、列车、广播、脚步 → WP-07C |
| 画质 | 主方向光实时阴影开关、性能 HUD 开关 | 雾/反射/水体/粒子/LOD/后期 → WP-06R / WP-08 |
| 舒适度 | 温和模式、本地座椅互动开关、操作引导开关 | 全屏舒适遮罩无官方 Overlay 入口 |
| 互动 | 手持状态、座椅状态、离座/回出生点、物品重置、交互优先级说明 | 扩展 15～25 物品 → 后续迭代 |
| 摄影 | 摄影模式（隐藏提示与非必要 UI）、推荐机位 | 原生相机取景/滤镜 → 系统能力 |
| 系统 | 三语切换、恢复默认设置、开发者诊断入口、版本与操作说明 | 存档/成就 → WP-07S |
| 性能 | 实测 FPS/帧时间/PSS/峰值、加载耗时、HUD 开关 | 性能剖析工具 → 后续 |
| 图鉴 | 占位（0/12+） | 百年记忆/图鉴/小游戏 → WP-07G |

菜单关闭后仍有两个稳定入口：**出生点前方常驻“空间菜单”胶囊**（Compose 指针，任何设备可点）与 **3D 菜单终端**（手柄/手势主交互，真机验证）。开发者诊断页只在菜单内部进入，默认隐藏。

---

## 6. 设置持久化

- 文件：`SharedPreferences("tp_cfg")`；Schema Version `2`。
- 键：`tp_cfg_lang`、`tp_cfg_vol_master/ambient/sfx/cinematic`、`tp_cfg_move_mode`、`tp_cfg_move_speed`、`tp_cfg_turn_mode`、`tp_cfg_turn_degrees`、`tp_cfg_dominant_hand`、`tp_cfg_comfort_mode`、`tp_cfg_photo_hide_hints`、`tp_cfg_show_guide`、`tp_cfg_seat_interact`、`tp_cfg_gfx_shadows`、`tp_cfg_gfx_fps_hud`、`tp_cfg_dev_unlocked`、`tp_cfg_debug_ball`、`tp_cfg_ver`。
- 写入：400ms 防抖 + `apply()`；退出/暂停时 `flushNow()`。
- 读取：全部钳位（音量 0～1、速度 0.5～3.0、分段角 15/30/45、枚举仅合法值）。
- 迁移：v0/v1→v2 用安全默认值补齐新键，不删除旧偏好。
- 恢复默认：只删除 `tp_cfg_*`，绝不触碰未来 `tp_save_*` 剧情/图鉴/成就。

---

## 7. 统一三维交互

- 每个可交互对象 = 实体 + `ModelComponent`（简易几何表示）+ `CollisionComponent`（盒形）+ `InteractableComponent` + `HoverEffectComponent`。
- 注册项包含稳定 id（`facility:...` / `item:...`）、语义 `kind`、世界坐标中心、命中半径、三语文案、唯一激活回调。
- 命中：`Scene.rayCast` 在 Stage 空间查询，按 `entity.id` 映射注册项；无结果时解析几何射线-球求交兜底并记录来源，绝不冒充官方命中。
- 手持物品时临时移除其命中体，避免挡住设施/菜单射线；放下后恢复。
- 时代切换：设施按时代分组启用/隐藏并同步命中体；物品按 `eraScope` 归位/隐藏/跨时代保留；座椅强制安全退出。

---

## 8. 座椅

- 6 座坐标来自 VRChat `WP06B2SceneAssembler.CreateBenchSeat`，按 `gltfX = -unityX` 转换、偏航取反。
- 入座：锚点移动到座椅位置与朝向，阻塞移动/传送，保留真实头部追踪与眼高；离座：回到座椅前方安全点。
- 时代切换：若当前座椅不属于目标时代，加载前强制退出。
- 本地开关 `tp_cfg_seat_interact` 只影响本应用；真机舒适度待验收。

---

## 9. 物品与设施闭环

- 物品池：4 款饮品共享上限 4；其余固定单实例。状态机：`sealed → opened → half_drunk → empty`（饮品）；车票/交通卡/报纸/照片翻面或折叠；手电筒开/关（视觉光束，真实照明留 WP-06R）。
- 设施：2026 售货机出货 → 拾取 → 使用 → 2026 回收箱回收（闭环）；验票机识别手持车票/交通卡并给出本地模拟反馈；2126 售货机为断电损毁提示（无假出货）。
- 重置：仅归位未手持物品，保护正在使用的道具；时代切换按 `eraScope` 处理。

---

## 10. 开发诊断与发行隔离

- 开发者诊断页：Provider 状态、注册/物品状态、锚点/头显偏航、帧率/帧时间、射线与命中来源、最后动作、音频/音量、测试入口状态；默认隐藏。
- 调试球默认隐藏，仅开发者页可开启。
- ADB 广播接收器仅当 `BuildConfig.DEBUG && BuildConfig.ALLOW_TEST_HOOKS` 时注册；release 构建 `ALLOW_TEST_HOOKS=false`，不注册接收器，不接受任意外部测试控制命令。
- 所有自动化命令日志带 `TEST_HOOK` 来源，与真实手柄/手势/eye-hand 分别记录，不混用验收层级。

---

## 11. 已知限制（不在本阶段伪造）

1. 模拟器不暴露手柄/手势 Provider；真机手柄、座位舒适度、手势抓取需 Space Pro 验收。
2. 本机无 RGB 摄像头，无法在模拟器启用官方手势；未强制开启摄像头。
3. 全屏舒适遮罩无官方 Overlay API，未实现。
4. 移动时 `worldRoot` 大场景原生同步在模拟器存在 0.2～0.5s 卡顿；真机待测。
5. 物品外观为简易原创几何占位（无 Unity 原生道具导出），美术资产留后续；交互语义、状态机与闭环已实现。
6. 手电筒为视觉光束开关，未接入真实聚光灯阴影（WP-06R）。
7. 完整空间音频（列车/广播/脚步）留 WP-07C；当前为程序化短音效。
