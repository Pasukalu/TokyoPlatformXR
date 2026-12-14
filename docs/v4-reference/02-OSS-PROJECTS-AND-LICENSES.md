# 02 — 可复用开源项目、许可证核验与源码路径清册

> 本文档中列出的每一个开源仓库、SPDX 许可证与内部源码路径均已核实，严禁直接照搬受版权限制的商业世界资产。
> 针对每个项目，给出**准确仓库地址、许可证合规要求、核心源码路径、关键算法以及 PICO Unity 6 / VRChat Built-in Forward 适配结论**，供 Astra Max 直接参考或按协议合规复用。

---

## 1. 许可与兼容性总览表

| 项目 | 官方地址 | 核实许可证 | 核心可复用内容 | PICO Unity 6 (Built-in Forward) | VRChat PC/PCVR (SDK 3.10.7) | 推荐优先级 |
|---|---|---|---|---|---|---|
| **norio/tokyo-platform** | `https://github.com/norio/tokyo-platform` | **MIT** | 原版光场、列车解析阴影、薄片植被 SSS、黑洞奇点、水体焦散、JR 站台尺寸与音景 | 直接移植算法 | 直接移植算法 | **P0（基石）** |
| **Google Filament** | `https://github.com/google/filament` | **Apache-2.0** | 多重散射 GGX、Lagarde `computeSpecularAO`、Geometric Specular AA、各向异性 BRDF、AgX 管线 | 抽取 HLSL 数学模块 | 抽取 HLSL 数学模块 | **P0（材质核心）** |
| **KhronosGroup/ToneMapping** | `https://github.com/KhronosGroup/ToneMapping` | **Apache-2.0** | `PBR_Neutral` 精确保色色调映射，防高亮偏色 | 极轻量，适合 `allowHDR=false` 端内映射 | 可与 AgX 并列作为菜单摄影色调选项 | **P0（色调）** |
| **Minimal AgX (IOLITE / Three.js)** | `https://iolite-engine.com/blog_posts/minimal_agx_implementation` & `three@0.187.0` | **MIT** | 无 LUT 6 阶多项式 AgX + Inset/Outset 矩阵（默认/Punchy 风格） | **首选端内电影级色调映射**（已编入 `V4_ToneMap_AgX.cginc`） | 既可用于 Shader 也可用于生成 PPv2 3D LUT | **P0（电影感核心）** |
| **REDSIM/VRCLightVolumes** | `https://github.com/REDSIM/VRCLightVolumes` | **MIT** | 3D 体素 L1 球谐定向间接光，让玩家 Avatar 融入高円寺黄昏/2126 站台光场 | 无需（单人场景直接用原版 3D 光场） | **强烈推荐**：解决 VRChat 玩家像“贴纸”悬浮在场景中的通病 | **P0（VRChat 光照）** |
| **Silent's Filamented** | `https://gitlab.com/s-ilent/filamented` | **Apache-2.0**（含部分 MIT） | Unity Built-in Forward 的 Filament PBR 完整实现，内置 Light Volumes / LTCGI / Bakery 钩子 | 可参考其 Built-in Forward 宏与 Specular AA 写法 | 可直接作为 VRChat 道具/建筑参考标准材质 | **P1（参考/集成）** |
| **PiMaker/LTCGI** | `https://github.com/pimaker/ltcgi` | **Mixed-MIT（需署名）** | 线性变换余弦实时面光源，最适合站台 2.73 m 荧光灯管与列车车厢窗光反射 | 移动端开销偏高，建议改用解析胶囊高光近似 | **高画质加分项**：让站台长条荧光灯在湿润地面与列车不锈钢车体上形成真实长条反射 | **P1（VRChat 高级光）** |
| **Okabintaro/z3y_shaders** | `https://github.com/Okabintaro/z3y_shaders` | **MIT**（含 Apache-2.0 / Unity Companion 片段） | Unity Built-in Forward 替换标准着色器，原生支持 Bakery MonoSH、非球谐烘焙高光、Quest 适配 | 参考其 Built-in Forward 轻量变体与 MonoSH 解码 | 参考其 Bakery MonoSH + 光照贴图高光还原 | **P1（烘焙高光）** |
| **MochiesCode/Mochies-Unity-Shaders** | `https://github.com/MochiesCode/Mochies-Unity-Shaders` | **MIT** | VRChat 经典开源水体、标准材质与粒子着色器，含完整 SPI 立体宏与焦散/倒影写法 | 参考 `WaterDefines.cginc` 移动水体简化结构 | 参考其 VRChat SPI 深度采样与水面法线扰动 | **P1（水体参考）** |
| **orels1/orels-Unity-Shaders** | `https://github.com/orels1/orels-Unity-Shaders` | **MIT** | 模块化 VRChat 世界着色器库（分层材质、视差、水体、光量支持） | 参考模块化 `.cginc` 组织方式 | 直接兼容 VCC/VPM | **P2（模块参考）** |
| **SlightlyMad/VolumetricLights** | `https://github.com/SlightlyMad/VolumetricLights` | **BSD-3-Clause** | 经典 Unity Built-in 体积光 Raymarch + 双边模糊参考实现 | 移动端过重，仅借鉴其 Henyey-Greenstein 相位与噪声抖动公式 | 桌面可选，VR 推荐解析光束网格替代 | **P2（算法参考）** |
| **Ben Golus A2C (bgolus)** | 技术论文/公开代码片段（Anti-aliased Alpha Test） | 公开算法模式（自行重写实现） | `fwidth(alpha)` 导数缩放 + `AlphaToMask On` 硬件 MSAA 抗锯齿树叶 | **必选**：2× MSAA 下即显著消除 2126 植被闪烁 | **必选**：4× MSAA 下边缘接近离线渲染品质 | **P0（植被必选）** |
| **Silent's Clear Water 2** | Booth / Silent 发布页 | **CC BY-SA 4.0（注意 ShareAlike 传染性！）** | VRChat 立体水体参考 | ⚠️ **仅学习思路，切勿直接复制代码**（ShareAlike 要求衍生代码同协议开源） | ⚠️ **仅学习思路，切勿直接复制代码** | **仅参考（避开传染协议）** |

