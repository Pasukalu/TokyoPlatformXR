# Tokyo Platform XR — V4 高级实时渲染与艺术设计研究资料包（交付 Astra Max）

> **定位**：本目录（`E:\TokyoPlatformXR\research\V4-REFERENCE\`）为 **Astra Max** 在 V4 阶段进行画质与艺术突破的直接输入资料库，涵盖原版 `norio/tokyo-platform`（Commit `77e10dba6e52ea762614c1d0130e032cb2667e5c`, MIT）的源码级深度拆解、已核验许可证的开源项目与源码路径、双平台（**PICO Unity 6 + VRChat PC/PCVR SDK 3.10.7**）渲染参数工程手册、日式铁路美学与体感规范、硬性技术红线，以及 **6 份可直接参考/集成的 Unity Built-in Forward 候选着色器模块**。
>
> **工程隔离声明**：本轮研究严格只写入 `E:\TokyoPlatformXR\research\V4-REFERENCE\`，**未改动**任何 PICO / VRChat 正式工程、上游源码或全局状态文件，避免与并行开发冲突。

---

## 1. 目录索引

### 研究与工程文档（4 份）
| 文件 | 核心内容 | Astra Max 使用时机 |
|---|---|---|
| [`01-UPSTREAM-DEEP-DIVE.md`](file:///E:/TokyoPlatformXR/research/V4-REFERENCE/01-UPSTREAM-DEEP-DIVE.md) | 原版 `norio/tokyo-platform` 17 个核心源码文件的精确公式、常数与渲染管线拆解 + WebGL2 到 Unity Built-in Forward 的差距落地矩阵 | V4 立项与对齐原版摄影气质时首先阅读 |
| [`02-OSS-PROJECTS-AND-LICENSES.md`](file:///E:/TokyoPlatformXR/research/V4-REFERENCE/02-OSS-PROJECTS-AND-LICENSES.md) | 13 个开源渲染/VRChat 项目的仓库地址、核实 SPDX 许可证、内部源码路径、合规注意事项（含避开 CC BY-SA 传染协议提醒）与最小零依赖组合方案 | 决定引入或参考外部代码/VPM 包时核查 |
| [`03-RENDERING-TECHNIQUES-AND-PARAMS.md`](file:///E:/TokyoPlatformXR/research/V4-REFERENCE/03-RENDERING-TECHNIQUES-AND-PARAMS.md) | 7 大渲染专题的落地算法与参数表：AgX/PBR Neutral 色调与 PPv2、双眼立体水体倒影、VR 安全体积光柱、接触阴影与间接光、植被透光/风场/A2C、微表面 PBR/雨水孔隙/拉丝钢、14.65s 黑洞穿越与 VR 舒适度红线 | 调优材质、灯光、水体、后处理与穿越演出参数时对照执行 |
| [`04-JAPANESE-RAIL-ART-AND-FEEL.md`](file:///E:/TokyoPlatformXR/research/V4-REFERENCE/04-JAPANESE-RAIL-ART-AND-FEEL.md) | JR 东日本高円寺站毫米级空间比例、2026 黄昏 vs 2126 盛夏色温哲学、环境叙事与“间（Ma）”、桌面 vs VR 步行/纯手势人体工学、VRChat SDK 3.10.7 与 PICO Space Pro 硬性技术上限清单 | 美术校正、布局优化、性能排障与多人同步审查时核对 |

### 可直接参考/集成的候选着色器模块（`shaders/`，6 份）
> **验证层级标注**：以下着色器代码均按 Unity Built-in Forward（Linear）、Single-Pass Instanced 立体渲染、Android Vulkan/GLES3 全 `float` 精度与 VRChat `_Udon` 全局规范编写；因本轮禁止改动正式 Unity 工程，当前状态为 **`候选参考代码 / 尚未在目标工程编译验证`**，集成后请在 Unity Editor 触发着色器编译与双端实测。

| 模块 | 主要功能与亮点 | 建议落地优先级 |
|---|---|---|
| [`shaders/V4_ToneMap_AgX.cginc`](file:///E:/TokyoPlatformXR/research/V4-REFERENCE/shaders/V4_ToneMap_AgX.cginc) | 行和已校验的 HLSL 行主序 **AgX Default / Punchy / TokyoDusk**、**Khronos PBR Neutral**、**Norio 软肩曲线** + IGN 8-bit 去色带抖动 + `V4_SHADER_TONEMAP` 宏分流（PICO `allowHDR=false` 端内映射 / VRChat HDR 透传） | **P0（立竿见影解决 PICO 死白过曝与塑料感）** |
| [`shaders/V4_Microsurface_PBR.cginc`](file:///E:/TokyoPlatformXR/research/V4-REFERENCE/shaders/V4_Microsurface_PBR.cginc) | Filament **Geometric Specular AA**（消 VR 盲道/铁轨闪烁）、**Lagarde Specular AO**、**多重散射 GGX 补偿**、**E233 拉丝不锈钢各向异性**、**Lagarde 雨水孔隙变暗**、**Norio `fwidth` 地砖倒角 + Surfgrad 凹凸**、**零阴影贴图开销的列车解析 AABB 阴影** | **P0（材质质感与 VR 抗闪烁核心）** |
| [`shaders/V4_Water_Stereo.cginc`](file:///E:/TokyoPlatformXR/research/V4-REFERENCE/shaders/V4_Water_Stereo.cginc) | VRChat 原生 `VRC_MirrorReflection` 双眼立体反射（`_ReflectionTex0/1`）+ PICO **Box-Projected Cubemap** + **顶棚双排荧光灯管解析倒影** + 双层波纹/雨滴/6 槽脚步水圈 + Beer-Lambert 吸收（`0.66, 0.28, 0.19`）+ 阴影遮罩焦散 | **P0（2126 视觉灵魂与雨天质感）** |
| [`shaders/V4_Foliage_Wind_A2C.cginc`](file:///E:/TokyoPlatformXR/research/V4-REFERENCE/shaders/V4_Foliage_Wind_A2C.cginc) | 原版薄片次表面透光（蓝光强吸收 + Henyey-Greenstein `g = 0.52` + 背面间接光场透射）+ 朝太阳 `0.019 m` 防自阴影偏移 + 两级阵风场 + **Ben Golus MSAA `AlphaToMask On` 抗闪烁** | **P0（2126 植被通透感与 VR 清晰度）** |
| [`shaders/V4_Volumetric_Sunbeams.shader`](file:///E:/TokyoPlatformXR/research/V4-REFERENCE/shaders/V4_Volumetric_Sunbeams.shader) | 完整 Unity ShaderLab 文件：VR 安全解析雨棚光柱（`< 0.2 ms`）、Mie 前向散射、近距玩家防穿模渐隐、三维世界流动微尘、默认免 Depth Prepass、`VRC_UDON` 宏双端一键切换 | **P1（2026 黄昏/2126 天窗氛围点睛）** |
| [`shaders/V4_Singularity_Transit.cginc`](file:///E:/TokyoPlatformXR/research/V4-REFERENCE/shaders/V4_Singularity_Transit.cginc) | 完整移植原版 `singularity.ts`（引力透镜弯曲星空、双像吸积盘、光子环、多普勒增亮、冲击波）+ `materials.ts` 沿站台扫掠断电与每 12 m **冷青应急荧光灯管** + VR 舒适安全世界空间波前溶解 | **P1（14.65s 旗舰叙事高潮）** |

---

## 2. 给 Astra Max 的推荐 V4 落地顺序（投入产出比从高到低）

1. **第一波（画质代差最大、风险最低）**：
   * PICO 端在全场景着色器末尾接入 `V4_ToneMap_AgX.cginc`（`V4_SHADER_TONEMAP` + `AgX TokyoDusk`），彻底终结 `allowHDR=false` 下的高光死白；VRChat 端配置 Post-Processing v2（Bloom 阈值 `0.85` + AgX 3D LUT，VR 禁畸变/色差/运动模糊）。
   * 主场景与列车材质接入 `V4_Microsurface_PBR.cginc` 的 **Geometric Specular AA + Lagarde Specular AO + 解析列车 AABB 阴影 + 拉丝不锈钢各向异性 + 雨水孔隙变暗**。
2. **第二波（2126 与光影氛围飞跃）**：
   * 植被统一启用 `AlphaToMask On` + `V4_Foliage_Wind_A2C.cginc`（薄片透光 + 朝太阳阴影偏移 + 阵风）。
   * 水体接入 `V4_Water_Stereo.cginc`：VRChat 轨道水面挂 `VRC_MirrorReflection`（放 `Default` 层，非 `Water` 层，带菜单性能开关），PICO 走 Box-Projected Probe + 荧光灯管解析倒影 + 脚步水圈 + 焦散。
   * 放置 `V4_Volumetric_Sunbeams.shader` 斜切光柱（2026 东檐 6–8 道、2126 破损天窗 5–7 道）。
3. **第三波（VRChat 社交光感 & 14.65s 终极演出）**：
   * VRChat 工程按需引入 **`REDSIM/VRCLightVolumes`（MIT）**（让玩家 Avatar 真正融入站台黄昏/盛夏光场）与可选 **`PiMaker/LTCGI`（Mixed-MIT 需署名）**。
   * 升级 14.65s 穿越演出：接入 `V4_Singularity_Transit.cginc` 的相对论黑洞天空 + 站台扫掠断电与冷青应急灯管 + 世界空间暖金波前 + 悬浮车票/余烬 + VR 零晃动触觉反馈。
