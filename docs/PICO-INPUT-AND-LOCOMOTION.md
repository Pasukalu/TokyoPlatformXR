# Tokyo Platform XR — PICO 输入与移动架构规范（PICO-INPUT-AND-LOCOMOTION）

> 适用平台：PICO Space Pro（Full Space 独立应用）
> SDK 基线：PICO Spatial SDK `6.3.4` + Kotlin `2.1.20` + Jetpack Compose + Stage（`StageStyle.Full`）
> 工程路径：`E:\TokyoPlatformXR\pico-spatial`
> 版本里程碑：WP-06A-2（统一输入、连续/传送移动、转向与舒适度、玩家碰撞、安全恢复、加载体验）

---

## 1. 设计目标与硬约束

1. **真实输入优先**：所有操作必须可由真实手柄/手势/头显触发；ADB 广播只能作为带 `TEST_HOOK` 标记的自动化辅助，绝不冒充玩家操作。
2. **绝不修改系统追踪**：不写回头部姿态、不强制转动头部、不震动摄像机、不强制眼高；只驱动应用侧玩家虚拟锚点 `PlayerAnchorPose`。
3. **坐标一致**：车站模型、光照、碰撞盒、安全点、传送落点与后续道具共用同一 `worldRoot` 变换；**只移动一个根节点**，绝不单独移动渲染模型。
4. **可验证几何**：玩家碰撞使用 manifest 障碍盒 + 站台边界 + 水平圆胶囊；不为 4,595～7,074 个渲染图元建复杂碰撞体。
5. **安全可回退**：任何位移前/后都做安全校验；只有当前位置不安全时才恢复，优先保留玩家原安全位置与水平朝向。

---

## 2. SDK 6.3.4 输入能力（AAR 签名 javap 核实 + 模拟器实测）

| 能力 | API | 核实方式 | 本机模拟器实测 |
|---|---|---|---|
| 手柄位姿 | `ControllerTrackingProvider.dataFlow/latestData` → `ControllerTrackingData.left/right: ControllerPose(position, rotation)` | AAR `tracking-6.3.4.aar` javap | `start=PENDING support=DEVICE_NOT_SUPPORTED`（模拟器不向应用暴露手柄追踪） |
| 手柄按键/摇杆/扳机/握持 | `addControllerActionListener { ControllerActionData }`，`ControllerAction` 含 `thumbstickValue(x,y)` / `triggerValue` / `gripValue` / `x/y/a/bButtonPressed` / `thumbstickPressed` | 同上 | 事件链路就绪；模拟器无真实手柄数据，无法注入摇杆 |
| 手势瞄准/捏合 | `HandTrackingProvider.dataFlow` → `HandTrackingData.leftAim/rightAim: HandAim(aimPose, aimValue, isReady)`、`leftPinch/rightPinch: HandPinch(pinchPose, pinchValue, isReady)` | 同上 | `start=PENDING support=WITHOUT_PERMISSION`（当前 APK 未声明手部追踪权限；模拟器也不提供摄像头手势） |
| 头显位姿 | `HMDTrackingProvider.dataFlow` → `HMDTrackingData.hmdPose: HMDPose(position, rotation)` | 同上 | `start=SUCCESS support=SUPPORTED state=STARTED`；日志 `HMD_POSE_BASIS pos=(0,0,0) yaw=0 forward=(0,0,-1)` |
| 每帧更新 | `SpatialView(update = …)` / Compose `withFrameNanos` | 官方示例与实测 | `SpatialView.update` 实测只在场景更新时触发（`frames` 不增长），最终改用 `withFrameNanos` 帧时钟 |
| 数学 | `Quat.rotateVector`、`Quat.toEulerAngles`、`EulerAngles.radianToDegree`、`Vector3.normalize` | foundation AAR javap | 用于“Stage 前方 = (0,0,-1)”的方向计算，运行日志与预期一致 |
| 场景射线（预留） | `Scene.rayCast(origin, dir, maxDistance, CollisionCastHitMode, CollisionGroup, referenceEntity)`；`CollisionComponent` + `ShapeResource.createBox/createCylinder/...` | core AAR javap | 本轮传送/按钮使用**可验证解析几何**（地面平面 + 射线-球求交），避免依赖模拟器不稳定的原生碰撞数据；官方碰撞体接入留 WP-06A-3 设施交互 |

