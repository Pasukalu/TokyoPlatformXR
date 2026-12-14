# 01 — 原版 `norio/tokyo-platform` 深度渲染与系统拆解

> 固定上游仓库：`E:\TokyoPlatformXR\upstream\tokyo-platform`（MIT License，Commit `77e10dba6e52ea762614c1d0130e032cb2667e5c`）。
> 本文档直接面向 **Astra Max** 在 V4 阶段的画质与体验突破，完整列出原版“为何看起来像实拍摄影而非普通 3D 场景”的源码位置、核心公式、常数参数与 Unity Built-in Forward（PICO XR + VRChat PC/PCVR）迁移差值。

---

## 1. 总览：原版电影级摄影感的七大底层支柱

原版并非依靠高模量或 8K 扫描贴图堆砌，而是依靠**精确的光学能量守恒 + 程序化高频微表面 + 空间连续的间接光场 + 克制的胶片级色调管理**：

| 支柱 | 原版源码 | 核心机制 | Unity XR / VRChat 迁移策略 |
|---|---|---|---|
| **1. 3D 六轴定向光场** | `src/materials.ts:23-49`, `src/daylight.ts:9-11` | `32×12×224` HalfFloat 3D 纹理（`daylight.bin` / `afterlight.bin`），6 轴方向按法线平方加权，法线偏移 `0.185 m` 采样 | 双端继续复用 3D 光场纹理；VRChat 可叠加 `VRC Light Volumes` 为玩家 Avatar 补全同源定向间接光 |
| **2. 零动态阴影开销的列车解析阴影** | `src/materials.ts:97-108` | 片段着色器内对移动列车 AABB 做精确射线-盒求交，无须动态阴影贴图即可把 240 m 编组阴影投射至铁轨与对向站台 | **强烈推荐直接集成至 V4 双端主着色器**：比动态阴影省 100% ShadowCaster DrawCall，且边缘无锯齿 |
| **3. 微表面程序化倒角与百年风化** | `src/materials.ts:52-95`, `src/patina.ts:71-154`, `src/surface.ts:43-76` | `fwidth` 屏幕空间导数抗锯齿砖缝、2048px 划痕/行李拖痕图、Surfgrad 屏幕空间法线梯度扰动（青苔/剥漆/裂缝/湿痕） | 移植进 `V4_Microsurface_PBR.cginc`，兼顾远距离抗闪烁（Geometric Specular AA） |
| **4. 物理级双层水体与焦散** | `src/water.ts`, `src/ripples.ts`, `src/waterline.ts`, `src/reflectionBounds.ts` | 轨道深水（`y = -0.5`）与站台浅积水（`y = +0.008`）双平面反射 + Frustum Scissor 裁剪 + Beer-Lambert 吸收 + 射线汇聚焦散 + 脚步水圈 | VRChat 用 `VRC_MirrorReflection`（`_ReflectionTex0/1`）实现真双眼平面反射；PICO 用 Box-Projected Cubemap + 程序化萤光灯带反射 + 焦散/Beer-Lambert |
| **5. 光学薄片植被透光与防自阴影** | `src/foliage.ts:3-64`, `src/patina.ts:156-163`, `src/rivergrass.ts:7-12` | 叶片光学厚度模型 + 蓝光强吸收（`0.82, 0.73, 1.95`）+ Henyey-Greenstein 前向散射（`g = 0.52`）+ 背面光场采样 + 朝太阳方向 `0.019 m` 偏移防双面自阴影 | 移植至 `V4_Foliage_Wind_A2C.cginc` 并叠加 Ben Golus MSAA `AlphaToMask On` 彻底消除 VR 树叶闪烁 |
| **6. 14.65s 电影式黑洞蚀变与空间波前** | `src/transit.ts`, `src/singularity.ts`, `src/chronology.ts`, `src/materials.ts:112-140`, `src/lift.ts`, `src/score.ts` | 引力透镜弯曲星空 + 双像吸积盘 + 多普勒增亮 + 沿站台 `Z` 轴横扫的断电与冷青应急荧光灯管 + 216 张悬浮回程车票 + 12,000 上升余烬 + Dmaj9 音景 | **VR 适配红线**：保留全部世界空间光影/粒子/应急灯/黑洞，**禁用**镜头抖动、强迫转头与全屏折射扭曲，改用空间声场 + 手柄微震动 |
| **7. 胶片级后处理链** | `src/optics.ts:31-218` | 18-tap Vogel 接触 AO + 32 步半分辨率体积光 + 5-Mip 渐进辉光 + 列车专属运动模糊 + 10 芒太阳衍射星芒 + 软肩高光去饱和曲线 + 暗部微青抬升 | **PICO 端（`allowHDR=false`）必须在着色器输出端集成 AgX/软肩色调映射**；VRChat PC 端用 Post-Processing v2（Bloom + AgX LUT）且 VR 模式关闭色差/暗角/镜头畸变/运动模糊 |

