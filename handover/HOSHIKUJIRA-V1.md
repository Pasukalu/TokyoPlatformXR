# HOSHIKUJIRA-V1 · 星鯨楽堂 交接

2026-12-18 · 目标：把星鯨楽堂（VRChat 世界）此前评审列出的 11 项全部完成并重新验证。

## 状态

- 世界 `research/ASTRA-02-worktree/vrc-world-test/Assets/Hoshikujira/Hoshikujira.unity`，生成器 `Hoshi.Studio`（`Assets/Hoshikujira/Editor`）。不要打开根目录下的 `vrc-world-test`。
- 正式包 `builds/Hoshikujira/release01/Hoshikujira.vrcw`，41,696,851 B，SHA256 `9864E900DC696A622B819EBCFD61337C638C71AF6737338B6F0C7D1D15F71FC8`，回执 `qa=false`。
- 旧包 `windtest01` 未改动。改动前备份 `backups/Hoshikujira/pre-HOSHIKUJIRA-V1-20261218-050912`。
- 镜像 `unity-xr-v5.5` 已本地提交，未推送、未上传。

## 已验证

- Editor：Compose、Stills、Proof、Sim 全部通过（`logs/Hoshikujira/*-v1a`）。Sim 35 步、44 次按键。
- 本地导出通过。
- 新增行为的 ClientSim 证据：首次引导四个状态、设置写入与读回、画质三档循环。

## 未验证

- VRChat 客户端、PCVR、多人、晚加入：`TestDesktop`、`TestDuo`、`TestVR` 均因 SDK 未登录以退出码 6 结束（`logs/Hoshikujira/Test*-release01`）。
- 真实客户端的 PlayerData 恢复、音频内存占用、自动画质触发。

## 阻塞

1. SDK 登录后复跑客户端测试；`TestDuo` 曾在 `VRC_SdkBuilder.VerifyCredentials` 空引用，需要登录状态复现。
2. 发行前确认 `TokyoPlatform/Audio/train_wheel_loop.wav`、`Hoshikujira/Art/*.png`、`Hoshikujira/Sound/*.wav` 的生成来源。

## 下一步

```powershell
pwsh -File tools/hoshikujira.ps1 -Stage TestDesktop,TestDuo,TestJoin,TestVR -Tag release01b -Slot 9864E900DC696A622B819EBCFD61337C638C71AF6737338B6F0C7D1D15F71FC8
```

镜像另有与本轮无关的预存差异（`CenturyMemoryArchive.cs`、`TidePost.cs`、`TideCandidate.unity`、`Tide/Lantern`、67 个 `SerializedUdonPrograms`），本轮未同步，需单独决定。

## 关键文件

- `reports/HOSHIKUJIRA-V1-report.md`：逐项结果、变更、验证范围、命令。
- `reports/HOSHIKUJIRA-V1-FILE-LIST.md`、`MANIFEST.json`、`HOSHIKUJIRA-V1-review-bundle.zip` 及校验文件。
- `docs/ASSET-LICENSES.md` 第 3.1 节：世界复用资产来源表。
