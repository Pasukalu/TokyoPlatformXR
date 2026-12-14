using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// V3 统一环境叙事与生活化互动道具控制器（严格本地反馈，1:1 匹配 PICO Unity V3）：
    /// kind 0 = 2026 朱红折纸鹤 (记忆 #06)
    /// kind 1 = 2026 高圆寺木制駅スタンプ纪念章台 (记忆 #07 + 盖章动画)
    /// kind 2 = 2026 立柱旁透明雨伞 (雨天/黄昏生活化互动)
    /// kind 3 = 2126 玻璃风铃 (记忆 #09 + 摇曳摆动与风铃声)
    /// kind 4 = 2126 百年时间胶囊 (记忆 #10 + 需≥3记忆或手持交通卡启封盒盖露出金色车票)
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class StoryPropInteractable : UdonSharpBehaviour
    {
        public const int KIND_ORIGAMI = 0;
        public const int KIND_EKI_STAMP = 1;
        public const int KIND_UMBRELLA = 2;
        public const int KIND_WIND_CHIME = 3;
        public const int KIND_TIME_CAPSULE = 4;

        public int propKind = KIND_ORIGAMI;
        public CenturyMemoryArchive memoryArchive;
        public LocalAudioSettings audioSettings;
        public LocalizationManager loc;
        public StationEnvironmentController envController;
        public StationInteractableItem icCardItem;

        [Header("Optional Animated Visuals & Audio")]
        public Transform animatedPart;
        public GameObject stampedCardVisual;
        public GameObject capsuleLedLocked;
        public GameObject capsuleLedOpen;
        public GameObject capsuleGoldenTicket;
        public AudioClip interactClip;

        private float _excite = 0f;
        private float _stampAnim = 0f;
        private float _capsuleOpen = 0f;

        void Start()
        {
            if (propKind == KIND_ORIGAMI) InteractionText = "赤い折り鶴を読む / 查看折纸鹤";
            else if (propKind == KIND_EKI_STAMP) InteractionText = "高円寺 駅スタンプを押す / 盖高圆寺纪念章";
            else if (propKind == KIND_UMBRELLA) InteractionText = "ビニール傘を調べる / 查看站台雨伞";
            else if (propKind == KIND_WIND_CHIME) InteractionText = "ガラス風鈴を鳴らす / 轻触玻璃风铃";
            else if (propKind == KIND_TIME_CAPSULE) InteractionText = "タイムカプセルを調べる / 检查百年时间胶囊";
            SyncCapsuleState();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (propKind == KIND_WIND_CHIME && animatedPart != null)
            {
                _excite = Mathf.Max(0f, _excite - dt * 0.45f);
                bool rainy = envController != null && envController.weatherMode == StationEnvironmentController.WEATHER_RAIN;
                float amp = (rainy ? 8.5f : 3.2f) + _excite * 22f;
                float ang = Mathf.Sin(Time.time * (2.6f + _excite * 3f)) * amp;
                animatedPart.localRotation = Quaternion.Euler(ang * 0.4f, 0f, ang);
            }
            else if (propKind == KIND_EKI_STAMP && animatedPart != null && _stampAnim > 0f)
            {
                _stampAnim = Mathf.Max(0f, _stampAnim - dt * 2.4f);
                float arc = Mathf.Sin(_stampAnim * Mathf.PI);
                float sx = Mathf.Lerp(0.145f, -0.09f, arc);
                float sy = 0.972f + 0.045f * Mathf.Sin(_stampAnim * Mathf.PI * 2f) * (_stampAnim > 0.5f ? 1f : -0.35f) - 0.032f * arc * arc;
                animatedPart.localPosition = new Vector3(sx, sy, 0.035f);
            }
            else if (propKind == KIND_TIME_CAPSULE && animatedPart != null)
            {
                bool unlocked = memoryArchive != null && ((memoryArchive.unlockedMask & CenturyMemoryArchive.BIT_TIME_CAPSULE) != 0);
                float target = unlocked ? 1f : 0f;
                _capsuleOpen = Mathf.MoveTowards(_capsuleOpen, target, dt * 1.4f);
                animatedPart.localRotation = Quaternion.Euler(-106f * _capsuleOpen, 0f, 0f);
                if (capsuleGoldenTicket != null && capsuleGoldenTicket.activeSelf)
                {
                    capsuleGoldenTicket.transform.localPosition = new Vector3(0f, 0.892f + 0.018f * Mathf.Sin(Time.time * 2.2f), 0.01f);
                }
            }
        }

        public void SyncCapsuleState()
        {
            if (propKind == KIND_EKI_STAMP && stampedCardVisual != null)
            {
                bool stamped = memoryArchive != null && ((memoryArchive.unlockedMask & CenturyMemoryArchive.BIT_EKI_STAMP) != 0);
                stampedCardVisual.SetActive(stamped);
                return;
            }
            if (propKind != KIND_TIME_CAPSULE) return;
            bool unlocked = memoryArchive != null && ((memoryArchive.unlockedMask & CenturyMemoryArchive.BIT_TIME_CAPSULE) != 0);
            if (capsuleLedLocked != null) capsuleLedLocked.SetActive(!unlocked);
            if (capsuleLedOpen != null) capsuleLedOpen.SetActive(unlocked);
            if (capsuleGoldenTicket != null) capsuleGoldenTicket.SetActive(unlocked);
            if (unlocked && _capsuleOpen < 0.01f) _capsuleOpen = 1f;
        }

        public override void Interact()
        {
            if (audioSettings != null)
            {
                if (interactClip != null) audioSettings.PlayItemSfx(interactClip);
                else audioSettings.PlayUiClick();
            }

            if (propKind == KIND_ORIGAMI)
            {
                if (memoryArchive != null) memoryArchive.UnlockMemory(CenturyMemoryArchive.BIT_ORIGAMI_CRANE);
            }
            else if (propKind == KIND_EKI_STAMP)
            {
                _stampAnim = 1f;
                if (stampedCardVisual != null) stampedCardVisual.SetActive(true);
                if (memoryArchive != null) memoryArchive.UnlockMemory(CenturyMemoryArchive.BIT_EKI_STAMP);
            }
            else if (propKind == KIND_WIND_CHIME)
            {
                _excite = 1f;
                if (memoryArchive != null) memoryArchive.UnlockMemory(CenturyMemoryArchive.BIT_WIND_CHIME);
            }
            else if (propKind == KIND_TIME_CAPSULE)
            {
                if (memoryArchive == null) return;
                bool hasCard = icCardItem != null && icCardItem.pickup != null && icCardItem.pickup.currentPlayer == Networking.LocalPlayer;
                if (memoryArchive.GetUnlockedCount() >= 3 || hasCard)
                {
                    memoryArchive.UnlockMemory(CenturyMemoryArchive.BIT_TIME_CAPSULE);
                    SyncCapsuleState();
                }
            }
        }
    }
}
