# WP-08 高级光影与艺术表现实施说明

> 本交付文件由 **WP-06R 收尾阶段** 从 Astra 成稿的 `docs/WP-08-TASK.md` 原样继承，仅增加交付头，避免重复维护。
> WP-06R 只完成研究、实验与实施书，**未启动 WP-08**；文中“待执行/建议/未验证”均保持原意，不得视为已实现。
> 依据：`docs/RENDERING-ARCHITECTURE.md`、`docs/PERFORMANCE-BASELINE.md`、`docs/RENDERING-CAPABILITY-MATRIX.md`、`reports/WP-06R-report.md`。

# WP-08 独立任务书 · 双时代光照与写实材质

**待执行。** 在 `E:/TokyoPlatformXR` 阅读 AGENTS.md、STATUS.md、docs/ROADMAP.md、ORIGINAL-RENDERING-ANALYSIS.md、RENDERING-ARCHITECTURE.md、RENDERING-CAPABILITY-MATRIX.md、VISUAL-QUALITY-STANDARD.md 与 PERFORMANCE-BASELINE.md。上游固定 `77e10dba6e52ea762614c1d0130e032cb2667e5c`，不写其工作树。仅 PICO 原生及 VRChat Windows，保持同等优先级。单 Agent、禁 Computer Use、禁改驱动、禁公开上传，不重建无关资产。每项故障最多两轮修复。

## 复用入口与对照

- 新建 `tools/wp08/`，复用 `tools/wp06r/audit.py`、`views.json`、`visual.py`、`floor_roi.py`、`cards.py`、`Chart.kt`、`StationField.cginc`、`WP06RProbe.cs`。以 `logs/WP-06R/evidence/field.json`、`pixels.json` 和 `floor-roi.json` 为只读基线。对比保持同机位、固定分辨率、时间、UI、太阳和曝光。另存 `logs/WP-08/`。每轮仅改一层，输出关闭、开启、恢复三图。
- PICO 根 `pico-spatial/app/src/main/java/com/pasukalu/tokyoplatformxr/`。`runtime/AssetManager.kt` 和 `EraModels.kt` 分开管理天空显示、镜面 IBL、间接漫反射、太阳和色彩。`runtime/WorldSceneController.kt` 只提交改变的时代与局部参数。新建 `runtime/StationLighting.kt`。图材质在 `research/WP-08-worktree/editor/` 从 `pico-spatial/editor-scene/` 的样板验证后再纳入受控资源。
- Unity 根 `vrc-world-test/Assets/TokyoPlatform/`。以 `Editor/TokyoGlbNativeImporter.cs`、`Editor/WP06RProbe.cs`、`WP06R/Station.shader`、`WP06R/StationField.cginc`、`Materials/TokyoPlatformStandardOpaque.shader`、`TokyoPlatformStandardCutout.shader`、`TokyoPlatformStandardTransparent.shader` 和 `Scripts/TokyoEraController.cs` 为入口。新建 `WP08/` 试验场景和 `Editor/WP08MaterialAudit.cs`，使用 `Editor/WP06BBuildGate.cs` 本地构建。只在副本中验证，避免更改 WP-06R 引用。禁止 URP/HDRP 与普通运行时 MonoBehaviour。

## 按风险实施

