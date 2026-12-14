using UdonSharp;
using UnityEngine;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// WP-06UI 三语本地化核心管理器（0=简体中文, 1=日本語, 2=English，严格本地）。
    /// 统一为个人便携菜单与车站公共终端提供真实三语文本与铭牌语言切换。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class LocalizationManager : UdonSharpBehaviour
    {
        public const int LANG_ZH = 0;
        public const int LANG_JA = 1;
        public const int LANG_EN = 2;

        public int currentLanguage = LANG_ZH;

        public void SetLanguage(int langIndex)
        {
            if (langIndex < 0 || langIndex > 2) langIndex = LANG_ZH;
            currentLanguage = langIndex;
        }

        public string Tr(string zh, string ja, string en)
        {
            if (currentLanguage == LANG_JA) return ja;
            if (currentLanguage == LANG_EN) return en;
            return zh;
        }

        public string GetLanguageNativeName(int langIndex)
        {
            if (langIndex == LANG_JA) return "日本語";
            if (langIndex == LANG_EN) return "English";
            return "简体中文";
        }
    }
}
