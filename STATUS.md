# Tokyo Platform XR — STATUS

- 当前阶段：**UNITY-XR-V4.5 视觉品质、公共界面与连续游玩升级完成**（V4/V3.6 完整保留）。PICO V4.5 APK 已构建、PlayCheck 通过、官方模拟器 `KOENJI READY`；VRChat V4.5 已构建 `.vrcw`、电影级/标准 A/B 与四段连续序列通过。

## V4.5 交付产物

- **PICO V4.5**：`builds/UNITY-XR/Koenji-XR-V4.5.apk`（214,014,633 B，SHA256 `B4AC33F9935EE8B8E522DC9279EB689247AF54423BD4069E1274708AFFAD9D35`）；`KOENJI PLAY OK`；`KOENJI READY` / RTX 5080 / 3D=True / clips=34。
- **VRChat V4.5**：`builds/V4.5-VRC/TokyoPlatform-V4.5.vrcw`（116,360,823 B，SHA256 `1984E6398D0E2D7CD4B7C6CFF977DAB0E6169A55E5194819D5EB37833EB8507F`）；8 层 `nonFinite=0`；12 电影级 + 12 标准机位；`.vrcw` `SUCCESS / EXIT 0`。
- **修复/打磨**：PICO `Craft_FurinBell.asset` 零法线修复；V4Baker 全 RGBA NaN/Inf 检查；JR 终端/导览板/个人菜单重绘与调试字样清理；VRC 电影级档位（无 Bloom/饱和度/锐化）与 PICO 米白 JR 终端；连续 walk/train/rain/14.65s eclipse 序列 GIF 与原版对照。
- **证据**：`reports/UNITY-XR-V4.5-report.md`、`reports/UNITY-XR-V4.5-FILE-LIST.md`、`reports/UNITY-XR-V4.5-review-bundle.zip`、`builds/V4.5-PICO/`、`builds/V4.5-VRC/`、`builds/V4.5-evidence/`。
- 未验证：PICO 真机、VRChat 客户端/PCVR/多人、电影级档位 GPU 帧率；V4.5 VRC 仍为候选场景。

- 当前阶段：**UNITY-XR-V4 双平台图形落地完成**（V3.6 稳定版完整保留）。PICO V4 APK 已构建、PlayCheck 15 机位通过、官方模拟器 `KOENJI READY`；VRChat V4 八层图集/水体绑定/12+8 机位通过并成功构建 `.vrcw`。

## V4 交付产物

- **PICO V4**：`builds/UNITY-XR/Koenji-XR-V4.apk`（212,350,527 B，SHA256 `09D3F3DD44383260327D9EB9CBF834E922CB1EEAD2A12A799DD4E0B9DB03F788`）；PlayCheck `KOENJI PLAY OK`，模拟器 `KOENJI READY` / RTX 5080 / 3D=True / clips=34；V4 烘焙沿用已通过结果，未重跑。
- **VRChat V4**：`builds/V4-VRC/TokyoPlatform-V4.vrcw`（115,366,395 B，SHA256 `68AE4D91C2BB25716095D747ACFB61C41CDCDA985FF37EB63C92FA30DE098056`）；八层图集、`Koenji_Rain.mat 4096 BC7` 水体绑定、12 环境机位 + 8 V4 机位通过，构建 `SUCCESS / EXIT 0`；仍为候选场景。
- **VRC 第 5 层 NaN 根因**：`EdoGlassDome` 风铃网格正反三角共享顶点导致零法线，Standard 归一化产生 NaN（仅 3 像素）；已将正/背面顶点分离并原地修复 `VRC_FurinBell.asset`，同步修复 PICO/ VRC 生成器；未删检查、未伪造黑色。修复后只重跑 `Optics.ps1 -Target VRC`。
- 详细证据：`reports/UNITY-XR-V4-report.md`、`reports/UNITY-XR-V4-FILE-LIST.md`、`reports/UNITY-XR-V4-review-bundle.zip`、`logs/ASTRA-V4/`、`builds/ASTRA-V4/`、`builds/V4-VRC/`。
- 未验证：PICO 真机、VRChat 客户端/PCVR/多人、V4 正式 VRC 主场景替换。