1. **零发光和通道。** 在 24 格对照板增加有效发光为零且不写扩展的控制格、实际浅色栏杆和真发光站灯。WP-05 清单中非零 factor 但 strength=0 的候选为 141/215 个。只规范确认受影响的材质，保留真正的照明和透明。取底色线性解码、实际 MR、AO R→目标槽、法线强度和切线手性逐步开关。测试标准球与铺装转 90°，验证正反面、UV 缝及 X 镜像。复查 `logs/WP-06B/winding-audit-Era2126.json` 的 25 网格 1,366 三角形，逐类确认，禁止全局双面。
2. **方向和标定。** 用同一全景生成线性 HDR 环境和匹配的显示背景，解 BC6H 后保留太阳高光。记录太阳向量、HDR 峰值、18% 灰卡与白卡的线性/显示响应。按 daylight.ts 对齐地平线、太阳、阴影和水高光。PICO 改 DirectionalLightComponent 的强度与方向并读回，等待提交完成后对照，解释 06R 实体开关无差别。单独消融 Stage IBL 与环境比例。Unity 保留 Linear，检查相机及客户端已有映射，尽量在材质和环境匹配，避免二次色调映射。按 1.08/1.15 和原肩部曲线建立离线图，禁止盲套跨引擎强度。
3. **间接光。** Unity 先验证原点、边界、负法线与 1.28 未来增益。每次保存检查 GUID、重开依赖并在构建内查两个场。用固定五点与随机样本作 GPU 读回，对照 CPU。静态 lightmap 与动态探针按对象选择，防止双算，ForwardAdd 不加 GI。PICO 先证实非空包、材质类型与参数，再按 A/B/C/D 能力选择。若可用二维采样，用 1536×336 无 mip 线性图集、世界根逆变换、三瓣六次采样。未通过时先局部验证额外顶点光或光照贴图与探针，不能把常量发光板直接铺全站。
4. **表面与玻璃。** 以 0.295×0.59 m 和 0.32×0.45 m 两种铺装为标尺，按导数衰减微纹理、磨痕、接缝和盲道高光。金属锈层同步影响粗糙、金属和颜色，苔藓按湿度、朝向和遮蔽分布，保留木材与涂装差异。玻璃标识独立排序，透明不写深度，检视两侧文字、交叠、站牌发白与反射。需要时分离薄玻璃和标签，禁止用双份透明面增加亮度。
5. **植被。** 先改代表性 2126 叶簇，按正反法线、厚度、背光遮蔽与色素近似透射。透射能量有界，保留叶背色差，不能固定加绿。裁切、阴影、风动和距离过渡共用形变，避免透明排序和一眼消失。PICO 节点不支持时以专用双面薄叶材质或预计算厚度退化，写明静态限制。
6. **水与反射。** 先在机位 06 加薄层湿润掩码、双频移动法线、粗糙度与按时代预滤的立方体。再做轨道水 −0.5 m 和浅水 0.008 m，按岸线、视角 Fresnel 和深度吸收区分。按性能决定 PC 双眼镜像或受限折射，失败回退探针。PICO 若无深度采样则用烘焙厚度和岸线，不宣称物理折射。避免每帧全场双重渲染和默认全屏抓取。按 WP-07A 共享时代参数驱动受光、侵蚀边界，禁止改叙事状态机。

## 验收与回滚

- 建议可复算的门槛。定点 GI 在线性空间与 CPU 参考最大绝对误差≤0.005，压缩近似另报 P95 和偏色。零强度发光格相对无发光同材质各通道均值差≤3 码值。机位 03 阴影近黑占比从 PICO 基线 91.25% 降到 5% 以下，01/04 浅色与文字无新增剪白，02 可见暖反弹，05 分清树冠、地被、远景，06 水边无硬穿插。附同视场对照与不匹配项，不用整图均值替代复核。
- 每端给出逐项增量 CPU、GPU、显存、draw、P95 帧时，遵守 WP-06O 已验预算。Unity 2022.3.22f1c1 Built-in，客户端热切时代，检查 Single-Pass Instanced 变体、双眼法线、左右反射与深度。桌面、PCVR、PICO 模拟器及真机分别留图，缺设备严禁标绿。实测 .vrcw 构建与 Kotlin 发行变体编译。所有图形选项仅作用于本地。
- 每类效果一个独立开关与回退材质，先关水面额外通道和高成本反射，再回退 GI、环境与原始材质映射，保留交互、时代就绪和已验证碰撞。恢复之前备份的 GUID、主场景哈希与材质表，再跑六机位。交付 `reports/WP-08-report.md`、源码、对照和证据审查包、SHA256 与 verify.json，更新状态后停止。