---

## 2. 逐模块源码拆解与精确参数

### 2.1 光照与天空基线（`src/daylight.ts`, `src/illumination.ts`）

* **太阳方向与辐照度**（`src/daylight.ts:3-8`）：
  * **2026 黄昏**：`sunDir = normalize(0.55, 0.245, -0.8)`（低角度斜射进站台檐下，仰角约 `14.2°`），`solarPower = RGB(15.8, 9.18, 4.77)`（暖金橘，色温约 3100K）。
  * **2126 盛夏正午**：`summerSun = normalize(0.729, 1.0, 0.534)`（高角度穿透破损雨棚缺口，仰角约 `48.0°`），`summerPower = RGB(9.6, 9.26, 8.12)`（清澈微暖日光，约 5400K）。
* **3D 间接光场网格**（`src/daylight.ts:9-11`, `src/materials.ts:23-49`）：
  * 网格分辨率：`32 × 12 × 224`（`pitch = 0.5 m`），原点 `origin = (-7.75, -0.75, -55.75)`，覆盖 `16 m × 6 m × 112 m`。
  * 纹理打包为 6 个连续 X 切片（`+X, -X, +Y, -Y, +Z, -Z`），总宽 `32 * 6 = 192`（HalfFloat 3D 纹理）。
  * **关键细节**：查询点必须沿世界法线外推 `0.185 m`（`pos + 0.185 * n`）以防止体素边界漏黑；最终乘 `PI`（2126 场景额外乘 `1.28` 补偿开敞植被漫反射）。
* **静态大阴影 + 动态采集 PMREM 环境探针**（`src/illumination.ts:85-134`）：
  * 阴影贴图一次性烘焙（`autoUpdate = false`），2026/2126 各自在加载完间接光与自发光灯管后，于 `(2.0, 1.57, 8.4)` 捕获 `384px` HalfFloat Cubemap 并经 `PMREMGenerator` 过滤，`environmentIntensity = 0.88`。
  * **启发**：Unity 中反射探针必须在**所有荧光灯管自发光与光场生效后**烘焙（或开启 Box Projection 覆盖 `[-4.25, +4.25] × [0, 4.13] × [-54, +54]` 站台腔体），否则不锈钢列车与湿润地砖会丢失标志性的冷青色条形高光！
* **天空着色与指数雾**（`src/illumination.ts:7-53`）：
  * 2026 黄昏地平线 `RGB(0.89, 0.485, 0.232)` 渐变至天顶 `RGB(0.19, 0.40, 0.78)`，叠加 Mie 太阳光晕与 `38×` HDR 太阳圆盘；指数平方雾密度 `0.0076`。
  * 2126 通过全景图 `r/b` 色度比分离积云与瑞利蓝天，指数平方雾密度 `0.0079`。

### 2.2 材质微表面与解析列车阴影（`src/materials.ts`, `src/patina.ts`, `src/surface.ts`）

