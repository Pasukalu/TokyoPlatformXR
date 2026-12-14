# UNITY-XR V4 双平台图形落地与 VRChat 烘焙修复报告

日期：2026-12-14  
上游：`77e10dba6e52ea762614c1d0130e032cb2667e5c`  
基线：UNITY-XR V3.6（完整保留，未覆盖）

## 1. 结果摘要

| 平台 | V4 产物 | 大小 / SHA256 | 实际验证 |
|---|---|---|---|
| PICO Unity 6 | `builds/UNITY-XR/Koenji-XR-V4.apk` | 212,350,527 B / `09D3F3DD44383260327D9EB9CBF834E922CB1EEAD2A12A799DD4E0B9DB03F788` | V4 APK 构建成功；`KOENJI PLAY OK`（15 机位）；官方 PICO 模拟器 `KOENJI READY` / `3D=True` / RTX 5080；V4 Editor 8 机位通过 |
| VRChat PC/PCVR | `builds/V4-VRC/TokyoPlatform-V4.vrcw` | 115,366,395 B / `68AE4D91C2BB25716095D747ACFB61C41CDCDA985FF37EB63C92FA30DE098056` | V4 八层图集烘焙通过；`BOUND Koenji_Rain.mat 4096 BC7`；V4 Editor 8 机位 + 12 环境机位通过；`.vrcw` 构建 `SUCCESS / EXIT 0` |

保留回退：`Koenji-XR-V3.6.apk`（`0ADD89A7…`）、`TokyoPlatform-V3.6-hdr.vrcw`（`7A23BA97…`）哈希未变。

## 2. VRChat 第 5 层 NaN 根因与修复

### 现象与定位

`V4Baker` 在 VRChat 候选场景第 5 层（2126 向上正交投影）检测到 3 个 `NaN` 像素，触发 `Invalid HDR plate 5`；在此之前第 0–4 层均有限、`magenta=0`。

新增最小 Editor 探针 `V4Probe.cs`（仅渲染第 5 层，按着色器/渲染器 A/B，不改变烘焙检查）：

- 全场景 7136 个启用渲染器，8 类着色器：`Opaque`、`Cutout`、`Transparent`、`Standard`、`Unlit/Texture`、`Koenji/Sunbeams`、`Particles/Standard Unlit`、`VRChat/Sprites/Default`。
- `FULL bad=3 R=3 G=3 B=3 meanG=0.1767`，坏像素全部为 `(NaN,NaN,NaN,1)`。
- 关闭 `Standard` 组 → `bad=0`；单独关闭 `EdoGlassDome` → `bad=0`；近景渲染该风铃 `EDO_CLOSE bad=87`。
- 根因**不是** V4 HDR/Film/微表面/植被/水体数学，而是 **`VRC_FurinBell` 风铃网格的零法线**：
  - `Astra02Upgrade.BuildFurinBellMesh()` 原实现把每个四边形的正、反两组三角形写入**同一组共享顶点**，再调用 `Mesh.RecalculateNormals()`；正反法线贡献精确抵消，全部顶点法线变为 `(0,0,0)`。
  - 材质 `V36Prop_EdoGlassBell` 使用 Unity `Standard`（透明玻璃）。Standard 片元着色器对法线归一化；零法线在向上正交视角覆盖到风铃的 3 个像素处产生 NaN（`LinearEyeDepth` 无关；关闭 `EdoGlassBell` 即消失）。
  - PICO 的 `StoryPropsBuilder.BuildFurinBellMesh()` 存在同源写法；因此同步修复两端生成器。

### 修复内容

