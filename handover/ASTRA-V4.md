# ASTRA-V4 — 移交高级图形攻关清单（V3.6 更新）

日期：2026-12-14  
当前交付基线：
- **PICO Unity 6 V3.6 APK**：`builds/UNITY-XR/Koenji-XR-V3.6.apk`（214,228,073 B，SHA256 `0ADD89A7E1DDB1D7EE6CA71959342586E5196554EB16C15F4EF2C71EF877CC1E`）— 官方模拟器运行通过，**XR 仍冻结关闭 Film/Water**。
- **VRChat PC/PCVR V3.6 HDR `.vrcw`**：`builds/V3.6-VRC/TokyoPlatform-V3.6-hdr.vrcw`（103,137,601 B，SHA256 `7A23BA97268014ADF2CD0C4964D14ECE8B296069673CF303E1B9E6F3D6366E4A`）— **HDR 天空构建失败问题已在 V3.6 彻底解决并交付**。
- 详细代码/证据：`reports/UNITY-XR-V3.6-report.md`、`reports/UNITY-XR-V3.6-FILE-LIST.md`、`logs/V3.6/`、`builds/UNITY-XR/V3.6-shots/`、`builds/V3.6-VRC/vrc-shots/`。

---

## A. [仍待 Astra 攻关] PICO XR 电影后处理与实验水体不兼容（V3.6 保持冻结）

**症状（继承 V3.5）**
- 在 Unity 6 + PICO OpenXR 单通道立体下启用 `TokyoFilm.OnRenderImage` 会导致模拟器全黑；仅禁用 Film 仍会出现 `TokyoWater` GrabPass/SSR 全屏水平串行伪影。
- 失败证据保留：`builds/UNITY-XR/Koenji-XR-V3.5-film.apk`、`builds/UNITY-XR/v35-emulator-stable.png`。
- V3.6 严格保留了 `StationAtmosphere.cs` 中的 `if (!xr)` 禁用保护，未改动 `TokyoFilm` / `TokyoWater` 底层代码。

**源码位置**
- `pico-unity/Assets/Koenji/Runtime/TokyoFilm.cs`（`OnRenderImage` + 5 级 RenderTexture/Graphics.Blit）
- `pico-unity/Assets/Koenji/Shaders/TokyoFilm.shader`
- `pico-unity/Assets/Koenji/Shaders/TokyoWater.shader`（`GrabPass _TPGrab` + SSR + 深度纹理）
- `pico-unity/Assets/Koenji/Runtime/StationAtmosphere.cs`（XR 禁用判断与创建入口）

**需要 Astra 处理**
1. 以 OpenXR 单通道立体安全路径（如兼容 `UNITY_STEREO_INSTANCING_ENABLED` / `UnityStereoTransformScreenSpaceTex` 的后处理或 URP RenderPass，或着色器内建 AgX 色调映射）替代传统 `OnRenderImage`。
2. 以无 GrabPass 的立体安全水体（参考 `research/V4-REFERENCE/shaders/` 的双目解析反射/Cubemap + 预烘焙岸线与法线波纹）替代 `TokyoWater`，并保留可切换开关与桌面/PlayCheck 完整画质。
3. （可选优化）注意模拟器低余量内存下首次 `Loading.Preload` 曾触发 `Standard` 变体反序列化 OOM；可酌情收窄 `Standard` 变体或以自定义轻量 PBR 着色器替代道具材质。

---

## B. [✅ 已在 V3.6 解决] VRChat HDR 天空构建 Failure

**根因结论**
- Unity 2022.3.22f1c1 + VRChat Worlds SDK 3.10.7 在 `ExportCurrentSceneResource` 期间会固定输出一条无害内部日志 `Build Finished, Result: Failure.`（包括已通过的 V3 构建亦存在该行）。
- V3.5 实验调用 `Astra02Build.Run` 时未传入 `-astraLog` / `-astraOut`，真正的 `SUCCESS / EXIT 0` 被写入默认 `logs/V2-VRC/vrc-build.log`，导致查看主日志时误判失败。

**V3.6 恢复方案与验证证据**
- 在 `vrc-world-test/Assets/TokyoPlatform/Astra02/Shaders/Sky.shader` 与 `RailSky.cginc` 中通过 `#define VRC_HDR_SKY` 直接采样 2048px `FAST01_sunrise.hdr`（2026）与 `FAST01_summer.hdr`（2126），替代静态 `Skybox/Panoramic`，同时完整保留动态雨天/薄雾/黄昏/星空与 14.65 s 日食奇点。
- `Astra02Build.cs` 已补充同步输出 `[Astra02Build] SUCCESS ...` 到 Unity 主日志。
- 构建验证：`logs/V3.6/vrc-build.log`（`EXIT 0`）、`logs/V3.6/vrc-build-unity.log`（确认 2 张 HDR 纹理与 12 张 Craft 纹理及 `Sunbeams.shader` 均已打入 `.vrcw`）、`builds/V3.6-VRC/vrc-shots/`（12 机位全部复核通过）。
- **后续事项**：仅待 VRChat Windows 客户端 / PCVR / 多人实机验收通过后，再将候选场景合并替换正式主场景。

---

## C. [仍待 Astra 接入] V4-REFERENCE 高级渲染模块

`research/V4-REFERENCE/shaders/` 中的 AgX、Microsurface、Water Stereo、Foliage Wind A2C、Singularity 目前仍为参考源码（注：V3.6 已率先独立实现并双端验证了立体安全解析体积光束 `Koenji/Sunbeams`）。其余模块请按单模块独立编译 → 截图 → 双端构建流程逐步接入。

---

## D. 尚未验证项（需真机/客户端环境）

- PICO Space Pro 真机纯手势、帧率、功耗与发热。
- VRChat Windows 客户端进入、PCVR 双眼渲染、UdonSharp 多人同步与后加入玩家测试。
