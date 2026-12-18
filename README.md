# 星鯨楽堂（Hoshikujira）· Tokyo Platform XR

> **当前活跃项目：星鯨楽堂（Hoshikujira · VRChat 世界）** — 本仓库后续仅持续更新与推送星鯨楽堂；原有 **Tokyo Platform XR** 的两条轨道（PICO 旗舰版 `UNITY-XR-V5.5` 与 VRChat 主线 `TideCandidate`）已归档，不再继续更新。

## 活跃项目：星鯨楽堂（HOSHIKUJIRA-V1 · 2026-12-18）

- **场景入口**：`vrc-world-test/Assets/Hoshikujira/Hoshikujira.unity`（Unity 2022.3.22f1c1 + VRChat Worlds SDK + UdonSharp；生成器 `Assets/Hoshikujira/Editor`）。
- **本地正式包**：`builds/Hoshikujira/release01/Hoshikujira.vrcw`（41,696,851 B，SHA256 `9864E900DC696A622B819EBCFD61337C638C71AF6737338B6F0C7D1D15F71FC8`，回执 `qa=false`；不提交到 Git）。
- **本轮内容**：个人设置 `PlayerData` 持久化、首次到访三步引导、长音频内存压缩、画质自动档。
- **已验证**：Editor（Compose / Stills / Proof / Sim；Sim 35 步、44 次按键）与 ClientSim（首次引导四状态、设置写入读回、画质三档循环）。
- **未验证**：VRChat 客户端、PCVR、多人、晚加入（SDK 未登录，退出码 `6`）。
- **文档与复跑**：[`reports/HOSHIKUJIRA-V1-report.md`](reports/HOSHIKUJIRA-V1-report.md) · [`handover/HOSHIKUJIRA-V1.md`](handover/HOSHIKUJIRA-V1.md) · `pwsh -File tools/hoshikujira.ps1`。
- **发行前待办**：确认 `TokyoPlatform/Audio/train_wheel_loop.wav`、`Hoshikujira/Art/*.png`、`Hoshikujira/Sound/*.wav` 的生成来源。

---

## 已归档项目（不再更新）：Tokyo Platform XR

以下两条历史轨道保留在仓库中作为归档参考，不再继续更新或推送新版本：

| 轨道 | 归档版本 | 状态 | 文档 / 备注 |
|---|---|---|---|
| **PICO Space Pro** (`pico-unity`) | `UNITY-XR-V5.5` (5.5.1 / 551) | **已归档**（2026-12-15） | 候选 APK 本地已构建未安装，未做 551 真机验收；见 [`reports/UNITY-XR-V5.5-FirstTrip-report.md`](reports/UNITY-XR-V5.5-FirstTrip-report.md) |
| **VRChat TideCandidate** (`vrc-world-test/Assets/Tide`) | `V5.4 Tide Post` | **已归档** | 保持原状态，客户端/PCVR/多人/晚加入未验证；见 [`handover/UNITY-XR-V5.4.md`](handover/UNITY-XR-V5.4.md) |

---

## 历史说明（归档）

