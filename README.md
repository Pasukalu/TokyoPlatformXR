# Tokyo Platform XR

**高円寺駅 2026 ⇄ 2126** — An interactive, bilingual (中文 / English) fan-made XR tribute to [norio/tokyo-platform](https://github.com/norio/tokyo-platform), rebuilt as two native-quality targets:

- **PICO Space Pro** — standalone Unity 6 / OpenXR / PICO XR application (`pico-unity`).
- **VRChat PC & PCVR** — Unity 2022.3.22f1c1 + VRChat Worlds SDK 3.10.7 + UdonSharp (`vrc-world-test`).

> Fan project. Original concept, code and assets: **norio / tokyo-platform**, MIT, commit `77e10dba6e52ea762614c1d0130e032cb2667e5c`. See [License & credits](#license--credits).  
> 非官方同人作品。原作与 MIT 许可见仓库内 `upstream/tokyo-platform/LICENSE`、`LICENSE` 与 `THIRD_PARTY_NOTICES.md`。

**Current public release:** [V3.6 — UNITY-XR](https://github.com/Pasukalu/TokyoPlatformXR/releases/tag/v3.6)

---

## 中文

### 项目亮点

2026 年的高円寺站是黄昏时分的现代高架站台；2126 年，同一座车站被百年植被、积水、锈蚀与苔藓重新接管。玩家可以在两个时代之间步行、探索、收集百年记忆、操作站台设施、乘坐列车、拍摄 35mm 照片，并在约 **14.65 秒**的日食/时空转场中见证车站穿越百年。

| 平台 | 当前版本 | 构建状态 | 已完成的验证 | 尚未验证 |
|---|---|---|---|---|
| **PICO Unity 6** | V3.6 APK | 已构建（ARM64 IL2CPP，Target API 36） | Unity PlayCheck `KOENJI PLAY OK`（15 机位、`pink=0`）；官方 PICO 模拟器（RTX 5080 / OpenXR）`KOENJI READY` + 实拍 | PICO Space Pro 真机纯手势、帧率、发热 |
| **VRChat PC/PCVR** | V3.6 HDR | `.vrcw` 构建成功（Unity 2022.3.22f1c1 + SDK 3.10.7） | Unity Editor 12 机位渲染；HDR 天空/材质/列车/道具在候选场景中实拍 | VRChat Windows 客户端实机、PCVR、多人同步与后加入玩家 |

> PICO XR 下的电影后处理 (`TokyoFilm`) 与实验 GetPass 水体 (`TokyoWater`) 因单通道立体兼容问题暂时关闭；桌面/Editor 保留完整效果。这是已知限制，详见 [`handover/ASTRA-V4.md`](handover/ASTRA-V4.md)。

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
- **高级渲染**：Astra02 间接光场/自定义天空、HDR 日出/夏云天空、湿润材质、金属/玻璃、植被与水面、体积光束、接触阴影、日食奇观；VRChat 额外保留动态天气与相机后处理路径。
- **VRChat 社交/网络**：UdonSharp 同步时代状态、14.65 秒状态机、列车时钟、多人同步广播/合影、菜单、座椅、拾取与本地设置。

> 功能清单以仓库源代码和 V3.6 报告为准；未验证项不视为完成。

### 当前已知限制

- **PICO 真机未验证**：纯手势、6DoF 追踪、性能/发热、长时间运行需在 Space Pro 实机验收。
- **VRChat 客户端/PCVR/多人未验证**：候选 `.vrcw` 已构建，Editor 12 机位通过；正式主场景尚未替换。
- **PICO XR Film/Water**：`TokyoFilm` 的 `OnRenderImage` 与 `TokyoWater` 的 GrabPass/SSR 在 XR 单通道立体下不兼容；当前 XR 运行时关闭，桌面/Editor 保留。详见 [`handover/ASTRA-V4.md`](handover/ASTRA-V4.md)。
- **V4-REFERENCE**：高级 AgX/微表面/立体水体/植被风摆/奇点着色器属于下一阶段参考与攻关资料，尚未全部接入生产构建。
- **二进制资产**：仓库不包含 Unity `Library`、SDK、PICO/VRChat SDK 包、大型 APK/VRCW、超大网格/纹理；完整运行构建与可选源资产包见 Releases。构建方法见 [`docs/BUILDING.md`](docs/BUILDING.md)。

### 仓库结构

```text
pico-unity/                 PICO Unity 6 工程（Koenji 运行时/Editor/着色器/Port/Sky/场景）
vrc-world-test/             VRChat 候选工程（Astra02 材质/着色器/场景、音频、Astra02Candidate）
tools/                      程序化音频/纹理、V3.5/V3.6 生成脚本、资源与验证工具
upstream/tokyo-platform/    原版 MIT 源码（src/、LICENSE、CREDITS.md）
docs/                       V3.6 报告、构建/验证说明、素材许可、V4 参考资料、截图
handover/                   ASTRA-V4 高级图形问题与进度
builds/                     本地运行产物（不提交 Git；Release 提供）
```

完整目录说明见 [docs/BUILDING.md](docs/BUILDING.md)。

### 构建与获取

1. 克隆本仓库。
2. 按 [`docs/BUILDING.md`](docs/BUILDING.md) 安装 Unity 6000.3.25f1（PICO）或 Unity 2022.3.22f1c1 + VRChat SDK 3.10.7（VRChat）；PICO/VRChat SDK 不随仓库分发。
3. 从 [Releases](https://github.com/Pasukalu/TokyoPlatformXR/releases/tag/v3.6) 下载：
   - `TokyoPlatformXR-V3.6-PICO-Unity6.apk` — PICO Unity 6 APK（214 MB，ARM64）
   - `TokyoPlatformXR-V3.6-VRChat-HDR.vrcw` — VRChat V3.6 HDR world（103 MB）
   - `TokyoPlatformXR-V3.6-PICO-source-assets.zip` — PICO 源资产（`StationData/` + `Koenji/Sections/`，解压到 `pico-unity/Assets/`）
   - `TokyoPlatformXR-V3.6-VRC-meshes.zip` — VRChat 源网格（`Meshes/`，解压到 `vrc-world-test/Assets/TokyoPlatform/`）
   - `UNITY-XR-V3.6-review-bundle.zip`、`SHA256SUMS.txt`
4. 原生运行/构建产物不提交普通 Git 历史，避免仓库膨胀和二进制污染。SDK 包（PICO XR / VRChat SDK）仍需按官方渠道安装，未随附。

### 验证（V3.6）

| 检查 | 结果 |
|---|---|
| PICO `KoenjiBuild.Wire` | 通过（4951 renderers, 34 clips, 105 colliders） |
| PICO `PlayCheck.Start` | `KOENJI PLAY OK`；15 张 1440×810；`pink=0` |
| PICO Android APK | `KOENJI ANDROID Succeeded`，214,228,073 B，SHA256 `0ADD89A7E1DDB1D7EE6CA71959342586E5196554EB16C15F4EF2C71EF877CC1E` |
| PICO 官方模拟器 | `KOENJI READY`（RTX 5080 / OpenXR PICO Display）；截图 `docs/media/pico/00-emulator.png` |
| VRChat `Astra02Upgrade.Run` | `hdrSky=True`，12 张工艺纹理、10 道 Sunbeams、E233 内饰与道具 |
| VRChat 12 机位 Render | 通过（2026 HDR 日出/2126 HDR 夏云/雨/黄昏/日食/列车/道具） |
| VRChat `.vrcw` 构建 | `Astra02Build` SUCCESS，103,137,601 B，SHA256 `7A23BA97268014ADF2CD0C4964D14ECE8B296069673CF303E1B9E6F3D6366E4A` |
| VRChat 客户端 / PCVR / 多人 | **尚未验证** |
| PICO Space Pro 真机 | **尚未验证** |

详见 [`docs/V3.6-report.md`](docs/V3.6-report.md) 与 [`docs/VERIFICATION.md`](docs/VERIFICATION.md)。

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

**Verified in V3.6:** PICO APK build, Unity PlayCheck (`KOENJI PLAY OK`, 15 cameras), official PICO emulator launch (`KOENJI READY` on RTX 5080 / OpenXR), VRChat candidate HDR `.vrcw` build and 12-camera Editor renders. **Not yet verified:** PICO Space Pro physical hardware, VRChat Windows client, PCVR, multiplayer. PICO XR film post-processing and experimental water are intentionally disabled in XR due to single-pass stereo incompatibility; the desktop/Editor path retains them. See [handover/ASTRA-V4.md](handover/ASTRA-V4.md).

**Build:** see [docs/BUILDING.md](docs/BUILDING.md). **Downloads:** [Releases](https://github.com/Pasukalu/TokyoPlatformXR/releases/tag/v3.6) — runnable APK / `.vrcw`, source asset packs, review bundle and SHA-256 checksums. Large binary assets are shipped as release assets, not committed to ordinary Git history.

**License:** original code/assets are MIT (norio); project code is MIT; third-party assets are CC0 as listed in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). SDKs and fonts are not redistributed.

---

*Repository maintained by Pasukalu. Not affiliated with or endorsed by norio, JR East, PICO, or VRChat.*
