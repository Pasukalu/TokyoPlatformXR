using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// WP-06UI 升级版车站公共信息终端控制器：
    /// - 专注公共共享时代、同步状态与作为个人便携菜单的固定备用入口。
    /// - 真实三语切换：同时切换高清铭牌材质（简体中文 / 日本語 / English）与动态状态文本，
    ///   不再只是切换单个状态标签。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class StationTerminalController : UdonSharpBehaviour
    {
        public TokyoEraController eraController;
        public LocalSettingsController localSettings;
        public LocalizationManager loc;

        [Header("Dynamic Status Display")]
        public Text statusEraText;
        public Text statusSyncText;
        public Text statusLocalText;

        [Header("Trilingual Plaque Renderers & Materials (0=ZH, 1=JA, 2=EN)")]
        public Renderer mainPlaqueRenderer;
        public Material[] mainPlaqueMats;
        public Renderer guideBoardRenderer;
        public Material[] guideBoardMats;

        [Header("Era Indicator Lamp Materials")]
        public Renderer lamp2026Renderer;
        public Renderer lamp2126Renderer;
        public Material lampOn2026Mat;
        public Material lampOn2126Mat;
        public Material lampOffMat;

        private float _nextRefreshTime = 0f;
        private int _appliedPlaqueLang = -1;

        void Start()
        {
            RefreshDisplay();
        }

        void Update()
        {
            if (Time.time < _nextRefreshTime) return;
            _nextRefreshTime = Time.time + 0.5f;
            RefreshDisplay();
        }

        public void RefreshDisplay()
        {
            if (eraController == null) return;

            int lang = loc != null ? loc.currentLanguage : (localSettings != null ? localSettings.languageIndex : 0);
            if (lang < 0 || lang > 2) lang = 0;

            // 真实切换三语高清主铭牌与操作说明板贴图
            if (_appliedPlaqueLang != lang)
            {
                if (mainPlaqueRenderer != null && mainPlaqueMats != null && lang < mainPlaqueMats.Length && mainPlaqueMats[lang] != null)
                    mainPlaqueRenderer.sharedMaterial = mainPlaqueMats[lang];
                if (guideBoardRenderer != null && guideBoardMats != null && lang < guideBoardMats.Length && guideBoardMats[lang] != null)
                    guideBoardRenderer.sharedMaterial = guideBoardMats[lang];
                _appliedPlaqueLang = lang;
            }

            int era = eraController.GetDisplayedEra();
            bool is2026 = (era == TokyoEraController.ERA_2026);
            bool transitioning = (eraController.syncedTransitionState == TokyoEraController.STATE_TRANSITIONING);
            float cd = eraController.GetRemainingCooldownSeconds();

            if (statusEraText != null)
            {
                if (transitioning)
                {
                    statusEraText.text = Tr(lang,
                        "正在切换时代 -> " + eraController.syncedTargetEra,
                        "時代切替中 -> " + eraController.syncedTargetEra,
                        "SWITCHING ERA -> " + eraController.syncedTargetEra);
                }
                else
                {
                    statusEraText.text = is2026
                        ? Tr(lang, "当前时代：2026 年（现代高圆寺站）", "現在：2026年（現代・高円寺駅）", "ERA: 2026 [MODERN KOENJI]")
                        : Tr(lang, "当前时代：2126 年（百年废墟）", "現在：2126年（廃墟・自然侵食）", "ERA: 2126 [OVERGROWN RUINS]");
                }
            }

            if (statusSyncText != null)
            {
                string cdStr = cd > 0.05f
                    ? Tr(lang, "冷却 " + Mathf.CeilToInt(cd) + "秒", "待機 " + Mathf.CeilToInt(cd) + "秒", "CD " + Mathf.CeilToInt(cd) + "s")
                    : Tr(lang, "就绪", "準備完了", "READY");
                statusSyncText.text = Tr(lang,
                    "同步 #" + eraController.syncedSequenceId + " | " + cdStr + " | 14.65s 电影穿越 + 动态列车已就绪",
                    "同期 #" + eraController.syncedSequenceId + " | " + cdStr + " | 14.65s 映画演出・列車発着 実装済",
                    "SYNC #" + eraController.syncedSequenceId + " | " + cdStr + " | 14.65s FILM + LIVE TRAIN");
            }

            if (statusLocalText != null && localSettings != null)
            {
                string photoStr = localSettings.photoModeEnabled ? Tr(lang, "开", "ON", "ON") : Tr(lang, "关", "OFF", "OFF");
                string seatStr = localSettings.seatInteractionEnabled ? Tr(lang, "开", "ON", "ON") : Tr(lang, "关", "OFF", "OFF");
                statusLocalText.text = Tr(lang,
                    "本地设置 | 摄影:" + photoStr + " | 座椅:" + seatStr + " | 按 [M] 或下方按钮打开个人菜单",
                    "ローカル | 写真:" + photoStr + " | 座席:" + seatStr + " | [M] または下ボタンで個人メニュー",
                    "LOCAL | PHOTO:" + photoStr + " | SEATS:" + seatStr + " | Press [M] or Button for Menu");
            }

            if (lamp2026Renderer != null)
                lamp2026Renderer.sharedMaterial = is2026 ? lampOn2026Mat : lampOffMat;
            if (lamp2126Renderer != null)
                lamp2126Renderer.sharedMaterial = !is2026 ? lampOn2126Mat : lampOffMat;
        }

        private string Tr(int lang, string zh, string ja, string en)
        {
            if (lang == 1) return ja;
            if (lang == 2) return en;
            return zh;
        }
    }
}
