# WP-04B — 材质因子规范化与静态网格合批样板

仅适用于 WP-04A 导出的扁平、世界坐标已烘焙的静态三角形 GLB。不是全量转换器、通用 glTF 优化器或运行时流式加载器。不会修改输入或原始仓库；目标文件必须不存在。

## Windows 运行

使用 WP-01 项目独立 Python。脚本依赖 Pillow；如未安装，可在项目 E 盘独立虚拟环境安装官方 PyPI Pillow（本次测试用 12.3.0），不要修改系统 Python。

```powershell
Set-Location E:\TokyoPlatformXR
$py = '.\tools\uv-python\cpython-3.12.15-windows-x86_64-none\python.exe'
& $py -c 'import PIL; print(PIL.__version__)'
# 仅当上一步缺少 Pillow 时，创建专用环境：
& $py -m venv .\tools\wp04b-venv
$py = '.\tools\wp04b-venv\Scripts\python.exe'
& $py -m pip install Pillow==12.3.0
# 使用现有 Pillow 时，跳过上述三条安装命令。
$out = '.\reports\WP-04B-probe'
foreach ($era in @('2026','2126')) {
  foreach ($profile in @('pc','pico')) {
    & $py .\tools\wp04b-kit\wp04b.py ".\reports\WP-04A-probe\$era-sample.glb" "$out\$era-$profile.glb" --profile $profile
    if ($LASTEXITCODE -ne 0) { throw "WP04B failed: $era / $profile" }
  }
}
```

如输出已存在，请选择新的输出目录，不覆盖已有验证成果。

## 处理内容

- 将超范围的 baseColorFactor 烘焙到其 sRGB 纹理（解码为线性、相乘、限幅、重新编码），roughnessFactor 烘焙到金属粗糙度纹理的 G 通道。保留透明度、其他通道；材质超范围以外的特性不擅自修正。可能与上游的 HDR/着色器表现有差异，需比较真实画面。
- PC 预设保留纹理尺寸；PICO 预设仅将已识别的普通表面基础色/遮罩限制到 1024，不缩小招牌和法线贴图。PNG 仍为 PNG；未做 ASTC、KTX2 或 GPU 内存优化。
- 同一 32m X/Z 网格、相同材质、相同顶点属性布局的静态网格合并，目标每批不超过 60000 顶点。长跨区网格、混合透明网格、单个超大网格保持独立；没有真正切割长几何体。所有坐标保持世界坐标。对无索引三角形建立顺序索引。
- 写出后重新读取并检查三角形数、边界、索引范围、属性数量、材质范围；使用有序三角形及其全部顶点属性的哈希多重集合确认合批前后相等。附带原网格到合批网格的映射。
- 这不是 Khronos 完整规范验证，未执行独立渲染器/Unity/PICO 测试；没有切线生成、碰撞体、动态物体、镜像实例导出路径的验证。不能外推样板合批率到完整场景。

## 本次实际测试

`test-results/` 是 ChatGPT 环境直接对用户上传的两个 WP-04A GLB 运行本脚本生成的四份报告。包含无索引三角形在内，2026 为 21628，2126 为 21896；两版分别从 33 primitive 合为 13、14 个，全部有序三角形属性哈希、边界一致。实际渲染质量和设备帧率仍待验证。每个时代 4 个长跨区网格保留未切割。

## 独立检查

- Khronos glTF Validator: https://github.com/KhronosGroup/glTF-Validator （从官方获取，不修改原工程依赖）。
- Blender：WP-00 曾检测到 D:\Program Files\Blender Foundation\Blender 5.3\blender.exe；WP-04A 检查列表未包含 D 盘。先检查准确路径，若不存在再记录。
- 先用已通过编译的旧样板 APK 完成真机验证；不要自动替换 APK 内 GLB。新模型独立验证通过后再建立实验 APK。
