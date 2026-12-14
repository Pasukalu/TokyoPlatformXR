# ASTRA-V4 · 双平台图形交接

2026-12-14。基线为 UNITY-XR-V3.6。PICO 使用 pico-unity，VRChat 的可构建工程是 research/ASTRA-02-worktree/vrc-world-test，场景为 Assets/TokyoPlatform/Astra02Candidate/Candidate.unity。没有替换正式 VRChat 主场景。原版 SHA 77e10dba6e52ea762614c1d0130e032cb2667e5c。原文件镜像保存在 backups/ASTRA-V4-v36。

已核对交接、参考库、两端 V3.6 实拍及源代码。先处理相机空间侵蚀、单通道 XR 的屏幕依赖和切线错误，然后落地水体的烘焙反射及折射。

已写入两端实际材质、天空、列车与环境光路径，PICO Android 编译排除 OnRenderImage。场景线性色调、法线方差抗闪、湿润材质与叶片透光等待定点渲染。下一步接入世界空间侵蚀及双眼水体。

双端水体已移除屏幕读取，使用车站空间反射、折射、波纹、焦散和吸收。PICO 复用脚步波源，补齐世界坐标侵蚀和时间余量。VRChat 日蚀使用吸积盘与星空，按原有 Udon 时间显示。光束改为有限体积积分。下一步烘焙投影图、替换旧交叉片并检查渲染。