> **重要事实**：模拟器向应用暴露的输入是**系统级 pointer/gaze-pinch**，而不是应用级 Controller/Hand Provider 数据。因此“真实输入验收”以 `pico-cli emulator input tap --source eye_hand` 的 GAZE_PINCH 事件到达 Compose 面板为准；手柄/手势 Provider 的真实运行验证需 PICO Space Pro 真机。

---

## 3. 模块职责

包：`com.pasukalu.tokyoplatformxr.input`、`…locomotion`。

| 模块 | 文件 | 职责 |
|---|---|---|
| 输入类型/日志 | `input/InputTypes.kt` | `DominantHand`、`LocomotionMode`、`TurnMode`、`TrackedRay`、`MoveIntent`、`InputActionSink`、`InputLog`、方向数学 |
| 手柄输入 | `input/ControllerInput.kt` | 官方 Provider 生命周期、位姿/动作缓存、SupportState 日志 |
| 手势输入 | `input/HandTrackingInput.kt` | 官方 Provider 生命周期、捏合/瞄准数据与真实能力状态 |
| 头显输入 | `input/HeadPoseProvider.kt` | 只读头显位姿与 Stage 水平偏航 |
| 交互射线 | `input/InteractionRay.kt` | 手柄/手势/头显三类射线构建、地面交点、世界方向换算、来源标注 |
| 动作路由 | `input/InputActionRouter.kt` | 摇杆死区、按键沿检测+冷却、捏合沿检测、连续意图、TEST_HOOK 注入 |
| 移动控制 | `locomotion/LocomotionController.kt` | 锚点权威状态、连续移动、分段/平滑转向、传送提交、安全校验、低帧率钳制、UI 节流发布 |
| 碰撞 | `locomotion/PlayerCollision.kt` | 水平圆胶囊 vs manifest 障碍盒 + 站台边界，轴分离滑动，子步防穿透 |
| 传送指示 | `locomotion/TeleportController.kt` | 薄圆盘落点标记，有效绿/无效红 |
| 3D 交互探针 | `locomotion/InteractionButton.kt` | 可被真实射线命中的测试球（`RAY_HIT → BUTTON_PRESSED → ACTION_EXECUTED` 三段日志），眼高自适应 |
| 加载背景 | `locomotion/LoadingBackdrop.kt` | 320m 天空穹顶（<1MB 资源），加载/失败期间避免纯黑虚空 |
| 安全恢复 | `runtime/SpawnAndRecovery.kt`（扩展） | manifest 解析、原始障碍盒、边界、最后安全点、最近已证安全点、恢复顺序 |
| 世界总控 | `runtime/WorldSceneController.kt`（扩展） | Provider 生命周期、每帧 tick、射线/传送预览、面板与 ADB 命令、加载背景、状态发布 |
| 原生面板 | `ui/StationControlPanel.kt`（扩展） | 输入状态、加载阶段+秒数+不定进度、移动/转向/舒适度入口、交互测试按钮 |
| 帧驱动 | `content/HomeStage.kt` | `withFrameNanos` 每帧调用 `onFrameTick()` |

---

## 4. 输入映射（默认，全部真实生效）

| 输入 | 动作 | 备注 |
|---|---|---|
| 左摇杆 / 触摸板 | 连续移动（前/后/左/右） | 死区 0.15，默认速度 1.5 m/s，模长归一化 |
| 右摇杆左右 | 分段转向（SNAP）或平滑转向（SMOOTH） | 分段默认 30°，可选 45°/15°，冷却 280ms；平滑默认 65°/s |
| 右扳机（沿） | 主交互 | 连续模式=射线按测试球；传送模式=确认落点 |
| 右握持（沿） | 切换连续 ↔ 传送移动 | 真实生效，面板同步 |
| 右 A/B 键（沿） | 主交互（备用） | |
| 左 A/X/Y 键（沿） | 显示/隐藏原生面板 | |
| 左摇杆按下（沿） | 返回出生点 | 保留当前朝向 |
| 右手捏合（沿） | 主交互 | 无手柄等效入口 |
| 左手捏合（沿） | 显示/隐藏面板 | 无手柄等效入口 |
| 头部水平朝向 | 移动方向参考；头显射线降级来源 | 只读，不写回 |

---

## 5. 坐标与移动数学

坐标空间与 WP-06A-1 完全一致：

1. `Stage`：右手系米制，+X 右、+Y 上、+Z 朝向用户，用户默认面朝 `-Z`。
2. `WorldSpace`（glTF 车站）：Y=0 为站台地面；出生点 `(2.36, 0, 10.26)`；范围 `x∈[-3.433, 3.433]`、`z∈[-53.34, 53.34]`。
3. `PlayerAnchorPose(worldPosition, worldYawDegrees)`：应用侧唯一权威玩家锚点。

