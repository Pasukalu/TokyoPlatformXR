# 能力与证据矩阵

WP-06R · 2026-12-14。**确认**表示查到源码、签名、文档或工具声明。**编译**表示通过目标工具链。**运行**标具体执行环境，**测量**有数值或原始图。**推测**是待证解释。**未验证**包括接口存在但未形成有效输出的路径。下表不把工具目录等同于设备能力。

## PICO Space Pro 原生路线

证据根 `logs/WP-06R/evidence/`。`sdk.txt`、`sdk-extra.txt` 为本机 Spatial SDK 6.3.4 核心 AAR 的公开 JVM 签名节选。`xbird-live.json` 来自本次 Spatial Editor 6.3.8 的 XBird-MCP 2.13.1 握手、86 个工具名、187 个稳定图节点及能力答复。`xbird-inventory.json` 是上次工具清单，分开存放。运行位置为官方模拟器 6.3.1 的 NVIDIA 路径。此节没有 PICO 真机验收。

|能力|可核实的依据|达到的最高层级与缺口|
|---|---|---|
|原生 PBR|`PhysicallyBasedMaterial.create`、setBaseColor、setMetallic、setRoughness、setAmbientOcclusion，`Chart.kt`|编译、模拟器运行、测量 18 球灰阶与金属对照|
|多纹理与法线|同一球 setNormalTexture、setBaseColorTexture、setRoughnessTexture，GLB 实际三图材质|模拟器运行。切线与去贴图对照可量，纹理单元上限未知|
|顶点颜色与双面|`cards.py` 写 COLOR_0 和 doubleSided，MaterialCullingMode 有签名|模拟器测量颜色，只有正面图，双面背光与背面法线待验|
|运行时材质更新|`Chart.update` 原生发光颜色，`chart-ref/emit`|模拟器实测球体显著改变，图材质动态参数未运行|
|HDR 及 IBL|TextureResource.load + ImageBasedLightingGenerationOption、StageEnvironmentLightingComponent.Single，合成 Radiance RGBE|模拟器编译、运行、量出小差异与指数恢复。没有证明 >1 数据全程保留，也未接原版 HDR 天幕|
|环境与太阳|`AssetManager` 绑定 Stage 与 EnvironmentLightingSettings，`pico-actions.log`|IBL 有可逆响应。主光启停三图相同，灯光控制影响和显示曲线尚未验证|
|ShaderGraphMaterial|`loadFromAssetBundle(AssetBundle,String)`、`setParameter` 有 int/bool/float、Color、Vector、Matrix、TextureResource 和 MaterialTextureParameter 重载|API 已确认。图节点预览能力为工具声明，缺有效内容包。未编译可用图材质|
|世界坐标与三维纹理|Stage Transform 可读写，已用于机位。未在本轮表面 API 中确认通用 sampler3D 入口|变换已运行。ShaderGraph 车站坐标、3D 过滤尚未验证，不能从 AAR 推断底层 API 任意可用|
|等效光场|`audit.py` 图集寻址和 `cards.py` 五个离线采样|CPU 测量、定点近似模拟器运行。GPU 图集待测|
|薄叶、透光|当前 XBird 材质能力将 subsurface_scattering 标为 unsupported|GLB 植被可见。拟用背面 N·L、厚度色与有界透射，未运行高级透光|
|水法线、反射、折射|法线贴图和粗糙金属球实际运行。物理折射和屏幕背景模糊在当前工具路径为 unsupported|环境响应可测。双法线平移、平面反射、屏幕追迹与水岸尚未验证|
|GPU 实例|`MeshInstancesResource.create(String,List<Instance>)` → `ModelComponent.meshInstances`|模拟器绘制八个金色标记，日志 INSTANCES 8。未验证单次 draw、上限或 18,300 个实例负载|
|空间剔除|可开关实体，测试按注册类别停用|模拟器测量实体开关，不证明自动视锥、遮挡或分区裁剪收益|
|压缩与包|Editor pack_project、spatialbundle 的 GLB 与 ASTC 6×6 尝试|空包成功，非空尝试失败。ASTC 实际驻留及压缩质量未知|
|注视点渲染|本轮 Stage/材质签名和模拟器没有可归因的开关与对照|未验证，不能承诺眼动驱动、固定等级或收益。需真机官方工具|
|消融与侵蚀|工具支持透明和近似发光，bump 仅 cataloged_unverified，几何 displacement 在 AI 预览路径受阻|无空间噪声裁切运行证据。普通透明无法证明深度与双眼遮挡正确|
|Editor 包加 Kotlin|`AssetBundle.load(String,LoadType)`、preloadModel、loadModelSuspend、releaseModel、close，`Entity.load(String,AssetBundle)`|签名确认，未完成非空导入、预加载、画面、释放闭环|

### 保留失败及最小复现

`tools/wp06r/editor.py` 复制 `pico-spatial/editor-scene/Sources` 与工程描述到 `research/WP-06R-worktree/editor/`，显式指定 `E:/XR-Dev/PICO/sdk/6.3/editor`，沿用 NVIDIA 进程级设置，通过 stdio 初始化和 tools/list。默认发现路径有问题，显式路径成功。material_list_templates 返回 catalog_status unavailable。添加 `Sources/Assets/feature-test.glb` 未获得实体完成证据，analyze_scene_performance 的引用、顶点、三角均为零。pack_project 返回成功，1 场景，1,470 ms，输出仅 **929 B**。没有拿它验证 Kotlin。

