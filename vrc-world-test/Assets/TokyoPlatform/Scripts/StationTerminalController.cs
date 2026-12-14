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

            // Real trilingual JR station terminal artwork (zh / ja / en).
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
                        "正在穿越时空 · 请注视站台尽头",
                        "時空を渡っています · ホーム奥をご覧ください",
                        "TRAVELING THROUGH TIME · watch the far platform");
                }
                else
                {
                    statusEraText.text = is2026
                        ? Tr(lang, "现在：2026 · 现代高圆寺站 4 号站台", "現在：2026年・現代の高円寺駅 4番線", "NOW: 2026 · MODERN KOENJI, PLATFORM 4")
                        : Tr(lang, "现在：2126 · 百年后的高圆寺站", "現在：2126年・百年後の高円寺駅", "NOW: 2126 · KOENJI A CENTURY LATER");
                }
            }

            if (statusSyncText != null)
            {
                string next = cd > 0.05f
                    ? Tr(lang, "时空门冷却中 " + Mathf.CeilToInt(cd) + " 秒", "時空ゲート準備中 " + Mathf.CeilToInt(cd) + " 秒", "Time gate recharging " + Mathf.CeilToInt(cd) + "s")
                    : Tr(lang, "14.65 秒百年穿越已就绪", "14.65秒の百年紀行 準備完了", "14.65s century transit is ready");
                statusSyncText.text = Tr(lang,
                    "百年の残響 — Echoes of a Century  ·  中央线快速 东京行 · " + next,
                    "百年の残響 — Echoes of a Century  ·  中央線快速 東京行 · " + next,
                    "ECHOES OF A CENTURY  ·  Chūō Rapid for Tokyo · " + next);
            }

            if (statusLocalText != null)
            {
                statusLocalText.text = Tr(lang,
                    "旅程：收集 10 枚残响 → 2126 北端潮汐邮局：按车票 → 左=潮声 / 右=列车 → 放纸船 → 重逢合照 → 归档 · 个人回信仅自己可见 · 晚加入自动同步时代/列车",
                    "旅：残響を10枚集める → 2126北端「潮汐郵便局」：切符 → 左=波音 / 右=電車 → 紙の船 → 再会写真 → アーカイブ・個人返信は自分のみ・途中参加も時代/列車を自動同期",
                    "Journey: gather 10 Echoes → 2126 north-end Tide Post: ticket → left Sea / right Train → paper boat → reunion photo → archive · your reply stays personal · late joiners sync era/train");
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
