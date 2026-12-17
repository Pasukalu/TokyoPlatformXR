# HOSHIKUJIRA-V1 · 星鯨楽堂 完善与发行候选

《星鯨楽堂 | The Whale Song Pavilion》· Pasukalu · 2026-12-18

Unity 2022.3.22f1c1 · VRChat Worlds SDK 3.10.7 · UdonSharp · 场景 `research/ASTRA-02-worktree/vrc-world-test/Assets/Hoshikujira/Hoshikujira.unity`
镜像 `unity-xr-v5.5`，仅本地提交，**未推送、未上传、未提交审核**。

## 交付物

- 正式世界包 [Hoshikujira.vrcw](../builds/Hoshikujira/release01/Hoshikujira.vrcw) · 41,696,851 B · SHA256 `9864E900DC696A622B819EBCFD61337C638C71AF6737338B6F0C7D1D15F71FC8` · 回执 `qa=false`，场景内无 `HKCheck`。
- 旧 QA 包 `builds/Hoshikujira/windtest01` 未改动，SHA256 仍为 `2979053B29A4FEE42DAD04DBC790D8BD3B52BCC7C4647001195D538499DB5BC0`。
- [审查包](HOSHIKUJIRA-V1-review-bundle.zip) 含源码增量、文档、命令与退出码、结构化验证结果、日志摘录和筛选截图；原始日志留在 `logs/Hoshikujira/`。
- 改动前备份 `backups/Hoshikujira/pre-HOSHIKUJIRA-V1-20261218-050912`；两份历史 QA 场景归档到 `backups/Hoshikujira/QA-archive-20261215`，本轮 Sim 产生的副本归档到 `backups/Hoshikujira/QA-20261218-051235`。

## 本轮完成的 11 项

| 项 | 内容 | 结果 |
|---|---|---|
| A1 | 正式（非 QA）世界包导出到新目录 `release01` | 导出成功，SDK 层与矩阵校验通过 |
| A2 | VRChat 客户端 / PCVR / 多人 / 晚加入 | **阻塞**：SDK 未登录，三个测试入口均以退出码 6 结束 |
| A3 | STATUS、交接、报告、清单、审查包、可复跑脚本、镜像同步 | 完成，见下文 |
| A4 | 复用资产许可与署名核查 | 完成，2 项待发行前确认 |
| B5 | 个人设置按玩家持久化（PlayerData，不外同步） | 已实现，ClientSim 内验证写入与读回 |
| B6 | 首次到访三步引导 | 已实现，ClientSim 内验证步骤推进与结束 |
| B7 | 长音频改为内存压缩 | 14 段长音频改为 `CompressedInMemory`，Sim 复验通过 |
| B8 | 画质分级：新增可选“自动”档 | 已实现，默认行为不变，Sim 内验证三档循环 |
| C9 | 非空间音频 seek 复核 | 结论：原风险不成立 |
| C10 | 晚加入路径代码审查 | 完成代码审查，真实验证仍阻塞 |
| C11 | 归档两份 QA 场景副本 | 完成，生成器保留 |

## 变更内容

**B5 个人设置持久化**（`HKRoom.cs`）

- 语言、音量、画质档、舒缓、摄影写入本玩家自己的 PlayerData：`Hoshi.Settings`（位压缩 int）和 `Hoshi.Visited`（bool）。`HKRoom` 仍是 `BehaviourSyncMode.None`，这些值不会进入任何同步变量。
- `Start()` 读取一次；数据晚到时（慢速加入）在前 10 秒每秒重试一次，且只在玩家本局尚未改动设置时应用。键不存在或布局未知时保持默认值。
- 每次按键后立即写回。真实客户端的 PlayerData 上传行为**未验证**。

**B6 首次到访引导**（`HKRoom.cs`、`Shaders/Legend.shader`）

- 复用已有的三步说明牌（`Overture.png`），不新增贴图。首次到访时牌面只点亮当前步骤，其余两步变暗，标题与页脚保持原亮度。
- 步骤按世界状态推进：未点亮三盏灯 → 第一步；三盏全亮 → 第二步；演出开始 → 第三步；演出超过 16 秒后结束引导并记住 `Hoshi.Visited`。晚加入者按当前状态直接落到对应步骤。
- 步骤行范围在 1152 px 列上实测（第一行 v 0.5625–0.72，第二行 0.402–0.5625，第三行 0.245–0.402）。

**B7 音频加载**（`Editor/Assembly.cs`）

- `Assets/Hoshikujira/Sound` 中 ≥ 8 秒的 14 段（`ebb`、`dawn`、`dusk`、9 段 `cylinder`、2 段 `sounding`）改为 `CompressedInMemory`，12 段短促音保持 `DecompressOnLoad`。按 32 kHz 立体声 16 位估算，每位客户端少解码约 38 MB。
- `Tide/Media` 与 `TokyoPlatform/Audio` 的共享音频**未改动**，避免影响同工程内的其他世界。
- 首次播放需要解码，理论上可能有极短延迟；真实客户端内存与延迟**未验证**。

**B8 画质三档**（`HKRoom.cs`、`Shaders/Legend.shader`）

- “画质”键由两档改为三档循环：完整 → 轻量 → 自动 → 完整。前两次按压的行为与原来一致。
- 自动档只在帧时间持续高于 21.5 ms（约 46 FPS）累计 4.5 秒后自动降到轻量一次，之后不会自行升回。开启镜子会回到完整档。
- 自动档启用时，“画质”牌面金色脉动提示。未新增按键与贴图。

**C9 / C10 复核**