> [!WARNING]
> **许可证合规底线**：
> 1. **Apache-2.0**（Filament / Khronos PBR Neutral / Filamented）与 **MIT**（tokyo-platform / Minimal AgX / VRC Light Volumes / Mochie / orels1 / z3y）均可安全用于本项目，但必须在 `CREDITS` / `docs/ASSET-LICENSES.md` 中保留原始版权声明与许可证文本。
> 2. **LTCGI** 要求在世界内或署名页显式注明：*"This world uses LTCGI by _pi_, see github.com/pimaker/ltcgi"*。
> 3. **CC BY-SA 4.0**（如 Silent's Clear Water）具有 ShareAlike 条款，**只作技术原理参考，严禁拷贝其源码进入闭源或非 SA 工程**。

---

## 2. 重点开源项目源码级精解

### 2.1 Google Filament（`google/filament` — Apache-2.0）
* **关键源码路径**：
  * `shaders/src/brdf.fs` — GGX 法线分布 `D_GGX`、Smith 联合几何遮蔽 `V_SmithGGXCorrelated`、各向异性 `D_GGX_Anisotropic` / `V_SmithGGXCorrelated_Anisotropic`、Charlie 光泽（布料/青苔绒感）。
  * `shaders/src/light_indirect.fs` — IBL 镜面反射、多重散射能量补偿 `energyCompensation = 1.0 + f0 * (1.0 / dfg.y - 1.0)`、Lagarde 镜面遮蔽 `computeSpecularAO`。
  * `shaders/src/shading_parameters.fs` — 几何法线曲率 Specular AA（`ddx(worldNormal)` / `ddy(worldNormal)` 方差映射至粗糙度下限）。
  * `libs/filabridge/` & `shaders/src/tone_mapping.fs` — AgX / ACES / PBR Neutral 色调映射实现。
* **给 Tokyo Platform XR 的直接价值**：
  * 粗糙金属（列车不锈钢车厢、站台不锈钢扶手、柱顶钢梁）在传统单次散射 GGX 下会发黑发死；加入 Filament 多重散射补偿后，拉丝不锈钢立刻恢复真实金属通透感。
  * 站台远景盲道凸点、排水格栅、钢轨扣件在 VR 头显中极易高频闪烁；加入 Filament 的 `GeometricSpecularAA`（`variance = 0.25`, `threshold = 0.18`）可从根源消除像素级噪点闪烁。

