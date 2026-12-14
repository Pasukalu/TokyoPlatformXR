using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// WP-06P 2026 站台交通卡 / 车票感应验票机样板（贴合原版 z=8.00 站台立柱侧面，不占中央通道）。
    /// - 物理靠近感应：手持原创 KOENJI PASS 交通卡或普通乘车券靠近读卡区，自动触发嘀声/打孔音、绿灯反馈与模拟状态显示。
    /// - 桌面快捷操作：手持交通卡或车票直接点击读卡器即可完成刷卡/验票；空手点击给出三语操作提示。
    /// - 绝不涉及任何真实支付或个人信息，仅为沉浸式日式车站体验模拟。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class StationCardReaderFacility : UdonSharpBehaviour
    {
        public StationInteractableItem icCardItem;
        public StationInteractableItem ticketItem;
        public LocalAudioSettings audioSettings;
        public LocalizationManager loc;
        public CenturyMemoryArchive memoryArchive;

        public Text readerScreenText;
        public Renderer statusLedRenderer;
        public Material ledIdleMat;
        public Material ledOkMat;

        private float _lastTriggerTime = -2f;
        private float _ledResetTime = 0f;
        private int _localTapCount = 0;

        void Start()
        {
            InteractionText = "ICカード・乗車券タッチ / 感应交通卡或车票";
            SetIdleScreen();
        }

        void Update()
        {
            if (_ledResetTime > 0f && Time.time >= _ledResetTime)
            {
                _ledResetTime = 0f;
                if (statusLedRenderer != null && ledIdleMat != null)
                    statusLedRenderer.sharedMaterial = ledIdleMat;
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (other == null) return;
            if (Time.time - _lastTriggerTime < 0.7f) return;

            StationInteractableItem item = other.GetComponent<StationInteractableItem>();
            if (item == null) return;

            if (item.itemKind == StationInteractableItem.KIND_IC_CARD)
            {
                HandleIcCardTap();
            }
            else if (item.itemKind == StationInteractableItem.KIND_TICKET)
            {
                HandleTicketValidate(item);
            }
        }

        public override void Interact()
        {
            VRCPlayerApi local = Networking.LocalPlayer;
            if (local == null || !local.IsValid()) return;

            // 若桌面/PCVR 玩家正手持交通卡或车票，直接点击读卡器即可触发
            if (icCardItem != null && icCardItem.pickup != null && icCardItem.pickup.currentPlayer == local)
            {
                HandleIcCardTap();
                return;
            }
            if (ticketItem != null && ticketItem.pickup != null && ticketItem.pickup.currentPlayer == local)
            {
                HandleTicketValidate(ticketItem);
                return;
            }

            if (audioSettings != null) audioSettings.PlayUiClick();
            if (readerScreenText != null)
            {
                readerScreenText.text = (loc != null)
                    ? loc.Tr(
                        "请手持 KOENJI PASS 交通卡或车票靠近感应",
                        "KOENJI PASS または乗車券をタッチしてください",
                        "Hold KOENJI PASS IC Card or Ticket near reader")
                    : "HOLD KOENJI PASS OR TICKET";
            }
        }

        private void HandleIcCardTap()
        {
            _lastTriggerTime = Time.time;
            _localTapCount++;
            if (audioSettings != null) audioSettings.PlayIcCardBeep();
            if (memoryArchive != null) memoryArchive.UnlockMemory(CenturyMemoryArchive.BIT_GATE_STAMP);
            FlashLedOk();

            if (readerScreenText != null)
            {
                readerScreenText.text = (loc != null)
                    ? loc.Tr(
                        "KOENJI PASS 感应成功 | 模拟余额 ¥1,280 (非真实支付)",
                        "KOENJI PASS タッチ完了 | 模擬残高 ¥1,280 (体験表示)",
                        "KOENJI PASS OK | SIMULATED ¥1,280 (DEMO ONLY)")
                    : "KOENJI PASS OK | SIMULATED ¥1,280";
            }
        }

        private void HandleTicketValidate(StationInteractableItem ticket)
        {
            _lastTriggerTime = Time.time;
            _localTapCount++;
            ticket.MarkTicketValidatedByReader();
            if (audioSettings != null) audioSettings.PlayTicketPunch();
            if (memoryArchive != null) memoryArchive.UnlockMemory(CenturyMemoryArchive.BIT_GATE_STAMP);
            FlashLedOk();

            if (readerScreenText != null)
            {
                readerScreenText.text = (loc != null)
                    ? loc.Tr(
                        "普通乘车券 检票完成 (高圆寺駅 · 2026)",
                        "普通乗車券 検札完了 (高円寺駅・2026)",
                        "COMMUTER TICKET VALIDATED (KOENJI · 2026)")
                    : "TICKET VALIDATED (KOENJI 2026)";
            }
        }

        private void FlashLedOk()
        {
            if (statusLedRenderer != null && ledOkMat != null)
            {
                statusLedRenderer.sharedMaterial = ledOkMat;
                _ledResetTime = Time.time + 1.5f;
            }
        }

        public void SetIdleScreen()
        {
            if (readerScreenText != null)
            {
                readerScreenText.text = (loc != null)
                    ? loc.Tr(
                        "IC / 车票感应机 | 请贴近 KOENJI PASS 或车票",
                        "IC・乗車券リーダー | カードまたは切符をタッチ",
                        "IC / TICKET READER | TAP CARD OR TICKET")
                    : "IC / TICKET READER | READY";
            }
        }

        public int GetLocalTapCount()
        {
            return _localTapCount;
        }
    }
}
