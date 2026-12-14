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

        public void OnBtnQualityHigh() { PlayClick(); if (localSettings != null) localSettings.SetQualityPreset(PerformanceController.PRESET_CINEMATIC); }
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
                : (loc != null ? loc.Tr("实时帧率", "リアルタイム FPS", "Live FPS") : "-- FPS");
            if (headerFpsText != null)
            {
                headerFpsText.gameObject.SetActive(perfController.showFpsHud);
                headerFpsText.text = fpsLine;
            }
            if (activeTab == TAB_PERF && perfReadoutText != null && loc != null)
            {
                string persistStr = (localSettings != null && localSettings.hasRestoredFromPersistence)
                    ? loc.Tr("已保存", "保存済み", "Saved")
                    : loc.Tr("正在载入", "読込中", "Loading");
                perfReadoutText.text =
                    loc.Tr("实时帧率：", "リアルタイム FPS：", "Live FPS: ") + fpsLine + "\n\n" +
                    loc.Tr("当前画质配置：", "現在の画質設定：", "Active Quality: ") + perfController.GetPresetNameLocalized(loc) + "\n" +
                    loc.Tr("方向光阴影：", "ディレクショナル影：", "Sun Shadows: ") + OnOff(perfController.shadowsEnabled) + "\n" +
                    loc.Tr("大气雾效：", "大気フォグ：", "Atmospheric Fog: ") + OnOff(perfController.fogEnabled) + "\n\n" +
                    loc.Tr("个人设置存档：", "個人設定の保存：", "Settings storage: ") + persistStr + "\n" +
                    loc.Tr("※ 画质与音频设置仅影响当前玩家，不会改变其他玩家的体验。", "※ 画質・音声設定は自分のみに適用され、他プレイヤーには影響しません。", "* Graphics/audio settings affect only you and never other players.");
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
                int mc = memoryArchive != null ? memoryArchive.GetUnlockedCount() : 0;
                string goal = mc >= 10
                    ? loc.Tr("十枚残响已集齐 · 去 2126 北端潮汐邮局：按车票 → 左键潮声/右键列车 → 放纸船 → 重逢合照 → 归档", "十の残響が揃いました · 2126北端「潮汐郵便局」へ：切符 → 左=波音/右=電車 → 紙の船 → 再会写真 → アーカイブ", "All 10 Echoes gathered · go to 2126 north-end Tide Post: ticket → left Sea / right Train → paper boat → reunion photo → archive")
                    : mc == 0
                        ? loc.Tr("先看站台导览板，再沿站台寻找第一枚百年记忆（[M] 查看操作）", "まず案内板を見て、ホームで最初の百年記憶を探す（[M] 操作説明）", "Read the station guide board, then find your first century memory along the platform ([M] controls)")
                        : loc.Tr("继续寻找剩余 " + (10 - mc) + " 枚百年记忆 · 图鉴页有线索", "残り " + (10 - mc) + " の記憶を探す · 図鑑タブにヒント", "Find the remaining " + (10 - mc) + " century memories · see Guide tab for hints");
                exploreStatusText.text = loc.Tr("当前时代：", "現在の時代：", "Current Era: ") + eraLabel + "\n" + cdStr + "\n" + loc.Tr("旅程目标：", "旅の目標：", "Journey Goal: ") + goal + "  (" + mc + "/10)";
            }
            SetTxt(exploreBtn2026Text, loc.Tr("切换至 2026（多人同步）", "2026年へ切替（全員同期）", "Switch to 2026 (Synced)"));
            SetTxt(exploreBtn2126Text, loc.Tr("切换至 2126（多人同步）", "2126年へ切替（全員同期）", "Switch to 2126 (Synced)"));
            SetTxt(exploreBtnSpawnText, loc.Tr("返回出生点（仅自己）", "初期地点へ戻る（ローカル）", "Return to Spawn (Local)"));
            SetTxt(exploreStoryLockedText, loc.Tr(
                "原版 14.65 秒电影式日食演出已实装（舒适度页可切柔和模式）。多人：任何旅人可发起公共穿越（18 秒冷却，房主仲裁）；晚加入者自动同步当前时代与列车；房主离开时自动移交并续接进行中的穿越；个人记忆/回信/画质/声音设置仅本地保存。十枚残响集齐后，到 2126 北端潮汐邮局：按车票读信 → 左侧波音或右侧列车 → 放纸船 → 重逢时按合照 → 归档；个人回信只写入自己的 PlayerData。",
                "14.65秒シネマティック日食演出 実装済（快適性タブで短縮可）。マルチ：誰でも公共時代移動を申請可（18秒クールダウン、オーナーが調停）。途中参加は時代・列車を自動同期。オーナー退出時は自動移譲し進行中の移動を継続。記憶・返信・画質・音量設定は個人保存。十の残響が揃ったら2126北端「潮汐郵便局」へ：切符 → 左=波音/右=電車 → 紙の船 → 再会写真 → アーカイブ。個人の返信は自分のPlayerDataのみに保存。",
                "14.65s Cinematic Eclipse Transit active (Gentle mode in Comfort). Multiplayer: any traveller may request a public era switch (18s cooldown, owner-arbitrated); late joiners auto-sync era & train; if the owner leaves, ownership transfers and an in-progress transit continues; memories, replies, graphics and audio stay local to each player. After 10 echoes, visit the 2126 north-end Tide Post: ticket → left Sea / right Train → paper boat → reunion photo → archive. Your reply is saved only to your own PlayerData."));

            // Tab 1: Environment (Live)
            SetTxt(envTitleText, loc.Tr("环境天气、动态列车与生态", "天気・列車・環境演出", "Weather, Dynamic Train & Atmosphere"));
            string curWeather = envController != null ? envController.GetWeatherLabelLocalized(loc) : "Clear";
            SetTxt(envWeatherBtnText, loc.Tr("切换本地天气：", "天気切替：", "Weather: ") + curWeather);
            SetTxt(envMelodyBtnText, loc.Tr("试听高圆寺发车旋律", "高円寺 発車メロディ試聴", "Preview Station Melody"));
            SetTxt(envCallTrainBtnText, loc.Tr("呼叫下班中央线（全员同步）", "次の電車を呼ぶ（全員同期）", "Call Next Train (Synced)"));
            SetTxt(envReservedDescText, loc.Tr(
                "当前天气：" + curWeather + "\n\n• 动态中央线 E233 快速列车按服务器时间多人同步进站、停靠开关门并播放发车旋律\n• 支持晴朗黄昏 / 东京细雨 / 晨雾微光 / 暮色夜景 4 种本地大气与雨丝/飘尘/落叶粒子\n• 2126 水潭及雨天地面支持反射、雨滴波纹与游鱼剪影",
                "現在の天気：" + curWeather + "\n\n• 中央線快速がサーバー時刻で全員同期発着・ドア開閉・発車メロディ再生\n• 夕暮れ / 東京の雨 / 朝霧 / 夜更けの4種ローカル天気と粒子演出\n• 2126水たまり反射・波紋・植生風揺れ実装済",
                "Active Weather: " + curWeather + "\n\n• Chūō Rapid train syncs across all players: approach, stop, sliding doors & melody\n• 4 local weather moods (Dusk / Rain / Mist / Night) + dust, rain & leaf particles\n• Reflective 2126 puddles with rain ripples, fish & wind-swaying foliage"));

            // Tab 2: Graphics
            SetTxt(gfxTitleText, loc.Tr("画质与电影摄影", "画質とシネマティック演出", "Graphics & Cinematic Look"));
            if (gfxCurrentText != null && perfController != null)
            {
                gfxCurrentText.text = loc.Tr("当前配置：", "現在のプリセット：", "Active Profile: ") + perfController.GetPresetNameLocalized(loc);
            }
            SetTxt(gfxBtnHighText, loc.Tr("电影级（全特效）", "シネマティック（全効果）", "Cinematic (Full Effects)"));
            SetTxt(gfxBtnBalancedText, loc.Tr("均衡（硬阴影 · 轻雾）", "バランス（ハード影＋軽霧）", "Balanced (Hard Shadows + Light Fog)"));
            SetTxt(gfxBtnPerfText, loc.Tr("性能（无阴影 · 无雾）", "パフォーマンス（影・霧なし）", "Performance (No Shadows / Fog)"));
            if (perfController != null)
            {
                SetTxt(gfxBtnShadowsText, loc.Tr("主方向光阴影：", "メイン太陽影：", "Sun Shadows: ") + OnOff(perfController.shadowsEnabled));
                SetTxt(gfxBtnFogText, loc.Tr("站台大气雾效：", "大気フォグ：", "Atmospheric Fog: ") + OnOff(perfController.fogEnabled));
            }
            SetTxt(gfxReservedNoteText, loc.Tr(
                "电影级：全特效水面反射与焦散、体积光、日食吸积盘/引力透镜与细腻高光质感。\n均衡/性能会降低阴影、雾效与水面特效密度；所有画质设置仅影响当前玩家。",
                "シネマティック：水面反射・コースティクス・光芒・日食降着円盤/重力レンズ・上質なハイライトを最大限に。\nバランス/パフォーマンスでは影・霧・水面効果を軽減します。設定は自分のみに適用されます。",
                "Cinematic: full water reflection/caustics, volumetric beams, eclipse accretion disk/lensing and refined highlights.\nBalanced/Performance reduce shadows, fog and water effects. All graphics settings are local to you."));

            // Tab 3: Audio
            SetTxt(audioTitleText, loc.Tr("声音设置（主音量 × 分类音量）", "音声設定（マスター × カテゴリ）", "Audio (Master × Category)"));
            SyncSlidersFromAudio();
            RefreshAudioTexts();
            SetTxt(audioTestBtnText, loc.Tr("试听提示音（验证当前音量）", "チャイム試聴（音量確認）", "Test Station Chime"));
            SetTxt(audioReservedNoteText, loc.Tr(
                "车站广播、列车、环境、四种脚步与道具音效均为空间音频；个人音量设置不会改变其他玩家的语音。",
                "駅放送・列車・環境音・4種の足音・アイテム音は空間オーディオです。個人音量は他プレイヤーのボイスに影響しません。",
                "Station PA, train, ambience, four surface footsteps and props are spatial audio. Personal volumes never alter other players' voices."));

            // Tab 4: Comfort
            SetTxt(comfortTitleText, loc.Tr("舒适度与个人交互", "快適性と個人操作", "Comfort & Personal Interaction"));
            if (localSettings != null)
            {
                string comfVal = (localSettings.comfortPreference == 0)
                    ? loc.Tr("标准", "標準", "Standard")
                    : loc.Tr("柔和（低刺激）", "ソフト（快適優先）", "Gentle (High Comfort)");
                SetTxt(comfortModeBtnText, loc.Tr("转场舒适度偏好：", "転移演出の強度：", "Transition Comfort: ") + comfVal);
                SetTxt(comfortGuideBtnText, loc.Tr("显示站台导览板：", "操作ガイド表示：", "Station Guide Board: ") + OnOff(localSettings.showInstructions));
                SetTxt(comfortSeatBtnText, loc.Tr("本地座椅互动：", "ローカル座席インタラクト：", "Local Seat Interaction: ") + OnOff(localSettings.seatInteractionEnabled));
            }
            SetTxt(comfortNoteText, loc.Tr(
                "• VR 模式下绝不强制旋转视角、不震动摄像机、不强制眼高。\n• 关闭「本地座椅互动」仅对你生效，不会打断或禁用其他玩家正在使用的座椅。",
                "• VR モードでは視点の強制回転・画面揺れ・目線固定を行いません。\n• 「ローカル座席」をオフにしても他プレイヤーの座席利用には影響しません。",
                "• Never forces VR head rotation, camera shake, or eye height.\n• Disabling Local Seat Interaction only affects you, never other seated players."));

            // Tab 5: Photo
            SetTxt(photoTitleText, loc.Tr("摄影与休闲模式", "写真・リラックスモード", "Photo & Leisure Mode"));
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
                    loc.Tr("站长 / Host：", "駅長 / Host：", "Host: ") + ownerName +
                    loc.Tr("  ·  纪念票券序列 #", "  ·  記念切符シリーズ #", "  ·  Commemorative Ticket Series #") + eraController.syncedSequenceId + "\n" +
                    loc.Tr("2026 售货机：场内 ", "2026 自販機：場内 ", "2026 Vending: Active ") + activeDrinks +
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
                "《百年の残響 — Echoes of a Century》／《百年残响》· Pasukalu 原创企划\n三日月澪（2026 站务员）与アオイ（2126 拾响者）被十枚残响连接；在 2126 北端启封时间胶囊，再去「残響の輪・潮汐郵便局」聆听百年回响：按车票读信 → 选潮声/列车 → 放纸船 → 重逢合照 → 归档。高円寺是这段百年叙事的起点。\n首次游玩：看导览板 → [M] / 腕部胶囊 / 终端开菜单 → 收集 10 枚残响 → 2126 时间胶囊 → 潮汐邮局。\n操作：桌面 WASD + 鼠标 / [M]；PCVR 左摇杆移动 + 右摇杆转向；左键/扳机互动。\n原作尊敬与授权：norio / tokyo-platform (MIT)；原创故事、角色插画、音乐、Logo、UI 与 CC0 素材为 Pasukalu 制作（AI 辅助美术按发布要求标注）。",
                "《百年の残響 — Echoes of a Century》· Pasukalu オリジナル企画\n三日月澪（2026年 駅務員）とアオイ（2126年 残響拾い）を結ぶ十の残響。2126北端でタイムカプセルを開け、「残響の輪・潮汐郵便局」で百年越しの手紙を聴こう：切符 → 波音/電車 → 紙の船 → 再会写真 → アーカイブ。高円寺は百年叙事の始まりの駅。\n初回：案内板 → [M] / 手首カプセル / 端末でメニュー → 残響を10枚集める → 2126タイムカプセル → 潮汐郵便局。\n操作：デスクトップ WASD + マウス / [M]；PCVR 左スティック移動・右スティック旋回；左クリック/トリガーで操作。\n原作への敬意とライセンス：norio / tokyo-platform (MIT)。物語・キャラクター・音楽・ロゴ・UI・CC0素材は Pasukalu 制作（AI 補助美術は公開時表記）。",
                "《百年の残響 — Echoes of a Century》· A Pasukalu Original\nTen Echoes connect Mio Mikazuki (2026 station attendant) and Aoi (2126 echo-gatherer). Open the Time Capsule at 2126's north end, then hear the century's last letter at the Tide Post: ticket → Sea/Train → paper boat → reunion photo → archive. Kōenji is where this century-spanning story begins.\nFirst visit: read the guide board → open the menu via [M] / wrist pill / terminal → gather 10 Echoes → Time Capsule in 2126 → Tide Post.\nControls: Desktop WASD + mouse / [M]; PCVR left stick move + right stick turn; click/trigger to interact.\nRespect & license: norio/tokyo-platform (MIT). Original story, characters, music, logo, UI and CC0 assets by Pasukalu (AI-assisted art disclosed at release)."));

            // Tab 9: Performance
            SetTxt(perfTitleText, loc.Tr("性能与个人设置状态", "パフォーマンスと設定状態", "Performance & Settings"));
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