### 2.2 Minimal AgX + Khronos PBR Neutral（MIT / Apache-2.0）
* **关键源码路径**：
  * 本地已锁定参考：`E:\TokyoPlatformXR\upstream\tokyo-platform\node_modules\three\src\renderers\shaders\ShaderChunk\tonemapping_pars_fragment.glsl.js`（行 79–197）。
  * Khronos 官方参考：`KhronosGroup/ToneMapping` → `PBR_Neutral/pbrNeutral.glsl`。
* **为何选 AgX 而非 Unity 默认 ACES / Neutral**：
  * 高円寺 2026 的核心视觉冲击在于**高强度暖橘夕阳（`RGB(15.8, 9.18, 4.77)`）**、**冷青荧光灯管（`0xe6fcff × 6.7`）**、**红色禁止标志/中央线橘红腰带**以及**穿越时的炽热黑洞吸积盘**。
  * 传统 ACES 在高亮度下会把橘红强行偏色为刺眼荧光黄、把深蓝偏成诡异紫蓝；**AgX 通过 Rec.2020 Inset 矩阵向白点平滑收敛**，让夕阳高光自然过渡为胶片奶油白、冷青灯管保持清冽、黑洞火环呈现真实热辐射层次。
  * 本研究包已将严格校验过**行和为 1.0（已正确转置为 HLSL 行主序）**的 AgX Default、AgX Punchy、Khronos PBR Neutral 与 Norio Soft-Shoulder 全部封装进 `shaders/V4_ToneMap_AgX.cginc`。

### 2.3 REDSIM/VRCLightVolumes（`REDSIM/VRCLightVolumes` — MIT）
* **关键源码路径（VPM 安装后）**：
  * `Packages/red.sim.lightvolumes/Shaders/LightVolumes.cginc`
  * 核心函数：`LightVolumeSH(worldPos, L0, L1r, L1g, L1b)` 与 `LightVolumeEvaluate(worldNormal, L0, L1r, L1g, L1b)`
* **给 VRChat 世界的直接价值**：
  * 原版高円寺的 3D 光场（`daylight.bin` / `afterlight.bin`）只能照亮使用自定义着色器的场景网格，**无法照亮进入世界的 VRChat 玩家 Avatar**（Avatar 使用 LilToon / Poiyomi / Standard，读取 Unity Light Probes 或 VRC Light Volumes）。
  * 主流 VRChat 玩家着色器（lilToon、Poiyomi、Filamented、ORL、Mochie）均已原生支持 `VRC Light Volumes`！只要在 VRChat 世界中放置覆盖 2026/2126 站台腔体的 Light Volumes 并在时代切换时通过 Udon 切换激活组，**所有进入世界的玩家服装、头发、皮肤都会被精准染上站台夕阳掠射暖光与顶棚荧光冷光**，沉浸感跃升一个代差！

### 2.4 PiMaker/LTCGI（`github.com/pimaker/ltcgi` — Mixed-MIT，需署名）
* **关键源码路径**：
  * VPM 路径：`Packages/dev.ltcgi.ltcgi/Shaders/LTCGI.cginc`（旧版手动导入：`Assets/_pi_/LTCGI/Shaders/LTCGI.cginc`）
* **给高円寺车站的精准用法**：
  * 站台两侧顶棚各有一排 2.73 m 长条荧光灯管（`x = ±2.97 m, y = 3.20 m`）。不要把 48 根灯管全设为 LTCGI 光源（超预算），而是**合并为左右各 2–4 条长矩形面光（或跟随玩家附近 3 跨的动态面光槽）**，仅在 VRChat PC 高画质档开启。
  * 效果：站台微湿的磨石子地砖、自动贩卖机金属面、长椅与停靠列车的拉丝车体上会出现**物理精确的条形荧光灯反射与柔和漫射补光**，并且可在穿越断电瞬间同步熄灭/切换应急灯颜色！