世界根反解（WP-06A-1 公式，WP-06A-2 逐帧复用）：

```text
stagePos = R_y(-yaw) · (-anchorPos)
stageRot = Quat(Y, -yaw)
```

连续移动（头部朝向参考）：

```text
forwardWorld = R_y(headWorldYaw) · (0,0,-1)
rightWorld   = R_y(headWorldYaw) · (1,0,0)
delta        = (forward·stickForward + right·stickStrafe) · speed · dt
anchor.pos  ← collision.resolve(anchor.pos, delta, era)
```

- `headWorldYaw = anchorYaw + hmdStageYaw`（Stage 内头部偏航 + 锚点偏航）。
- 转向：`SNAP` 直接改 `anchorYaw ± snapDeg`；`SMOOTH` 按 `rate · 65°/s · dt` 逐步积分。
- 低帧率保护：`dt > 0.3s` 时按 `0.1s` 计算（配合 0.25m 子步碰撞，避免瞬移与穿透）；日志 `FRAME_HITCH_SPIKE`。

---

## 6. 玩家碰撞

- 玩家：水平圆，半径 `0.28 m`；地面恒定 y=0（站台为平面）。
- 障碍：`2026/2126-full-manifest.json` 的 31 个 `obstacles` 盒（柱、座椅、售货机、灯箱、墙体等），保存**原始半宽/半深**，查询时按玩家半径膨胀。
- 边界：`x∈[-3.433+0.34, 3.433-0.34]`、`z∈[-53.34+0.34, 53.34-0.34]`（半径 + 6cm 内缩）。
- 解算：轴分离滑动（先 X 后 Z），单帧位移按 ≤0.25m 拆分子步（最多 6 步），斜向撞墙可沿墙滑动。
- 实测（NVIDIA 模拟器，2026/2126）：从 `(1.5, 8.0)` 向 -X 移动，停在 **x≈0.46**（柱半宽 0.175 + 半径 0.28），日志 `COLLISION_BLOCKED axis=(true,false)`；边界处停在 **x≈3.08**（上限 3.093）。

---

## 7. 传送

- 落点：`TrackedRay`（优先主导手手柄 → 手势 → 头显）× 地面平面 `y=0`（Stage 空间），要求 `dir.y < -0.05`、距离 0.25～12m。
- 有效性：站台边界内、不在障碍盒内（含玩家半径）、距当前锚点 ≤ 9m；否则标记红色并显示原因。
- 提交：仅主交互（扳机/捏合）时执行，更新锚点并记录安全点；指示器为绿色圆盘，无效红色。
- 舒适：传送为瞬时位移 + 输入冷却（280ms），不做强制转头/震动；全屏渐暗遮罩因 SDK 缺少官方 Overlay 入口，按“未实现（WP-06A-3/06UI）”记录，不以假动画冒充。
- 实测：合法落点 `(1.5, 8.0)`、`(1.41, 7.50)` 执行成功；`(10, 0)` 拒绝 `out_of_bounds`；`(0, 8)` 拒绝 `inside_obstacle`；超距拒绝 `too_far`。

---

## 8. 安全恢复

顺序（仅在当前位置不安全时触发）：

1. 当前位置（若安全）→ 保留；
2. 最后一次验证安全的锚点 `lastSafeAnchor`；
3. 最近的已证安全点（4 个双时代开阔点中最近的）；
4. 原版出生点 `(2.36, 0, 10.26)`。

- 时代切换：加载前后各验证一次；不安全才恢复，保留水平朝向。
- 越界/卡入：每帧 `ensureSafeOrRecover()` 兜底；恢复日志 `SAFETY_MOVE_RECOVERY` / `SAFETY_RELOCATE`。
- 实测：时代切换 `ERA_SWITCH_KEEP_POS`（安全保留）；传送拒绝路径不改变位置。

---

## 9. 加载体验

- 加载前：玩家仍可自由转头（HMD 追踪不中断），输入影响位置的动作被暂停。
- 背景：释放旧模型前先创建低成本天空穹顶（目标时代 50KB PNG + 320m 球），避免纯黑虚空；实测加载期截图可见天空与面板。
- 面板：显示“正在加载 <年> 车站…”、真实阶段文案（释放旧资源/异步加载）、已等待秒数、12 段不定进度条（不编造百分比）、失败时重试/降级样板按钮。
- 资源：严格执行单时代独占；**绝不**同时保留两份完整 GLB；加载完成后销毁背景穹顶。
- 实测：2026 冷启 92,987ms（PSS 602.9MB）；2126 加载 132,704ms（PSS 948.4MB）。

