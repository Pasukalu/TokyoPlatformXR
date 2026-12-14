import os
ROOT=r"E:\TokyoPlatformXR"
status="""# Tokyo Platform XR — STATUS

- 当前任务：**WP-06O-2（双平台 GPU 实例化、距离 LOD、空间分区样板）已完成实验/样板阶段并停止**；因 **PICO 实例层移动 3.29 Hz** 未达到生产条件，**未合入正式生产路径**，按用户要求**未自动开始 WP-06O-3**。
- 固定研究基准 SHA：`77e10dba6e52ea762614c1d0130e032cb2667e5c`（未改上游）
- 技术路线：PICO = Spatial SDK 6.3.4 + Stage + Kotlin；VRChat = Unity 2022.3.22f1c1 + Built-in + Worlds SDK 3.10.7；未改 NVIDIA 驱动、未重装模拟器、未上传。
- 关键交付：`reports/WP-06O-2-report.md`、`reports/WP-06O-2-review-bundle.zip`、`reports/WP-06O-2-FILE-LIST.md`、`logs/WP-06O-2/`、`backups/WP-06O-2-pre/`

## WP-06O-2 已完成/已验证

- **备份**：`backups/WP-06O-2-pre/`（PICO 源码、2026/2126 GLB 与 manifest、VRChat Assets、APK、构建记录；1.1 GB；逐文件 SHA256）。
- **盲道实例**：从上游 `deck.ts tactile()` 精确提取 **18,300** 个凸点（18,300 唯一 ID，16 个 manifest 选中矩阵全部匹配；732,000 三角形与 GLB 材质 16 一致）；输出区域/LOD/时代数据 `tools/wp06o2/tactile-instances.json`（4.78 MB）和去凸点实验 GLB。
- **PICO 样板实例/LOD**：两个相邻区域 R_06/R_07，1,335 实例、4 个 MeshInstancesResource；静止 **60.00 Hz**（3×30 s 早期窗口 P95 16.92～18.17 ms；20 s 复测 P95 17.08 ms）；`Resource.toGlobal()` 修复 LOD 切换关闭网格崩溃；六机位截图 2026 4 张 + 2126 2 张已保存。
- **PICO 移动限制（关键负结果）**：同一实例样板移动 30 s 仅 **3.29 Hz**（P95 481.65 ms，最大 506.90 ms，>100 ms 97 次）。**实例层挂接每帧移动的 worldRoot 不具生产条件**，未合入正式生产。
- **VRChat 探针**：Editor 期 28 区 ×3 LODGroup（84 Renderer，LOD 总三角形 1,464,000）、两区域展开/合批/512 实例对照；Unity 2022.3.22f1c1 本地世界构建通过（SDK 日志 `RunExportSceneResource=True`）；Batch 的 Draw/SetPass 为 0，实际 draw call 未获得；未在 VRChat 客户端/PCVR；生成资产约 309.5 MB，仅实验。
- **移动长尾基线**：WP-06O-1 正式版移动 55.879 Hz，P50/P95/P99 16.67/17.073/18.354 ms，最大 **508.608 ms**，>50/>100 ms 各 **7** 次；未解决，保留诊断。
- **物品父节点加固**：`ItemSystem.attachInitialItems(era, parent: Entity)` 非空；动态生成前校验有效父节点，禁止孤立实体；正式 debug APK 已编译（`502,871,449 B`，SHA256 `543EF733B8811AD497D6DEB0A6EA7C4BD9AF7841BDC7E5BDDA352C27E5F9EFC5`）。
- **长几何分区**：完成盲道 8 m×左右侧 28 区与 VRChat 区域合批/LOD 样板；长铁轨/站台地面/雨棚的正式裁切、UV/法线/切线插值和碰撞缺口验证**未实施**。

## 验证层级

- `已实现`：实例提取、去凸点 GLB、PICO 实例/LOD 样板、VRChat 探针、物品父节点 guard。
- `已编译`：PICO 实验包 `.o2`、正式 debug APK、Unity C# 探针、VRChat 本地世界构建通过。
- `已运行/已测量`：PICO 静止/移动/加载/PSS、六机位截图；VRChat Editor Renderer/三角形/Render 时间；移动长尾原始日志。
- `未验证`：PICO 真机、VRChat 客户端/PCVR、实际 Draw Calls、逐帧 GPU/呈现、双眼、全站实例化、长几何正式分区、移动优化。
- **未集成**：PICO 实例层未进入正式生产；正式 GLB/场景未替换；VRChat 正式场景未改。

## 下一步

- 审阅 `reports/WP-06O-2-review-bundle.zip`；本阶段停止。
- 后续方向：PICO 改用“区域合批静态网格”或“静态实例根 + 锚点补偿”再测移动；继续全量实例资源阶梯（2/4/8）与长铁轨/地面/雨棚分区；VRChat 需客户端/PCVR 与实际 Draw Call 验证。**不自动开始 WP-06O-3。**
"""
open(os.path.join(ROOT,"STATUS.md"),"w",encoding="utf-8").write(status)
# ROADMAP
p=os.path.join(ROOT,"docs","ROADMAP.md"); s=open(p,encoding="utf-8").read()
row="| **WP-06O-1** | PICO WP-06A-3 严重运行性能回归的定位与修复 |"
line=[l for l in s.splitlines() if l.startswith("| **WP-06O-1**")][0]
add="| **WP-06O-2** | 双平台盲道 GPU 实例化、距离 LOD 与空间分区样板 | **实验/样板完成，未生产集成**：18,300 实例精确提取；PICO 两区域样板静止 60.00 Hz、移动 **3.29 Hz 不可生产**；VRChat 28 区×3 LOD 探针与本地世界构建通过（Draw Calls 未获得）；物品父节点加固已编译；长铁轨/地面/雨棚正式分区未实施（`reports/WP-06O-2-report.md`、`WP-06O-2-review-bundle.zip`） |"
assert line in s; s=s.replace(line,line+"\n"+add,1)
oldplan="| WP-06O-2 | 性能与资源结构优化 | 恢复盲道 GPU 实例化与距离分级、长轨道/跨区网格拆分、LOD、显存与纹理优化（WP-06O-1 已完成前置回归修复） |"
newplan="""| WP-06O-2 | 双平台 GPU 实例化、距离 LOD、空间分区样板 | ⚠️ 样板/实验完成，生产集成未通过（PICO 移动 3.29 Hz）；已停止，未进入 WP-06O-3 |
| WP-06O-3 | 资源结构、合批/静态网格与加载释放优化 | 规划；先处理 PICO 移动原生开销、区域合批静态网格、长铁轨/地面/雨棚裁切与资源释放 |"""
assert oldplan in s; s=s.replace(oldplan,newplan)
# pending bullet
anchor="- **WP-06A-3 回归已修复**"
i=s.find(anchor); assert i>=0
k=s.find("\n\n",i); k=len(s) if k<0 else k
bullet="\n- **WP-06O-2 负结果**：PICO MeshInstancesResource 在静止时 60 Hz，但挂到每帧移动的 worldRoot 后，1,335 实例即降至 3.29 Hz；正式生产未集成实例层，保留 WP-06O-1 基线。VRChat 探针完成 Editor 构建但缺客户端 Draw Call/PCVR；长几何分区未实施。"
s=s[:k]+bullet+s[k:]
open(p,"w",encoding="utf-8").write(s)
# AGENTS
p=os.path.join(ROOT,"AGENTS.md"); s=open(p,encoding="utf-8").read()
old="| WP-06O-2 | 性能与资源结构优化（实例化/LOD/分区/加载释放闭环） | 规划（实施说明见 `docs/WP-06O-IMPLEMENTATION.md`） |"
new="""| WP-06O-2 | 双平台盲道 GPU 实例化、距离 LOD、空间分区样板 | ⚠️ 实验/样板完成；PICO 实例层移动 3.29 Hz 未达生产条件，正式未集成；VRChat Editor 探针构建通过；停止，未进入 WP-06O-3 |
| WP-06O-3 | 资源结构、区域合批静态网格、加载释放优化 | 规划 |"""
assert old in s; s=s.replace(old,new)
anchor="- **WP-06O-1 已交付**："; i=s.find(anchor); assert i>=0
k=s.find("\n\n",i); k=len(s) if k<0 else k
bullet="\n- **WP-06O-2 已交付（实验/样板，未生产集成）**：18,300 盲道实例精确提取；PICO 两区域样板静止 60.00 Hz、移动 3.29 Hz 负结果；VRChat 28 区×3 LOD 探针与本地世界构建通过；物品父节点加固已编译；长几何正式分区未实施。详见 `reports/WP-06O-2-report.md`、`reports/WP-06O-2-FILE-LIST.md`。"
s=s[:k]+bullet+s[k:]
open(p,"w",encoding="utf-8").write(s)
print("docs updated")
