# UNITY-XR-V5.5 交接

Pasukalu · 2026-12-15 · 当前只交付离线候选，保持无手柄完整通关为本轮门槛。

- 工程根目录 E:/TokyoPlatformXR，Git 镜像 E:/TokyoPlatformXR-git，分支 unity-xr-v5.5，源码提交 15528bb。上游固定 77e10dba6e52ea762614c1d0130e032cb2667e5c。此前 V5.4 报告与构建原位保留。
- PICO 的维护入口在 pico-unity/Assets/Koenji/Runtime、Assets/Tide 和 Koenji/Editor。使用现有 Station.unity 和 TidePost.prefab。旧 shared-assets/Tide/Src 不是本次运行时补丁的完整副本，请勿用旧生成器覆盖两端。
- V6 旅程在 Journeys/main 与 Journeys/qa-N 分离。调参入口为 StationGame.gestureSettings，普通用户默认不显示调试。QA 模式可从快捷 → 掌心 → QA 打开面板。
- V5.5 可执行文件与验证等级见[主报告](../reports/UNITY-XR-V5.5-report.md)。设备恢复后按[集中验收表](../reports/UNITY-XR-V5.5-headset.md)验证。不要在此之前判定发行通过或转入后续原创世界。

## 离线复跑

在项目根目录使用 PowerShell 7，Unity 工程同一时刻只开一个实例。

```powershell
./tools/v55-editor.ps1 -InputOnly
./tools/v55-editor.ps1 -Grove
./tools/v55-editor.ps1 -Build -Grove
```

第一行只跑模拟交互与练习。第二行增加六进程旅程存储、场景回归和分区样板。第三行还会重新导入、烘焙并生成 V5.5 APK。在运行第三行前保留需要对照的 V5.5 候选。输出到 logs/V55/run-* 与 builds/V55。最终 Android 构建入口为 Koenji.Editor.KoenjiBuild.ApkV55，禁止使用旧 ApkV54 输出路径。

本轮按相同方法分批执行。整合版最终证据为 handsCold1 至 handsCold6、gesturePaths、handsInput、handsPlay、handsGrove、apkHands。第 4、5 进程之间间隔约 11 小时，按同一隔离编号完成恢复。Editor 测试不会写入正式旅程。真实旧存档、光学识别及性能仍待测。

VRChat 本机项目在 research/ASTRA-02-worktree/vrc-world-test。先用 TideAtelier.Proof，再用 TideBuild.Run 并明确传入 -astraOut E:/TokyoPlatformXR/builds/V5-VRC/TokyoPlatform-V5.5.vrcw 和独立 -astraLog。编辑器为 D:/Program Files/Unity 2022.3.22f1c1/Editor/Unity.exe。仅本地导出，无发布动作。