- 当前阶段：**UNITY-XR-V3.6 双平台精品化升级与 VRChat HDR 恢复完成**。PICO V3.6 APK 已构建并通过 PlayCheck 15 机位与官方模拟器实测；VRChat V3.6 HDR 构建失败根因已解决，已输出带 2048px 双时代摄影 HDR 天空的 `.vrcw` 并通过 12 机位实拍复核。
- 固定上游：`77e10dba6e52ea762614c1d0130e032cb2667e5c`；未改驱动、未公开发布、未使用 Computer Use/子 Agent；PICO XR Film/Water 维持 V3.5 冻结保护留交 Astra。

## V3.6 交付产物

- **PICO Unity 6**：`builds/UNITY-XR/Koenji-XR-V3.6.apk`（214,228,073 B，SHA256 `0ADD89A7E1DDB1D7EE6CA71959342586E5196554EB16C15F4EF2C71EF877CC1E`）
  - 接线 `KoenjiBuild.Wire` 通过（4951 renderers, 34 clips, 105 colliders）；PlayCheck **KOENJI PLAY OK**（15 张 1440×810，`pink=0`）。
  - PICO 官方模拟器（RTX 5080 / OpenXR）：`KOENJI READY`，`TOTAL PSS: 773,880 KB`，零报错，实拍 `builds/UNITY-XR/V3.6-shots/00-emulator.png`。
- **VRChat PC/PCVR（HDR 恢复）**：`builds/V3.6-VRC/TokyoPlatform-V3.6-hdr.vrcw`（103,137,601 B，SHA256 `7A23BA97268014ADF2CD0C4964D14ECE8B296069673CF303E1B9E6F3D6366E4A`）
  - `Astra02Upgrade.Run` 通过（`hdrSky=True`）；`Astra02Render.Run` 12 机位实拍通过（`builds/V3.6-VRC/vrc-shots/`）；`Astra02Build.Run` `SUCCESS / EXIT 0`。
- **保留回退版本**：`Koenji-XR-V3.apk`、`Koenji-XR-V3.5.apk`、`TokyoPlatform-V3-final.vrcw` 完整保留未覆盖。

## 本轮实际完成

1. **列车内外饰与材质**：12 节 E233-0 深度内凹车门玄关、门楣双 LCD、中吊广告、吊环、扶手、座椅、前脸与受电弓；双端 `Car.shader` 修复白爆与 Z 轴 NaN 噪点并新增拉丝不锈钢各向异性高光。
2. **手工 PBR 道具与体积光束**：双端 12 张真实日文字体/法线工艺纹理，重构折纸鹤、桧木高円寺印章台（盖章红印翻显）、木柄雨伞、江户玻璃风铃与苔藓铜牌百年时间胶囊 + 底部接触阴影 + 10 道立体安全 `Koenji/Sunbeams` 体积光柱。
3. **音频与交互打磨**：连续协同发音日语 PA、4 材质脚步声（混凝土/盲道/积水/落叶）、35mm 自拍倒计时、PICO 9-slice 圆角 JR 空间 UI、贝塞尔弧形手势射线、30 cm 直接捏合抓取与微震动。
4. **VRChat HDR 根因定位与恢复**：确认 V3.5 误判源于未传 `-astraLog`/`-astraOut` 与 Unity 2022/VRCSDK 无害 `Build Finished, Result: Failure.` 日志；将 2048px `FAST01_sunrise/summer.hdr` 原生集成入 `Koenji/Sky`（保留雨/雾/黄昏/14.65s 日食）并成功构建 `.vrcw`。

## 未验证与留交 Astra

- **未验证**：PICO Space Pro 真机纯手势/性能/发热；VRChat 客户端/PCVR/多人实机测试。
- **留交 Astra（`handover/ASTRA-V4.md`）**：PICO XR 单通道立体兼容 Film 后处理与无 GrabPass 水体；`research/V4-REFERENCE/shaders/` 高级着色器逐项接入。

## 交付与审查包

- `reports/UNITY-XR-V3.6-report.md`、`reports/UNITY-XR-V3.6-FILE-LIST.md`
- `reports/UNITY-XR-V3.6-review-bundle.zip`（附 `.sha256` 与 `.verify.json`）
- `handover/ASTRA-V4.md`、`logs/V3.6/`、`builds/UNITY-XR/V3.6-shots/`、`builds/V3.6-VRC/vrc-shots/`