**高円寺駅 2026 ⇄ 2126** — An interactive, bilingual (中文 / English) fan-made XR tribute to [norio/tokyo-platform](https://github.com/norio/tokyo-platform), rebuilt as two native-quality targets:

- **PICO Space Pro** — standalone Unity 6 / OpenXR / PICO XR application (`pico-unity`).
- **VRChat PC & PCVR** — Unity 2022.3.22f1c1 + VRChat Worlds SDK 3.10.7 + UdonSharp (`vrc-world-test`).

> Fan project. Original concept, code and assets: **norio / tokyo-platform**, MIT, commit `77e10dba6e52ea762614c1d0130e032cb2667e5c`. See [License & credits](#license--credits).  
> 非官方同人作品。原作与 MIT 许可见仓库内 `upstream/tokyo-platform/LICENSE`、`LICENSE` 与 `THIRD_PARTY_NOTICES.md`。

**Archived public release:** [V4.5 — UNITY-XR](https://github.com/Pasukalu/TokyoPlatformXR/releases/tag/v4.5)  
**Archived source snapshot:** **UNITY-XR V5.4 — 潮汐邮局 / Tide Post** (PICO 5.4.0 + VRChat `TideCandidate.unity`; local builds, not uploaded to PICO/VRChat)

---

## 中文

### V5.4 潮汐邮局（当前源码）

《百年の残響 — Echoes of a Century》在 2026⇄2126 车站主线上新增原创章节 **潮汐邮局（Tide Post）**：2126 北端的机械邮局、三日月澪与アオイ的相纸插画、折纸船回信、潮声/列车双分支与重逢演出；集齐十枚残响后按车票→选潮声或列车→放纸船→重逢合照→归档，个人回信仅写入自己的存档（PICO `tideReply` / VRChat `PlayerData("tp_tide_reply")`），可重听/重选/归档。原 V5.2 主线、High 画质上限、包名与存档兼容性保留。

- **PICO V5.4**：`Koenji-XR-V5.4.apk`（5.4.0/540，`Station.unity` + `Resources/TidePost.prefab`；258,425,139 B，`AAE44D7E…`）。
- **VRChat V5.4**：`TokyoPlatform-V5.4.vrcw`（由 `Assets/Tide/TideCandidate.unity` 构建，35 个 UdonSharp 程序；139,920,266 B，`AA236D95…`）。
- **已验证**：PICO Editor ArtProof 双路线/归档/图鉴（`TIDE BOTH REPLIES PASS`、`GROVE ready 136`）；VRC Editor Proof（`TIDE RELOAD PROOF PASS`）与 18 机位（12 站台/环境 + 6 邮局页）。
- **待验证**：V5.4 真机性能（2026/2126/邮局/穿越/6 min）、`v5grove=0/1` A/B（默认仍 0；静态 14→136 区块、面积 −10.84%、三角面不变、资产 18.2 MB，不能等同 FPS 提升）、`v5tide` 真机落盘、物理输入；VRChat 客户端/PCVR/多人/晚加入。详见 [`handover/UNITY-XR-V5.4.md`](handover/UNITY-XR-V5.4.md) 与 [`reports/UNITY-XR-V5.4-report.md`](reports/UNITY-XR-V5.4-report.md)。

<table>
<tr>
<td align="center"><img src="docs/media/v54/pico-tide-contact.png" alt="PICO V5.4 潮汐邮局双分支" width="100%"><br><sub>PICO · 潮汐邮局：车票、双分支、重逢、归档与图鉴</sub></td>
<td align="center"><img src="docs/media/v54/vrc-tide-contact.png" alt="VRChat V5.4 TideCandidate" width="100%"><br><sub>VRChat · TideCandidate：12 机位 + 邮局 6 页</sub></td>
</tr>
</table>

> 原创美术/音乐/故事由 Astra 与 Pasukalu 制作；角色插画等 5 张 PNG 为 AI 辅助生成（OpenAI 图像生成，按账户条款用于本项目；发布时标注）。上游 norio/tokyo-platform (MIT) 与 CC0 来源保留。

### 项目亮点

2026 年的高円寺站是黄昏时分的现代高架站台；2126 年，同一座车站被百年植被、积水、锈蚀与苔藓重新接管。玩家可以在两个时代之间步行、探索、收集百年记忆、操作站台设施、乘坐列车、拍摄 35mm 照片，并在约 **14.65 秒**的日食/时空转场中见证车站穿越百年。

| 平台 | 当前版本 | 构建状态 | 已完成的验证 | 尚未验证 |
|---|---|---|---|---|
| **PICO Unity 6** | V4.5 APK | 已构建（ARM64 IL2CPP，Target API 36）；V4.5 烘焙/水体/光学/JR 终端/风铃修复已集成 | V4.5 PlayCheck `KOENJI PLAY OK`（15 机位）；官方 PICO 模拟器 `KOENJI READY` + 实拍；V4.5 连续序列/对照 | PICO Space Pro 真机纯手势、帧率、发热 |
| **VRChat PC/PCVR** | V4.5 HDR | `.vrcw` 构建成功（Unity 2022.3.22f1c1 + SDK 3.10.7） | V4.5 八层图集/水体；12 电影级 + 12 标准机位；电影级 A/B、JR 终端/导览板、连续序列与 `.vrcw` 通过 | VRChat Windows 客户端实机、PCVR、多人同步、电影级档位 GPU 帧率 |

> V4 已用**无屏幕读取**的 V4 水体与着色器内 V4Optics 调色替代原 GetPass/OnRenderImage 路径；PICO XR 的 `TokyoFilm` 仍关闭，但 V4 画面在 PICO/PlayCheck 与模拟器中均已验证。详见 [`docs/V4.5-report.md`](docs/V4.5-report.md) 与 [`handover/ASTRA-V4.md`](handover/ASTRA-V4.md)。


### V4.5 视觉品质与体验升级（当前）

- **水体**：无 GrabPass 的站点空间反射/折射、预烘焙站点图集（PICO 2048×2048 ASTC 6×6；VRChat 4096×2048 BC7）、岸线、动态波纹与焦散；PICO 与 VRChat 均已实际绑定并渲染。
- **光影**：AgX 风格中性轴色调映射与胶片肩部、间接光场、接触阴影、空气透视、HDR 日出/夏云天空、湿润微表面与几何 SpecularAA。
- **时空事件**：黑洞吸积盘、光子环、引力透镜弯折、星空、雨/暮色/薄雾与 14.65 秒时空穿越共存。
- **VRChat 画质路径**：更高分辨率图集、8 taps 体积光、独立环境机位与后续 V4.5 电影级选项；仍在 VRChat 官方支持的能力范围内。
- **稳定性**：VRChat 第 5 层 NaN 根因为风铃玻璃网格零法线（正反三角共享顶点导致 `RecalculateNormals` 抵消）；V4/V4.5 已改为独立正背面顶点并原地修复两端 `.asset`；未删除烘焙数值检查，未用黑色伪造。V4.5 的 `V4Baker` 进一步检查全部 R/G/B/A 通道的 NaN/Infinity。
- **V4.5 公共界面**：重绘三语 JR 终端铭牌与车站导览板，清除 `WP-xx`、`未开放`、`LOCAL/SYNC/ERA`、`开发者` 等调试字样；PICO 站台终端改为米白/墨绿 JR 风格。
- **V4.5 VRChat 电影级档位**：默认 Cinematic，提供真实可切档的胶片 halation、对比/分离色调、水体焦散反射、湿表面、引力透镜/吸积盘/光子环与体积光束强化；无 Bloom/饱和度/锐化；另有 12 机位电影级/标准 A/B 与四段连续序列 GIF。

### 视觉展示 — PICO Unity 6

<table>
<tr>
<td align="center"><img src="docs/media/pico/01-station.png" alt="PICO 2026 黄昏站台" width="100%"><br><sub>2026 黄昏站台 · 湿地面反射 · 夕照与雨棚</sub></td>
<td align="center"><img src="docs/media/pico/00-emulator.png" alt="PICO 模拟器实拍 E233 列车" width="100%"><br><sub>PICO 官方模拟器实拍 · E233-0 列车与站台门</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/pico/08-rapid-doors.png" alt="PICO 列车内凹玄关与站台" width="100%"><br><sub>E233 内凹车门玄关、LCD、站台公共信息终端</sub></td>
<td align="center"><img src="docs/media/pico/06-water.png" alt="PICO 2126 植被与水面" width="100%"><br><sub>2126 百年废墟 · 植被、轨道与水面（Editor PlayCheck）</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/pico/09-eclipse.png" alt="PICO 日食转场" width="100%"><br><sub>14.65 秒日食/时空转场视觉</sub></td>
<td align="center"><img src="docs/media/pico/15-time-capsule.png" alt="PICO 百年时间胶囊" width="100%"><br><sub>百年记忆 #10 · 苔藓时间胶囊与金色车票</sub></td>
</tr>
</table>

### 视觉展示 — VRChat PC / PCVR

<table>
<tr>
<td align="center"><img src="docs/media/vrc/vrc-01-2026.png" alt="VRChat 2026 HDR 黄昏站台" width="100%"><br><sub>2026 HDR 日出天空 · 高円寺站台</sub></td>
<td align="center"><img src="docs/media/vrc/vrc-05-2126.png" alt="VRChat 2126 盛夏植被站台" width="100%"><br><sub>2126 HDR 夏云 · 植被与百年废墟</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/vrc/vrc-07-train-interior-doors.png" alt="VRChat E233 列车与站台" width="100%"><br><sub>E233 列车、站台门与公共信息终端</sub></td>
<td align="center"><img src="docs/media/vrc/vrc-08-rain-2026.png" alt="VRChat 2026 雨天" width="100%"><br><sub>动态天气 · 雨天的 2026 站台</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/vrc/vrc-10-eclipse.png" alt="VRChat 日食" width="100%"><br><sub>日食/时空转场（VRChat 候选世界）</sub></td>
<td align="center"><img src="docs/media/vrc/vrc-12-time-capsule-2126.png" alt="VRChat 2126 时间胶囊" width="100%"><br><sub>2126 时间胶囊与苔藓铜牌</sub></td>
</tr>
</table>

### V4.5 对照与连续游玩

- 同机位/水体：[2026 对照](docs/media/v45/comparison-2026.jpg) · [2126 对照](docs/media/v45/comparison-2126.jpg) · [水体对照](docs/media/v45/comparison-water.jpg)
- VRChat 电影级/标准 A/B：[cinematic-ab.jpg](docs/media/v45/cinematic-ab.jpg)
- 连续序列 GIF（walk / train / rain / 14.65s eclipse）见 Release 的 `UNITY-XR-V4.5-review-bundle.zip` 与 `builds/V4.5-*/sequence-gif/`。

### 原版对照

原版由 norio 在 WebGL/Three.js 中实现。下列截图取自原版固定机位，用于对照，不代表像素级复刻：

| 原版 2026 | 原版 2126 |
|---|---|
| <img src="docs/media/original/2026-01-initial.jpg" alt="原版 2026" width="100%"> | <img src="docs/media/original/2126-01-initial.jpg" alt="原版 2126" width="100%"> |
| <img src="docs/media/original/2026-02-platform-centre.jpg" alt="原版 2026 站台" width="100%"> | <img src="docs/media/original/2126-06-water-vegetation.jpg" alt="原版 2126 水与植被" width="100%"> |

当前版本使用 Unity 的物理光照、HDR 天空、PBR 材质、空间音频和 XR 交互；原版用于提供比例、光影气质、构图、色彩与叙事参考。原版地址：<https://norio.github.io/tokyo-platform/>。

### 已实现的主要功能

- **两个完整时代**：2026 现代高円寺站与 2126 百年后废墟；双向切换、14.65 秒时空事件、日食/空间侵蚀、天气/黄昏/雨/雾。
- **E233-0 中央线快速列车**：内凹车门玄关、对侧车窗、LCD 门楣屏、吊环、拉丝扶手、行李架、酒红长椅、车头/车尾外观、受电弓、可开门与纵深内饰。
- **可探索的站台互动**：公共信息终端（三语菜单）、售票/检票、售货机、回收箱、座椅、雨伞、手电筒、报纸、老照片、车票、IC 卡等。
- **10 枚百年记忆与轻度解谜**：车票/读卡器、夕刊、售货机、生锈售货机、旧照片、折纸鹤、高円寺木制印章台、长椅等候中央线、玻璃风铃、苔藓时间胶囊；集齐 10/10 获得旅人金徽。
- **PICO 纯手势与手柄**：PICO OpenXR 手势追踪、捏合交互、传送/步行、腕部菜单、手势射线/落点环、触觉步反馈；同时保留手柄路径。
- **35mm 摄影模式**：取景器、三分线/对焦框、自拍倒计时、保存 PNG；菜单、设置、三语 UI、空间音频与 34 轨声音（日语站台广播、发车旋律、环境、列车、脚步、道具音效）。
- **高级渲染（V4）**：V4Optics（AgX 风格调色/胶片肩部/线性合成）、V4Material（SpecularAA/Lagarde AO/叶片风摆/覆盖率抗闪）、V4Water（无 GrabPass 的站点空间反射/折射/波纹/焦散/吸收）、V4Singularity/RailSky（吸积盘/光子环/引力透镜/星空）、解析体积 Sunbeams、HDR 日出/夏云天空、接触阴影与湿润材质；全部在 V4 双端烘焙/构建中落地。
- **VRChat 社交/网络**：UdonSharp 同步时代状态、14.65 秒状态机、列车时钟、多人同步广播/合影、菜单、座椅、拾取与本地设置。

> 功能清单以仓库源代码和 V3.6 报告为准；未验证项不视为完成。

### 当前已知限制

- **PICO 真机未验证**：纯手势、6DoF 追踪、性能/发热、长时间运行需在 Space Pro 实机验收。
- **VRChat 客户端/PCVR/多人未验证**：候选 `.vrcw` 已构建，Editor 12 机位通过；正式主场景尚未替换。
- **PICO XR Film**：`TokyoFilm` 的 `OnRenderImage` 在 XR 单通道立体下仍关闭；V4/V4.5 画面由 V4Optics 内联合成与 V4Water 承担。详见 [`handover/ASTRA-V4.md`](handover/ASTRA-V4.md)。
- **VRChat 候选场景**：V4.5 仍构建 `Astra02Candidate/Candidate.unity`，未替换正式主场景，等待客户端/PCVR/多人实机验收。
- **电影级性能/连续序列**：V4.5 的 Cinematic 档 GPU 帧率未在 VRChat 客户端/PCVR 实测；walk/train/rain/eclipse GIF 为 Editor 逐帧捕获，不是真机/客户端实时录屏。
- **二进制资产**：仓库不包含 Unity `Library`、SDK、PICO/VRChat SDK 包、大型 APK/VRCW、超大网格/纹理；完整运行构建与可选源资产包见 Releases。构建方法见 [`docs/BUILDING.md`](docs/BUILDING.md)。

### 仓库结构

```text
pico-unity/                 PICO Unity 6 工程（Koenji 运行时/Editor/着色器/Port/Sky/场景）
vrc-world-test/             VRChat 候选工程（Astra02 材质/着色器/场景、音频、Astra02Candidate）
tools/                      程序化音频/纹理、V4Optics 烘焙脚本、资源与验证工具
upstream/tokyo-platform/    原版 MIT 源码（src/、LICENSE、CREDITS.md）
docs/                       V4.5/V4 报告、构建/验证说明、素材许可、V4 烘焙/截图
handover/                   ASTRA-V4 高级图形问题与进度
builds/                     本地运行产物（不提交 Git；Release 提供）
```

完整目录说明见 [docs/BUILDING.md](docs/BUILDING.md)。

### 构建与获取

1. 克隆本仓库。
2. 按 [`docs/BUILDING.md`](docs/BUILDING.md) 安装 Unity 6000.3.25f1（PICO）或 Unity 2022.3.22f1c1 + VRChat SDK 3.10.7（VRChat）；PICO/VRChat SDK 不随仓库分发。
3. 从 [Releases](https://github.com/Pasukalu/TokyoPlatformXR/releases/tag/v4.5) 下载：
   - `TokyoPlatformXR-V4.5-PICO-Unity6.apk` — PICO Unity 6 V4.5 APK（214 MB，ARM64）
   - `TokyoPlatformXR-V4.5-VRChat-HDR.vrcw` — VRChat V4.5 HDR world（116 MB）
   - `TokyoPlatformXR-V4.5-PICO-source-assets.zip` — PICO 源资产（含修复后的 `Craft_FurinBell.asset`，解压到 `pico-unity/Assets/`）
   - `TokyoPlatformXR-V4.5-VRC-meshes.zip` — VRChat 源网格（`Meshes/`，解压到 `vrc-world-test/Assets/TokyoPlatform/`）
   - `UNITY-XR-V4.5-review-bundle.zip`、`SHA256SUMS.txt`
4. 原生运行/构建产物不提交普通 Git 历史，避免仓库膨胀和二进制污染。SDK 包（PICO XR / VRChat SDK）仍需按官方渠道安装，未随附。

### 验证（V4.5）

| 检查 | 结果 |
|---|---|
| PICO V4.5 烘焙 | 8 层 `nonFinite=0`；`BOUND Water.mat 2048 ASTC_6x6` |
| PICO V4.5 APK | 214,014,633 B；SHA256 `B4AC33F9935EE8B8E522DC9279EB689247AF54423BD4069E1274708AFFAD9D35` |
| PICO V4.5 PlayCheck | `KOENJI PLAY OK`；15 张；`builds/V4.5-PICO/play-*.png` |
| PICO V4.5 模拟器 | `KOENJI READY`（RTX 5080 / PICO Display / 3D=True / clips=34） |
| VRChat V4.5 烘焙 | 8 层 `nonFinite=0`；`BOUND Koenji_Rain.mat 4096 BC7` |
| VRChat V4.5 渲染 | 12 电影级 + 12 标准机位；A/B mean 6.4–7.4 RGB；4 段连续序列 |
| VRChat V4.5 `.vrcw` | `SUCCESS / EXIT 0`，116,360,823 B；SHA256 `1984E6398D0E2D7CD4B7C6CFF977DAB0E6169A55E5194819D5EB37833EB8507F` |
| VRChat 客户端 / PCVR / 多人 | **尚未验证** |
| PICO Space Pro 真机 | **尚未验证** |

详见 [`docs/V4.5-report.md`](docs/V4.5-report.md) 与 [`docs/VERIFICATION.md`](docs/VERIFICATION.md)。

### License & credits

- **Original project**: [norio/tokyo-platform](https://github.com/norio/tokyo-platform), MIT, commit `77e10dba6e52ea762614c1d0130e032cb2667e5c` — original `LICENSE` preserved at `upstream/tokyo-platform/LICENSE`.
- **This project’s code & shaders**: MIT; original copyright + modifications retained (see [`LICENSE`](LICENSE)).
- **Third-party assets**: Poly Haven CC0 textures/skies, Wikimedia Commons CC0 photos, freesound CC0 footsteps, and original procedurally generated audio/textures. Full attribution: [`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md), [`docs/ASSET-LICENSES.md`](docs/ASSET-LICENSES.md).
- **Fonts**: Craft textures are rendered locally using Windows Japanese system fonts (Yu Gothic / Yu Mincho). No font files are redistributed; see third-party notices.
- **SDKs**: PICO Unity Integration SDK and VRChat Worlds SDK are not redistributed; install them from their official channels under their own licenses.
- **AI assistance**: code, shaders, documentation and procedural asset generation were produced with AI-assisted development tools and reviewed/tested by the developer. No third-party copyrighted assets were generated by AI.

### English

**Tokyo Platform XR** is a bilingual fan-made XR reimagining of [norio/tokyo-platform](https://github.com/norio/tokyo-platform): a 2026 dusk Koenji station and its 2126 overgrown centennial counterpart, built twice:

- **PICO Space Pro** — native Unity 6 / OpenXR standalone app.
- **VRChat PC/PCVR** — Unity 2022.3.22f1c1 + Worlds SDK 3.10.7 + UdonSharp.

Highlights include the two-era station, a 14.65 s eclipse/time transition, E233-0 commuter train with deep door vestibules and interior, 10 century memories and light puzzles, 35 mm photography, spatial audio with Japanese station announcements and four-material footsteps, hand-tracked PICO interactions, HDR sunrise/summer skies, wet-surface materials, volumetric sunbeams, water, vegetation and procedural PBR story props.

**Verified in V4.5:** PICO V4.5 APK, PlayCheck (`KOENJI PLAY OK`, 15 cameras), official emulator (`KOENJI READY` / RTX 5080 / 3D=True), VRChat V4.5 bake (`nonFinite=0`), 12 cinematic + 12 standard Editor renders, 8 continuous sequence GIFs, and candidate `.vrcw` build. **Not yet verified:** PICO Space Pro physical hardware, VRChat Windows client, PCVR, multiplayer, cinematic GPU frame rate. See [handover/ASTRA-V4.md](handover/ASTRA-V4.md).

**Build:** see [docs/BUILDING.md](docs/BUILDING.md). **Downloads:** [Releases](https://github.com/Pasukalu/TokyoPlatformXR/releases/tag/v4.5) — runnable APK / `.vrcw`, source asset packs, review bundle and SHA-256 checksums. Large binary assets are shipped as release assets, not committed to ordinary Git history.

**License:** original code/assets are MIT (norio); project code is MIT; third-party assets are CC0 as listed in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). SDKs and fonts are not redistributed.

---

*Repository maintained by Pasukalu. Not affiliated with or endorsed by norio, JR East, PICO, or VRChat.*