1. **屏幕空间导数抗锯齿地砖（`src/materials.ts:52-80`）**：
   * 站台主地砖尺寸 `0.295 m × 0.59 m`，站台边缘石材 `0.32 m × 0.45 m`。
   * 用 `fwidth(tiles)` 动态展宽灰缝过渡宽度，远看自动退化为均质漫反射，彻底避免莫尔纹；同时叠加 `2048×2048` 划痕/轮箱拖痕/鞋印图（`src/surface.ts:43-76`）和边缘积垢，最终斜率扰动 `slope * 0.184`、粗糙度调制 `[0.32, 0.94]`。
2. **解析式移动列车投影（`src/materials.ts:97-108`）**：
   * 列车沿 `x = -5.99 m`（半宽 `1.52 m`）、`y ∈ [-0.88, 3.96]`、`z ∈ [nose - 240, nose]` 运动。
   * 对每个片段从世界坐标沿 `sunDir` 发射射线与该 AABB 求交，交程长度 `leave - enter` 经 `1 - smoothstep(0, 0.138, leave - enter)` 得到柔和列车投影。
   * **收益**：无需将 10 节列车加入动态阴影渲染队列，PICO 移动 GPU 和 VRChat PC 均节省巨量顶点开销。
3. **百年风化与 Surfgrad 屏幕空间凹凸（`src/patina.ts:71-154`）**：
   * 三平面映射生成水渍垂流（`q * vec2(2.64, 0.149)`）、分叉裂纹（`decayMap`）、漆皮剥落、锈斑与青苔（沿地脚 `y < 0.89 m`、柱基与水线聚集）。
   * 采用 Morten Mikkelsen 的 **Surface Gradient 屏幕空间法线扰动**（`dFdx(-vViewPosition)` / `dFdy(-vViewPosition)` 对标量 `relief` 求表面梯度），无需额外切线空间法线贴图即可让青苔厚层、裂纹凹槽与剥漆台阶呈现出惊人的侧光立体感！
   * 水下轨道保留扫描碎石、枕木（`0.625 m` 间距）与铁轨锈钢，并叠加水藻覆层（`atStation.y < -1.07`）。

### 2.3 双层水体、焦散与脚步涟漪（`src/water.ts`, `src/ripples.ts`, `src/waterline.ts`, `src/reflectionBounds.ts`）

* **双平面高度与色散吸收**（`src/waterline.ts:6-8`）：
  * 淹没轨道槽水位：`trackLevel = -0.50 m`；站台浅积水水位：`puddleLevel = +0.008 m`。
  * Beer-Lambert 吸收系数：`waterExtinction = vec3(0.66, 0.28, 0.19)`（红光衰减最快，绿次之，青蓝最通透，水深 `0.89 m` 时呈现写实东京雨水/清溪青绿色）。
* **物理焦散贴图预烘焙**（`src/ripples.ts:8-52`）：
  * 叠加 26 个周期谐波生成 `384×384` 法线斜率场（`RG` 通道），再用折射光线向水底投影汇聚（双线性 splat + 5-tap 核平滑）存入 `B` 通道！运行时双层错向采样 `1.8*a*b + 0.54*(a+b)`，只消耗 2 次纹理采样即获得真实光学聚焦焦散，并受太阳阴影遮蔽（背阴处无焦散）。
* **雨棚滴水与玩家脚步水圈**（`src/ripples.ts:58-84`, `src/waterline.ts:83-88`）：
  * 网格单元内随机相位模拟雨棚檐下偶发水滴（周期 `4.8 s`，扩散速度 `0.47 m/s`）。
  * 维护 6 槽环形缓冲 `steps[6] = (x, z, timestamp)`，玩家踩中 `waterMargin(x, z) > 0` 时写入世界坐标，生成 `0.9 m/s` 扩散涟漪并衰减 `1.68 s`，**转身离开时水圈依然留在原地**。
* **深水 vs 浅水渲染差异**（`src/water.ts:149-184`）：
  * 深水：折射偏移 + 焦散调制的轨道底色 + `exp(-extinction * depth / max(-refracted.y, 0.3))` 透射 + 阳光控制的散射水体色（背阴 `(0.009, 0.153, 0.205)` / 阳面 `(0.016, 0.47, 0.54)`）+ Schlick Fresnel（`0.024 + 0.957 * (1 - NoV)^4.7`）+ 双波瓣太阳高光（`17 * pow(spec, 1860) + 0.67 * pow(spec, 140)`）。
  * 浅积水：湿润混凝土基底变暗偏冷（`slab * (0.53, 0.59, 0.61)`），再按高反照率 Fresnel（`min(0.96, 0.25 + 0.95 * fresnel)`）直接混合锐利倒影。

