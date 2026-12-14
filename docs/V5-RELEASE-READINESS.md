# UNITY-XR V5.1 — 发布准备与权限/隐私/许可检查

> 本文件记录 V5.1《百年の残響 — Echoes of a Century》/《百年残响》（Pasukalu 原创企划，2026-12-14）正式产品化检查。PICO 与 VRChat 均**未上传/未公开发布**；V5 保持本地统一交付，V4.5 Release 保持不变。

## 1. 应用身份与版本

| 项目 | 值 |
|---|---|
| PICO 应用名（launcher label） | `百年の残響 — Echoes of a Century`（中文名《百年残响》；开发者 Pasukalu） |
| 包名 | `com.pasukalu.tokyoplatform.xr` |
| versionName / versionCode | `5.1.0` / `510`（包名与 PlayerPrefs 键保持不变，V5.0 存档可直接读取） |
| 公司 | `Pasukalu` |
| 引擎 / PICO SDK | Unity 6000.3.25f1 / PICO Unity XR SDK 6.3.2（manifest `pxr.sdk.version_code=6032`） |
| 图标 | `pico-unity/Assets/Koenji/Textures/AppIcon.png`（768×768，深墨绿 + 日食/回声环原创标志 + 百年の残響/ECHOES OF A CENTURY/PASUKALU）；构建时写入 Android launcher icon |
| V5.4 APK（潮汐邮局） | 258,425,139 B · SHA256 `AAE44D7E343E2075C1B0A3EAA7A864511F0AF81594A9A7584BB57B7EC0402E70`（`Station.unity` + TidePost/TideGrove；5.4.0/540） |
| V5.4 VRChat | `builds/V5-VRC/TokyoPlatform-V5.4.vrcw` · 139,920,266 B · SHA256 `AA236D95CE9E3A8726FB8BB57DB6DF90B1C8D97BDC9B3B917874F348A48A19C1`（由 `TideCandidate.unity` 构建） |
| 保留 V5.2 APK / VRCW | `CCBBA323…` / `8AF49D3F…`（未覆盖，可回退） |
| APK 签名 | 当前为本地开发构建签名（debug/默认 keystore），**上架前需替换为正式发布 keystore 并重新签名**（未执行） |
| VRChat 世界 | `TokyoPlatform-V5.vrcw`（候选场景 `Astra02Candidate`；PC/PCVR；未上传） |

启动品牌：`RailBoard` 世界空间「开始界面」——《百年の残響 — Echoes of a Century》原创 wordmark（日食/回声环标志）、开场叙事（三日月澪/アオイ/响き守）、2.5 秒启动演出（扩散回声环 + 进度条）、开始/继续/跳过/重玩；主菜单、HUD、教程卡、图鉴 5 页、结局、Echo Ring 与图标统一墨绿/纸白/朱橙/暮金/回声青视觉。原创主题曲 `Resources/Brand/theme_echoes.wav`（60 秒，纯合成，Pasukalu 原创）用于启动与「残響の輪」/结局。

## 2. 权限清单（PICO）

APK manifest（由 PICO SDK 与 Unity 合并）仅包含：

| 权限 | 用途 | 是否必需 | 处理 |
|---|---|---|---|
| `com.picovr.permission.HAND_TRACKING` | PICO 官方手部追踪 | 是（核心手势输入） | 保留，商店权限说明中写明“用于手势交互，不录制/不上传图像” |
| `android.permission.INTERNET` | PICO SDK / Unity 运行时与系统服务可能使用；应用自身无自定义网络请求 | 平台默认 | 应用业务逻辑离线；不发送遥测/个人数据 |
| `android.permission.WRITE_SETTINGS` | PICO SDK 用于显示刷新率/性能模式等系统设置（90 Hz） | PICO SDK 需要 | 保留并说明；未用于修改用户其他设置；如需严格最小权限可在确认 SDK 行为后移除并回归 90 Hz |
| 无 | CAMERA / RECORD_AUDIO / 位置 / 通讯录 / 外部存储读写 / 电话 | — | 未申请 |

- 未申请相机/麦克风/位置/存储权限；照片通过 Unity `ScreenCapture` 保存到应用私有目录 `persistentDataPath/Photos`，不写入公共相册。
- **隐私摘要**：PICO 应用离线运行；账号/个人资料/手柄/手部数据不离开设备；`PlayerPrefs` 仅保存本地进度/设置；性能日志仅写入本地 logcat（`V5PERF`/`V5DIAG`，不含个人身份信息）；无第三方统计 SDK、无广告。
- VRChat：身份、语音、好友与平台数据由 VRChat 平台处理；世界仅使用 `VRCPlayerApi` 的本地 `PlayerData` 保存个人记忆进度，同步状态仅包含时代/列车/合影倒计时等公共世界状态；不使用外部网络服务、不收集额外个人数据。

## 3. 资源许可与署名