- `HKSound.KeepTime` 只作用于 `concert` 与 `layers`，两者都是非空间音源（`spatialBlend=0`），因此不存在空间音源 seek 跳变。空间音源中只有 `call` 在演出起点做一次定位。
- 晚加入：`HKConductor` 的分数、修订号、两个服务器时间原点和飞行/夜晚状态均为同步变量，新玩家会收到完整状态；`HKRoom` 用服务器时间计算演出进度与音乐位置，迟到者从正确位置加入。`OnOwnershipTransferred` 不覆盖权威状态，新所有者补发一次序列化。以上为代码审查结论，**真实客户端未验证**。

**A4 许可与署名**

| 资产 | 来源 | 状态 |
|---|---|---|
| `Tide/Media/{lacquer,tide,duet,portraits}.png` | 本项目 V5.3 用 OpenAI 图像生成 | 发布须标注 AI 辅助美术 |
| `Tide/Media/{mio,aoi,rail,return}.wav` | `tools/tide/score.py` 原创合成，无采样 | 本项目原创 |
| `TokyoPlatform/Audio/{koenji_melody,sfx_ui_click,sfx_bell_shrine}.wav` | `tools/gen_station_audio.py` 原创合成 | 本项目原创 |
| `TokyoPlatform/Textures/Craft/Craft_HinokiWood.png` | `tools/gen_craft_textures.py` 原创 | 本项目原创 |
| `TokyoPlatform/Audio/train_wheel_loop.wav` | 生成脚本未在仓库留存 | **发行前确认来源或重新生成** |
| `Hoshikujira/Art/*.png`、`Sound/*.wav` | 生成工具未随工程留存 | **发行前确认来源与字体许可** |

世界内署名牌已写明 AI 辅助的编程、视觉与音乐，并保留 norio 的 MIT 全文。逐项表已写入 `docs/ASSET-LICENSES.md` 第 3.1 节，镜像的 `THIRD_PARTY_NOTICES.md` 已同步。

## 验证范围

| 层级 | 结果 |
|---|---|
| Editor 批处理 · Compose | 通过。6 个 UdonSharp 程序编译，`HKRoom` 字节码 21,336 B；作者三角面 553,264，网格 75，碰撞体 160，音源 17 |
| Editor 批处理 · Stills | 通过。所有 Shader 无错误；新增 `IntroGuide`、`MixerAuto` 两张状态证据 |
| Editor 批处理 · Proof | 通过。301 节点、75 渲染器、39 程序、719,264 三角面；可行走 10,741 格约 303 m²、108 视点、5,152 边界采样、缺口 0 |
| Editor · ClientSim（Sim） | 通过，35 步、44 次按键。两次完整穿越、控制、奖励、纸船归位，首次引导的四个状态、设置写入读回、画质三档循环 |
| 本地导出 | 通过，`qa=false`，字节数与哈希由回执和独立 `Get-FileHash` 双重确认 |
| VRChat 客户端 / PCVR / 多人 / 晚加入 | **未运行**。`TestDesktop`、`TestDuo`、`TestVR` 均记录 `SDK panel=True SDK authenticated=False`，退出码 6 |
| 真实客户端的 PlayerData、音频内存、自动画质 | **未验证** |

## 本轮命令

```powershell
pwsh -File tools/hoshikujira.ps1 -Stage Compose,Stills,Proof,Sim -Tag v1a
pwsh -File tools/hoshikujira.ps1 -Stage Export -Tag release01 -Dest builds/Hoshikujira/release01
pwsh -File tools/hoshikujira.ps1 -Stage TestDesktop,TestDuo,TestVR -Tag release01 -Slot 9864E900DC696A622B819EBCFD61337C638C71AF6737338B6F0C7D1D15F71FC8
pwsh -File tools/hoshikujira-bundle.ps1 -Head (git -C E:/TokyoPlatformXR-git rev-parse HEAD)
```

`tools/hoshikujira.ps1` 一次只运行一个 Unity，导出目录必须不存在，Sim/QAExport 产生的 `QA_*.unity` 与 ClientSim 玩家数据在阶段结束后归档或清理。日志目录已存在时拒绝覆盖。本轮证据采集完成后，脚本补了一行：镜像内没有 `research/ASTRA-02-worktree` 时改用 `vrc-world-test`，开发目录行为不变。

镜像按既有约定同步：世界资产、6 个 Hoshikujira 程序资产、`STATUS.md`、`docs/ASSET-LICENSES.md`、`THIRD_PARTY_NOTICES.md`、`handover/HOSHIKUJIRA-V1.md`、两个 `tools` 脚本与 `reports/HOSHIKUJIRA-V1-*.md`。提交 `3214336` 仅为本地提交。

## 阻塞与下一步

1. **登录 VRChat SDK 后复跑客户端测试**（不绕过登录）：用上面的 `-Slot` 命令依次执行 `TestDesktop`、`TestDuo`、`TestJoin`、`TestVR`，验证单人与双人、晚加入、PCVR、PlayerData 恢复、音频内存和自动画质。之前的 `TestDuo` 曾出现 `VRC_SdkBuilder.VerifyCredentials` 空引用，需要在登录状态下复现。
2. **发行前确认两项资产来源**：`train_wheel_loop.wav` 与 `Hoshikujira/Art`、`Sound` 的生成工具。
3. **镜像预存差异（本轮未同步）**：开发目录与镜像的 `Assets/TokyoPlatform/Scripts/CenturyMemoryArchive.cs`、`Assets/Tide/TidePost.cs`、`Assets/Tide/TideCandidate.unity` 内容不同，`Assets/Tide/Lantern` 与 `Assets/Tide/Editor/Lantern*.cs` 只存在于开发目录，另有 67 个 `SerializedUdonPrograms` 不同。这些属于其他世界，不在本轮清单内，需单独决定同步方向。
