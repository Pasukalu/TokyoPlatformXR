# Tokyo Platform XR — WP-04A：纹理语义验证工具包

只执行最小材质验证，不启动全量转换，不改变发布路线。

## 文件
- `run-wp04a.mjs`：固定提交 + 独立 worktree + 源图 SHA256 检查 + TypeScript 类型检查 + 浏览器导出。
- `wp04-probe.ts`：基于已成功的 WP-02 探针改进：添加道砟样本，从原始 JPG 恢复基础色、法线、粗糙度与 AO，保留 Canvas 招牌、实例颜色，近似复现未来场景非有机物熄灯。
- `texture-sources-manifest.json`：来自用户提交的 WP-03S 源码包。只读取其中 JPG 对应文件；不下载新素材。
- `audit-glb.py`：标准库脚本，检查 GLB 文件头、材质纹理索引与纹理槽；返回 2 表示至少一端缺少目标纹理槽。它不是完整 glTF validator。
- `HomeStage-timer.patch`：可选 Kotlin 补丁，修复样板自动切换计时早于模型成功加载的问题，并继续传播协程取消。只在当前文件与 WP-03S 源码相符时应用。
- `HomeStage.timer-fix.kt`：相同补丁的完整参考版本；不要未经比较直接覆盖现有代码。

## 运行
将压缩包中的文件解压至 `E:\TokyoPlatformXR\tools\wp04a-kit`，运行：
```powershell
Set-Location E:\TokyoPlatformXR
& .\tools\node-v24.24.0-win-x64\node.exe .\tools\wp04a-kit\run-wp04a.mjs 'E:\TokyoPlatformXR'
```
输出 `reports\WP-04A-probe`；独立 worktree `research\wp04-probe-worktree`。
需要已有上游固定提交、原始 JPG、现有 node_modules 与 Chrome。不修改原始 upstream，拒绝覆盖既有 worktree 或非空输出目录。
失败后先查看 `typecheck.log`（若已生成）、`vite.log`、`browser-errors.json`；不要盲目删除 worktree 或重试。
使用项目内的 Python：
```powershell
& .\tools\uv-python\cpython-3.12.15-windows-x86_64-none\python.exe .\tools\wp04a-kit\audit-glb.py .\reports\WP-04A-probe\2026-sample.glb .\reports\WP-04A-probe\2126-sample.glb
```
检查两个时代均包含 baseColor、normal、roughMetal、ao 纹理槽，必要时在 Blender 检查方向、招牌与道砟；旧样板无 normal/roughMetal/ao，应该返回 2。
若样板选择未命中道砟，记录分类和 bounds；不把失败写成通过。

## 边界
- 不是全量转换器。长轨道未裁剪；没有自定义老化、光场、阴影、水体、动态列车、后期植被、碰撞。
- 使用源 JPEG 代替桌面 BCn 压缩后的图像；依据原 scripts/textures.py 提取绿色遮罩通道，不把粗糙度/AO 当作透明度。glTF 导出器负责标准纹理通道编码；仍需检查实际生成结果。
- GLB 中的实例色通过材质乘色实现；不能直接扩展到数万实例，后续需合批。
- 暂未在 Windows 实际执行；Node 脚本语法、TS 转译语法、固定源码注入锚点已检查。真实 TS 类型检查、浏览器导出、Blender 和真机仍需本机验证。
- 本地 Kotlin 计时补丁尚未编译或真机测试。
