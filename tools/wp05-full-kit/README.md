# WP-05 — 全量静态资源转换（首轮候选工具）

固定上游：`77e10dba6e52ea762614c1d0130e032cb2667e5c`。仅用于已验证的东京车站工程，不是通用 glTF 转换器。

## 运行（Windows PowerShell）

将本目录解压到 `E:\TokyoPlatformXR\tools\wp05-full-kit`。复用 Node 24、Chrome、上游已有 node_modules，不安装新依赖。先运行 2026，再验证，之后才运行 2126；不要并行运行两个时代。

```powershell
Set-Location E:\TokyoPlatformXR
$node = '.\tools\node-v24.24.0-win-x64\node.exe'
$py = '.\tools\wp04b-venv\Scripts\python.exe'
& $node .\tools\wp05-full-kit\run-wp05.mjs 'E:\TokyoPlatformXR' 2026
if ($LASTEXITCODE -ne 0) { throw 'Export failed; inspect logs before retry' }
& $py .\tools\wp05-full-kit\audit-full.py .\reports\WP-05-full\2026\2026-static.glb --manifest .\reports\WP-05-full\2026\2026-manifest.json --report .\reports\WP-05-full\2026\audit.json
```

2026 验证通过后，用同样命令把 `2026` 全部替换为 `2126`。每个时代建立独立工作树 `research/wp05-full-<era>`，输出 `reports/WP-05-full/<era>/`，不覆盖旧模型。脚本启动临时 Chrome 与 Vite 服务，退出时关闭它们；不是 Computer Use。若 Chrome 路径不在标准目录，用 `WP02_CHROME` 指定已有 exe。运行前确认 E 盘足够空间并将不使用的 Unity 工程关闭。若失败，保留日志、归档输出和工作树；不要粗暴递归删除 node_modules 联接。先确认 junction 类型，按已有 WP-04A 安全流程处理，不删除上游依赖。

## 设计与验收

- 在原作合批前提取两个时代的 raw 静态几何。沿用 WP-04A 的纹理源 SHA256 校验、BCn 中性源解码近似、未来发光材质规则、世界变换。将材质越界系数烘焙到纹理；无法保留的恒定越界值、顶点色限幅明确记录。自定义 shader 不被 GLB 保存。
- 保留实际每个实例，静态凸点展开为几何；不要假设 WP-05 survey 三角形数已经计算所有实例展开数量。manifest 记录实际 sourceTriangles/outputTriangles，两者必须相等。
- 按 32m 网格、材质和属性布局合批，单个输出网格目标不超过 60,000 顶点。大型/密集跨区网格按三角形质心分配并重建索引，不对跨界三角形进行几何裁切；保留真实 bounds。稀疏大平面和仍跨区的部分独立保留。透明物体不与其他对象混合合批；超大透明网格仍会拆分，排序行为需要实测。
- 一个时代输出一个静态主 GLB（PC 资产基线），避免在每个分区重复写入纹理。分区是网格组织，不是运行时流式加载。未实现两个时代间的共享纹理文件库；不能凭 UUID 认定内容相同。
- 不自动输出 PICO 全量优化版本，不将主 GLB 替换进 APK，不将 WP-04B 样板优化器直接用于全量资产。先测试 WP-04B 实验 APK 及 Unity 导入，再决定目标平台压缩、LOD、碰撞与分区加载。
- `audit-full.py` 独立检查 GLB 结构、缓冲区、索引、有限浮点数、材质范围及 manifest 数量。之后必须使用已有 Khronos Validator 对完整模型做规范验证，使用已有 Blender 5.3 实际导入并渲染（源参考机位），检查透明玻璃、未来植被、招牌、大网格、完整城市、法线贴图和外观。不要把统计值当作 GPU 实测；不要因为切线或 NPOT 警告就停在无限修复循环中。
- 动态列车、鱼群、落叶、粒子、天空、运行时水体、池塘植物/河草、原版间接光场及后期效果不属于本轮静态导出；后续单独移植。透明材质的 depthWrite/renderOrder 与原引擎不同。GLB 未自动生成切线、碰撞、光照贴图或 GPU 压缩。原版 spawn/walk bounds 与 obstacles 导出为辅助数据，不能直接视作碰撞系统。
- 出现未支持纹理、属性或材质时明确报错；不要静默丢弃几何。源代码许可保留于原作；第三方资源授权仍需核实。

## 已测试与未测试

当前聊天环境已通过 runner 的 Node 语法检查、TypeScript transpileModule 语法转译及源码注入锚点检查；`audit-full.py` 在用户实际上传的 2126 PC/PICO 两个 WP-04B 样板运行通过（附 JSON）。未安装 Three.js 0.187 完整依赖，未运行全量浏览器导出、完整 TS 类型检查、Blender 或任何真机测试。本工具为首轮本地验证候选。最多两轮最小修复；有阻碍则保存日志和源码，继续独立任务。不能将其称为已完成的全量转换器。