1. **VRChat** `Astra02Upgrade.cs`：拆分 `FillFurinBell(Mesh)`；正、背面使用**独立顶点**（294 顶点、480 三角形），保留真实双面中空玻璃；`RecalculateNormals()` 后校验 `zero/non-finite normals == 0`；`BuildFurinBellMesh()` 复用该几何。
2. **PICO** `StoryPropsBuilder.cs`：同样拆分正/背面顶点并加入零/非有限法线校验，供后续重建使用。
3. 已序列化的 `VRC_FurinBell.asset` 以 `Astra02Upgrade.RepairFurinAsset()` 原地修复（不重建场景/不改变 GUID）。
4. 未删除 `V4Baker` 的 `pink`/`luminance`/`NaN` 检查；未将 NaN 染黑或跳过；`V4Baker` 与 `Optics.ps1` 内嵌源码保持一致（本次修复未改 V4Baker 逻辑，无需改写其嵌入源码）。
5. 修复后只重跑 `pwsh -NoProfile -File .\tools\astra-v4\Optics.ps1 -Target VRC`；未重跑 PICO 烘焙。

### 数学与有限值审计

| 位置 | 审计结论 |
|---|---|
| `V4_FurinBell` 法线 | **实际错误点**：共享顶点正反三角导致零法线 → Standard `normalize(0)` NaN；已修复/校验 |
| `StationSurface` 法线 | `o.Normal=normalize(n)`、`WorldNormalVector` 与修复后的风铃网格；探针近景/全层 `bad=0` |
| `V4_GeometricSpecularAA` | `max(filteredRoughness2,1e-4)`、`saturate`、`sqrt(sqrt(...))`；无零/负开方输入 |
| `V4_LagardeSpecularAO` | `pow(max(NoV+ao,1e-4), exp2(...))`，底数严格正 |
| `KJCoverage` | `max(.052,fwidth(a))`、`max(1e-6, ...)`，无除零 |
| `V4Optics` / `V4Print` | 分母 `x*(2.43*x+.76)+.147 ≥ .147`；`log2(max(l,.00018))`；`pow(f,2.2)` 底数非负 |
| `Sunbeams` | `sqrt(max(0,...))`、`pow(max(.19,...),-1.5)`、`max(dist,1e-4)`、`dy` 最小值保护；最终结果有限 |
| `RailSky` / `V4Singularity` | `asin(clamp())`、`saturate`、指数衰减与混合；`_V4Eddies` 采样已绑定 |
| `V4Water` / `Rain` | 无屏幕抓取；`saturate` 与 `max` 保护；图集 `_StationAtlas` 已绑定 |
| `HDR` 输出 | 8 层 `linearG`：0.1513 / 0.1977 / 0.1361 / 0.2888 / 0.2200 / 0.1777 / 0.1006 / 0.1628；全部 `magenta=0`，`NaN/Inf` 检查保留 |

## 3. V4 图形模块与生产集成

- **V4 Optics**：`V4Print`/AgX 风格中性轴拟合、肩部高光滚降、线性合成；PICO 使用 `_TPLinearComposite`，VRC 使用 `_UdonTPLinearComposite`；烘焙单眼探针保留线性 HDR 输出。
- **V4 Material**：几何微表面 SpecularAA、Lagarde 镜面 AO、叶片风摆、裁剪覆盖率抗闪、植物线性调色。
- **V4 Water**：移除屏幕抓取/GrabPass；基于预烘焙 4096×2048 站点图集、岸线、波浪与站点空间反射/折射；PICO 2048 ASTC 6×6，VRC 4096 BC7；V4Baker 自动绑定图集；V4 水面已实际渲染并出图。
- **V4 Singularity / RailSky**：吸积盘、黑洞环、星空、雨/薄雾/黄昏/日食共存；V3.6 HDR 2048 天空保留。
- **Sunbeams**：解析有限体积射线积分（VRC 8 taps、PICO 4 taps），无 GrabPass。
- **E233 / 道具 / 植被 / 音频 / 交互**：继承 V3.6 全部内容；未降低画质或回退功能。
- **PICO**：V4 场景接线、V4 图集/水体绑定已包含在 V4 APK；`StationAtmosphere` XR 路径继续避免 OnRenderImage/GrabPass；V4 Editor 8 机位、PlayCheck 15 机位、模拟器实拍均通过。
- **VRChat**：候选场景 `Astra02Candidate/Candidate.unity` 完成 V4 烘焙/水面绑定并构建 `.vrcw`；正式主场景尚未替换，等待客户端/PCVR/多人实机验收后再合并。

