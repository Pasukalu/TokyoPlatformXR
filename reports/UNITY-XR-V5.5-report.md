# 《百年の残響》V5.5 离线候选构建报告

Pasukalu · 2026-12-15 · **可进入 PICO 无手柄集中实测，尚未通过真机验收。**

## 交付身份

| 产物 | 本地路径 | 字节 | SHA-256 |
|---|---|---:|---|
| PICO V5.5 | builds/UNITY-XR/Koenji-XR-V5.5.apk | 270378325 | 2C4A0B2F53B736AFC5BDD9FC75FDEA41748B777CE0FE57A557B14901CCBC8B6A |
| VRChat Windows 候选 | builds/V5-VRC/TokyoPlatform-V5.5.vrcw | 139846559 | ED37337047F10646F49F5E26C339BD98725B9ECFFDEA2815FCFE6FC2682D6AB6 |
| 保留 PICO V5.4 | builds/UNITY-XR/Koenji-XR-V5.4.apk | 258425139 | AAE44D7E343E2075C1B0A3EAA7A864511F0AF81594A9A7584BB57B7EC0402E70 |
| 保留 VRChat V5.4 | builds/V5-VRC/TokyoPlatform-V5.4.vrcw | 139920266 | AA236D95CE9E3A8726FB8BB57DB6DF90B1C8D97BDC9B3B917874F348A48A19C1 |

PICO 包名 com.pasukalu.tokyoplatform.xr，版本 5.5.0 / 550，arm64-v8a，UnityPlayerActivity，HAND_TRACKING 权限。aapt2 与 apksigner 验证了包身份及签名，两代签名证书 SHA-256 一致。表中为磁盘文件长度。Unity 构建摘要中的内部字节统计不作为 APK 大小。前阶段 V5.5 APK 已另存于 logs/V55/preSupplement/Koenji-XR-V5.5-315c8e2.apk。

## 改动和验证边界

- [存档与剧情](UNITY-XR-V5.5-save.md)采用只读旧键迁移、双代 JSON、校验、关键点提交和分支归档。六个独立 Editor 进程验证两种顺序，追加整合版重复六个进程。实际 V5.0、5.2、5.4 用户数据未读取，旧版兼容测试使用字段样本。未清除数据。
- [手势与教程](UNITY-XR-V5.5-interaction.md)包括左右单手指向、腕环主菜单、右掌快捷预览、头向备用、握取、近触、移动、转向和独立练习。确定性样本中 20 次打开、20 次关闭按钮点击、20 次拿放都通过，十步练习完整通过。合成输入不含真实跟踪噪声。实体手柄未测，非本轮验收条件。
- [图形与性能](UNITY-XR-V5.5-performance.md)记录了眼缓冲倍率、固定注视点渲染和各向异性采样、光场、水体及叶簇远景样板。普通与实验路径两轮 Editor PlayCheck 均通过，包括 2026、穿越、2126、十枚残响和返回。远景网格减少约 42.59%，尚无 GPU 实测。未提高全局倍率，未启用高频追踪。
- [美术清单与角色设定](UNITY-XR-V5.5-art.md)记录一幅新合照、程序化练习票和三语信件图集的使用方式。验收包收录 32 张 Editor 截图及额外的植被对照图。实机双眼清晰度和舒适度待测。
- [集中验收表](UNITY-XR-V5.5-headset.md)列出实际操作、采样和故障记录要求。充电期间处于离线阶段，官方性能采集状态 SKIPPED，连续运行有效样本为 0 秒。未安装到用户设备，未运行任何真实手势或休眠测试。

## 回归与已知问题

PICO 采用 V5.4 的 Unity 6 Station.unity 与 Resources/TidePost.prefab。未转回历史 Kotlin 工程。PICO XR 6.3.2、XRI 3.4.0 与 XR Hands 1.7.3 未更新。没有依据将故障归因于单独的 OpenXR 1.4.0。未改系统配置、驱动、安全边界或上游。

VRChat 使用 Unity 2022.3.22f1c1、Worlds 3.10.7 及 UdonSharp，未引入 PICO 运行时。TideAtelier.Proof 重载通过，TideBuild.Run 导出 TideCandidate.unity，35 个 Udon 程序，退出码 0。旧构建器日志头仍写 V5.4，SetCurrentBuilder 泛型反射调用被跳过。以实际场景、导出结果及目标文件哈希核对。此 VRCW 是对既有 VRChat 路径的独立回归重建，未移植 PICO 专有交互。ClientSim、VRChat 客户端、PCVR、多人、晚加入及 PlayerData 均尚未验证，未上传世界。

部分 Unity 6 批处理日志有搜索索引启动异常 ArgumentOutOfRangeException，堆栈为 UnityEditor.Search.SearchDatabase 与 SearchInit.IndexationOnStartup。另有 Editor 许可状态刷新和未使用字段提示。运行测试断言、截图和构建均完成。保留日志摘录，不声称所有日志零异常。首次 Android 编译中 Editor 专用 CheckPanel 引用已改为运行时 ShowPanel，最终构建 errors=0。

## 可复现性

独立分支 `unity-xr-v5.5` 由 af507d8 建立。315c8e2 保留核心存档、画面、快捷交互和工具，15528bb 加入手势仲裁与训练。源码和文档在原仓库独立分支，安装包、世界文件和原始本机日志仅本地保留。参考[交接说明](../handover/UNITY-XR-V5.5.md)。精简验收包按相对路径提供增量源码、必要资源、编辑器脚本、图像、日志摘录和清单。依赖既有工程、SDK 与大型场景资产，无法单独作为从零导入工程。