### 2.5 VRChat 原生立体平面倒影：`VRC_MirrorReflection` + `_ReflectionTex0/1`
* **核心机制（无需第三方脚本，原生 SPI 双眼立体正确）**：
  * 在 VRChat 中，自行编写脚本创建反射相机常因 Single-Pass Instanced（SPI）左右眼投影矩阵差异导致 VR 双眼重影或撕裂。
  * 正确做法：在 2126 淹没轨道水面（`y = -0.50 m`）或站台大积水区（`y = +0.008 m`）挂接 VRChat SDK 原生 `VRC_MirrorReflection` 组件，将水面网格置于 `Default`（或自定义 `PlanarReflect`）层（**严禁放在内置 `Water` 层**，因为 VRChat 镜子会硬编码忽略 `Water` 层！），自定义水体着色器采样 `_ReflectionTex0`（左眼）与 `_ReflectionTex1`（右眼），再用双层水波法线做屏幕坐标扰动并融合 Beer-Lambert 吸收与焦散（完整实现见 `shaders/V4_Water_Stereo.cginc`）。
  * **性能控制**：Reflect Layers 仅勾选 `Default`（站台建筑、植被、天空、列车），取消勾选小道具与粒子；最大分辨率限制 `512`（中档）或 `1024`（高档），提供菜单一键切换至 `Box-Projected Cubemap` 模式（零额外相机开销）。

### 2.6 Silent's Filamented / z3y_shaders / Mochie's Shaders（Built-in Forward 工程范本）
* **Silent's Filamented**（`https://gitlab.com/s-ilent/filamented`，Apache-2.0）：
  * 展示了如何在 Unity Built-in Forward 管线中无缝接入 Google Filament BRDF、Box-Projected Reflection Probes、Geometric Specular AA、LTCGI 与 VRC Light Volumes，其 `Shared/` 头文件结构是编写自定义 Built-in Forward 着色器的最佳工程模板。
* **Okabintaro/z3y_shaders**（`https://github.com/Okabintaro/z3y_shaders`，MIT）：
  * 其 **Bakery MonoSH + Lightmap Specular** 解码思路非常值得 V4 借鉴：即使不使用实时点光源，也能从烘焙定向光照贴图/3D 光场中提取主导光方向，为静态场景表面恢复清晰的法线凹凸高光。
* **MochiesCode/Mochies-Unity-Shaders**（`https://github.com/MochiesCode/Mochies-Unity-Shaders`，MIT）：
  * `Mochie/Water Shader/` 提供了成熟的 Unity Built-in Forward 双眼立体深度重建（`LinearEyeDepth` + SPI 偏移修正）与移动端简化水体参考，可直接对照排查 PICO 与 VRChat PCVR 的立体水深差错。

---

## 3. 推荐给 Astra Max 的“零依赖”最小组合方案

为避免引入臃肿的第三方巨型包拖慢构建或引发 Unity 2022（VRChat）与 Unity 6（PICO）双端版本冲突，建议采用**“核心算法自研内联（本目录 `shaders/*.cginc`）+ VRChat 仅按需选装 1–2 个标准 VPM 照明包”**策略：

1. **双端共享（零外部依赖，直接复制 `V4-REFERENCE/shaders/`）**：
   * `V4_ToneMap_AgX.cginc`（AgX / PBR Neutral / Norio 软肩）
   * `V4_Microsurface_PBR.cginc`（多重散射 GGX + Specular AA + 雨水孔隙变暗 + 拉丝各向异性 + 程序化地砖/风化 + 解析列车阴影 + Lagarde Specular AO）
   * `V4_Water_Stereo.cginc`（立体平面/Box-Cubemap 双模式水体 + Beer-Lambert + 焦散 + 荧光灯管倒影 + 脚步涟漪）
   * `V4_Foliage_Wind_A2C.cginc`（薄片双波瓣 SSS + 阵风 + MSAA `AlphaToMask On`）
   * `V4_Volumetric_Sunbeams.shader`（VR 安全解析光柱）
   * `V4_Singularity_Transit.cginc`（相对论黑洞奇点 + 世界空间波前 + 应急冷青荧光灯）
2. **仅 VRChat 工程按需通过 VCC/VPM 引入**：
   * `REDSIM/VRCLightVolumes`（MIT，强烈建议必选，大幅提升多人社交时的 Avatar 光照融合度）
   * `PiMaker/LTCGI`（Mixed-MIT 需署名，高画质锦上添花，用于站台顶棚灯管真实面光反射）
