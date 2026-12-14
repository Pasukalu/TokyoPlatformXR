using UdonSharp;
using UnityEngine;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// WP-06P 公共物品与生活化设施统一注册协调器（仅本地调度入口，绝不抢夺他人所有权）。
    /// - 时代切换时通知各时代专属物品安全放手并复位，保留跨时代工具（手电筒、交通卡）。
    /// - 供个人菜单「多人」页一键安全重置所有未被玩家持有的公共物品与饮料池。
    /// - 汇总设施实时状态供菜单显示。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class StationItemRegistry : UdonSharpBehaviour
    {
        public VendingMachineController vending2026;
        public StationRecycleBin recycleBin2026;
        public StationCardReaderFacility cardReader2026;
        public StationInteractableItem[] standaloneItems;

        public void OnLeavingEra(int leavingEra)
        {
            if (leavingEra == TokyoEraController.ERA_2026 && vending2026 != null)
            {
                vending2026.OnEraLeaving2026();
            }

            if (standaloneItems != null)
            {
                for (int i = 0; i < standaloneItems.Length; i++)
                {
                    if (standaloneItems[i] != null)
                    {
                        standaloneItems[i].OnLeavingEra(leavingEra);
                    }
                }
            }
        }

        public void RequestResetAllUnheldPublicItems()
        {
            if (vending2026 != null)
            {
                vending2026.RequestResetAllDrinks();
            }

            if (standaloneItems != null)
            {
                for (int i = 0; i < standaloneItems.Length; i++)
                {
                    if (standaloneItems[i] != null)
                    {
                        standaloneItems[i].RequestPublicResetIfUnheld();
                    }
                }
            }
        }

        public int GetStandaloneItemCount()
        {
            return (standaloneItems != null) ? standaloneItems.Length : 0;
        }

        public int GetActiveDrinkCount()
        {
            return (vending2026 != null) ? vending2026.GetActiveDrinkCount() : 0;
        }

        public int GetTotalDispensedCount()
        {
            return (vending2026 != null) ? vending2026.syncedDispenseCount : 0;
        }

        public int GetTotalRecycledCount()
        {
            return (vending2026 != null) ? vending2026.syncedRecycledCount : 0;
        }
    }
}
