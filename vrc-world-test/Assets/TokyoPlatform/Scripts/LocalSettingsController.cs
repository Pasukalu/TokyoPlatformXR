using UdonSharp;
using UnityEngine;
using VRC.SDK3.Persistence;
using VRC.SDKBase;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// WP-06P 修复版本地个人设置与 VRChat PlayerData 持久化控制器（严格本地 BehaviourSyncMode.None）。
    /// 修复 WP-06UI 遗留隐患：
    /// 1. 修正 OnPlayerRestored 顺序：先设置 hasRestoredFromPersistence = true，再触发迁移写回与脏标刷新，确保迁移结果真正写回云端。
    /// 2. 跟踪恢复前用户操作位掩码 (_preRestoreEditedMask)：若玩家在 OnPlayerRestored 完成前已手动调整某项设置，
    ///    云端恢复时保留玩家最新操作且在恢复完成后写回，绝不被旧云端值覆盖。
    /// 3. 未来版本防护：若云端 tp_cfg_ver > CURRENT_SCHEMA_VERSION，兼容读取已知字段且写入时绝不降级版本号。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class LocalSettingsController : UdonSharpBehaviour
    {
        public const int CURRENT_SCHEMA_VERSION = 1;

        // 恢复前修改字段位掩码
        private const int BIT_LANG = 1 << 0;
        private const int BIT_PHOTO = 1 << 1;
        private const int BIT_GUIDE = 1 << 2;
        private const int BIT_COMFORT = 1 << 3;
        private const int BIT_SEATS = 1 << 4;
        private const int BIT_AUDIO = 1 << 5;
        private const int BIT_GFX = 1 << 6;

        // ---- 统一稳定的 PlayerData 键名（与 docs/SETTINGS-SCHEMA.md 一致） ----
        private const string K_VER = "tp_cfg_ver";
        private const string K_LANG = "tp_cfg_lang";
        private const string K_VOL_MASTER = "tp_cfg_vol_master";
        private const string K_VOL_AMBIENT = "tp_cfg_vol_ambient";
        private const string K_VOL_SFX = "tp_cfg_vol_sfx";
        private const string K_VOL_CINEMATIC = "tp_cfg_vol_cinematic";
        private const string K_PHOTO = "tp_cfg_photo_hide_hints";
        private const string K_GUIDE = "tp_cfg_show_guide";
        private const string K_COMFORT = "tp_cfg_comfort_mode";
        private const string K_SEATS = "tp_cfg_seat_interact";
        private const string K_GFX_PRESET = "tp_cfg_gfx_preset";
        private const string K_GFX_SHADOWS = "tp_cfg_gfx_shadows";
        private const string K_GFX_FOG = "tp_cfg_gfx_fog";
        private const string K_GFX_FPS = "tp_cfg_gfx_fps_hud";

        [Header("Local-Only Visual Targets")]
        public GameObject[] localGuideObjects;
        public GameObject[] photoModeExtraHints;

        [Header("Connected Subsystems")]
        public LocalizationManager localization;
        public LocalAudioSettings audioSettings;
        public PerformanceController performanceController;
        public TokyoEraController eraController;
        public SpawnRecoveryController spawnRecovery;
        public StationTerminalController terminalController;
        public PersonalMenuController personalMenuController;

        [Header("Local Settings State (Not Synced)")]
        public bool photoModeEnabled = false;
        public bool showInstructions = true;
        public int comfortPreference = 0; // 0=Standard, 1=Gentle
        public bool seatInteractionEnabled = true;
        public int languageIndex = 0; // 0=zh-CN, 1=ja-JP, 2=en-US

        [Header("Persistence Runtime Status (Read-Only Info)")]
        public bool hasRestoredFromPersistence = false;
        public int loadedSchemaVersion = 0;
        public bool futureSchemaDetected = false;

        private int _preRestoreEditedMask = 0;
        private bool _persistenceDirty = false;
        private float _nextFlushTime = 0f;
        private const float SAVE_DEBOUNCE_SECONDS = 0.8f;

        void Start()
        {
            // 启动阶段仅按内存默认刷新视觉，绝不在 OnPlayerRestored 之前写入 PlayerData
            ApplyAllLocalSystems();
        }

        void Update()
        {
            if (_persistenceDirty && hasRestoredFromPersistence && Time.time >= _nextFlushTime)
            {
                _persistenceDirty = false;
                WriteAllSettingsToPlayerData();
            }
        }

        public override void OnPlayerRestored(VRCPlayerApi player)
        {
            // 严格仅处理本地玩家，绝不读取/应用其他玩家的个人设置
            if (player == null || !player.isLocal) return;

            bool needsWriteBack = false;
            int ver = 0;
            if (PlayerData.TryGetInt(player, K_VER, out ver))
            {
                loadedSchemaVersion = ver;
                LoadSettingsFromPlayerData(player, _preRestoreEditedMask);

                if (ver < CURRENT_SCHEMA_VERSION)
                {
                    MigrateSchema(ver, CURRENT_SCHEMA_VERSION);
                    needsWriteBack = true;
                }
                else if (ver > CURRENT_SCHEMA_VERSION)
                {
                    // 检测到未来更高版本存档：保持兼容读取，写回时绝不降级版本号
                    futureSchemaDetected = true;
                    Debug.Log("[TokyoSettings] Detected newer settings schema v" + ver + " (client v" + CURRENT_SCHEMA_VERSION + "); preserving version.");
                }
            }
            else
            {
                loadedSchemaVersion = CURRENT_SCHEMA_VERSION;
                if (_preRestoreEditedMask != 0) needsWriteBack = true;
            }

            if (_preRestoreEditedMask != 0)
            {
                needsWriteBack = true;
            }

            // 必须先置 hasRestoredFromPersistence = true，再调用 MarkDirtyForPersistence，避免迁移写回被静默丢弃
            hasRestoredFromPersistence = true;
            if (needsWriteBack)
            {
                MarkDirtyForPersistence();
            }

            ApplyAllLocalSystems();
            Debug.Log("[TokyoSettings] OnPlayerRestored completed for local player (schema v" + loadedSchemaVersion + ", writeBack=" + needsWriteBack + ").");
        }

        private void LoadSettingsFromPlayerData(VRCPlayerApi player, int skipMask)
        {
            int iVal;
            float fVal;
            bool bVal;

            if ((skipMask & BIT_LANG) == 0 && PlayerData.TryGetInt(player, K_LANG, out iVal))
                languageIndex = Mathf.Clamp(iVal, 0, 2);

            if ((skipMask & BIT_PHOTO) == 0 && PlayerData.TryGetBool(player, K_PHOTO, out bVal))
                photoModeEnabled = bVal;

            if ((skipMask & BIT_GUIDE) == 0 && PlayerData.TryGetBool(player, K_GUIDE, out bVal))
                showInstructions = bVal;

            if ((skipMask & BIT_COMFORT) == 0 && PlayerData.TryGetInt(player, K_COMFORT, out iVal))
                comfortPreference = Mathf.Clamp(iVal, 0, 1);

            if ((skipMask & BIT_SEATS) == 0 && PlayerData.TryGetBool(player, K_SEATS, out bVal))
                seatInteractionEnabled = bVal;

            if ((skipMask & BIT_AUDIO) == 0 && audioSettings != null)
            {
                if (PlayerData.TryGetFloat(player, K_VOL_MASTER, out fVal))
                    audioSettings.masterVolume = Mathf.Clamp01(fVal);
                if (PlayerData.TryGetFloat(player, K_VOL_AMBIENT, out fVal))
                    audioSettings.ambientVolume = Mathf.Clamp01(fVal);
                if (PlayerData.TryGetFloat(player, K_VOL_SFX, out fVal))
                    audioSettings.sfxVolume = Mathf.Clamp01(fVal);
                if (PlayerData.TryGetFloat(player, K_VOL_CINEMATIC, out fVal))
                    audioSettings.cinematicVolume = Mathf.Clamp01(fVal);
            }

            if ((skipMask & BIT_GFX) == 0 && performanceController != null)
            {
                if (PlayerData.TryGetInt(player, K_GFX_PRESET, out iVal))
                    performanceController.qualityPresetIndex = Mathf.Clamp(iVal, 0, 4);
                if (PlayerData.TryGetBool(player, K_GFX_SHADOWS, out bVal))
                    performanceController.shadowsEnabled = bVal;
                if (PlayerData.TryGetBool(player, K_GFX_FOG, out bVal))
                    performanceController.fogEnabled = bVal;
                if (PlayerData.TryGetBool(player, K_GFX_FPS, out bVal))
                    performanceController.showFpsHud = bVal;
            }
        }

        private void MigrateSchema(int fromVer, int toVer)
        {
            Debug.Log("[TokyoSettings] Migrating settings schema v" + fromVer + " -> v" + toVer);
            loadedSchemaVersion = toVer;
        }

        private void RecordUserEdit(int fieldBit)
        {
            if (!hasRestoredFromPersistence)
            {
                _preRestoreEditedMask |= fieldBit;
                return;
            }
            MarkDirtyForPersistence();
        }

        private void MarkDirtyForPersistence()
        {
            if (!hasRestoredFromPersistence) return;
            _persistenceDirty = true;
            _nextFlushTime = Time.time + SAVE_DEBOUNCE_SECONDS;
        }

        private void WriteAllSettingsToPlayerData()
        {
            // 若检测到更高版本存档，写入时保持原高版本号，绝不降级
            int verToWrite = (loadedSchemaVersion > CURRENT_SCHEMA_VERSION)
                ? loadedSchemaVersion
                : CURRENT_SCHEMA_VERSION;

            PlayerData.SetInt(K_VER, verToWrite);
            PlayerData.SetInt(K_LANG, Mathf.Clamp(languageIndex, 0, 2));
            PlayerData.SetBool(K_PHOTO, photoModeEnabled);
            PlayerData.SetBool(K_GUIDE, showInstructions);
            PlayerData.SetInt(K_COMFORT, Mathf.Clamp(comfortPreference, 0, 1));
            PlayerData.SetBool(K_SEATS, seatInteractionEnabled);

            if (audioSettings != null)
            {
                PlayerData.SetFloat(K_VOL_MASTER, Mathf.Clamp01(audioSettings.masterVolume));
                PlayerData.SetFloat(K_VOL_AMBIENT, Mathf.Clamp01(audioSettings.ambientVolume));
                PlayerData.SetFloat(K_VOL_SFX, Mathf.Clamp01(audioSettings.sfxVolume));
                PlayerData.SetFloat(K_VOL_CINEMATIC, Mathf.Clamp01(audioSettings.cinematicVolume));
            }

            if (performanceController != null)
            {
                PlayerData.SetInt(K_GFX_PRESET, Mathf.Clamp(performanceController.qualityPresetIndex, 0, 4));
                PlayerData.SetBool(K_GFX_SHADOWS, performanceController.shadowsEnabled);
                PlayerData.SetBool(K_GFX_FOG, performanceController.fogEnabled);
                PlayerData.SetBool(K_GFX_FPS, performanceController.showFpsHud);
            }
        }

        // ---- 公开本地设置操作接口 ----
        public void SetLanguage(int lang)
        {
            languageIndex = Mathf.Clamp(lang, 0, 2);
            ApplyAllLocalSystems();
            RecordUserEdit(BIT_LANG);
        }

        public void ToggleLanguage()
        {
            SetLanguage((languageIndex + 1) % 3);
        }

        public void TogglePhotoMode()
        {
            photoModeEnabled = !photoModeEnabled;
            ApplyAllLocalSystems();
            RecordUserEdit(BIT_PHOTO);
        }

        public void ToggleInstructions()
        {
            showInstructions = !showInstructions;
            ApplyAllLocalSystems();
            RecordUserEdit(BIT_GUIDE);
        }

        public void CycleComfortPreference()
        {
            comfortPreference = (comfortPreference + 1) % 2;
            ApplyAllLocalSystems();
            RecordUserEdit(BIT_COMFORT);
        }

        public void ToggleSeatInteraction()
        {
            seatInteractionEnabled = !seatInteractionEnabled;
            ApplyAllLocalSystems();
            RecordUserEdit(BIT_SEATS);
        }

        public void SetMasterVolume(float v)
        {
            if (audioSettings == null) return;
            audioSettings.masterVolume = Mathf.Clamp01(v);
            audioSettings.ApplyAllVolumes();
            RecordUserEdit(BIT_AUDIO);
        }

        public void SetAmbientVolume(float v)
        {
            if (audioSettings == null) return;
            audioSettings.ambientVolume = Mathf.Clamp01(v);
            audioSettings.ApplyAllVolumes();
            RecordUserEdit(BIT_AUDIO);
        }

        public void SetSfxVolume(float v)
        {
            if (audioSettings == null) return;
            audioSettings.sfxVolume = Mathf.Clamp01(v);
            audioSettings.ApplyAllVolumes();
            RecordUserEdit(BIT_AUDIO);
        }

        public void SetCinematicVolume(float v)
        {
            if (audioSettings == null) return;
            audioSettings.cinematicVolume = Mathf.Clamp01(v);
            audioSettings.ApplyAllVolumes();
            RecordUserEdit(BIT_AUDIO);
        }

        public void SetQualityPreset(int preset)
        {
            if (performanceController == null) return;
            performanceController.SetPreset(preset);
            NotifyUi();
            RecordUserEdit(BIT_GFX);
        }

        public void ToggleShadows()
        {
            if (performanceController == null) return;
            performanceController.SetCustomShadows(!performanceController.shadowsEnabled);
            NotifyUi();
            RecordUserEdit(BIT_GFX);
        }

        public void ToggleFog()
        {
            if (performanceController == null) return;
            performanceController.SetCustomFog(!performanceController.fogEnabled);
            NotifyUi();
            RecordUserEdit(BIT_GFX);
        }

        public void ToggleFpsHud()
        {
            if (performanceController == null) return;
            performanceController.showFpsHud = !performanceController.showFpsHud;
            NotifyUi();
            RecordUserEdit(BIT_GFX);
        }

        public void ReturnToSpawn()
        {
            if (spawnRecovery != null) spawnRecovery.RespawnLocalPlayer();
        }

        /// <summary>
        /// 仅恢复 tp_cfg_* 个人设置默认值，绝不清除未来 tp_save_* 收集/剧情存档，绝不影响多人时代状态。
        /// </summary>
        public void ResetToDefaults()
        {
            languageIndex = LocalizationManager.LANG_ZH;
            photoModeEnabled = false;
            showInstructions = true;
            comfortPreference = 0;
            seatInteractionEnabled = true;

            if (audioSettings != null)
            {
                audioSettings.masterVolume = 0.85f;
                audioSettings.ambientVolume = 0.75f;
                audioSettings.sfxVolume = 0.80f;
                audioSettings.cinematicVolume = 0.85f;
            }
            if (performanceController != null)
            {
                performanceController.showFpsHud = true;
                performanceController.SetPreset(PerformanceController.PRESET_CINEMATIC);
            }

            ApplyAllLocalSystems();
            RecordUserEdit(BIT_LANG | BIT_PHOTO | BIT_GUIDE | BIT_COMFORT | BIT_SEATS | BIT_AUDIO | BIT_GFX);
        }

        public void ApplyAllLocalSystems()
        {
            if (localization != null)
                localization.SetLanguage(languageIndex);

            if (audioSettings != null)
                audioSettings.ApplyAllVolumes();

            if (performanceController != null)
                performanceController.ApplyQualitySettings();

            if (eraController != null)
                eraController.SetAllSeatsLocalInteractionEnabled(seatInteractionEnabled);

            bool showGuides = showInstructions && !photoModeEnabled;
            if (localGuideObjects != null)
            {
                for (int i = 0; i < localGuideObjects.Length; i++)
                    if (localGuideObjects[i] != null) localGuideObjects[i].SetActive(showGuides);
            }
            if (photoModeExtraHints != null)
            {
                for (int i = 0; i < photoModeExtraHints.Length; i++)
                    if (photoModeExtraHints[i] != null) photoModeExtraHints[i].SetActive(!photoModeEnabled);
            }

            NotifyUi();
        }

        private void NotifyUi()
        {
            if (terminalController != null) terminalController.RefreshDisplay();
            if (personalMenuController != null) personalMenuController.RefreshCurrentPage();
        }
    }
}
