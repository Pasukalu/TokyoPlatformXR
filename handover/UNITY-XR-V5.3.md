# 《百年の残響》V5.3 候选章 · 潮汐邮局
Pasukalu · 2026-12-15 · 基于 UNITY-XR-V5.2，原作 norio/tokyo-platform 固定 77e10dba6e52ea762614c1d0130e032cb2667e5c

## 体验与接手

PICO 从原有 pico-unity/Assets/Station.unity 进入。VRChat 用 research/ASTRA-02-worktree/vrc-world-test/Assets/Tide/TideCandidate.unity。保持原有 V5 打包输出不变，后续构建另命名。评审包是两个现有工程的增量，包含烘好的预制体与候选场景。不要直接执行历史迁移脚本 pico.py，不要用旧装配器覆盖工程。

在 2126 原残响之环位置（世界坐标 −1.90, 0.04, 4.60），从正前方 z≈6.65 看进邮局。收齐十枚后按车票、听澪留下的两句、选左侧潮声键或右侧列车键、按折好的船。第 13.6 秒两人重逢时登记回信，第 21 秒起按合照归档，可以重来。离开 6 米或跨时代会中止本次演出。没有强制相机运动。两位角色以相纸插画出镜，声音通过旋律和拟音表达。远景是弧形绘景，原创建筑为立体微缩戏台，未制作可步入新地图或骨骼人物。

按原键前缀新增 PICO tideReply，保留 echoRingHeard 与 endingSeen。VRChat 继续用个人残响掩码及全局时代，在本地演出，恢复后写 tp_tide_reply。两端 1 表示潮声，2 表示列车。世界内其他玩家不会收到个人答案。菜单修正第一个动作键与第五标签共用编号 4 的冲突，第一个动作键现为 16。

## 交接给 DeepSeek V4.1 Flash Max

- PICO Unity 6000.3.25f1 的 TideAtelier.Bind 已烘焙，Koenji.Editor.V5EchoCheck.ArtProof 已在原站台 Play Mode 跑通两支、归档重玩及图鉴，使用编辑器注入十枚进度及直接 Touch。未证明输入射线、真机持久化或全流程通关。启动索引时 UnityEditor.Search.SearchDatabase 报一次越界，回调继续并完成两支，详见 final-proof 摘录。Android 后续另行构建，复验旧存档、手势、视线、教程与休眠。
- VRChat Unity 2022.3.22f1c1 的 TideAtelier.Bind 编译 35 个 UdonSharp 程序并另存场景，TideAtelier.Proof 重开核对引用并拍摄，未跑客户端、多人或 PCVR。场景中旧设备会挡住个别远景角度，正面近景可见。复验不同身高、碰撞、交互距离、加入/切时代和 PlayerData 恢复，避免旧构建脚本固定打开 Candidate.unity。
- 高画质恢复原 Cutout 可见性。PICO 实验层通过已有启动参数 v5grove=1 开，缺省为 0。仅快速材质生效。原图集 4 种轮廓按实际 alpha 缩窄横向边，14 组网格分成 136 块，275156 三角面不变，表面积约减 10.84%。13–15 m 滞回切换不透明远树冠。资源 TideGrove.asset 约 18.2 MB 未压缩。注意远景轮廓增厚、分区 draw call 与内存成本。用同路线分别测 0/1 和 High，保留 V5.2 的 6 分钟测试口径。未测新 FPS。
- 先验结果和复现脚本见 docs/V5.2-PERF-BASELINE.md。原 APK CCBBA323…、VRCW 8AF49D3F… 的 SHA256 已复核。本次无安装、上传、审核及版本号变动。回退快照在 backups/PreTide/V52.zip，含被改动前的源文件和素材，旧场景及安装包始终保留。

## 资产来源与发行边界

- shared-assets/Tide 下 duet、portraits、tide、mark、lacquer 五张 PNG 均于本轮用 OpenAI 图像生成制作。portraits 仅以本轮 duet 为角色参考。对应重逢合照、单人照片、远景与海面、纸船图标、釉面/黄铜/木材/和纸。按账户适用的 OpenAI 输出条款用于本项目，未主张独占权。发布时标注 AI 辅助美术并复核平台要求。
- tools/tide/atelier.py 制作柜体、车票、纸船、机械怀表、铁桥、三节电车、相纸和信群的网格。press.py 排三语信纸、品牌字标、邮局牌匾与车票，使用本机已安装字体栅格化，未打包字体。score.py 合成两首乐曲和六段效果声，无第三方录音或采样。原创代码、文本、几何和音频随 Pasukalu 本作品使用，不另授公共素材许可。
- 场景内车站、植被原贴图与基础网格等继承 V5.2。保留 upstream/tokyo-platform/LICENSE、CREDITS.md 与 docs/ASSET-LICENSES.md，不将上游内容标作完全原创。
- 宣传片由 VRChat 候选场景在编辑器逐帧拍摄，PostalReel.Render 加 tools/tide/mix.ps1 生成。导演机位与片尾仅用于宣传，独立 MP4 另交付。镜头并非头显或 VRChat 客户端录屏。