## 4. 构建与验证证据

| 检查 | 结果 | 证据 |
|---|---|---|
| V4 第 5 层修复前探针 | `FULL bad=3`、`EDO_CLOSE bad=87` | `logs/ASTRA-V4/V4Probe-20261214-205312.log` |
| 风铃资产原地修复 | `normals=294 zero=0 verts=294 tris=480` | `logs/ASTRA-V4/V4FurinRepair-20261214-205426.log` |
| 修复后探针 | `FULL bad=0`、`EDO_CLOSE bad=0` | `logs/ASTRA-V4/V4Probe-20261214-205440.log` |
| VRC 重跑 `Optics.ps1 -Target VRC` | 8 层全部有限；`BOUND Assets/.../Koenji_Rain.mat 4096 BC7`；`PASS editor D3D11` | `logs/ASTRA-V4/VRC-20261214-205500.log`、`Optics-VRC-rerun.out` |
| PICO V4 烘焙（之前完成，未重跑） | 8 层有限；`BOUND Assets/Koenji/Water.mat 2048 ASTC_6x6`；`PASS` | `logs/ASTRA-V4/PICO-20261214-204617.log` |
| PICO V4 APK | `KOENJI ANDROID Succeeded errors=0`，212,350,527 B | `logs/ASTRA-V4/pico-apk-v4.log` |
| PICO V4 PlayCheck | `KOENJI PLAY OK`，15 张 | `logs/ASTRA-V4/pico-playcheck-v4.log`、`builds/ASTRA-V4/PICO/play-*.png` |
| PICO V4 模拟器 | `KOENJI READY XR=PICO Display / RTX 5080 / 3D=True / clips=34` | `logs/ASTRA-V4/pico-v4-logcat.txt`、`00-emulator.png` |
| VRC V4 渲染 | 12 环境机位 + 8 V4 机位 | `logs/ASTRA-V4/vrc-render-v4.log`、`builds/V4-VRC/vrc-shots/`、`builds/ASTRA-V4/VRC/` |
| VRC V4 `.vrcw` | `SUCCESS / EXIT 0`，115,366,395 B | `logs/ASTRA-V4/vrc-build-v4.log`、`builds/V4-VRC/TokyoPlatform-V4.vrcw` |

## 5. 尚未验证 / 限制

- PICO Space Pro 真机：纯手势、6DoF、帧率、发热、长时间运行未验证。
- VRChat Windows 客户端、PCVR、多人同步/后加入玩家未验证；V4 VRC 仍为候选场景构建，未替换正式主场景。
- PICO 现有 `Craft_FurinBell.asset` 为 V3.6 资产；本次遵守“不重跑 PICO 烘焙”，仅同步修复源生成器并验证 V4 PlayCheck/模拟器无 NaN；下一次 PICO 重建将生成独立正背面法线资产。
- 体感/舒适度、VRChat 客户端性能、帧率与网络测试仍待真机/客户端环境。

## 6. 交付物

- PICO：`builds/UNITY-XR/Koenji-XR-V4.apk`
- VRChat：`builds/V4-VRC/TokyoPlatform-V4.vrcw`
- V4 渲染：`builds/ASTRA-V4/PICO/`、`builds/ASTRA-V4/VRC/`、`builds/V4-VRC/vrc-shots/`
- 验收包：`reports/UNITY-XR-V4-review-bundle.zip`（附 `.sha256`、`.verify.json`）
- 文件清单：`reports/UNITY-XR-V4-FILE-LIST.md`
- V3.6 稳定回退完整保留。
