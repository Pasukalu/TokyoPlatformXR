# Tokyo Platform XR — 个人设置与持久化数据结构规范（SETTINGS-SCHEMA）

> 本规范定义了 **VRChat（SDK 3.10.7 `VRC.SDK3.Persistence.PlayerData`）** 与未来 **PICO Space Pro（本地 JSON 存档）** 共享的个人设置键名、数据类型、合法取值范围、默认值及版本迁移契约。

---

## 1. 命名空间与状态隔离红线

- **设置键前缀**：统一使用 `tp_cfg_`（Tokyo Platform Config），与未来 WP-07S 游戏进度存档前缀 `tp_save_`（百年记忆、图鉴、成就、小游戏记录）严格分离。
- **恢复默认设置**只重置 `tp_cfg_*` 键，**绝不清除**任何 `tp_save_*` 收集与剧情进度。
- **绝不保存公共多人状态**（如 `syncedCurrentEra`、冷却时间、售货机出货计数等均属于房间状态，不得写入 `PlayerData`）。
- **绝不跨玩家污染**：`OnPlayerRestored(VRCPlayerApi player)` 与 `OnPlayerDataUpdated` 中必须检查 `player.isLocal`，其他客户端绝不得读取并应用他人的个人设置至本地场景。
- **读取前禁止覆盖**：本地玩家未触发 `OnPlayerRestored(localPlayer)` 之前，严禁将本地默认值写回 `PlayerData`（防止网络慢时覆盖云端已保存偏好）。
- **高频写入节流**：滑块拖动或连续点击仅置脏标记 `_persistenceDirty = true`，按 ≥ `0.8 s` 防抖间隔统一批量写入 `PlayerData`。

---

## 2. 设置字段总表（Schema Version = 1）

| Key | 类型 | 默认值 | 合法范围 / 枚举 | WP-06UI 状态 | 说明 |
|---|---|---:|---|---|---|
| `tp_cfg_ver` | `int` | `1` | `>= 1` | ✅ 已实现 | 设置数据结构版本号，用于后续迁移 |
| `tp_cfg_lang` | `int` | `0` | `0=zh-CN`, `1=ja-JP`, `2=en-US` | ✅ 已实现 | 界面与终端三语本地化语言 |
| `tp_cfg_vol_master` | `float` | `0.85` | `[0.0, 1.0]` | ✅ 已实现 | 游戏总音量（与各分轨音量相乘） |
| `tp_cfg_vol_ambient` | `float` | `0.75` | `[0.0, 1.0]` | ✅ 已实现 | 站台环境音分类音量 |
| `tp_cfg_vol_sfx` | `float` | `0.80` | `[0.0, 1.0]` | ✅ 已实现 | UI 与设施交互音效音量 |
| `tp_cfg_vol_cinematic` | `float` | `0.85` | `[0.0, 1.0]` | ✅ 已实现 | 时空穿越提示音/演出音量 |
| `tp_cfg_vol_bgm` | `float` | `0.70` | `[0.0, 1.0]` | 🔒 WP-07C 预留 | 背景音乐音量（已定键名，待音源接入） |
| `tp_cfg_vol_train` | `float` | `0.80` | `[0.0, 1.0]` | 🔒 WP-07C 预留 | 列车轨道声音量 |
| `tp_cfg_vol_announce` | `float` | `0.80` | `[0.0, 1.0]` | 🔒 WP-07C 预留 | 车站广播音量 |
| `tp_cfg_vol_footstep` | `float` | `0.65` | `[0.0, 1.0]` | 🔒 WP-07C 预留 | 脚步声音量 |
| `tp_cfg_photo_hide_hints` | `bool` | `false` | `true / false` | ✅ 已实现 | 摄影模式：隐藏本地操作说明与提示 |
| `tp_cfg_show_guide` | `bool` | `true` | `true / false` | ✅ 已实现 | 是否显示本地站台操作说明板 |
| `tp_cfg_comfort_mode` | `int` | `0` | `0=Standard, 1=Gentle` | ✅ 已实现 | 转场舒适度偏好（供 WP-07A 演出读取） |
| `tp_cfg_seat_interact` | `bool` | `true` | `true / false` | ✅ 已实现 | 本地座椅互动开关（仅影响本地玩家） |
| `tp_cfg_gfx_preset` | `int` | `1` | `0=Cinematic, 1=High, 2=Balanced, 3=Perf, 4=Custom` | ✅ 架构已实现 | 本地画质配置（WP-06UI 实际驱动阴影/雾效/像素光照；不改 VRChat 全局设置） |
| `tp_cfg_gfx_shadows` | `bool` | `true` | `true / false` | ✅ 已实现 | 本地主方向光软阴影开关（真实生效） |
| `tp_cfg_gfx_fog` | `bool` | `true` | `true / false` | ✅ 已实现 | 本地站台大气雾效开关（真实生效） |
| `tp_cfg_gfx_fps_hud` | `bool` | `true` | `true / false` | ✅ 已实现 | 是否在菜单顶栏显示实时 FPS 与帧时间 |

