using UdonSharp;
using UnityEngine;
using UnityEngine.UI;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// 2126 废墟时代损毁售货机交互 + 跨时代手电筒轻度解谜（记忆 #04：锈蚀投币口里的 2026.12.14 黄铜纪念币）。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class BrokenVendingInteractable : UdonSharpBehaviour
    {
        public Text feedbackText;
        public StationInteractableItem flashlightItem;
        public CenturyMemoryArchive memoryArchive;
        public LocalizationManager loc;
        private float _hideAt = 0f;

        void Start()
        {
            InteractionText = "錆びた自販機を調べる / 检查生锈售货机";
        }

        public override void Interact()
        {
            bool torchLit = (flashlightItem != null && flashlightItem.syncedState != 0);
            if (torchLit && memoryArchive != null)
            {
                memoryArchive.UnlockMemory(CenturyMemoryArchive.BIT_RUST_FLASHLIGHT);
            }

            if (feedbackText != null)
            {
                feedbackText.gameObject.SetActive(true);
                if (torchLit)
                {
                    feedbackText.text = (loc != null)
                        ? loc.Tr("★ 记忆 #04 解锁：手电照亮投币口内的「2026.12.14」黄铜纪念币！",
                                 "★ 記憶 #04 解放：懐中電灯が「2026.12.14」真鍮貨を照らした！",
                                 "★ MEMORY #04: Torch reveals brass token '2026.12.14' inside!")
                        : "MEMORY #04 UNLOCKED: 2026.12.14 BRASS TOKEN";
                }
                else
                {
                    feedbackText.text = (loc != null)
                        ? loc.Tr("投币口里长出了一株小蕨，暗处似乎有金属反光……请打开手电筒再试。",
                                 "投入口にシダが伸び、奥に何か光る……懐中電灯を点けて調べよう。",
                                 "A fern grows in the coin slot. Something glints inside — turn on the Torch!")
                        : "OUT OF ORDER (2126) - SOMETHING GLINTS INSIDE (USE TORCH)";
                }
                _hideAt = Time.time + 5.0f;
            }
        }

        void Update()
        {
            if (_hideAt > 0f && Time.time >= _hideAt)
            {
                _hideAt = 0f;
                if (feedbackText != null)
                    feedbackText.gameObject.SetActive(false);
            }
        }
    }
}
