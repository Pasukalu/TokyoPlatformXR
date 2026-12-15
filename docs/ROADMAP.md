# 双平台路线图

唯一当前进度见 [STATUS](../STATUS.md)。本页记录决策、验证顺序与入口。旧任务编号和负结果保留在[历史路线图](history/ROADMAP-before-V5.5-audit.md)。

## 当前顺序

1. **只解决首次游玩的跨时代教学阻塞。** 在新档教学移动步骤提前穿越，转向后进入买饮料步骤。检查当前时代的目标是否激活、可到达、可单手命中。目标不存在时明确引导玩家一键返回，保留已有收集和分支，不强制移动或旋转。覆盖普通路径、提前穿越、丢手、重启、坐姿。成功标准为能取饮料、放下并继续穿越教学。十步手势练习不能替代这个测试。
2. 在可重复的相同路线测量点击、拿放、双线归档与恢复，分开记录主动取消与无法确认的操作。完成至少 365 秒连续前台采集。CPU/GPU 数据缺失时先补采集，再决定是否调整画质。
3. VRChat 按独立证据验收桌面和 PCVR、双客户端、晚加入、所有权切换和 PlayerData。两端都保留候选与稳定包，正式发布另行授权。

## 引擎与工具分工

| 环节 | 决策 |
|---|---|
| [PICO CLI](https://developer.picoxr.com/document/pico-cli/quickstart-common/) | 用于环境、项目识别、设备、日志和性能采集。项目检测未配置时先查本地嵌入包和 Loader，不能据此重装 SDK。 |
| [Unity 路线](https://developer.picoxr.com/document/pico-cli/quickstart-unity/) | 保留 Unity 6 的 Station、PXR_Loader、手部输入、双眼 Shader 和 Android 构建。用普通追踪建立基线，手势优先。按机位对比眼缓冲、FFR、叶簇过绘、纹理与热状态，保留 AgX。 |
| [Spatial SDK](https://developer.picoxr.com/document/pico-cli/quickstart-spatial/) | Android/Kotlin 原生空间应用方案。复用已有空间交互研究，避免为同一游戏再维护第三套主场景、存档和着色器。 |
| [OpenXR](https://developer.picoxr.com/document/unity-openxr/) | 跨运行时 XR 接口。现有工程未启用独立 Unity OpenXR 包。仅在明确的兼容或移植需求出现后评估，先验证输入、双眼和性能等价性。参阅 [Unity 入口](https://developer.picoxr.com/document/?platform=unity) 与 [SDK 目录](https://developer.picoxr.com/document/discover/pico-sdks/)。 |
| VRChat PC | 2022.3.22f1c1 Built-in、Worlds 3.10.7。保留光场、烘焙和 PC 材质，按桌面与 PCVR 分别检查批次、透明、显存和帧时间。用原生拾取与 UdonSharp，公共时代状态独立于个人回信和画质。PICO 的 JSON 与手势组件不要移植到 Udon。 |

## 最短验证路径

PowerShell 7 在开发根目录执行。只读 Git 对照、日志分析和包校验可并行。两套 Unity、设备性能采集和重负载任务错开。每次只跑相关链路。

| 变更 | 入口及证据 |
|---|---|
| 开工、交接或复盘 | `pwsh -File tools/v55-audit.ps1`。可加 `-Session logs/V55/device-20261215-152418` 汇总指定会话，加 `-CheckBuilds` 对照 5.4/5.5 已知包。只比对指定已跟踪脚本、Shader 和候选场景。新文件仍需显式审查。 |
| 输入和菜单 | `pwsh -File tools/v55-editor.ps1 -InputOnly`。仅模拟。测试采集脚本可用 `pwsh -File tools/tests/v55-observation.ps1`，不连接设备。 |
| 存档、剧情或图形 | `pwsh -File tools/v55-editor.ps1` 跑六进程、站台和输入。只有叶簇对照才加 `-Grove`。保留对照截图。默认不打包，`-Build` 会重烘且写固定 V5.5 APK，必须先保留原候选。 |
| 真机 | `pico-cli project detect --project ./pico-unity --format json`、`pico-cli device list --format json`。确认设备和 QA 进程边界，按[验收表](../reports/UNITY-XR-V5.5-headset.md)操作。观察中断读 incomplete.json，启动异常读 hands-launch.txt。分析 GPU 可先查 `pico-cli perf live --help` 与 `pico-cli perf trace --help`。 |
| VRChat | `pwsh -File tools/v55-vrc.ps1 -Export -WhatIf` 检查新输出目录。实际导出前执行 TideAtelier.Proof 并保留旧截图。新导出使用 `-Export`，会验证场景、复制记录及字节数。不可直接调用会默认覆盖 V5.4 的 TideBuild.Run。 |

每轮完成后只更新 STATUS 的源码、验证级别、阻塞与下一项。新证据按独立目录保存。旧报告里的 GIT、安装和设备状态均以该次记录日期为准。