### 2.4 植被光学透光、水草与落叶（`src/foliage.ts`, `src/rivergrass.ts`, `src/windfall.ts`, `src/fish.ts`）

* **薄片次表面散射（`src/foliage.ts:35-64`）**：
  * 按部位区分厚度：叶脉/中肋厚（透光少）、叶尖薄（透光强）、枝干极厚（`+4.0*twig` 吸收透光）。
  * 吸收光谱：`opticalDepth = vec3(0.82, 0.73, 1.95) * thickness`，透射率 `transmission = mix(pigment, sqrt(pigment), 0.54) * exp(-opticalDepth)`。
  * **间接背光透射**：采样背面 3D 光场 `stationLight(atStation, -worldN) * 0.46 / PI`，令雨棚阴影下的藤蔓依然通透鲜活。
  * **直射太阳透射**：裹角光照 `wrap = max(0, (-NoL + 0.24) / 1.24)` × **Henyey-Greenstein 相位函数（`g = 0.52`）** × 倾斜光程修正 `exp(-opticalDepth * 0.42 * (1 - |back|))`。
  * **防双面叶片自阴影（`src/foliage.ts:28-33`）**：阴影坐标不沿法线偏移，而是**沿太阳方向偏移 `+0.019 * sunVector`**，避免从叶背抬头仰望时半数树叶落入自身阴影！
* **生态动态细节**：
  * 水草摆动（`src/rivergrass.ts:7-12`）：按 `uv.y^2` 固定根部、摆动叶尖，随水流与微风呈相位行波。
  * 飘落树叶（`src/windfall.ts`）：仅从 2126 破损雨棚开口（`roofGaps`）飘落，5 色秋/夏枯叶调色板，折叠 9 顶点几何体 + 横风阵风。
  * 轨道浅溪锦鲤/鱼群（`src/fish.ts`）：7 组椭圆形巡游鱼群，领头锦鲤橘红 `0xee7226`、伴鱼青灰 `0x53847a` 与深墨绿 `0x142e2e`，GPU 顶点正弦摆尾（按 `part^2` 尾部振幅递增）。

### 2.5 14.65s 电影式时空穿越与黑洞奇点（`src/transit.ts`, `src/singularity.ts`, `src/chronology.ts`, `src/materials.ts:112-140`, `src/lift.ts`, `src/score.ts`）

* **精确时间轴常数**（`src/transit.ts`）：总时长 `duration = 14.65 s`，奇点展开 `reveal = 2.04 s`，坍缩触发 `collapse = 12.15 s`（从 `12.15 s` 至 `14.65 s` 为 `2.50 s` 世界空间波前过渡）。
* **黑洞奇点天空着色器**（`src/singularity.ts:44-117`）：
  * 相对论引力偏折：`bend = smoothstep(0, 0.8, side) * radius^2 / max(1e-4, dist^2)`，弯曲后方深蓝星云与双层星点（`stars(sky*114) + 0.44*stars(sky*232)`）。
  * 吸积盘远侧双像映射：`imagePos = p * (1 - 1/d^2)`，上半像 `y *= 5.3`、下半压缩副像 `y *= 13.0`；边缘光子环 `8.4 * exp(-rim * 166) + 0.87 * exp(-rim * 24)`；左侧多普勒相对论增亮 `eastGlow = 0.93 - 0.48 * clamp(p.x * 0.51, -1, 1)`；开普勒较差自转剪切 `orbit = phi - t * 3.8 * pow(max(r, 1.35), -1.29)`；`t = reveal` 时刻沿径向扩张的炽热冲击波环。
