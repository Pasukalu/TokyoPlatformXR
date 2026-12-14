using UdonSharp;
using UnityEngine;
using VRC.SDK3.Components;
using VRC.SDK3.UdonNetworkCalling;
using VRC.SDKBase;
using VRC.Udon.Common.Interfaces;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// WP-06P 统一站台可交互物品控制器（搭配 VRCPickup + VRCObjectSync + Rigidbody + BoxCollider）。
    /// 统一驱动以下代表性物品，桌面键鼠与 PCVR 均可单手操作：
    /// - KIND_TICKET (0)：原创车票（翻面阅览 / 检票打孔，预留 WP-07G 百年记忆收集接口）
    /// - KIND_IC_CARD (1)：原创交通卡 KOENJI PASS（翻面阅览 + 贴近读卡器刷卡反馈，跨时代携带）
    /// - KIND_NEWSPAPER (2)：2026 站台报纸（折叠 <-> 展开双形态切换阅读）
    /// - KIND_OLD_PHOTO (3)：2126 百年旧照片（正面旧影 <-> 背面手写年代线索，预留 WP-07G 接口）
    /// - KIND_FLASHLIGHT (4)：跨时代应急手电筒（多人同步开关照明，SpotLight 无实时阴影 + 体积光锥）
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.Continuous)]
    public class StationInteractableItem : UdonSharpBehaviour
    {
        public const int KIND_TICKET = 0;
        public const int KIND_IC_CARD = 1;
        public const int KIND_NEWSPAPER = 2;
        public const int KIND_OLD_PHOTO = 3;
        public const int KIND_FLASHLIGHT = 4;

        public const int ERA_CROSS = 0;
        public const int ERA_2026_ONLY = 2026;
        public const int ERA_2126_ONLY = 2126;

        [Header("Catalog Metadata (docs/ITEM-CATALOG.json)")]
        public string itemId = "item_generic";
        public int itemKind = KIND_TICKET;
        public int eraScope = ERA_CROSS;
        public bool isCollectible = false;
        public string reservedMemoryId = "";

        [Header("Core References")]
        public VRCPickup pickup;
        public Rigidbody itemRigidbody;
        public BoxCollider itemCollider;
        public LocalAudioSettings audioSettings;
        public CenturyMemoryArchive memoryArchive;

        [Header("Home Pose & Recovery")]
        public Vector3 homePosition;
        public Quaternion homeRotation = Quaternion.identity;
        public float recycleHeightY = -3.5f;

        [Header("State Visuals (Mapped Locally, Never Synced Directly)")]
        public GameObject visualStateA; // Folded / Front / Off
        public GameObject visualStateB; // Unfolded / Back / On
        public GameObject ticketValidatedMark;

        [Header("Flashlight Visuals (KIND_FLASHLIGHT Only, Shadows=None)")]
        public Light flashlightSpotLight;
        public GameObject flashlightBeamMesh;
        public Renderer flashlightLensRenderer;
        public Material lensOffMat;
        public Material lensOnMat;

        [UdonSynced] public int syncedState = 0; // Bit 0: toggle/flip/on; Bit 1: ticket validated
        [UdonSynced] public int syncedGeneration = 1;
        [UdonSynced] public bool syncedIsHeld = false;
        [UdonSynced] public int syncedHolderPlayerId = -1;

        private int _appliedState = -1;
        private float _nextCheckTime = 0f;

        void Start()
        {
            if (itemRigidbody == null) itemRigidbody = GetComponent<Rigidbody>();
            if (pickup == null) pickup = GetComponent<VRCPickup>();
            if (flashlightSpotLight != null) flashlightSpotLight.shadows = LightShadows.None;
            ApplyLocalVisualState(true);
        }

        void OnEnable()
        {
            ApplyLocalVisualState(true);
        }

        void Update()
        {
            if (Time.time < _nextCheckTime) return;
            _nextCheckTime = Time.time + 1.0f;

            if (Networking.IsOwner(gameObject))
            {
                if (syncedIsHeld && (pickup == null || !pickup.IsHeld))
                {
                    syncedIsHeld = false;
                    syncedHolderPlayerId = -1;
                }

                if (transform.position.y < recycleHeightY)
                {
                    ForceDropIfHeld();
                    OwnerResetToHomeInternal(false);
                }
            }
        }

        public override void OnPickup()
        {
            VRCPlayerApi local = Networking.LocalPlayer;
            if (Networking.IsOwner(gameObject) && local != null && local.IsValid())
            {
                syncedIsHeld = true;
                syncedHolderPlayerId = local.playerId;
            }
            UpdatePrompts();
        }

        public override void OnDrop()
        {
            if (Networking.IsOwner(gameObject))
            {
                syncedIsHeld = false;
                syncedHolderPlayerId = -1;
            }
        }

        public override void OnPickupUseDown()
        {
            if (!Networking.IsOwner(gameObject))
            {
                Networking.SetOwner(Networking.LocalPlayer, gameObject);
            }

            if (itemKind == KIND_FLASHLIGHT)
            {
                syncedState = (syncedState == 0) ? 1 : 0;
                if (audioSettings != null) audioSettings.PlayFlashlightClick();
            }
            else if (itemKind == KIND_NEWSPAPER)
            {
                syncedState = (syncedState == 0) ? 1 : 0;
                if (audioSettings != null) audioSettings.PlayPaperRustle();
                if (syncedState == 1 && memoryArchive != null)
                    memoryArchive.UnlockMemory(CenturyMemoryArchive.BIT_ECLIPSE_PAPER);
            }
            else if (itemKind == KIND_TICKET)
            {
                // Bit 0 = 翻面（正面/背面）；首次翻看或使用保持清晰反馈
                int validatedBit = syncedState & 2;
                int flippedBit = (syncedState & 1) == 0 ? 1 : 0;
                syncedState = validatedBit | flippedBit;
                if (audioSettings != null) audioSettings.PlayPaperRustle();
            }
            else
            {
                // IC 卡 / 2126 旧照片：正面 <-> 背面翻阅
                syncedState = (syncedState == 0) ? 1 : 0;
                if (audioSettings != null) audioSettings.PlayPaperRustle();
                if (itemKind == KIND_OLD_PHOTO && syncedState == 1 && memoryArchive != null)
                    memoryArchive.UnlockMemory(CenturyMemoryArchive.BIT_OLD_PHOTO);
            }

            ApplyLocalVisualState(false);
        }

        public override void OnDeserialization()
        {
            ApplyLocalVisualState(false);
        }

        public void MarkTicketValidatedByReader()
        {
            if (itemKind != KIND_TICKET) return;
            if (!Networking.IsOwner(gameObject))
                Networking.SetOwner(Networking.LocalPlayer, gameObject);

            syncedState = syncedState | 2;
            ApplyLocalVisualState(false);
        }

        public bool IsTicketValidated()
        {
            return (itemKind == KIND_TICKET) && ((syncedState & 2) != 0);
        }

        public bool IsHeldByAnyPlayer()
        {
            if (pickup != null)
            {
                if (pickup.IsHeld) return true;
                if (pickup.currentPlayer != null && pickup.currentPlayer.IsValid()) return true;
            }
            if (syncedIsHeld)
            {
                if (syncedHolderPlayerId < 0) return true;
                VRCPlayerApi holder = VRCPlayerApi.GetPlayerById(syncedHolderPlayerId);
                if (holder != null && holder.IsValid()) return true;
            }
            return false;
        }

        public void ForceDropIfHeld()
        {
            if (pickup != null && pickup.IsHeld)
            {
                pickup.Drop();
            }
            if (Networking.IsOwner(gameObject))
            {
                syncedIsHeld = false;
                syncedHolderPlayerId = -1;
            }
        }

        /// <summary>
        /// 公共重置入口：发往当前物品合法所有者执行，保护正被玩家持有的物品。
        /// </summary>
        public void RequestPublicResetIfUnheld()
        {
            if (IsHeldByAnyPlayer()) return;
            if (Networking.IsOwner(gameObject))
            {
                OwnerResetToHomeInternal(false);
            }
            else
            {
                SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(NetResetHomeWithGen), syncedGeneration, false);
            }
        }

        [NetworkCallable]
        public void NetResetHomeWithGen(int expectedGeneration, bool forceEvenIfHeld)
        {
            if (!Networking.IsOwner(gameObject)) return;
            if (!forceEvenIfHeld && expectedGeneration > 0 && syncedGeneration != expectedGeneration) return;
            if (!forceEvenIfHeld && IsHeldByAnyPlayer()) return;
            OwnerResetToHomeInternal(forceEvenIfHeld);
        }

        /// <summary>
        /// 时代切换时调用：仅该时代专属物品强制放手并复位，跨时代物品保持在玩家手中或原位。
        /// </summary>
        public void OnLeavingEra(int leavingEra)
        {
            if (eraScope == ERA_CROSS) return;
            if (eraScope != leavingEra) return;

            ForceDropIfHeld();
            if (Networking.IsOwner(gameObject))
            {
                OwnerResetToHomeInternal(true);
            }
        }

        private void OwnerResetToHomeInternal(bool resetState)
        {
            if (!Networking.IsOwner(gameObject)) return;

            if (itemRigidbody != null)
            {
                itemRigidbody.velocity = Vector3.zero;
                itemRigidbody.angularVelocity = Vector3.zero;
            }
            transform.position = homePosition;
            transform.rotation = homeRotation;

            syncedGeneration++;
            syncedIsHeld = false;
            syncedHolderPlayerId = -1;
            if (resetState)
            {
                syncedState = 0;
            }
            ApplyLocalVisualState(true);
        }

        private void ApplyLocalVisualState(bool force)
        {
            if (!force && _appliedState == syncedState) return;

            if (itemKind == KIND_FLASHLIGHT)
            {
                bool isOn = (syncedState != 0);
                if (flashlightSpotLight != null)
                {
                    flashlightSpotLight.shadows = LightShadows.None;
                    flashlightSpotLight.enabled = isOn;
                }
                if (flashlightBeamMesh != null) flashlightBeamMesh.SetActive(isOn);
                if (flashlightLensRenderer != null)
                    flashlightLensRenderer.sharedMaterial = isOn ? lensOnMat : lensOffMat;
            }
            else if (itemKind == KIND_NEWSPAPER)
            {
                bool unfolded = (syncedState != 0);
                if (visualStateA != null) visualStateA.SetActive(!unfolded);
                if (visualStateB != null) visualStateB.SetActive(unfolded);
                if (itemCollider != null)
                {
                    itemCollider.size = unfolded
                        ? new Vector3(0.46f, 0.014f, 0.30f)
                        : new Vector3(0.24f, 0.016f, 0.30f);
                }
            }
            else
            {
                // 车票 / IC 卡 / 2126 旧照片：翻转子网格面向观察，同时保留票面正反双面材质
                bool showBack = ((syncedState & 1) != 0);
                if (visualStateA != null) visualStateA.SetActive(!showBack);
                if (visualStateB != null) visualStateB.SetActive(showBack);
                if (ticketValidatedMark != null)
                {
                    ticketValidatedMark.SetActive((itemKind == KIND_TICKET) && ((syncedState & 2) != 0));
                }
            }

            _appliedState = syncedState;
            UpdatePrompts();
        }

        private void UpdatePrompts()
        {
            if (pickup == null) return;
            if (itemKind == KIND_FLASHLIGHT)
            {
                pickup.InteractionText = "懐中電灯 / 应急手电筒";
                pickup.UseText = (syncedState != 0) ? "消灯 / 关闭照明" : "点灯 / 开启照明";
            }
            else if (itemKind == KIND_NEWSPAPER)
            {
                pickup.InteractionText = "高円寺夕刊 / 2026 站台报纸";
                pickup.UseText = (syncedState != 0) ? "折りたたむ / 折叠报纸" : "広げて読む / 展开阅读";
            }
            else if (itemKind == KIND_TICKET)
            {
                bool stamped = (syncedState & 2) != 0;
                pickup.InteractionText = stamped ? "普通乗車券 (検札済) / 车票(已验)" : "普通乗車券 / 2026 车票";
                pickup.UseText = ((syncedState & 1) != 0) ? "表面を見る / 查看正面" : "裏面を見る / 查看背面";
            }
            else if (itemKind == KIND_IC_CARD)
            {
                pickup.InteractionText = "KOENJI PASS / 原创交通卡";
                pickup.UseText = ((syncedState & 1) != 0) ? "表面を見る / 查看正面" : "裏面を見る / 查看背面";
            }
            else if (itemKind == KIND_OLD_PHOTO)
            {
                pickup.InteractionText = "古写真 (2126) / 百年旧照片";
                pickup.UseText = ((syncedState & 1) != 0) ? "写真を見る / 查看正面" : "裏面のメモ / 查看背面字迹";
            }
        }
    }
}
