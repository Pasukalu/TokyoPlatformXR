using UdonSharp;
using UnityEngine;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// 2026 自动售货机饮料选择按键（0=绿茶, 1=黑咖啡, 2=汽水）。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class VendingSelectButton : UdonSharpBehaviour
    {
        public VendingMachineController vendingController;
        public int drinkIndex = 0;

        public override void Interact()
        {
            if (vendingController != null)
            {
                vendingController.RequestDispense(drinkIndex);
            }
        }
    }
}