- 上游原作 `norio/tokyo-platform`（MIT），署名与许可证保留于 `docs/ASSET-LICENSES.md` / `CREDITS`。
- 项目原创几何、材质、UI、音效与程序化音频为 CC0/原创；Poly Haven、Wikimedia Commons、freesound 等 CC0 资源按 `docs/ASSET-LICENSES.md` 记录。
- 教程语音：使用本机 Windows SAPI 语音合成（Microsoft Huihui / Zira）离线生成 `Resources/Tutorial/voice_zh_*.wav`、`voice_en_*.wav`，无网络 TTS 服务；合成输出用于本项目的说明旁白。日语语音因构建机未安装 ja-JP SAPI 语音，当前回退为英语旁白 + 日语屏幕文字（已在报告标注）。
- 原创品牌与内容：作品名/世界观/角色（三日月澪、アオイ、响き守）/「残響の輪」/故事文本/主题曲/Logo/图标/UI/启动与结局演出均为 Pasukalu 原创；未使用其他 VRChat 创作者新增的原创内容。高円寺站与中央线作为故事起点与公共文化背景；上游 norio/tokyo-platform (MIT) 的署名与许可证完整保留。
- PICO SDK / Unity 使用各自许可；VRChat Worlds SDK 3.10.7 / UdonSharp 使用 VRChat 创作者条款。
- 应用图标为本项目原创生成，未使用受版权保护素材。

## 4. 发布前仍需完成（未执行，因本次约束不上传/不发布）

1. 使用正式发布 keystore 重新签名 APK（当前为本地开发签名）。
2. PICO Vibe Lab：商店页文案/截图/视频、隐私政策公开 URL、内容分级、权限说明、设备兼容（PICO Space Pro / Android 16）、版本说明、审核提交。
3. VRChat：世界缩略图、描述、标签、内容警告、性能排名与 PC 平台设置、VRChat 客户端/PCVR/多人实测、上传（本次约束禁止）。
4. 真机最终人工验收：物理手势/腕部按钮/坐姿/单手/休眠恢复/完整通关/结局/重置确认；长时发热与功耗；VRC 客户端。
5. 商店合规复核：`WRITE_SETTINGS` 最小化评估、隐私政策链接、README/许可证随包分发。
6. 版本发布清单：APK/VRCW 哈希、存档迁移说明（`saveVer=5`）、回退 V4.5/V4/V3.6 包。

## 5. 存档与迁移

- `PlayerPrefs`（PICO）新增：`saveVer=5`、`hasSave`、`resumeEra`、`resumeX/Z/Yaw`、`leftHanded`、`seated`、`subtitles`、`largeText`、`guidance`、`diag`、`heightTrim`、`customScale/Shadow/Msaa/Beams/Water/Ffr`、`tutorialDone`、`endingSeen`、`qualityMode`。
- 旧 V4.5 键（`memory`、`return`、`photos`、`weather`、`mode`、音量、`quality`）继续读取；LegacyPref/LegacyPref2 迁移保留。
- 首次进入显示「开始旅程 / 跳过引导」；已有存档显示「继续旅程 / 重玩引导」，继续时恢复上次时代、位置、朝向、记忆、照片、画质与设置；后台/退出/20 s 自动存档。
- VRChat：`PlayerData` 个人记忆继续沿用；`saveVer`/迁移逻辑在 V4.5 既有实现中保留。

## 6. 图标/品牌文件

- 图标：`pico-unity/Assets/Koenji/Textures/AppIcon.png`（768×768）。
- 品牌资源：`Resources/Brand/emblem.png`、`Resources/Brand/logo_start.png`、`Resources/Brand/theme_echoes.wav`；生成脚本 `tools/make_echo_brand.py`、`tools/make_echo_theme.py`；预览 `builds/V5-evidence/brand-sheet.png`。
- 启动/开始界面：`RailBoard` 世界空间品牌海报与回声环演出（见 `builds/V5-PICO/tutorial/00-start.png`、`02-menu-open.png`）。
- 版本与包名以最终真机 `dumpsys package` 复核（见报告）；包名保持 `com.pasukalu.tokyoplatform.xr`，应用标签与图标随 V5.1 更新。

## 7. 品牌更名与兼容性（V5.1）

- **保持**：工程路径、APK 交付路径 `builds/UNITY-XR/Koenji-XR-V5.apk`、VRC 路径 `builds/V5-VRC/TokyoPlatform-V5.vrcw`、包名 `com.pasukalu.tokyoplatform.xr`、PlayerPrefs 键前缀、V4.5/V4/V3.6 历史包与 `.vrcw` 均未改动。
- **更新**：应用 launcher label、versionName/versionCode、图标、启动/主菜单/教程/图鉴/结局/社交菜单/VRC 终端品牌文案、应用内故事与原创场景（残響の輪）、主题曲。
- **存档**：仅新增 `echoRingHeard`（默认 0）与 `customFast`（默认 1）；旧键名与 `saveVer` 不变；V5.0 旧存档可读。
- **下游待办**：正式 keystore 重签；PICO Vibe Lab / VRChat 上线文案与截图需使用新品牌名与图标；旧 V5.0 报告/截图包已由 V5.1 交付包取代，V4.5 保留。
