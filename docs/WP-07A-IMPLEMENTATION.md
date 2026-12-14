# WP-07A 电影式时空穿越实施说明

> 本交付文件由 **WP-06R 收尾阶段** 从 Astra 成稿的 `docs/WP-07A-TASK.md` 原样继承，仅增加交付头，避免重复维护。
> WP-06R 只完成研究、实验与实施书，**未启动 WP-07A**；文中“待执行/建议/未验证”均保持原意，不得视为已实现。
> 依据：`docs/RENDERING-ARCHITECTURE.md`、`docs/PERFORMANCE-BASELINE.md`、`docs/RENDERING-CAPABILITY-MATRIX.md`、`reports/WP-06R-report.md`。

# WP-07A 独立任务书 · 14.65 秒时空事件

**待执行。** 在 `E:/TokyoPlatformXR` 先读 AGENTS.md、STATUS.md、docs/ROADMAP.md、ORIGINAL-RENDERING-ANALYSIS.md、INTERACTION-SPEC.md、ASSET-LICENSES.md 及 WP-06O 就绪接口报告。只开发 PICO 原生 Full Space 与 VRChat Windows PC。固定上游 `77e10dba6e52ea762614c1d0130e032cb2667e5c` 不修改。单 Agent，禁 Computer Use、上传、改驱动、改渲染管线或新增普通运行时 MonoBehaviour。每项故障最多两轮修复。

## 产物和接入点

1. 在 `tools/wp07a/` 编写 `timeline.json`、确定性采样器与逐时间点对照。参照 `upstream/tokyo-platform/src/transit.ts`、`chronology.ts`、`singularity.ts`、`lift.ts`、`audio.ts`、`illumination.ts`、`optics.ts` 及 `main.ts`。同一时间输入生成速度、天空暗化、日蚀半径、碎片相位、侵蚀、声音包络和时代。保留原作署名并逐项核音频许可。未确认的录音以原创或自制声音替代。
2. PICO 路径 `pico-spatial/app/src/main/java/com/pasukalu/tokyoplatformxr/`。新建 `runtime/CinematicTimeline.kt`，由 `runtime/WorldSceneController.kt` 持有，衔接 `runtime/AssetManager.kt` 和 WP-06O 的就绪快照，复用 `audio/AudioBus.kt`、`locomotion/SeatController.kt`、`items/ItemSystem.kt`、`ui/SpatialMenu.kt`。维持现有设置持久化与三语。预解码、复用有界音源和声音总线，禁止每帧创建 AudioTrack。
3. VRChat 路径 `vrc-world-test/Assets/TokyoPlatform/`。保留 `Scripts/TokyoEraController.cs` 唯一所有者和 Manual 同步，沿用 `Scripts/CinematicTimelineStub.cs` 的 OnEraTransitionStarted / Completed 接口，替换占位行为时迁移原引用。用 `Editor/WP06B2SceneAssembler.cs`、`WP06PSceneAssembler.cs`、`WP06BBuildGate.cs` 装配独立 `WP07A/Probe.unity`，运行时仅 UdonSharp、允许组件和支持立体的材质。保留原 0.6 s 快速切换分支。

## 时间、画面和声音

**设计取舍。** 原作事件时钟 14.65 s，age 从约 12.15 s 用 3.35 s 积分到 1。为满足产品整段 14.65 s，建议前 12.15 s 保持原速，令 `age=clamp((t−12.15)/2.50,0,1)`。原作采样器另保留到 15.50 s 作为差异对照，不能静默声称完全等时。声音包络跟随调整后的 age，原始音频尽量按正常音高播放。

