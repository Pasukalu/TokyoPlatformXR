using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// WP-06P 2026 站台真实回收箱设施（直接复用原版站台 RecycleBin 位置 (-0.258, 0, 5.57)）。
    /// - 物理投递：饮料罐或矿泉水瓶进入投递触发区时，由物品所有者带代次向售货机权威池回收并播放提示音。
    /// - 桌面快捷操作：桌面玩家手持饮料直接点击回收箱亦可一键投入回收，无需复杂投掷。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class StationRecycleBin : UdonSharpBehaviour
    {
        public VendingMachineController vending2026;
        public LocalAudioSettings audioSettings;
        public CenturyMemoryArchive memoryArchive;
        public Text counterText;
        public Renderer indicatorLampRenderer;
        public Material lampIdleMat;
        public Material lampActiveMat;

        private float _lampResetTime = 0f;

        void Start()
        {
            InteractionText = "缶・ペットボトル回収 / 投入空罐回收";
            int initCount = (vending2026 != null) ? vending2026.syncedRecycledCount : 0;
            NotifyRecycledCountChanged(initCount);
        }

        void Update()
        {
            if (_lampResetTime > 0f && Time.time >= _lampResetTime)
            {
                _lampResetTime = 0f;
                if (indicatorLampRenderer != null && lampIdleMat != null)
                    indicatorLampRenderer.sharedMaterial = lampIdleMat;
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (other == null) return;
            VendingDrinkItem drink = other.GetComponent<VendingDrinkItem>();
            if (drink == null) return;

            // 仅由该饮料的当前 Owner 发起带代次的权威回收，避免多人重复发送
            if (Networking.IsOwner(drink.gameObject))
            {
                drink.RequestRecycleFromBin();
                FlashFeedback();
            }
        }

        public override void Interact()
        {
            VRCPlayerApi local = Networking.LocalPlayer;
            if (local == null || !local.IsValid() || vending2026 == null || vending2026.pooledDrinks == null) return;

            // 桌面/PCVR 快捷投递：若本地玩家正持有任一饮料，点击回收箱即可直接回收
            VendingDrinkItem[] list = vending2026.pooledDrinks;
            for (int i = 0; i < list.Length; i++)
            {
                VendingDrinkItem d = list[i];
                if (d == null || !d.gameObject.activeSelf || d.pickup == null) continue;
                if (d.pickup.currentPlayer == local)
                {
                    if (!Networking.IsOwner(d.gameObject))
                        Networking.SetOwner(local, d.gameObject);
                    d.RequestRecycleFromBin();
                    FlashFeedback();
                    return;
                }
            }

            if (audioSettings != null) audioSettings.PlayUiClick();
            if (counterText != null)
            {
                counterText.text = "RECYCLE BIN | HOLD DRINK TO DROP (#" + vending2026.syncedRecycledCount + ")";
            }
        }

        public void NotifyRecycledCountChanged(int count)
        {
            if (counterText != null)
            {
                counterText.text = "CAN / PET RECYCLE | TOTAL: " + count;
            }
        }

        private void FlashFeedback()
        {
            if (audioSettings != null) audioSettings.PlayRecycleChime();
            if (memoryArchive != null) memoryArchive.UnlockMemory(CenturyMemoryArchive.BIT_CENTURY_ECHO);
            if (indicatorLampRenderer != null && lampActiveMat != null)
            {
                indicatorLampRenderer.sharedMaterial = lampActiveMat;
                _lampResetTime = Time.time + 1.2f;
            }
        }
    }
}
