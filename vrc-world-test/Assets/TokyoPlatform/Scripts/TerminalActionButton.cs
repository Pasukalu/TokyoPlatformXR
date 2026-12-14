using UdonSharp;
using UnityEngine;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// WP-06UI 车站公共信息终端物理按键：支持桌面键鼠点击与 PCVR 手柄扳机触发。
    /// actionId:
    ///   0 = Switch to 2026 (Synced via Owner)
    ///   1 = Switch to 2126 (Synced via Owner)
    ///   2 = Return to Spawn (Local)
    ///   3 = Toggle Photo Mode (Local)
    ///   4 = Toggle Guide/Instructions (Local)
    ///   5 = Cycle Comfort Preference (Local)
    ///   6 = Cycle Language ZH/JA/EN (Local)
    ///   7 = Open / Toggle Personal Portable Menu (Local)
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class TerminalActionButton : UdonSharpBehaviour
    {
        public int actionId = 0;
        public TokyoEraController eraController;
        public LocalSettingsController localSettings;
        public PersonalMenuController personalMenu;
        public LocalAudioSettings audioSettings;

        public override void Interact()
        {
            if (audioSettings != null) audioSettings.PlayUiClick();

            if (actionId == 0 && eraController != null)
                eraController.RequestSwitchTo2026();
            else if (actionId == 1 && eraController != null)
                eraController.RequestSwitchTo2126();
            else if (actionId == 2 && localSettings != null)
                localSettings.ReturnToSpawn();
            else if (actionId == 3 && localSettings != null)
                localSettings.TogglePhotoMode();
            else if (actionId == 4 && localSettings != null)
                localSettings.ToggleInstructions();
            else if (actionId == 5 && localSettings != null)
                localSettings.CycleComfortPreference();
            else if (actionId == 6 && localSettings != null)
                localSettings.ToggleLanguage();
            else if (actionId == 7 && personalMenu != null)
                personalMenu.ToggleMenu();
        }
    }
}