|时间 s|实施要求|
|---|---|
|触发前|故事模式仅一次。准备目标脚下和可见区、碰撞、代理、天空、光场、音效和材质预热。就绪后在车头越过 Z+6 等条件触发，若错过则安全安排下一次经过。准备中原时代可活动。禁止先起表再载入整个 GLB|
|0…1.30|固定 impactZ，车速 14.85×[1−S(.05,1.12)+S(12.25,12.91)]。以独立轨道时钟计算位移。0.47…1.30 压暗街声与日光，玩家头和手保持自由|
|1.30…2.95|保留轮廓与导向标识。2.05 开始揭示盘面，0.9 秒形成。音频 cue 从演出绝对偏移播放|
|2.95…10.94|空间固定的日蚀与薄光环，碎片按稳定种子、世界锚点和时间解析求值。盘面乘 `1+0.12*sin(4.6u)*exp(−1.57u)`，u=max(0,t−2.94)。提供弱光、低动态版本|
|10.94…12.25|盘面消退，12.15 开始时代侵蚀。以车站空间坐标和共同随机种子让远处先切，两时代采用互补裁切。12.17…12.99 恢复日光|
|12.25…14.65|轨道时钟复速，近区逐步完成。碰撞保持单一权威，脚下安全校验后只切一次。14.65 终态同帧可操作，注销旧时代特效和资源引用，不插加载屏|

S 为按 t 取 smoothstep。使用解析计时或积分曲线表，不能靠逐帧累加决定网络终点。声音参考 `audio.ts`，f=age²(3−2age)，音乐 1−f、街声 (1−f)(1−0.991×暗化)、树冠 f、通道声 sin²(π age)，原作漂移超过 0.18 秒重定位。淡化重定位避免爆音，f>0.82 后引入鸟鸣。玩家独立音量和静音优先。降特效仅改变本地画法，不改变时代、时钟与碰撞。禁止摇头、变眼高、强制转向和单眼屏幕冲击。空间菜单、手势与手柄、桌面键鼠及 PCVR 均可退出局部强刺激。

## 就绪、同步与失败恢复

- `准备 → 已预热 → 已排期 → 演出 → 终态`，每次请求带递增序号。单机使用单调时钟，挂起恢复后按设计冻结本地故事时钟或恢复到经验证的安全点。资源不足退回原时代，显示可以重试的原因。个人快速旅行允许中止本地演出且不重复发奖。
- VRChat 仅 Owner 在 OwnerHandleSwitchRequest 校验当前状态、冷却与目标，并写 syncedCurrentEra、syncedTargetEra、syncedTransitionState、syncedSequenceId、syncedServerTimeBase、syncedTransitionDuration 和必要的共享起点/种子，再 RequestSerialization。建议预告起点留网络提前量。接收端在反序列化和 ReconcileLocalFromSyncedState 按 `Networking.GetServerTimeInSeconds()−syncedServerTimeBase` 直接采样，负值预热，超过时长落终态。不要靠一次网络事件重播历史。
- 后加入者在已有状态重建当前相位，不补放错过的一次性声音。Owner 离开由继任者检查序号后延续时间，拒绝旧的延时回调，提交终态幂等，失败沿用重试。个别慢客户端先显示预装代理和安全碰撞，不阻塞其他人。跳过只改本地视听，服务器结算时刻不变。座椅退出与物品返还沿用原安全逻辑，避免多人重复回收。

## 验收及撤回

- 采样 0、0.47、1.12、2.05、2.95、6、10.94、12.15、12.25、12.99、14.65、15.50 秒，保存两端曲线、音频起点、首帧就绪以及与参考的差异。测试 30/60/90 Hz、长帧、重复请求、中止和恢复。逻辑终态误差不超过一个当地更新周期，额外等待 0，视觉连续、无双重碰撞、没有悬空或丢物。
- 两个独立 VRChat 客户端覆盖桌面与 PCVR，追加在 3、11、13.5 秒进入及 Owner 中途离开。建议排除启动网络抖动后相位差 P95≤100 ms，序号终态全员一致。确认本地静音、低刺激、摄影和菜单互不串改。PICO 模拟器和真机分开留证，真机覆盖无手柄。未具备硬件的项逐条留空。
- 快速切换继续可用。回滚时先停新请求和声音、释放挑战代次、恢复唯一原时代碰撞，再还原 TimelineStub、原场景和同步字段初值，重建基线。交付 `reports/WP-07A-report.md`、审查包、校验、时间采样和双端视频或帧序列，更新状态后停止。
