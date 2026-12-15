# UNITY-XR-V5.5 交接

Pasukalu · 2026-12-15 · 构建快照。真机已开始验证，进展以 [STATUS](../STATUS.md) 为准。

- 工程根目录 E:/TokyoPlatformXR，Git 镜像 E:/TokyoPlatformXR-git，分支 unity-xr-v5.5，源码提交 15528bb。上游固定 77e10dba6e52ea762614c1d0130e032cb2667e5c。此前 V5.4 报告与构建原位保留。
- PICO 的维护入口在 pico-unity/Assets/Koenji/Runtime、Assets/Tide 和 Koenji/Editor。使用现有 Station.unity 和 TidePost.prefab。旧 shared-assets/Tide/Src 不是本次运行时补丁的完整副本，请勿用旧生成器覆盖两端。
- V6 旅程在 Journeys/main 与 Journeys/qa-N 分离。调参入口为 StationGame.gestureSettings，普通用户默认不显示调试。QA 模式可从快捷 → 掌心 → QA 打开面板。
- V5.5 可执行文件与验证等级见[主报告](../reports/UNITY-XR-V5.5-report.md)。下一次实测按[集中验收表](../reports/UNITY-XR-V5.5-headset.md)验证。不要在此之前判定发行通过或转入后续原创世界。

## 验证入口

执行入口统一在[路线图](../docs/ROADMAP.md)。初版 Editor 证据在 logs/V55 下的 handsCold1 至 handsCold6、gesturePaths、handsInput、handsPlay、handsGrove 与 apkHands。两种重启顺序均通过，第 4 与第 5 个 Editor 进程间隔约 11 小时。这不代表头显持续运行。

设备安装和初测分别见 logs/V55/device-20261215-152359 与 device-20261215-152418。后者是中断样本，不能补填完整观察结果。原 VRChat 回执见 logs/V55/vrc-result.log。用 tools/v55-vrc.ps1 的 -Result 和 -Artifact 可离线核对现有导出。