---

## 3. 版本迁移与容错契约

1. **首次游玩（无 `tp_cfg_ver` 键）**：使用上表默认值，在 `OnPlayerRestored` 完成后初始化并标记可持久化；用户首次主动改动任意设置后写入 `tp_cfg_ver = 1`。
2. **版本升级迁移（`storedVer < CURRENT_SCHEMA_VERSION`）**：按版本号顺序执行无损迁移函数（例如 `MigrateV1ToV2()`），为新增键填充安全默认值并保留旧键用户偏好，完成后更新 `tp_cfg_ver`。
3. **异常值钳位**：所有整数枚举与浮点音量在读取后均执行 `Mathf.Clamp` 校验，防止损坏数据导致异常索引或音频爆音。
4. **WP-07S 完整存档扩展预留**：未来 WP-07S 在 `tp_save_ver`、`tp_save_memories_mask`、`tp_save_achievements_mask`、`tp_save_stats_json` 下独立存储收集与成就数据，与本设置控制器解耦。


---

## 4. PICO 本地实现（WP-06A-3，Schema Version = 2）

PICO 端已从“仅内存设置”升级为 `SharedPreferences("tp_cfg")` 持久化（`runtime/LocalSettingsStore.kt`）：

- 保留第 2 节 `tp_cfg_*` 语义；PICO 新增并已持久化的键：
  | Key | 类型 | 默认值 | 范围 | 说明 |
  |---|---:|---|---|---|
  | `tp_cfg_move_mode` | `string` | `continuous` | `continuous / teleport` | 移动方式 |
  | `tp_cfg_move_speed` | `float` | `1.5` | `[0.5, 3.0]` | 连续移动速度 m/s |
  | `tp_cfg_turn_mode` | `string` | `snap` | `snap / smooth` | 转向方式 |
  | `tp_cfg_turn_degrees` | `int` | `30` | `15 / 30 / 45` | 分段转向角 |
  | `tp_cfg_dominant_hand` | `string` | `right` | `right / left` | 主导手（改变摇杆/主交互/菜单映射） |
  | `tp_cfg_gfx_shadows` | `bool` | `true` | — | 主方向光实时阴影（真实生效） |
  | `tp_cfg_dev_unlocked` | `bool` | `false` | — | 开发者诊断页解锁标记 |
  | `tp_cfg_debug_ball` | `bool` | `false` | — | 调试探针显隐（默认隐藏） |
- 写入节流：400ms 防抖 + `apply()`；`ON_PAUSE`/退出 `flushNow()`。
- 版本迁移：`storedVer < 2` 时以安全默认值补齐新键，保留旧偏好；`tp_cfg_ver` 写回 2。
- 恢复默认：仅删除 `tp_cfg_*` 键，不触碰 `tp_save_*`（与 VRChat 侧契约一致）。
- 未持久化项（运行时 UI 状态）：菜单/诊断页开关、当前资源层级缓存。
- PICO 已实现真实音源：按钮/拾取/开罐/饮用/回收/验票/座椅/传送（程序化原创合成）；BGM/列车/广播/脚步键位仍按第 2 节 WP-07C 预留。
