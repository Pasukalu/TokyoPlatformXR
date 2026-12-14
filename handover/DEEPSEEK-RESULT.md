# DEEPSEEK-RESULT — ASTRA-02 接力结果

日期：2026-12-14
上游：`77e10dba6e52ea762614c1d0130e032cb2667e5c`

## 结论

ASTRA-02 候选代码已在本机恢复并完成一部分验证；**未达到生产集成条件**，WP-06O-3 **未完成运行验收**。正式 PICO 工程、正式 GLB、正式 VRChat 场景与正式 APK 均未被候选覆盖。

## 已完成

- `restore_astra02.py` 用指定 venv 执行，写入 23 个文件，38 个文件、missing=[]；
- `inventory.py`、`field.py`、`test_candidate.py`、`apk_proof.py compare`、`movement.py` 均实际运行并记录退出码；`CANDIDATE_CPU_OK`；
- EraGate GateTest 用 Gradle 缓存 Kotlin 编译器运行：`GATE_OK`；
- 正式源码/场景/GUID/APK 快照：`handover/ASTRA-02/evidence/snapshot-before.json`；
- APK 对照：同字节数但不同 SHA256，`classes7.dex` 改变；不是取错输出或缓存；
- 隔离 `.astra02` 包移动 A/B：候选与无补丁对照在三窗口中均为约 7.4/34/60 Hz，root 提交仅 ~0.03/0.04 ms；**无收益，移动补丁撤回**；
- 双时代 6…14 m CPU 光片样片、map/constant、UV1 元数据校验；R_07 10 边静态盲道样片；资源散列/图片重复审计；
- VRChat 隔离工程 AstraMigration：`ASTRA02 VERIFIED`，2026 208 材质/4595 槽、2126 235/7074 槽，源场景哈希不变；
- VRChat 导出回调 True，生成 491.8 MB 构建 log；但 Unity `Build Finished, Result: Failure`，没有保留 `.vrcw`，不视为通过；
- PICO 候选 Kotlin 模块（RegionStore/EraGate/StationLighting）在隔离 app 编译成功；
- 候选包已卸载，正式生产 app 已重新启动。

## 未完成

- PICO RegionStore 两相邻区域运行、加载取消/迟到结果、引用计数生命周期、10 次时代切换内存；
- 静态盲道正式替换、draw/三角形/视觉回归；
- PICO 设备 UV1/光照实际显示；
- VRChat 最终 `.vrcw` 构建失败修复、客户端/PCVR/Udon 回归；
- 加载时间、内存增长、移动长尾的实际改善。

## 未合入

movement.patch、PICO 光照样片、RegionStore/EraGate、VRChat Candidate 材质均保留在 `handover/ASTRA-02` 与 `research/ASTRA-02-worktree`，未覆盖正式版本。生产状态保持 WP-06O-1/06O-2 的既有行为。

## 关键文件

- `reports/ASTRA-02-V-report.md`、`reports/ASTRA-02-V-review-bundle.zip`
- `reports/WP-06O-3-report.md`、`reports/WP-06O-3-review-bundle.zip`
- `handover/ASTRA-02/evidence/result.json`
- `handover/ASTRA-02/evidence/snapshot-before.json`
- `handover/ASTRA-02/generated/*.glb` / `*.manifest.json`
- `handover/ASTRA-NEXT-QUESTIONS.md`
