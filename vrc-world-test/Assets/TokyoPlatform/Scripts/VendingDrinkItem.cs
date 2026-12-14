using UdonSharp;
using UnityEngine;
using VRC.SDK3.Components;
using VRC.SDKBase;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// WP-06P 统一可拾取饮品控制器（共享承载 3 款易拉罐 + 矿泉水 PET 瓶，搭配 VRCPickup + VRCObjectSync + VRCObjectPool）。
    /// - 同步 syncedDrinkType (0=绿茶罐,1=黑咖啡罐,2=汽水罐,3=矿泉水瓶)、syncedGeneration (防槽位复用过期回收)、
    ///   syncedConsumeStage (0=未开封,1=已开封,2=饮用中,3=空瓶/空罐)、syncedIsHeld 与 syncedHolderPlayerId。
    /// - 绝不同步 Material 或 Mesh 对象，全部通过本地映射表恢复，支持后加入玩家完整状态还原。
    /// - 桌面与 PCVR 均可单手拾取、按使用键依次开封/饮用/喝完，投入站台回收箱或跌落时带代次发起权威回收请求。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.Continuous)]
    public class VendingDrinkItem : UdonSharpBehaviour
    {
        public const int VARIANT_GREENTEA = 0;
        public const int VARIANT_COFFEE = 1;
        public const int VARIANT_CIDER = 2;
        public const int VARIANT_WATER_BOTTLE = 3;

        public const int STAGE_SEALED = 0;
        public const int STAGE_OPENED = 1;
        public const int STAGE_HALF_DRUNK = 2;
        public const int STAGE_EMPTY = 3;

        [Header("Pool & Core References")]
        public VendingMachineController ownerVending;
        public LocalAudioSettings audioSettings;
        public VRCPickup pickup;
        public MeshFilter bodyMeshFilter;
        public Renderer bodyRenderer;
        public BoxCollider itemCollider;

        [Header("Local Visual Mappings (Never Synced Directly)")]
        public Mesh canBodyMesh;
        public Mesh bottleBodyMesh;
        public Material[] drinkTypeMaterials; // 0=GreenTea, 1=Coffee, 2=Cider, 3=MineralWater
        public GameObject canTabClosedObj;
        public GameObject canTabOpenedObj;
        public GameObject bottleCapClosedObj;
        public GameObject bottleCapOpenedObj;
        public GameObject emptyStateBadgeObj;

        [Header("Pool Metadata")]
        public int poolSlotIndex = 0;
        public float recycleHeightY = -3.5f;

        [UdonSynced] public int syncedDrinkType = 0;
        [UdonSynced] public int syncedGeneration = 0;
        [UdonSynced] public int syncedConsumeStage = 0;
        [UdonSynced] public bool syncedIsHeld = false;
        [UdonSynced] public int syncedHolderPlayerId = -1;

        private int _appliedDrinkType = -1;
        private int _appliedStage = -1;
        private float _nextCheckTime = 0f;
        private int _returnRequestedGen = -1;

        void Start()
        {
            ApplyLocalVisuals(true);
        }

        void OnEnable()
        {
            _returnRequestedGen = -1;
            ApplyLocalVisuals(true);
        }

        void Update()
        {
            if (Time.time < _nextCheckTime) return;
            _nextCheckTime = Time.time + 1.0f;

            // 若持有者已离线但 syncedIsHeld 仍残留，由当前 Owner 自动清理持有标记
            if (Networking.IsOwner(gameObject) && syncedIsHeld && (pickup == null || !pickup.IsHeld))
            {
                syncedIsHeld = false;
                syncedHolderPlayerId = -1;
            }

            if (_returnRequestedGen != syncedGeneration && transform.position.y < recycleHeightY && ownerVending != null)
            {
                if (Networking.IsOwner(gameObject))
                {
                    _returnRequestedGen = syncedGeneration;
                    ForceDropIfHeld();
                    ownerVending.RequestReturnSlot(poolSlotIndex, syncedGeneration, false);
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
            UpdatePickupPromptText();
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

            if (syncedConsumeStage < STAGE_EMPTY)
            {
                syncedConsumeStage++;
                if (audioSettings != null)
                {
                    if (syncedConsumeStage == STAGE_OPENED)
                    {
                        if (syncedDrinkType == VARIANT_WATER_BOTTLE) audioSettings.PlayBottleCap();
                        else audioSettings.PlayCanOpen();
                    }
                    else
                    {
                        audioSettings.PlayDrinkSip();
                    }
                }
                ApplyLocalVisuals(false);
            }
            else
            {
                // 已为空罐/空瓶：播放轻提示音提醒可投入回收箱
                if (audioSettings != null) audioSettings.PlayUiClick();
            }
        }

        public override void OnDeserialization()
        {
            ApplyLocalVisuals(false);
        }

        public void ResetForDispense(int drinkType, int generation)
        {
            if (drinkType < 0) drinkType = 0;
            if (drinkTypeMaterials != null && drinkType >= drinkTypeMaterials.Length) drinkType = 0;

            _returnRequestedGen = -1;
            if (Networking.IsOwner(gameObject))
            {
                syncedDrinkType = drinkType;
                syncedGeneration = generation;
                syncedConsumeStage = STAGE_SEALED;
                syncedIsHeld = false;
                syncedHolderPlayerId = -1;
            }
            ApplyLocalVisuals(true);
        }

        /// <summary>
        /// 投入站台回收箱触发：本地持有者主动放手并携带当前代次请求权威回池，杜绝 syncedIsHeld 同步延迟竞争。
        /// </summary>
        public void RequestRecycleFromBin()
        {
            if (ownerVending == null) return;
            if (_returnRequestedGen == syncedGeneration) return;
            if (!Networking.IsOwner(gameObject)) return;

            _returnRequestedGen = syncedGeneration;
            ForceDropIfHeld();
            ownerVending.RequestReturnSlot(poolSlotIndex, syncedGeneration, true);
        }

        /// <summary>
        /// 多重持有状态保护检查（不单依赖可能延迟的 syncedIsHeld）：
        /// 同时检查 pickup.IsHeld、pickup.currentPlayer、syncedIsHeld、持有者是否仍在线，以及非池 Owner 的最新所有权归属。
        /// </summary>
        public bool IsProtectedFromPoolReclaim(int poolOwnerPlayerId, bool allowNonOwnerReturn)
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

            // 远端玩家刚拾取时 VRChat 会立即转移物体所有权，但 syncedIsHeld 可能滞后一帧；
            // 非主动回收场景下，若物体归属于其他在线玩家且仍在站台高度以上，视为受保护不强收。
            if (!allowNonOwnerReturn && transform.position.y >= recycleHeightY)
            {
                VRCPlayerApi objOwner = Networking.GetOwner(gameObject);
                if (objOwner != null && objOwner.IsValid() && objOwner.playerId != poolOwnerPlayerId)
                {
                    return true;
                }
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

        private void ApplyLocalVisuals(bool force)
        {
            if (!force && _appliedDrinkType == syncedDrinkType && _appliedStage == syncedConsumeStage) return;

            bool isBottle = (syncedDrinkType == VARIANT_WATER_BOTTLE);

            if (bodyMeshFilter != null)
            {
                Mesh targetMesh = isBottle ? bottleBodyMesh : canBodyMesh;
                if (targetMesh != null && bodyMeshFilter.sharedMesh != targetMesh)
                {
                    bodyMeshFilter.sharedMesh = targetMesh;
                }
            }

            if (itemCollider != null)
            {
                if (isBottle)
                {
                    itemCollider.center = new Vector3(0f, 0.095f, 0f);
                    itemCollider.size = new Vector3(0.068f, 0.205f, 0.068f);
                }
                else
                {
                    itemCollider.center = new Vector3(0f, 0.062f, 0f);
                    itemCollider.size = new Vector3(0.066f, 0.124f, 0.066f);
                }
            }

            if (bodyRenderer != null && drinkTypeMaterials != null && syncedDrinkType >= 0 && syncedDrinkType < drinkTypeMaterials.Length)
            {
                Material mat = drinkTypeMaterials[syncedDrinkType];
                if (mat != null) bodyRenderer.sharedMaterial = mat;
            }

            bool isOpened = (syncedConsumeStage >= STAGE_OPENED);
            if (canTabClosedObj != null) canTabClosedObj.SetActive(!isBottle && !isOpened);
            if (canTabOpenedObj != null) canTabOpenedObj.SetActive(!isBottle && isOpened);
            if (bottleCapClosedObj != null) bottleCapClosedObj.SetActive(isBottle && !isOpened);
            if (bottleCapOpenedObj != null) bottleCapOpenedObj.SetActive(isBottle && isOpened);
            if (emptyStateBadgeObj != null) emptyStateBadgeObj.SetActive(syncedConsumeStage >= STAGE_EMPTY);

            _appliedDrinkType = syncedDrinkType;
            _appliedStage = syncedConsumeStage;
            UpdatePickupPromptText();
        }

        private void UpdatePickupPromptText()
        {
            if (pickup == null) return;
            bool isBottle = (syncedDrinkType == VARIANT_WATER_BOTTLE);

            if (syncedDrinkType == VARIANT_GREENTEA) pickup.InteractionText = "煎茶 / 绿茶罐";
            else if (syncedDrinkType == VARIANT_COFFEE) pickup.InteractionText = "珈琲 BLACK / 黑咖啡";
            else if (syncedDrinkType == VARIANT_CIDER) pickup.InteractionText = "サイダー / 汽水罐";
            else pickup.InteractionText = "天然水 / 矿泉水瓶";

            if (syncedConsumeStage == STAGE_SEALED)
                pickup.UseText = isBottle ? "キャップを開ける / 拧开瓶盖" : "タブを開ける / 拉开易拉环";
            else if (syncedConsumeStage == STAGE_OPENED)
                pickup.UseText = "飲む / 饮用 (1/2)";
            else if (syncedConsumeStage == STAGE_HALF_DRUNK)
                pickup.UseText = "飲み干す / 喝完 (2/2)";
            else
                pickup.UseText = isBottle ? "空ボトル (回収箱へ) / 空瓶可回收" : "空き缶 (回収箱へ) / 空罐可回收";
        }
    }
}
