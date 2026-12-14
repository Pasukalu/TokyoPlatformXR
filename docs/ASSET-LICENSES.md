# 资产与许可（ASSET-LICENSES）

## 1. 上游代码

| 项 | 内容 |
|---|---|
| 项目 | tokyo-platform |
| 作者 | norio |
| 许可证 | **MIT** |
| 固定提交 | `77e10dba6e52ea762614c1d0130e032cb2667e5c` |
| 来源 | <https://github.com/norio/tokyo-platform> |

MIT 要求：在所有副本或实质性部分中保留版权声明与许可声明。
本项目在 `upstream/tokyo-platform/LICENSE` 保留原件，交付物中保留署名。

## 2. 上游第三方资产（来自上游 `CREDITS.md`）

### 天空与表面 — Poly Haven，CC0

<https://polyhaven.com/license>

| 资产 | 作者 |
|---|---|
| Qwantani Sunrise、Kloofendal 48d Partly Cloudy | Greg Zaal、Jarod Guest |
| Concrete Floor、Forest Floor | eye-candy.xyz |
| Concrete Floor Worn 001 | Dimitrios Savva、Rico Cilliers |
| Asphalt 02、Concrete Moss | Rob Tuytel |
| Corrugated Iron | Dimitrios Savva、Jenelle van Heerden |
| Rusty Metal 04、Gravel Stones | Amal Kumar |

### 海报照片与声音

| 资产 | 作者 | 许可 |
|---|---|---|
| Mount Fuji（Wikimedia Commons） | Shellparakeet | CC0 |
| Spicy miso ramen（Wikimedia Commons） | Douglas Perkins | CC0 |
| Puddle footsteps（freesound 106395，经 SFX Free） | j1987 | CC0（已剪辑为九步） |

## 3. 本项目新增资产

| 资产 | 来源 | 许可 | 状态 |
|---|---|---|---|
| 2026-static.glb / 2126-static.glb | 由本项目转换脚本从上游生成 | 继承上游 MIT + CC0 组成 | 已生成 |
| Blender 渲染图 | 本项目渲染 | 同上 | 已生成 |
| 场景脚本、UdonSharp 逻辑 | 本项目编写 | 待定（发行前确认） | 进行中 |
| WP-06UI / WP-06P 原创程序化 WAV 音效（12 份：`amb_station_breeze`、`sfx_ui_click`、`sfx_era_chime`、`sfx_vending_clunk`、`sfx_can_open`、`sfx_bottle_cap`、`sfx_drink_sip`、`sfx_paper_rustle`、`sfx_flashlight_click`、`sfx_ic_card_beep`、`sfx_ticket_punch`、`sfx_recycle_chime`） | 本项目 Python 波形脚本原创合成（`tools/wp06b-kit/generate-wp06p-assets.py` 等） | **CC0 1.0**（本项目原创，无第三方依赖） | 已生成 |
| WP-06UI / WP-06P 原创 UI 铭牌与道具包装贴图（19 张：三语终端铭牌/侧板、原创饮料/矿泉水/车票/KOENJI PASS/夕刊/旧照片/读卡器面板） | 本项目 Python PIL 脚本原创绘制（虚构原创品牌，零复制真实铁路或商业商标） | **CC0 1.0**（本项目原创） | 已生成 |
| WP-06P 原创雕刻道具网格（4 份：`ItemMesh_BeverageCan350`、`ItemMesh_WaterBottle500`、`ItemMesh_FlashlightBody`、`ItemMesh_FlashlightBeamCone`） | 本项目 `WP06PSceneAssembler.cs` 程序化生成 | **CC0 1.0**（本项目原创） | 已生成 |
| `TokyoUiOsFont.fontsettings` | Unity OS 字体名称回退引用（11 项 Pan-CJK 系统字体名），**零复制未获许可系统字体文件** | 系统运行时按名解析，无再分发字体文件 | 已生成 |

**未使用任何付费素材、未使用收费服务、未引入未经许可的第三方资产。**

## 4. 发行前必须完成

- [ ] 逐项核查上游仓库实际许可证与每项再分发资格（不能仅凭模型判断）。
- [ ] 在 PICO 应用与 VRChat 世界内保留署名与许可证文本。
- [ ] 披露实际使用的 AI 工具（VRChat AI 使用披露要求）。
- [ ] 确认新增代码的许可证归属。
- [ ] 未经用户授权不上传公开审核。

## 5. 禁止事项

- 不复制其他作品的受版权保护资产、代码、音乐或品牌视觉（参考作品只借鉴设计理念）。
- 不伪造许可证或署名。
- 不绕过任何授权或安全守卫。