* **站台断电波前与冷青应急荧光灯**（`src/materials.ts:112-140`）：
  * 黑暗与断电以 `delay = clamp((z - impactZ) * 0.021, -0.53, 0.61)` 沿 108 米站台纵向传播。
  * 每隔 3 跨（`12 m` 周期）保留一组**冷青色应急荧光灯管**（位于 `x = ±2.97, y = 3.2, z = 12*floor((z-4)/12)+10`，胶囊线段半长 `1.28 m`），在暖橘色黑洞掠射光（`vec3(0.26, 0.088, 0.028)`）与深渊夜色间形成极具冲击力的**冷暖双色戏剧光照**！
* **世界空间穿越波前**（`src/chronology.ts:4-34`）：
  * 不是简单全屏淡入淡出！远景天际线先变（`0.72 * (1 - farField)`），随后沿景深与屏幕径向向脚下推进，前沿伴随双层腐蚀噪波与暖金边缘辉光（`vec3(1.0, 0.68, 0.27)`）。
  * **Unity 双端等效方案**：Unity 无需双相机全屏渲染（VR 成本过高），直接在世界空间着色器里用 `dist = length(worldPos - _WaveOrigin)` 结合 3D 侵蚀噪波驱动 2026 溶解出 / 2126 显现入 + 暖金前沿自发光带（见 `shaders/V4_Singularity_Transit.cginc`）。
* **反重力悬浮车票与上升余烬**（`src/lift.ts`）：
  * 216 张 `高円寺 → 高円寺`（`17:24:46` 发行）回程纸票在反重力场中卷曲飘起，`InstanceID == 0` 的主角车票专门停驻在玩家开局视野通道前（`x=2.38, z=9.46, y≈1.5 m`）；`t = collapse` 时刻失去升力骤然坠落（`fall^2 * 2.98`）。
  * 12,000 颗暖橘余烬在 `t ∈ [10.93, 12.93]` 加速拉伸成线（`slant = 1 - rush * 0.79`）被奇点吸走。
* **程序化穿越音景**（`src/score.ts`）：
  * `0.32 s` 起 6 组顶棚继电器断电跳闸声（每 `0.082 s` 一次，从左向右声像扫掠）→ `1.22 s` 低频沉降与短暂寂静呼吸 → `reveal (2.04 s)` 与 `collapse (12.15 s)` 双重次低音冲击（`118→34 Hz` 与 `93→34 Hz`）→ **Dmaj9 悬留和弦长音**（`D1/D2/A2/D3/A3/C#4/E4` 左右声道微失谐拍频）+ 4 个空灵飘散的车站发车铃碎片（`D5, A5, C#6, E5`，`3.48 s` 起间隔 `0.92 s`）。

### 2.6 胶片后处理与第一人称步行手感（`src/optics.ts`, `src/walk.ts`, `src/dust.ts`）

* **接触 AO（`src/optics.ts:31-61`）**：18 采样黄金角 Vogel 螺旋，半径 `0.38 m`（屏幕上限 `128 px`），`40 m` 衰减，最暗限制 `0.34`，并在高亮区域自动减弱（`smoothstep(0.35, 1.0, avg)`）避免把高光弄脏。
* **体积光柱（`src/optics.ts:63-84`）**：半分辨率 32 步阴影贴图步进（最远 `39 m`）+ 交错梯度噪波（IGN）抖动去条带，相位 `1 / (0.056 + max(0, 1 - dot(view, sunDir)))`；2026 暖橘 `(1.0, 0.557, 0.187)`、2126 淡绿白 `(0.94, 0.98, 0.89)`。
* **空气悬浮尘埃/花粉（`src/dust.ts`）**：2300 颗粒子直接读取太阳阴影深度图，只在阳光穿过雨棚缝隙的光束内按 `pow(max(0, dot(viewDir, sunDir)), 9)` 强烈前向闪烁，在阴影区完全不可见！
* **胶片软肩曲线与调色（`src/optics.ts:163-218`）**：
  * 高光先行轻度去饱和（`0.09 * smoothstep(1, 4, luma)`），再通过有理曲线 `(x*(2.46*x+0.04))/(x*(2.43*x+0.76)+0.147)` 柔和压肩。
  * **色彩克制是写实关键**：2026 饱和度为 **`0.868`**（刻意压低饱和度模拟富士/柯达写实胶片感，避免“电子游戏塑料感”），2126 饱和度提升至 **`1.086`** 并带暗部冷青 `(.0015, .006, .012)` 抬升。