---

## 10. 帧率与性能（模拟器实测，非真机结论）

- 静止时 `withFrameNanos` 约 60fps（3.5s 内 211 帧）。
- 移动/转向时每次 `worldRoot` 变换更新会触发原生大场景同步，模拟器实测出现 0.2～0.5s 卡顿（`FRAME_HITCH_SPIKE`），有效连续移动速度明显低于 1.5m/s（约 0.4～0.8m/s）。
- 已做缓解：复用 `TransformComponent` 数值 setter；面板状态 2s 节流；低帧率位移上限 0.1s；碰撞子步防穿透。
- **不得**将上述模拟器帧率/耗时等同于 PICO Space Pro 真机性能；真机性能与舒适度仍待验证（WP-06A-2 无真机）。

---

## 11. 验证矩阵（NVIDIA 模拟器，官方 `-gpu angle_indirect`）

| # | 项目 | 方式 | 结果 |
|---|---|---|---|
| 1 | NVIDIA 启动 | `tools/pico/start-emulator-nvidia.ps1` | ✅ 选中 RTX 5080 |
| 2 | 冷启动 | `am start` + `LOAD_OK` | ✅ 2026 92.99s |
| 3 | 2026 完整场景 | 截图 | ✅ 车站/天空/面板正确 |
| 4 | 手柄输入事件 | 官方 Provider | ⚠️ 模拟器不暴露（DEVICE_NOT_SUPPORTED），真机待验证 |
| 5 | 真实射线按钮点击 | `pico-cli input tap --source eye_hand` → Compose | ✅ `BUTTON_PRESSED`/`ACTION_EXECUTED`，`panelPresses=1` |
| 6 | 前后左右移动 | TEST_HOOK 同代码路径 | ✅ 2026 前移 1.64m/2.5s；2126 1.5m/2s |
| 7 | 斜向移动 | TEST_HOOK | ✅ 位置同时变化 |
| 8 | 分段转向 | TEST_HOOK / 面板 | ✅ ±30° |
| 9 | 平滑转向 | TEST_HOOK rate ±1 | ✅ yaw 0→-126.6°（1.5s 注入，模拟器卡顿导致略超） |
| 10 | 传送移动 | TEST_HOOK + 面板 | ✅ 合法落点执行；非法落点拒绝 |
| 11 | 障碍物碰撞 | 柱体 | ✅ 停在 x≈0.46（2026）/0.51（2126） |
| 12 | 站台边界 | 边界处 | ✅ x≈3.08 |
| 13 | 返回出生点 | 面板/命令 | ✅ 回到 (2.36, 10.26) |
| 14 | 安全时代切换 | 2026↔2126 | ✅ 保留安全位置，加载 132.7s |
| 15 | 加载期间反馈 | 实拍 | ✅ 天空背景 + 加载文案 + 秒数 |
| 16 | 暂停/恢复 | HOME | ⚠️ 部分：PICO OS 6 弹出系统确认框，Activity 未进入 ON_PAUSE（已知） |
| 17 | 连续运行 | 会话 | ✅ 模拟器累计 42 分钟、多轮加载/切换零崩溃 |
| 18 | 2126 回归 | 移动/碰撞/交互 | ✅ 通过 |

---

## 12. 未验证与后续接口

**未验证**：PICO Space Pro 真机手柄/手势/舒适度、全屏舒适遮罩、真实帧率与功耗、座椅/拾取（WP-06A-3）。

**下一阶段接口**（WP-06A-3 复用）：

- `InputActionSink` / `TrackedRay` / `InputActionRouter`：将 `onPrimaryAction(ray)` 扩展为设施/道具 `InteractableComponent` 命中分发。
- `InteractionRay`：接入官方 `CollisionComponent + InteractableComponent + HoverEffectComponent` 与 `Scene.rayCast`。
- `PlayerCollision` / `SpawnAndRecovery`：供座椅、门、售货机、检票机与跨时代道具共用。
- `LocomotionController`：提供 `anchor` 安全点供座椅/传送/演出使用；`CinematicTransitionHooks` 预留 WP-07A。
- `LocalSettingsStore`：新增 `tp_cfg_move_mode`、`tp_cfg_turn_mode`、`tp_cfg_turn_degrees`、`tp_cfg_dominant_hand`、`tp_cfg_comfort_mode` 等键的持久化（WP-06A-3）。
