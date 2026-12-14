# WP-02 源码探针 / WP-03 前置验证包

仅用于固定上游 `77e10dba6e52ea762614c1d0130e032cb2667e5c`。这不是完整转换器，不需要 Unity，也不代表纹理还原成功。Node 脚本已做语法检查；没有在实际 Windows、Three.js 或 Unity 环境运行。TypeScript 与 GLTFExporter 的运行兼容性须本机验证。

将本包解压至 `E:\TokyoPlatformXR\tools\wp02-kit`。从 PowerShell 使用项目自己的 Node 24 执行：

```powershell
Set-Location E:\TokyoPlatformXR
& .\tools\node-v24.24.0-win-x64\node.exe .\tools\wp02-kit\run-wp02.mjs 'E:\TokyoPlatformXR'
```

需要现有 Git PATH、WP-01 的 node_modules 和 Chrome。脚本建立独立 Git worktree `research/wp02-probe-worktree`，共享只用于依赖解析的 node_modules junction，Vite 缓存改到 worktree 自己的目录。只在 worktree 增加探针并修改两个源码入口；原始 checkout 保持不变。使用 5337 本地端口和有界面的 Chrome 自动化，不需要用户点击。若 Chrome 路径特殊，先配置 `$env:WP02_CHROME='实际chrome.exe路径'`。

输出 `reports/WP-02-probe/`：两个 GLB、两个 JSON manifest、`probe-report.json`、Vite 和浏览器错误日志。程序仅选择少量代表性静态网格与实例，不剪裁长网格，不包含列车、完整未来水体、音频或碰撞。原始 BCn 压缩纹理与自定义 shader 仅记录元数据；可用的 CanvasTexture 主色/自发光贴图放入 GLB。未来样本位于 futureModel 内部合批前，尚未经过最终自发光处理及老化 shader。GLB 只验证结构、位置、比例和部分基础材质；Unity 中的导入、坐标系、法线及实际视觉需后续验证。若某个类别为 0，请记录而非宣称已覆盖。实例颜色仅记录。

失败时保存现有 worktree 与输出，不要自动删除或覆盖。只做一次针对性诊断，必要时第二次最小修复；返回错误和相关源码。重试前先归档报告并由 Agent 明确处理已有 worktree（不要误删上游）。

下一步：完整纹理路径须使用 texture-sources 和 scripts/textures.py 研究 RGB/粗糙度打包、法线重建、HDR 色彩空间；在 Unity 分别完成代表样本的导入和对比后才全量导出。
