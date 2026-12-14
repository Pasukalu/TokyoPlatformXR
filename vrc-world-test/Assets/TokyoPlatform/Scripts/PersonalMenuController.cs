using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// WP-06UI 玩家个人便携空间菜单控制器（WorldSpace Canvas + VRCUiShape，严格本地 BehaviourSyncMode.None）。
    /// - 桌面端按 M 键或通过车站公共终端按钮开关；PCVR 端通过左手腕轻量菜单胶囊或公共终端按钮开关。
    /// - 呼出时在玩家前方 1.35m 水平悬停，绝不锁头；走离超过 4.8m 自动收起。
    /// - 完整覆盖 10 大分类信息架构；所有可操作控件均为真实功能，未开放系统明确标注 WP-xx 并禁用。
    /// - 全页面与按钮文案支持 简体中文 / 日本語 / English 实时三语切换。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class PersonalMenuController : UdonSharpBehaviour
    {
        public const int TAB_EXPLORE = 0;
        public const int TAB_ENV = 1;
        public const int TAB_GRAPHICS = 2;
        public const int TAB_AUDIO = 3;
        public const int TAB_COMFORT = 4;
        public const int TAB_PHOTO = 5;
        public const int TAB_ARCHIVE = 6;
        public const int TAB_MULTI = 7;
        public const int TAB_SYSTEM = 8;
        public const int TAB_PERF = 9;

        [Header("Core Controllers")]
        public TokyoEraController eraController;
        public LocalSettingsController localSettings;
        public LocalizationManager loc;
        public LocalAudioSettings audioSettings;
        public PerformanceController perfController;
        public VendingMachineController vending2026;
        public StationItemRegistry itemRegistry;
        public StationEnvironmentController envController;
        public StationTrainController trainController;
        public CenturyMemoryArchive memoryArchive;

        [Header("Spatial Placement & Triggers")]
        public GameObject menuPanelRoot;
        public GameObject vrWristToggleRoot;
        public Text vrWristToggleText;
        public float spawnDistance = 1.35f;
        public float autoCloseDistance = 4.8f;

        [Header("Top Header Bar")]
        public Text headerTitleText;
        public Text headerEraPillText;
        public Text headerFpsText;
        public Text headerCloseText;

        [Header("Sidebar Navigation (10 Tabs)")]
        public Image[] tabButtonImages;
        public Text[] tabButtonLabels;
        public GameObject[] pageRoots;

        [Header("Tab 0: Explore")]
        public Text exploreTitleText;
        public Text exploreStatusText;
        public Text exploreBtn2026Text;
        public Text exploreBtn2126Text;
        public Text exploreBtnSpawnText;
        public Text exploreStoryLockedText;

        [Header("Tab 1: Environment (Live Weather & Train Melody)")]
        public Text envTitleText;
        public Text envReservedDescText;
        public Text envWeatherBtnText;
        public Text envMelodyBtnText;
        public Text envCallTrainBtnText;

        [Header("Tab 2: Graphics")]
        public Text gfxTitleText;
        public Text gfxCurrentText;
        public Text gfxBtnHighText;
        public Text gfxBtnBalancedText;
        public Text gfxBtnPerfText;
        public Text gfxBtnShadowsText;
        public Text gfxBtnFogText;
        public Text gfxReservedNoteText;

        [Header("Tab 3: Audio")]
        public Text audioTitleText;
        public Text audioMasterLabel;
        public Text audioAmbientLabel;
        public Text audioSfxLabel;
        public Text audioCinematicLabel;
        public Slider sliderMaster;
        public Slider sliderAmbient;
        public Slider sliderSfx;
        public Slider sliderCinematic;
        public Text audioTestBtnText;
        public Text audioReservedNoteText;

        [Header("Tab 4: Comfort")]
        public Text comfortTitleText;
        public Text comfortModeBtnText;
        public Text comfortGuideBtnText;
        public Text comfortSeatBtnText;
        public Text comfortNoteText;

        [Header("Tab 5: Photo")]
        public Text photoTitleText;
        public Text photoModeBtnText;
        public Text photoHideMenuBtnText;
        public Text photoSpotsText;
        public Text photoCountdownBtnText;
        public AudioClip cameraShutterClip;

        [Header("Tab 6: Archive (Reserved WP-07G)")]
        public Text archiveTitleText;
        public Text archiveReservedDescText;

        [Header("Tab 7: Multiplayer")]
        public Text multiTitleText;
        public Text multiStatusText;
        public Text multiResetDrinksBtnText;
        public Text multiNoteText;

        [Header("Tab 8: System")]
        public Text systemTitleText;
        public Text sysLangZhText;
        public Text sysLangJaText;
        public Text sysLangEnText;
        public Text sysResetDefaultsText;
        public Text sysHelpCreditsText;

        [Header("Tab 9: Performance")]
        public Text perfTitleText;
        public Text perfReadoutText;
        public Text perfFpsToggleText;

        [Header("Theme Colors (UI-DESIGN-SYSTEM.md)")]
        public Color colorTabNormal = new Color(0.122f, 0.149f, 0.180f, 0.96f);
        public Color colorTabSelected = new Color(0.184f, 0.490f, 0.341f, 1.00f);

        public int activeTab = TAB_EXPLORE;
        public bool isMenuOpen = false;

        private bool _suppressSliderCallbacks = false;

        void Start()
        {
            if (menuPanelRoot != null) menuPanelRoot.SetActive(isMenuOpen);
            SelectTab(TAB_EXPLORE);
            RefreshCurrentPage();
        }

        void Update()
        {
            VRCPlayerApi local = Networking.LocalPlayer;
            if (local == null || !local.IsValid()) return;

            bool isVr = local.IsUserInVR();

            // 1. 桌面端官方键盘快捷键 M（仅非 VR 生效）
            if (!isVr && Input.GetKeyDown(KeyCode.M))
            {
                ToggleMenu();
            }

            // 2. PCVR 左手腕轻量菜单胶囊（仅 VR 模式显示，不遮挡主视野）
            if (vrWristToggleRoot != null)
            {
                if (vrWristToggleRoot.activeSelf != isVr)
                    vrWristToggleRoot.SetActive(isVr);

                if (isVr)
                {
                    VRCPlayerApi.TrackingData leftHand = local.GetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand);
                    vrWristToggleRoot.transform.position = leftHand.position + leftHand.rotation * new Vector3(0.05f, 0.06f, -0.04f);
                    vrWristToggleRoot.transform.rotation = leftHand.rotation * Quaternion.Euler(45f, 0f, 0f);
                }
            }

            // 3. 玩家走远自动收起便携菜单，避免残留遮挡场景
            if (isMenuOpen && menuPanelRoot != null)
            {
                float dist = Vector3.Distance(local.GetPosition(), menuPanelRoot.transform.position);
                if (dist > autoCloseDistance)
                {
                    CloseMenu();
                }
            }
        }

        public void ToggleMenu()
        {
            if (isMenuOpen) CloseMenu();
            else OpenMenuInFrontOfPlayer();
        }

        public void OpenMenuInFrontOfPlayer()
        {
            if (audioSettings != null) audioSettings.PlayUiClick();
            VRCPlayerApi local = Networking.LocalPlayer;
            if (local != null && local.IsValid() && menuPanelRoot != null)
            {
                VRCPlayerApi.TrackingData head = local.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
                Vector3 fwd = head.rotation * Vector3.forward;
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
                fwd.Normalize();

                Vector3 targetPos = head.position + fwd * spawnDistance + Vector3.down * 0.12f;
                // 保持在合理站台视线高度
                float floorY = local.GetPosition().y;
                targetPos.y = Mathf.Clamp(targetPos.y, floorY + 0.95f, floorY + 1.85f);

                menuPanelRoot.transform.position = targetPos;
                menuPanelRoot.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
                menuPanelRoot.SetActive(true);
            }
            isMenuOpen = true;
            RefreshCurrentPage();
        }

        public void CloseMenu()
        {
            if (audioSettings != null) audioSettings.PlayUiClick();
            isMenuOpen = false;
            if (menuPanelRoot != null) menuPanelRoot.SetActive(false);
        }

        // ---- 左侧 10 大标签页切换 ----
        public void OnTabExplore() { SelectTab(TAB_EXPLORE); }
        public void OnTabEnv() { SelectTab(TAB_ENV); }
        public void OnTabGraphics() { SelectTab(TAB_GRAPHICS); }
        public void OnTabAudio() { SelectTab(TAB_AUDIO); }
        public void OnTabComfort() { SelectTab(TAB_COMFORT); }
        public void OnTabPhoto() { SelectTab(TAB_PHOTO); }
        public void OnTabArchive() { SelectTab(TAB_ARCHIVE); }
        public void OnTabMulti() { SelectTab(TAB_MULTI); }
        public void OnTabSystem() { SelectTab(TAB_SYSTEM); }
        public void OnTabPerf() { SelectTab(TAB_PERF); }

        public void SelectTab(int tabIdx)
        {
            if (tabIdx < 0 || tabIdx > 9) tabIdx = 0;
            if (activeTab != tabIdx && audioSettings != null) audioSettings.PlayUiClick();
            activeTab = tabIdx;

            if (pageRoots != null)
            {
                for (int i = 0; i < pageRoots.Length; i++)
                    if (pageRoots[i] != null) pageRoots[i].SetActive(i == activeTab);
            }
            if (tabButtonImages != null)
            {
                for (int i = 0; i < tabButtonImages.Length; i++)
                    if (tabButtonImages[i] != null)
                        tabButtonImages[i].color = (i == activeTab) ? colorTabSelected : colorTabNormal;
            }
            RefreshCurrentPage();
        }

        // ---- 按钮事件回调（全部对接真实系统） ----
        public void OnBtnSwitch2026() { PlayClick(); if (eraController != null) eraController.RequestSwitchTo2026(); }
        public void OnBtnSwitch2126() { PlayClick(); if (eraController != null) eraController.RequestSwitchTo2126(); }
        public void OnBtnReturnSpawn() { PlayClick(); if (localSettings != null) localSettings.ReturnToSpawn(); }

        public void OnBtnQualityHigh() { PlayClick(); if (localSettings != null) localSettings.SetQualityPreset(PerformanceController.PRESET_HIGH); }
        public void OnBtnQualityBalanced() { PlayClick(); if (localSettings != null) localSettings.SetQualityPreset(PerformanceController.PRESET_BALANCED); }
        public void OnBtnQualityPerf() { PlayClick(); if (localSettings != null) localSettings.SetQualityPreset(PerformanceController.PRESET_PERFORMANCE); }
        public void OnBtnToggleShadows() { PlayClick(); if (localSettings != null) localSettings.ToggleShadows(); }
        public void OnBtnToggleFog() { PlayClick(); if (localSettings != null) localSettings.ToggleFog(); }

        public void OnSliderMasterChanged()
        {
            if (_suppressSliderCallbacks || sliderMaster == null || localSettings == null) return;
            localSettings.SetMasterVolume(sliderMaster.value);
            RefreshAudioTexts();
        }
        public void OnSliderAmbientChanged()
        {
            if (_suppressSliderCallbacks || sliderAmbient == null || localSettings == null) return;
            localSettings.SetAmbientVolume(sliderAmbient.value);
            RefreshAudioTexts();
        }
        public void OnSliderSfxChanged()
        {
            if (_suppressSliderCallbacks || sliderSfx == null || localSettings == null) return;
            localSettings.SetSfxVolume(sliderSfx.value);
            RefreshAudioTexts();
        }
        public void OnSliderCinematicChanged()
        {
            if (_suppressSliderCallbacks || sliderCinematic == null || localSettings == null) return;
            localSettings.SetCinematicVolume(sliderCinematic.value);
            RefreshAudioTexts();
        }
        public void OnBtnTestAudioChime()
        {
            if (audioSettings != null) audioSettings.PlayEraChime();
        }

        public void OnBtnCycleComfort() { PlayClick(); if (localSettings != null) localSettings.CycleComfortPreference(); }
        public void OnBtnToggleGuide() { PlayClick(); if (localSettings != null) localSettings.ToggleInstructions(); }
        public void OnBtnToggleSeats() { PlayClick(); if (localSettings != null) localSettings.ToggleSeatInteraction(); }

        public void OnBtnTogglePhotoMode() { PlayClick(); if (localSettings != null) localSettings.TogglePhotoMode(); }
        public void OnBtnHideMenuForPhoto() { CloseMenu(); }

        public void OnBtnResetVendingDrinks()
        {
            PlayClick();
            if (itemRegistry != null) itemRegistry.RequestResetAllUnheldPublicItems();
            else if (vending2026 != null) vending2026.RequestResetAllDrinks();
            RefreshCurrentPage();
        }

        public void OnBtnLangZh() { PlayClick(); if (localSettings != null) localSettings.SetLanguage(LocalizationManager.LANG_ZH); }
        public void OnBtnLangJa() { PlayClick(); if (localSettings != null) localSettings.SetLanguage(LocalizationManager.LANG_JA); }
        public void OnBtnLangEn() { PlayClick(); if (localSettings != null) localSettings.SetLanguage(LocalizationManager.LANG_EN); }
        public void OnBtnResetDefaults() { PlayClick(); if (localSettings != null) localSettings.ResetToDefaults(); }

        public void OnBtnToggleFpsHud() { PlayClick(); if (localSettings != null) localSettings.ToggleFpsHud(); }
        public void OnBtnCycleWeather() { PlayClick(); if (envController != null) envController.CycleWeatherMode(); RefreshCurrentPage(); }
        public void OnBtnPlayMelody() { PlayClick(); if (trainController != null) trainController.PlayStationMelodyPreview(); }
        public void OnBtnCallNextTrain() { PlayClick(); if (eraController != null) eraController.RequestCallNextTrain(); }
        public void OnBtnGroupPhotoCountdown() { PlayClick(); if (eraController != null) eraController.RequestGroupPhotoCountdown(); }

        public void StartLocalGroupPhotoCountdown()
        {
            if (audioSettings != null) audioSettings.PlayUiClick();
            SendCustomEventDelayedSeconds(nameof(_PhotoTick2), 1.0f);
            SendCustomEventDelayedSeconds(nameof(_PhotoTick1), 2.0f);
            SendCustomEventDelayedSeconds(nameof(_PhotoShutter), 3.0f);
        }
        public void _PhotoTick2() { if (audioSettings != null) audioSettings.PlayUiClick(); }
        public void _PhotoTick1() { if (audioSettings != null) audioSettings.PlayUiClick(); }
        public void _PhotoShutter()
        {
            if (audioSettings != null && cameraShutterClip != null) audioSettings.PlayItemSfx(cameraShutterClip);
            else if (audioSettings != null) audioSettings.PlayEraChime();
        }

        private void PlayClick()
        {
            if (audioSettings != null) audioSettings.PlayUiClick();
        }

        // ---- 定时 FPS 刷新（仅每 0.5s 由 PerformanceController 触发；未采样前明确标注 UI 预览而非假帧率） ----
        public void RefreshFpsTelemetry()
        {
            if (perfController == null) return;
            bool hasLiveSample = perfController.currentFps > 0.1f;
            string fpsLine = hasLiveSample
                ? (perfController.currentFps.ToString("F0") + " FPS (" + perfController.currentFrameTimeMs.ToString("F1") + " ms)")
                : (loc != null ? loc.Tr("待运行采样 (-- FPS)", "計測待機 (-- FPS)", "Runtime Pending (-- FPS)") : "-- FPS");
            if (headerFpsText != null)
            {
                headerFpsText.gameObject.SetActive(perfController.showFpsHud);
                headerFpsText.text = fpsLine;
            }
            if (activeTab == TAB_PERF && perfReadoutText != null && loc != null)
            {
                string persistStr = (localSettings != null && localSettings.hasRestoredFromPersistence)
                    ? loc.Tr("已就绪 (PlayerData v1)", "同期済 (PlayerData v1)", "Ready (PlayerData v1)")
                    : loc.Tr("本地内存 (等待恢复)", "ローカル待機中", "Local Memory (Pending Restore)");
                perfReadoutText.text =
                    loc.Tr("实时帧率：", "リアルタイム FPS：", "Live FPS: ") + fpsLine + "\n\n" +
                    loc.Tr("当前画质配置：", "現在の画質設定：", "Active Quality: ") + perfController.GetPresetNameLocalized(loc) + "\n" +
                    loc.Tr("方向光阴影：", "ディレクショナル影：", "Sun Shadows: ") + OnOff(perfController.shadowsEnabled) + "\n" +
                    loc.Tr("大气雾效：", "大気フォグ：", "Atmospheric Fog: ") + OnOff(perfController.fogEnabled) + "\n\n" +
                    loc.Tr("个人设置持久化：", "個人設定の永続化：", "Persistence: ") + persistStr + "\n" +
                    loc.Tr("※ 所有画质与音频设置仅本地生效，绝不影响其他玩家。", "※ すべての設定はローカル専用で他プレイヤーに影響しません。", "* All graphics/audio settings are strictly local.");
            }
        }

        // ---- 完整三语全页面刷新 ----
        public void RefreshCurrentPage()
        {
            if (loc == null) return;

            // 顶部栏与手腕胶囊
            if (vrWristToggleText != null) vrWristToggleText.text = loc.Tr("菜单", "メニュー", "MENU");
            if (headerTitleText != null) headerTitleText.text = loc.Tr("高圆寺站 · 个人菜单", "高円寺駅・個人メニュー", "Koenji Station · Personal Menu");
            if (headerCloseText != null) headerCloseText.text = loc.Tr("关闭 [M]", "閉じる [M]", "Close [M]");

            int curEra = eraController != null ? eraController.GetDisplayedEra() : 2026;
            if (headerEraPillText != null)
            {
                headerEraPillText.text = (curEra == 2026)
                    ? loc.Tr("2026 现代", "2026 現代", "2026 Modern")
                    : loc.Tr("2126 废墟", "2126 廃墟", "2126 Ruins");
            }

            // 侧边 10 标签三语刷新
            if (tabButtonLabels != null && tabButtonLabels.Length >= 10)
            {
                SetTxt(tabButtonLabels[0], loc.Tr("探索", "探索", "Explore"));
                SetTxt(tabButtonLabels[1], loc.Tr("环境 · 天气", "環境・天気", "Weather"));
                SetTxt(tabButtonLabels[2], loc.Tr("画质", "画質", "Graphics"));
                SetTxt(tabButtonLabels[3], loc.Tr("声音", "音声", "Audio"));
                SetTxt(tabButtonLabels[4], loc.Tr("舒适度", "快適性", "Comfort"));
                SetTxt(tabButtonLabels[5], loc.Tr("摄影", "写真", "Photo"));
                SetTxt(tabButtonLabels[6], loc.Tr("百年记忆", "百年記憶", "Memories"));
                SetTxt(tabButtonLabels[7], loc.Tr("多人", "マルチ", "Multiplayer"));
                SetTxt(tabButtonLabels[8], loc.Tr("系统", "システム", "System"));
                SetTxt(tabButtonLabels[9], loc.Tr("性能", "性能", "Performance"));
            }

            // Tab 0: Explore
            SetTxt(exploreTitleText, loc.Tr("探索与时代切换", "探索・時代切替", "Explore & Era Control"));
            if (exploreStatusText != null && eraController != null)
            {
                float cd = eraController.GetRemainingCooldownSeconds();
                string eraLabel = (curEra == 2026) ? loc.Tr("2026 年（现代高圆寺站）", "2026年（現代・高円寺駅）", "2026 (Modern Koenji Station)")
                                                   : loc.Tr("2126 年（百年废墟与植被）", "2126年（廃墟と自然侵食）", "2126 (Overgrown Ruins)");
                string cdStr = cd > 0.05f
                    ? loc.Tr("公共冷却剩余：" + Mathf.CeilToInt(cd) + " 秒", "クールダウン残り：" + Mathf.CeilToInt(cd) + " 秒", "Shared Cooldown: " + Mathf.CeilToInt(cd) + "s")
                    : loc.Tr("状态：可发起公共时代切换", "状態：時代切替可能", "Status: Ready for Shared Era Switch");
                exploreStatusText.text = loc.Tr("当前时代：", "現在の時代：", "Current Era: ") + eraLabel + "\n" + cdStr;
            }
            SetTxt(exploreBtn2026Text, loc.Tr("切换至 2026（多人同步）", "2026年へ切替（全員同期）", "Switch to 2026 (Synced)"));
            SetTxt(exploreBtn2126Text, loc.Tr("切换至 2126（多人同步）", "2126年へ切替（全員同期）", "Switch to 2126 (Synced)"));
            SetTxt(exploreBtnSpawnText, loc.Tr("返回出生点（仅自己）", "初期地点へ戻る（ローカル）", "Return to Spawn (Local)"));
            SetTxt(exploreStoryLockedText, loc.Tr("原版 14.65 秒电影式日食时空穿越演出已实装（可在舒适度页切换柔和模式）", "14.65秒シネマティック日食演出 実装済（快適性タブで短縮可）", "14.65s Cinematic Eclipse Transit Active (Toggle Gentle in Comfort)"));

            // Tab 1: Environment (Live)
            SetTxt(envTitleText, loc.Tr("环境天气、动态列车与生态（本地实时生效）", "天気・列車・環境演出（ローカル即時反映）", "Weather, Dynamic Train & Atmosphere (Local)"));
            string curWeather = envController != null ? envController.GetWeatherLabelLocalized(loc) : "Clear";
            SetTxt(envWeatherBtnText, loc.Tr("切换本地天气：", "天気切替：", "Weather: ") + curWeather);
            SetTxt(envMelodyBtnText, loc.Tr("试听高圆寺发车旋律", "高円寺 発車メロディ試聴", "Preview Station Melody"));
            SetTxt(envCallTrainBtnText, loc.Tr("呼叫下班中央线（全员同步）", "次の電車を呼ぶ（全員同期）", "Call Next Train (Synced)"));
            SetTxt(envReservedDescText, loc.Tr(
                "当前天气：" + curWeather + "\n\n• 动态中央线 E233 快速列车按服务器时间多人同步进站、停靠开关门并播放发车旋律\n• 支持晴朗黄昏 / 东京细雨 / 晨雾微光 / 暮色夜景 4 种本地大气与雨丝/飘尘/落叶粒子\n• 2126 水潭及雨天地面支持反射、雨滴波纹与游鱼剪影",
                "現在の天気：" + curWeather + "\n\n• 中央線快速がサーバー時刻で全員同期発着・ドア開閉・発車メロディ再生\n• 夕暮れ / 東京の雨 / 朝霧 / 夜更けの4種ローカル天気と粒子演出\n• 2126水たまり反射・波紋・植生風揺れ実装済",
                "Active Weather: " + curWeather + "\n\n• Chūō Rapid train syncs across all players: approach, stop, sliding doors & melody\n• 4 local weather moods (Dusk / Rain / Mist / Night) + dust, rain & leaf particles\n• Reflective 2126 puddles with rain ripples, fish & wind-swaying foliage"));

            // Tab 2: Graphics
            SetTxt(gfxTitleText, loc.Tr("本地画质设置（不影响其他玩家）", "ローカル画質設定（他プレイヤー影響なし）", "Local Graphics (Does Not Affect Others)"));
            if (gfxCurrentText != null && perfController != null)
            {
                gfxCurrentText.text = loc.Tr("当前配置：", "現在のプリセット：", "Active Profile: ") + perfController.GetPresetNameLocalized(loc);
            }
            SetTxt(gfxBtnHighText, loc.Tr("高画质（软阴影 + 雾效）", "高画質（ソフト影＋霧）", "High (Soft Shadows + Fog)"));
            SetTxt(gfxBtnBalancedText, loc.Tr("均衡（硬阴影 + 雾效）", "バランス（ハード影＋霧）", "Balanced (Hard Shadows + Fog)"));
            SetTxt(gfxBtnPerfText, loc.Tr("性能（关闭阴影与雾效）", "パフォーマンス（影・霧オフ）", "Performance (No Shadows / Fog)"));
            if (perfController != null)
            {
                SetTxt(gfxBtnShadowsText, loc.Tr("主方向光阴影：", "メイン太陽影：", "Sun Shadows: ") + OnOff(perfController.shadowsEnabled));
                SetTxt(gfxBtnFogText, loc.Tr("站台大气雾效：", "大気フォグ：", "Atmospheric Fog: ") + OnOff(perfController.fogEnabled));
            }
            SetTxt(gfxReservedNoteText, loc.Tr(
                "注：电影级扩展 / 反射 / 水体 / 植被密度 / 粒子 / 后期将在 WP-06O 与 WP-08 接入，不修改 VRChat 客户端全局设置。",
                "注：シネマティック拡張・反射・水面・植生・パーティクル・ポスト処理は WP-06O / WP-08 で実装予定です。",
                "Note: Cinematic extras, Reflections, Water, Foliage LOD, Particles & Post-FX arrive in WP-06O / WP-08."));

            // Tab 3: Audio
            SetTxt(audioTitleText, loc.Tr("本地声音设置（主音量 × 分类音量）", "ローカル音声設定（マスター × カテゴリ）", "Local Audio (Master × Category)"));
            SyncSlidersFromAudio();
            RefreshAudioTexts();
            SetTxt(audioTestBtnText, loc.Tr("试听提示音（验证当前音量）", "チャイム試聴（音量確認）", "Test Station Chime"));
            SetTxt(audioReservedNoteText, loc.Tr(
                "背景音乐 / 列车声 / 车站广播 / 脚步声分类接口已预留（WP-07C 实装音源后自动生效）；绝不调节他人语音。",
                "BGM・列車・駅放送・足音のカテゴリは WP-07C で音源実装後に有効化されます（他プレイヤーのボイスは変更しません）。",
                "BGM, Train, Broadcast & Footstep channels are reserved for WP-07C (VRChat player voices are never modified)."));

            // Tab 4: Comfort
            SetTxt(comfortTitleText, loc.Tr("VR 舒适度与本地交互偏好", "VR 快適性・ローカル操作設定", "VR Comfort & Local Preferences"));
            if (localSettings != null)
            {
                string comfVal = (localSettings.comfortPreference == 0)
                    ? loc.Tr("标准", "標準", "Standard")
                    : loc.Tr("柔和（低刺激）", "ソフト（快適優先）", "Gentle (High Comfort)");
                SetTxt(comfortModeBtnText, loc.Tr("转场舒适度偏好：", "転移演出の強度：", "Transition Comfort: ") + comfVal);
                SetTxt(comfortGuideBtnText, loc.Tr("显示站台操作说明板：", "操作ガイド表示：", "Station Guide Board: ") + OnOff(localSettings.showInstructions));
                SetTxt(comfortSeatBtnText, loc.Tr("本地座椅互动：", "ローカル座席インタラクト：", "Local Seat Interaction: ") + OnOff(localSettings.seatInteractionEnabled));
            }
            SetTxt(comfortNoteText, loc.Tr(
                "• VR 模式下绝不强制旋转视角、不震动摄像机、不强制眼高。\n• 关闭「本地座椅互动」仅对你生效，不会打断或禁用其他玩家正在使用的座椅。",
                "• VR モードでは視点の強制回転・画面揺れ・目線固定を行いません。\n• 「ローカル座席」をオフにしても他プレイヤーの座席利用には影響しません。",
                "• Never forces VR head rotation, camera shake, or eye height.\n• Disabling Local Seat Interaction only affects you, never other seated players."));

            // Tab 5: Photo
            SetTxt(photoTitleText, loc.Tr("摄影与休闲模式（仅本地）", "写真・リラックスモード（ローカル）", "Photo & Leisure Mode (Local Only)"));
            if (localSettings != null)
            {
                SetTxt(photoModeBtnText, loc.Tr("摄影模式（隐藏提示）：", "写真モード（案内非表示）：", "Photo Mode (Hide Hints): ") + OnOff(localSettings.photoModeEnabled));
            }
            SetTxt(photoHideMenuBtnText, loc.Tr("立即隐藏个人菜单（按 M / 腕钮恢复）", "個人メニューを隠す（M / 手首で再表示）", "Hide Personal Menu (Press M / Wrist to Reopen)"));
            SetTxt(photoCountdownBtnText, loc.Tr("多人合影 3-2-1 倒计时快门音（全员同步）", "集合写真 3-2-1 カウントダウン（全員同期）", "Synced 3-2-1 Group Photo Chime"));
            SetTxt(photoSpotsText, loc.Tr(
                "推荐自然合影机位（请搭配 VRChat 原生相机）：\n1. [2026-A] 出生点站牌：(-2.36, 10.26) 望向高圆寺站牌与黄昏站台\n2. [2026-B] 北段长轴：(-1.80, 24.00) 拍摄雨棚纵深与晚霞\n3. [2126-A] 百年废墟对比：(-2.36, 10.26) 歪斜站牌与藤蔓车厢\n4. [2126-B] 北段林荫座椅：(-1.85, 24.50) 可坐姿合影",
                "おすすめ撮影スポット（VRChat 標準カメラ推奨）：\n1. [2026-A] 駅名標前：(-2.36, 10.26) 夕暮れのホームと高円寺看板\n2. [2026-B] 北側ホーム：(-1.80, 24.00) 屋根の奥行きと夕景\n3. [2126-A] 廃墟対比：(-2.36, 10.26) 傾いた看板と蔦の車両\n4. [2126-B] 木漏れ日ベンチ：(-1.85, 24.50) 座り撮影に最適",
                "Recommended Photo Spots (Use Native VRChat Camera):\n1. [2026-A] Spawn Sign: (-2.36, 10.26) Koenji sign & dusk platform\n2. [2026-B] North Vista: (-1.80, 24.00) Canopy perspective & sunset\n3. [2126-A] Century Contrast: (-2.36, 10.26) Tilted sign & vine train\n4. [2126-B] Shaded Bench: (-1.85, 24.50) Natural seated group shot"));

            // Tab 6: Archive (Live 5 Century Memories)
            SetTxt(archiveTitleText, loc.Tr("百年记忆与跨时代轻度解谜（PlayerData 持久化）", "百年の記憶・謎解きアーカイブ（自動保存）", "Century Memories & Cross-Era Mystery (Saved)"));
            SetTxt(archiveReservedDescText, memoryArchive != null ? memoryArchive.BuildArchiveText(loc) : loc.Tr("百年记忆系统加载中…", "読込中…", "Loading Archive…"));

            // Tab 7: Multiplayer
            SetTxt(multiTitleText, loc.Tr("多人共享状态、公共物品与设施", "マルチプレイ共有・公共アイテム設備", "Multiplayer State, Public Items & Facilities"));
            if (multiStatusText != null && eraController != null)
            {
                VRCPlayerApi owner = Networking.GetOwner(eraController.gameObject);
                string ownerName = (owner != null && owner.IsValid()) ? owner.displayName : "Local";
                int activeDrinks = (itemRegistry != null) ? itemRegistry.GetActiveDrinkCount() : (vending2026 != null ? vending2026.GetActiveDrinkCount() : 0);
                int totalDisp = (itemRegistry != null) ? itemRegistry.GetTotalDispensedCount() : (vending2026 != null ? vending2026.syncedDispenseCount : 0);
                int totalRec = (itemRegistry != null) ? itemRegistry.GetTotalRecycledCount() : (vending2026 != null ? vending2026.syncedRecycledCount : 0);
                int propCount = (itemRegistry != null) ? itemRegistry.GetStandaloneItemCount() : 0;

                multiStatusText.text =
                    loc.Tr("时代控制器所有者：", "時代コントローラ所有者：", "Era Owner: ") + ownerName +
                    loc.Tr(" | Manual 序列 #", " | Manual 連番 #", " | Manual Seq #") + eraController.syncedSequenceId + "\n" +
                    loc.Tr("2026 售货机池(上限4)：在场 ", "2026 自販機プール(上限4)：生成中 ", "2026 Vending Pool (Cap 4): Active ") + activeDrinks +
                    loc.Tr(" | 累计出货 ", " | 出荷 ", " | Dispensed ") + totalDisp +
                    loc.Tr(" | 回收箱已收 ", " | 回収済 ", " | Recycled ") + totalRec + "\n" +
                    loc.Tr("站台公共道具：", "ホーム公共アイテム：", "Station Props: ") + propCount +
                    loc.Tr(" 件（车票/IC卡/报纸/旧照片/跨时代手电筒）", " 点（切符/ICカード/新聞/古写真/懐中電灯）", " (Ticket/IC Card/Paper/Photo/Flashlight)");
            }
            SetTxt(multiResetDrinksBtnText, loc.Tr("重置所有无人持有的公共物品与饮品", "未所持の公共アイテム・飲料をリセット", "Reset All Unheld Public Items & Drinks"));
            SetTxt(multiNoteText, loc.Tr(
                "物品操作：点击/抓取拾取，左键/扳机使用（开罐饮用/翻面/展开报纸/开关手电筒）。\n空罐可投入售货机旁回收箱；交通卡与车票可贴近立柱读卡器。重置不会抢夺他人手中物品。",
                "操作：クリック/グリップで拾い、トリガーで使用（開栓飲用・反転・新聞展開・ライト点灯）。\n空き缶は回収箱へ、ICカード/切符は柱リーダー機へ。所持中のアイテムは強制没収しません。",
                "Item Controls: Click/Grip to pick up, Trigger/Click to use (open/drink, flip, unfold, flashlight).\nDrop empty drinks in the recycle bin; tap IC card/ticket on pillar reader. Held items are protected."));

            // Tab 8: System
            SetTxt(systemTitleText, loc.Tr("系统、语言与关于", "システム・言語・クレジット", "System, Language & About"));
            SetTxt(sysLangZhText, "简体中文" + (loc.currentLanguage == 0 ? " ✓" : ""));
            SetTxt(sysLangJaText, "日本語" + (loc.currentLanguage == 1 ? " ✓" : ""));
            SetTxt(sysLangEnText, "English" + (loc.currentLanguage == 2 ? " ✓" : ""));
            SetTxt(sysResetDefaultsText, loc.Tr("恢复默认设置（不清除未来游戏存档）", "設定を初期化（将来の進行データは保持）", "Reset Settings to Defaults (Keeps Save Progress)"));
            SetTxt(sysHelpCreditsText, loc.Tr(
                "版本：Tokyo Platform XR · UNITY-XR-V3\n操作：桌面 [M] / PCVR 左手腕 / 公共终端；拾取道具后按左键或扳机使用；支持 10 枚百年记忆与多人同步列车/合影倒计时。\n原作致谢：norio / tokyo-platform (MIT) 及本项目原创 CC0 音频与道具。",
                "バージョン：Tokyo Platform XR・UNITY-XR-V3\n操作：デスクトップ [M] / PCVR 左手首 / 案内端末；10の百年記憶・全員同期列車・集合写真タイマー対応。\n原作クレジット：norio / tokyo-platform (MIT) およびオリジナル CC0 素材。",
                "Version: Tokyo Platform XR · UNITY-XR-V3\nControls: Desktop [M] / PCVR Wrist / Terminal; 10 Century Memories, zero-drift synced train & group photo timer.\nCredits: Based on norio/tokyo-platform (MIT) & original CC0 audio/props."));

            // Tab 9: Performance
            SetTxt(perfTitleText, loc.Tr("性能监控与持久化状态", "パフォーマンス・永続化状態", "Performance & Persistence"));
            if (perfController != null)
            {
                SetTxt(perfFpsToggleText, loc.Tr("顶栏显示实时 FPS：", "ヘッダー FPS 表示：", "Header FPS Readout: ") + OnOff(perfController.showFpsHud));
            }
            RefreshFpsTelemetry();
        }

        private void SyncSlidersFromAudio()
        {
            if (audioSettings == null) return;
            _suppressSliderCallbacks = true;
            if (sliderMaster != null) sliderMaster.value = audioSettings.masterVolume;
            if (sliderAmbient != null) sliderAmbient.value = audioSettings.ambientVolume;
            if (sliderSfx != null) sliderSfx.value = audioSettings.sfxVolume;
            if (sliderCinematic != null) sliderCinematic.value = audioSettings.cinematicVolume;
            _suppressSliderCallbacks = false;
        }

        private void RefreshAudioTexts()
        {
            if (audioSettings == null || loc == null) return;
            SetTxt(audioMasterLabel, loc.Tr("游戏总音量：", "マスター音量：", "Master Volume: ") + Mathf.RoundToInt(audioSettings.masterVolume * 100f) + "%");
            SetTxt(audioAmbientLabel, loc.Tr("站台环境音：", "環境音：", "Ambient Breeze: ") + Mathf.RoundToInt(audioSettings.ambientVolume * 100f) + "%");
            SetTxt(audioSfxLabel, loc.Tr("交互与设施音效：", "UI・設備効果音：", "UI & Facility SFX: ") + Mathf.RoundToInt(audioSettings.sfxVolume * 100f) + "%");
            SetTxt(audioCinematicLabel, loc.Tr("时空穿越提示音：", "時空演出サウンド：", "Era Chime / Cinematic: ") + Mathf.RoundToInt(audioSettings.cinematicVolume * 100f) + "%");
        }

        private string OnOff(bool v)
        {
            if (loc == null) return v ? "ON" : "OFF";
            return v ? loc.Tr("开", "オン", "ON") : loc.Tr("关", "オフ", "OFF");
        }

        private void SetTxt(Text t, string s)
        {
            if (t != null) t.text = s;
        }
    }
}