* **第一人称步行物理（`src/walk.ts:127-169`）**：
  * 眼高 `1.563 m`（蹲伏 `0.96 m`），步行 `1.69 m/s`、快走 `3.12 m/s`，动态步幅 `stride = 0.632 + 0.086 * speed`，左右脚偏置 `±0.111 m` 精准检测盲道区（`|x| > 2.95 m`）与水洼区，驱动差异化声像脚步声与世界空间水花。

---

## 3. 原版 WebGL2 vs Unity Built-in Forward 差距矩阵（Astra Max 行动清单）

| 视觉/体验维度 | 原版实现 | PICO Unity 6（`allowHDR=false`, Vulkan Multiview）最优替代 | VRChat PC/PCVR（SDK 3.10.7, Built-in Forward, SPI）最优替代 |
|---|---|---|---|
| **HDR 与色调映射** | 全浮点 RT + 软肩曲线 + 5-Mip Bloom | **着重突破**：无相机 HDR 后处理时，在全部世界/天空/水体着色器末尾统一调用 `V4_ApplyFilmOutput()`（AgX / Norio 软肩 + IGN 抖动） | 相机开启 HDR + Post-Processing v2（Bloom 阈值 `0.75` + 自定义 AgX / 胶片 3D LUT），VR 下禁暗角/色差/畸变 |
| **水体倒影** | 双高度 Planar RT + 40 步 SSR | Box-Projected Station Reflection Probe + 荧光灯管解析条形高光 + 双层焦散 + 脚步水圈（零额外相机开销） | `VRC_MirrorReflection`（`_ReflectionTex0/1` 双眼真平面倒影，默认提供画质开关，仅反射站台主体与天空层） |
| **体积光柱** | 32 步阴影 Raymarch | `V4_Volumetric_Sunbeams.shader` 解析斜切光束网格 + Mie 相位 + 阴影遮罩尘埃粒子（<0.2 ms） | 同源解析光束网格 + 阴影区触发粒子；桌面高画质可选柔和深度淡出 |
| **接触阴影与间接光** | 18-tap 屏幕空间 AO + 3D 6 轴光场 + 列车解析阴影 | 保留 3D 光场 + **接入列车解析 AABB 阴影** + 顶点/贴图 AO 转 Lagarde `ComputeSpecularAO` + 柱脚/长椅接触阴影贴花 | 3D 光场 + 列车解析阴影 + **集成 `VRC Light Volumes`（MIT）**照亮玩家 Avatar + 可选 `LTCGI` 荧光灯管面光高光 |
| **植被与抗闪烁** | 薄片 SSS + 朝太阳阴影偏移 | 移植 `V4_Foliage_Wind_A2C.cginc`（双叶 SSS + 阵风 + **`AlphaToMask On`** 2×/4× MSAA 抗锯齿） | 同源 `V4_Foliage_Wind_A2C.cginc`（4× MSAA A2C + 阴影 Pass `clip` 回退） |
| **微表面写实感** | `fwidth` 砖缝 + Surfgrad 青苔 + 划痕图 | 移植 `V4_Microsurface_PBR.cginc`（Geometric Specular AA + 多重散射 GGX 能量补偿 + 雨水孔隙变暗 + 不锈钢拉丝各向异性） | 同源，且支持 `_UdonTPWeather` 实时驱动雨滴波纹与站台雨淋湿润度 |
| **时空穿越特效** | 双场景 RT 屏幕空间波前 + 镜头震动 | 单场景世界空间径向波前溶解 + 完整相对论黑洞天空 + 应急冷青荧光灯管 + 悬浮车票/余烬 + 手柄震动（**零镜头晃动**） | 同源世界空间波前 + `_UdonTPEvent` 全房多人同步时间戳（所有玩家同时看到一致的奇点与应急灯扫掠） |
