# PICO Space Pro 无手柄集中验收表

2026-12-15 · UNITY-XR-V5.5 · 当前为离线开发阶段。以下所有头显项目均为 **尚未验证**。请逐行填写，保留失败样本。

## 配置和兼容性

- 既往连接识别型号 B3110、应用 540。设备固件、系统运行时版本与实际采样率待重新读取。Unity 6000.3.25f1，PICO XR 6.3.2 嵌入包，PXR_Loader，XR Hands 1.7.3，XRI 3.4.0，Input System 1.20.1。项目未安装独立 com.unity.xr.openxr 包，不能据此推断设备底层 OpenXR 版本。
- [PICO OpenXR SDK 更新说明](https://developer.picoxr.com/document/updates-unity-openxr/)列出 1.4.0 与系统 5.13.0 的捏合射线问题。当前项目未确认符合该组合，不把该问题当作根因，也不针对它改动 AndroidManifest。
- [PICO 手部追踪](https://developer.picoxr.com/document/unity/hand-tracking/)及[人体工学与限制](https://developer.picoxr.com/document/pico-unity-pico-xr-guide/ergonomics-and-limitations/)提示需注意距离、角度和手指遮挡。测试时从胸前常用范围逐步移至边缘。不要将文档示意范围直接当作 B3110 的合格阈值。
- 先测普通模式。PXR_ProjectSetting 中 handTracking 为 1，highFrequencyHand 为 0，ControllersAndHands 保留。手柄未到，不列为本轮通过条件。60 Hz 高频只在普通模式有基线且温度、帧时间允许时另行评估。

## 隔离测试流程

仅在恢复实测后使用。PowerShell 7，从项目根目录执行。先确认授权的真实 B3110 在前台可用，游戏已正常退出。脚本按指定设备复核机型、版本和运行状态。只用 install -r 升级，不卸载、不清除数据。如签名不匹配或有活动进程立即停止。

```powershell
$devices = (pico-cli device list --format json | ConvertFrom-Json).data.devices
$headsets = @($devices | Where-Object { $_.type -eq 'real-device' -and $_.state -eq 'device' })
if ($headsets.Count -ne 1) { throw 'Select one authorized headset' }
$id = $headsets[0].id
$qa = Get-Random -Minimum 100000 -Maximum 10000000
./tools/v55-device.ps1 -Device $id -Mode Install
./tools/v55-device.ps1 -Device $id -Mode Hands -Slot $qa -ObserveSeconds 365
```

记下槽号。不要从桌面图标启动测试。Hands 以隔离新档启动，观察窗口内连续佩戴，保持应用前台。采样结束后可以继续游玩。退出后用同一编号恢复。换独立槽测试相反顺序。单独做后台、休眠和恢复，避免混入连续前台数据。下列命令在各自上一轮结束后分别执行。

```powershell
./tools/v55-device.ps1 -Device $id -Mode Hands -Slot $qa
./tools/v55-device.ps1 -Device $id -Mode Hands -Slot ($qa+100)
./tools/v55-device.ps1 -Device $id -Mode Verify -Slot ($qa+200)
./tools/v55-device.ps1 -Device $id -Mode Walk -Slot ($qa+300)
./tools/v55-device.ps1 -Device $id -Mode Grove -Slot ($qa+400)
```

Verify 预置九枚残响，仅停止已核实的隔离进程。Walk 自动移动与穿越 365 秒。Grove 对照分区 LOD。三者独立于真人验收。日志输出到 logs/V55/device-*。脚本仅做了解析和代码检查，尚未连接头显跑通。遇到系统边界、休眠、丢焦或 PID 改变，应标为样本中断并单独保留证据。

## 验收记录

| 测试项 | 验证方法 | 实机结果 |
|---|---|---|
| 身份 | 固件、版本、跟踪模式、惯用手、亮度、佩戴姿态 | 待测 |
| 入口 | 20 次打开再关闭，分别记录腕环、掌心、捏合按钮、备用头向。检查菜单期间世界无误响应 | 待测 |
| 点击 | 连续 20 次目标点击。长捏不连击，移出取消，左右手换指不继承原点击 | 待测 |
| 拾取 | 连续 20 次取放。车票、旧照、饮料与手电筒，握拳随手、近捏、掉追踪、非法落点归位 | 待测 |
| 动作冲突 | UI 指向中尝试移动、拿票时翻掌、捏住期间遮挡、双手交叉及更换主手 | 待测 |
| 手势训练 | 十步无提示外援完成、停留不自动前进、跳过、再进、完成后旅程不变 | 待测 |
| 运动 | 左中指平移、右中指分段与平滑转向、仅传送、转身和安全复位 | 待测 |
| 环境 | 明暗两种环境、离开视野、近远、单手与双手、坐姿及站姿 | 待测 |
| 完整路线 A | 单手从 2026 到 2126 集齐十枚，读信 → 潮声 → 折船启航 → 重逢 → 合照归档 → 退出 → 继续 → 列车 → 退出 → 恢复两条记录 | 待测 |
| 完整路线 B | 另一只手、新槽，先列车再潮声，执行同样的两次冷启动，记录是否使用头向辅助 | 待测 |
| 生命周期 | 折船、航行、归档灯亮三处各测失焦、摘戴、休眠后恢复，返回柜台保留步骤 | 待测 |
| 旧档 | 仅用可再现旧版样本或副本验证 5.0/5.2/5.4。禁止将用户主档作为测试夹具 | 待测 |
| 性能 | 2026、穿越、2126、邮局、两支重逢、至少 6 分钟持续前台。记录 CPU/GPU、帧分位、内存、热状态和绘制统计 | 待测 |
| 图像 | 双眼画面、文字离轴清晰度、水边和反射、光影、树冠过绘与 LOD 跳变 | 待测 |
| 实体手柄 | 左右切换、扳机、菜单、抓放、触觉和自动切回手势 | 待到货后测试 |

每轮记录动作意图、目标、次数、实际成功数、误触、漏触、主动取消、延迟中位数与 P95、丢手持续时间和复现方式。日志行数只能证明应用察觉到的事件。完全未识别的动作需对照观察员记录。单帧脚本耗时、捏合持续时间与光学端到端延迟分列，无法测量的项目填 N/A。按设备数据校准 GestureTuning 中指距、持续时间、腕环偏移、手宽比例、移动死区与转向行程。一次改变一组参数，保留同路线对照。
