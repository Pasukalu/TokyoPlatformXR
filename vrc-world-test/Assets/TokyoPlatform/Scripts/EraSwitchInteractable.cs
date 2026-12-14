using UdonSharp;
using UnityEngine;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// 保留兼容入口：转发至 TokyoEraController.RequestToggleEra()（所有者权威同步）。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class EraSwitchInteractable : UdonSharpBehaviour
    {
        public TokyoEraController eraController;

        public override void Interact()
        {
            if (eraController != null)
            {
                eraController.RequestToggleEra();
            }
        }
    }
}
