# 高円寺 · PICO Unity XR（UNITY-XR-V3）

**打开** `E:\TokyoPlatformXR\pico-unity`（Unity 6000.3.25f1），主场景 `Assets/Station.unity`，直接 Play（勿再执行 Assemble）。官方 PICO XR 6.3.2，ARM64 IL2CPP，Linear Forward，包名 `com.pasukalu.tokyoplatform.xr`。

**完整纯手势（无需手柄即可通关全部 10 枚记忆）**
- **瞄准选择 / 拾取 / 使用 / 传送落点**：食指捏合（配空间激光射线与抛物线传送光环）。
- **平滑步行**：空手时按住中指捏合向前行走。
- **放下手中物品**：手持物品时轻捏中指捏合。
- **30° 转向**：左手无名指捏合左转 / 右手无名指捏合右转。
- **开关 4 标签空间菜单**：左手掌心朝向眼睛并轻触浮现的橙色胶囊 / 左手小指捏合 / 低头停留 1 秒。
- 同时完整支持 PICO 手柄、纯视线停留与桌面键鼠（WASD / QE / 鼠标 / Tab / T / F / G / **P 键 35mm 拍照** / Esc）。

**4 标签空间菜单 & 10 枚百年记忆（自动持久化 `Koenji.XR.3.`，兼容 v1/v2 迁移）**
- **旅程·探索**：2026↔2126 穿越（14.65s 电影 / 1.35s 舒适）、4 天气（黄昏/细雨/晨雾/夜景）、故事/自由探索模式、呼叫下班中央线、35mm 实拍存 PNG 摄影模式、发车旋律试听。
- **百年记忆 (10/10)**：01 改札验票、02 夕刊、03 饮料回收、04 2126 手电照亮生锈售货机、05 2126 旧照背面、06 2026 长椅朱红折纸鹤、07 2026 木制高圆寺纪念章台、08 2026 长椅静候列车开门、09 2126 玻璃风铃、10 2126 苔藓百年时间胶囊（集齐 3+ 记忆或刷交通卡启封）。
- **图鉴·手势**：4 页中英日三语高圆寺中央线铁道与 2126 生态图鉴 + 纯手势指南。
- **声音·设置**：主音量 / 环境音 / 交互与列车 / 日语站台广播 4 路独立音量、柔影画质、转向与三语切换。

**V3 构建与验证**
- 自动化播放验证：`pwsh -File .\pico-unity\Tools\Unity.ps1 -Step Play -Tag v3`（`KOENJI PLAY OK`，15 张 1440×810 实拍图位于 `builds/UNITY-XR/`）。
- ARM64 APK：`builds/UNITY-XR/Koenji-XR.apk`（`188,058,468 B`，SHA256 `CEE7FC414C4CAE36841EDA2860EFA66ECA4A446A57D1D433F71F2B6F05F004A8`）。
- 官方模拟器验证：`pwsh -File .\pico-unity\Tools\Emulator.ps1` 已在 RTX 5080 OpenXR 实测通过（`ready=true / clips=31 / SITES=34`），V3 实拍图 `builds/UNITY-XR/emulator.png`；PICO Space Pro 真机纯手势与帧率尚待真机实测。
