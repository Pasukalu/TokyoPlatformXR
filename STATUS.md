# Tokyo Platform XR · 当前状态

## 活跃项目：星鯨楽堂（VRChat 世界）

**HOSHIKUJIRA-V1 · 2026-12-18 · 当前唯一持续更新与推送至 GitHub 的项目。**

- 正式包 `builds/Hoshikujira/release01/Hoshikujira.vrcw`（41,696,851 B，`9864E900…`，回执 `qa=false`），工程入口 `research/ASTRA-02-worktree/vrc-world-test/Assets/Hoshikujira/Hoshikujira.unity`（镜像 `vrc-world-test/Assets/Hoshikujira/Hoshikujira.unity`）。
- 已完成个人设置 PlayerData 持久化、首次到访三步引导、长音频内存压缩、画质自动档。Editor（Compose / Stills / Proof / Sim）与 ClientSim 通过。
- VRChat 客户端、PCVR、多人、晚加入因 SDK 未登录未运行（退出码 `6`）。[报告](reports/HOSHIKUJIRA-V1-report.md) · [交接](handover/HOSHIKUJIRA-V1.md) · 复跑 `pwsh -File tools/hoshikujira.ps1`。
- 发行前需确认 `TokyoPlatform/Audio/train_wheel_loop.wav`、`Hoshikujira/Art/*.png`、`Hoshikujira/Sound/*.wav` 的生成来源。

### 候选修复 · 2026-12-24（未发布）
个人设置和首次到访进度改为在本地 `OnPlayerRestored` 后读写。慢加入时，先点过的控制项保持屏幕上看到的值，其余沿用旧档；仅完成过引导也能恢复，无需曾经改过设置。存档键和位布局不变。

复跑：`dotnet run --project tools/tests/HoshikujiraPersistence/Regressions.csproj`。此轻量夹具用真实 HKKey、HKRoom 和 SDK 替身验证事件顺序、首次到访、部分设置合并，**不代替** Unity/UdonSharp 编译、ClientSim、多人或 PCVR 实测。发行包仍是上面的 release01。

QA 清理仅归档本轮 `slot.txt` 指明的场景、meta 和对应 ClientSim PlayerData；其他测试槽保留，缺失或无效收据时不动文件。可用 `pwsh -File tools/tests/hoshikujira-qa-cleanup.ps1` 离线验证（模拟 Unity 启动，使用真实临时目录和文件）。

客户端 Stage 未登录时会保留延期退出码 6（包括混合多个 Stage）；延期后遇到真实错误优先报失败。退出码夹具：`pwsh -File tools/tests/hoshikujira-stage-results.ps1`。

## 已归档（不再更新）

### PICO 旗舰版 · UNITY-XR-V5.5（2026-12-15 归档）

- 归档状态：5.5.1 / 551 已构建，未安装，不再继续更新。镜像 `unity-xr-v5.5`，源码 `6a1be03`，接管基线 `95042df`。[修复报告](reports/UNITY-XR-V5.5-FirstTrip-report.md) · [候选 APK](builds/UNITY-XR/Koenji-XR-V5.5.1.apk) · [SHA256](builds/UNITY-XR/Koenji-XR-V5.5.1.apk.sha256)。
- Editor 六场景、双线六进程、PlayCheck、20 轮合成手势和十步练习通过（部分 Editor 进程有 Search 索引异常）。日志 `logs/V55/first/run-20261215-183318`。
- 最近真机记录为 550（`logs/V55/device-20261215-152418`），前台最后有效检查 342.42 / 365 秒，2026 / 2126 平均 62.7 / 70.6 FPS。未运行 PICO 模拟器、551 真机测试、实际旧档升级或持续性能验证。

### VRChat 主线 · TideCandidate（归档）

- 保持原状态，不再继续更新；客户端、PCVR、多人、晚加入与 PlayerData 尚未验证。
- 镜像另有与 `HOSHIKUJIRA-V1` 无关的预存差异（`CenturyMemoryArchive.cs`、`TidePost.cs`、`TideCandidate.unity`、`Tide/Lantern`、67 个 `SerializedUdonPrograms`），未同步。
