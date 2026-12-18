# UNITY-XR-V5.5 · 首次游玩修复候选

《百年の残響 — Echoes of a Century》 · Pasukalu · 2026-12-15

**5.5.1 / 551**　`com.pasukalu.tokyoplatform.xr` · ARM64 · Unity 6000.3.25f1 · PICO XR 6.3.2

本地镜像 `unity-xr-v5.5`，基线 `95042df`，源码 `6a1be038b731218d8893d69f4902789293221ff6`。未推送。

## 交付物

- [独立候选 APK](../builds/UNITY-XR/Koenji-XR-V5.5.1.apk)　270,381,897 字节
- SHA256　`464D7B8E05BADDD0BD42645C9BA7585B410CF5DEA81B744D23C05AC507AFA3FF`
- Android SDK aapt 和 apksigner 验证包名、版本、启动入口、SDK、架构和签名。签名证书与 550 相同。稳定版 5.4、5.5 的 APK 和 VRCW 仍符合原报告哈希。构建后 ProjectSettings.asset 与接管时字节一致。未安装、卸载或清数据。
- [审查包](UNITY-XR-V5.5-FirstTrip-review-bundle.zip) 含源码增量、补丁、Editor 截图和筛选后的断言结果。原始日志留在 `logs/V55/first/run-20261215-183318`。

## 接管与修复

接管时镜像干净，开发目录有 14 个 C# 文件的改动和两个新增 .meta。上轮 baseline 已复现未来无咖啡目标。trip1resume 与 input1 失败后，trip2 四场景及 input3 已通过，当时没有 551 APK。保留并扩展这些改动。

- 引导按钮随时代、手中物和有效碰撞体变化。在 2126 提供返回入口，保留已有进度。只有主动放下饮料才推进，穿越回收、替换和异常归位均回到取饮料步骤。沿用存档版本 6，冷启动不恢复手持物。
- 玩家可选原地继续、原地取咖啡，仍走售货机按钮和有限物品池。到店按钮只在确认后移动，不修改朝向。位于未来邮局范围时先阻止穿越，保留物品，允许自行离开或确认移到安全空地。过渡期间隐藏教学并取消旧按压。
- 提示环使用朝向眼睛的局部 XY 平面并与机身留出间距。UI 按目标及指针捕获，松开确认。腕环需要稳定张掌、向内移动和短暂停留。附近物品和 UI 优先，握拳短暂遮挡允许保持抓取，重置同步碰撞体。手柄与头向备用入口保留。

## 验证范围

| 层级 | 结果 |
| --- | --- |
| Unity Editor · Station.unity | 六场景通过。正常直指咖啡键、原地完成且位姿不变、邮局重叠保护、坐姿提前穿越及丢手取消、跨进程恢复和跨时代自动归位、完成后重启。开始及快捷菜单经捏合射线选择。常规移动和转头由测试设置位置与朝向，时间演出加速推进。 |
| Editor 回归 | 两种回信顺序共六个进程通过，验证十枚残响、剧情中断、归档和重载。5.0、5.2、5.4 合成旧档与损坏回退通过。PlayCheck 通过。 |
| 确定性模拟 | 30、60、72、90、120 Hz 输入抗抖和丢手。90 Hz 左右手交替 20 轮，开关菜单、UI 点击、抓取和放下各 20 次，误触 0、漏触 0。十步练习与腕环负例通过。设备脚本用合成 CLI / ADB 回执验证警告、休眠、换进程、正常结束、551 识别和错版拦截。 |
| Android 编译 | BuildPipeline 成功，错误 0。Unity 的 bytes 为构建统计，文件大小以实际 APK 为准。 |
| PICO 模拟器、真机 | 本轮均未运行。真实关节遮挡、首次上手成功率、旧档实机升级、性能与持续前台待验。旧版 550 的设备记录只用来定位问题。 |

14 次 Editor 测试中有 12 次记录了 UnityEditor.Search.SearchDatabase 的 ArgumentOutOfRangeException，均已核对堆栈并通过业务断言，退出码为 0。构建有移动端多像素灯性能警告。原始日志中的模拟计时不代表设备延迟。下一步在 B3110 上使用新的隔离 QA 槽，分别单手完成正常和提前穿越路线，观察腕环误触、连续抓放、休眠恢复与帧率。设备脚本须显式使用 `-FirstTrip` 选择 551，默认仍校验 550。

## 本轮命令

```powershell
pwsh -File tools/v55-first-trip.ps1 -Build
pwsh -File tools/tests/v55-observation.ps1
pwsh -File tools/v55-audit.ps1 -CheckBuilds
git -C E:/TokyoPlatformXR-git diff 95042df 6a1be03 --check
Get-FileHash builds/UNITY-XR/Koenji-XR-V5.5.1.apk -Algorithm SHA256
```

测试可去掉 `-Build` 重跑。构建入口拒绝覆盖同名候选。