独立 spatialbundle 尝试直接 GLB 和 ASTC 6×6 打包出现退出码 −529697949。改用绝对工程路径后记录 Sqlite error(21)，最后一次重试退出 1、没有有效输出。见 `native-error.log`。遵守每类故障两轮上限。后续要求先以实体路径和几何统计确认异步导入完成，再验包内资源名及真机材质，不把空包作为 WP-06O 前提。工具返回的 unsupported 仅限定该版本的这条创作路径。

## VRChat Windows

Unity 2022.3.22f1c1、Built-in、Linear、D3D11、Worlds SDK 3.10.7。原运行逻辑保留 UdonSharp。入口 `vrc-world-test/Assets/TokyoPlatform/Editor/WP06RProbe.cs` 仅在 Editor，实验资源位于同级 `WP06R/`。

|能力|证据和结果|边界|
|---|---|---|
|三种原 PBR 与顶点色|逐一核对 Opaque、Cutout、Transparent 的 Standard Surface、颜色、法线、金属平滑度、AO、Emission 和 Cull。原场景六机位 Editor 运行|未验证所有材质语义和透明排序。仅 Opaque 切入实验|
|3D 漫反射场|`SystemInfo.supports3DTextures=True`，RGBAHalf 纹理、`LightingStation_GI`、目标 3.5、ForwardBase 替换、其余交回 Standard，编译 D3D11|两时代六个 Editor 输出和一次有效世界构建。未在 VRChat 客户端测试|
|静态与实时组合|实心材质 200/225，改变 4,269/5,178 个 Renderer 的材质引用，保留方向光与镜面|静态光场与直接光组合已测。场景 lightmaps=0，LIGHTMAP_ON 分支、动态物体跨格未执行|
|HDR 天空及曝光|按当前三色环境、天空材质与雾拍基线，相机允许 HDR，读回 sRGB ARGB32|原作 BC6H 天空、太阳对齐和 tone mapper 尚未接入。不能以相机勾选 HDR 证明链路精度|
|双面叶片及透光|原裁切、Cull 与顶点色随场景运行|传输函数、背光影和两眼一致性未验|
|水与反射探针|实测 ReflectionProbe=0，06 清楚显示缺水面|拟按时代烘立方体，暂不依赖深度纹理和逐眼平面镜|
|实例与 LOD|supportsInstancing=True，着色器含 multi_compile_instancing|硬件与变体确认。现有展开几何、距离 LOD、实际合批与 draw 数未测|
|侵蚀与时间参数|`Scripts/TokyoEraController.cs` 已有序号、目标与服务器时间，`CinematicTimelineStub.cs` 明确未实现|可复用同步入口，着色器裁切和双端时间轴均未实现|
|双眼|Surface 生成路径保留 instancing 变体，无单眼屏幕缓存。当前读取 `PlayerSettings.stereoRenderingPath=SinglePass`，序列化值 1|**不能标为 Single-Pass Instanced 已生效**。本阶段未改项目设置。实际客户端和 PCVR 左右眼需另验|
|SDK 限制|使用已有 `WP06BBuildGate.RunBuildForScene`，层、碰撞矩阵、SDK 请求及导出均通过|按允许组件和 Udon 暴露 API 实现，禁普通运行时 MonoBehaviour、强制渲染管线替换或任意原生插件。上传、审核及 ClientSim、真实多人均未执行|

`unity-build.log` 显示两时代引用在保存后重开仍为 200/225，构建内含 F2026.asset、F2126.asset 各 3.9 MB 和 Station.shader 58.0 KB。SDK RunExportSceneResource 返回 True，测试世界 `scene-standalonewindows64-probe-b0d555d7-3870-494d-a0c3-0bd832cf7c1f.vrcw`，压缩 93.3 MB，解压 491.8 MB。记录日志中的名称与大小，未保留可独立分发的 .vrcw。首次 89.2 MB 导出缺失引用，已按磁盘内容和依赖树复核，不能用首次结果验收。

### 后续图形限制

手写顶点/片元的 pass 必须包括实例输入 ID、`UNITY_SETUP_INSTANCE_ID`、`UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO`，片元需眼索引时使用 `UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX`。屏幕输入按对应宏声明与采样，分别验证立体数组和桌面模式。Surface 生成代码也要检查最终变体及左右眼，编译通过只作第一关。优先使用物体或站点空间的材质计算，不依赖不存在的运行时相机回调。

## 官方资料与适用范围

- [PICO 材质](https://developer.picoxr.com/document/spatial-sdk/material/) · [图材质](https://developer.picoxr.com/document/spatial-sdk/shader-graph-material/) · [PICO CLI](https://developer.picoxr.com/zh/document/pico-cli/command-reference)。调用签名以本地 6.3.4 AAR 为准。
- [DirectionalLightComponent](https://developer.picoxr.com/spatial-api/6.2.8/spatialpack/core/com.pico.spatial.core.ecs/-directional-light-component/index.html) 是旧版单位参考。6.3.4 的本地签名只证明参数类型，物理标定未完成。
- [Unity 2022.3 单通道实例化](https://docs.unity3d.com/cn/2022.3/Manual/SinglePassInstancing.html) · [VRChat 允许的世界组件](https://creators.vrchat.com/worlds/whitelisted-world-components/) · [后加入与同步状态](https://creators.vrchat.com/worlds/udon/networking/late-joiners/)。资料描述不替代目标客户端验收。
