# Tokyo Platform XR · 当前状态

**UNITY-XR-V5.5 · 2026-12-15 · 无手柄首次游玩修复 5.5.1 / 551 已构建，未安装，待真机验收。**

- 镜像 `unity-xr-v5.5`，源码 `6a1be03`，接管基线 `95042df`。开发目录与镜像见 [AGENTS](AGENTS.md)。[修复报告](reports/UNITY-XR-V5.5-FirstTrip-report.md) · [候选 APK](builds/UNITY-XR/Koenji-XR-V5.5.1.apk) · [SHA256](builds/UNITY-XR/Koenji-XR-V5.5.1.apk.sha256)。
- 教程能从提前穿越恢复，主动放下和自动归位独立判断。支持原地完成，邮局占地受阻时先提示。单手腕环、近场拿放、按下与松开判定和咖啡提示环已更新。包名、签名、存档版本未变。5.4 / 5.5 原 APK 和 VRCW 哈希复核通过。
- Editor 六场景、双线六进程、PlayCheck、20 轮合成手势和十步练习通过。部分 Editor 进程有 Search 索引异常。日志 `logs/V55/first/run-20261215-183318`。复跑 `pwsh -File tools/v55-first-trip.ps1`。构建选项 `-Build` 拒绝覆盖现有候选。
- **下一步** 在 B3110 用新 QA 槽验证单手首次游玩、提前穿越、丢手和退出续玩。设备脚本 `tools/v55-device.ps1` 用 `-FirstTrip` 校验 551，默认仍为 550。未运行 PICO 模拟器、551 真机测试、实际旧档升级或持续性能验证，未达到发行验收。
- 最近的真机记录仍是 550，见 `logs/V55/device-20261215-152418`。前台最后有效检查 342.42 / 365 秒，2026 和 2126 游戏窗口平均 62.7 / 70.6 FPS。VRChat TideCandidate 保持原状态，客户端、PCVR、多人、晚加入与 PlayerData 尚未验证。
- **星鯨楽堂（VRChat 世界）** 2026-12-18 完成 HOSHIKUJIRA-V1：正式包 `builds/Hoshikujira/release01`、个人设置 PlayerData 持久化、首次到访三步引导、长音频内存压缩、画质自动档。Editor 与 ClientSim 通过；客户端、PCVR、多人、晚加入因 SDK 未登录未运行。[报告](reports/HOSHIKUJIRA-V1-report.md) · [交接](handover/HOSHIKUJIRA-V1.md) · 复跑 `pwsh -File tools/hoshikujira.ps1`。
