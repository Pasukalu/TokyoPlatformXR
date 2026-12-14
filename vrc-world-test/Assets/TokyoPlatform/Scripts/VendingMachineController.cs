using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDK3.Components;
using VRC.SDK3.UdonNetworkCalling;
using VRC.SDKBase;
using VRC.Udon.Common.Interfaces;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// WP-06P 升级版 2026 自动售货机单一权威对象池控制器（支持 3 款饮料罐 + 矿泉水瓶，共 4 款）。
    /// 修复 WP-06UI 遗留隐患：
    /// 1. 引入单调递增 syncedGenerationCounter，使用 SDK 3.10.7 [NetworkCallable] 传递 (slotIndex, expectedGeneration, fromRecycleBin)，
    ///    彻底阻止槽位复用后过期网络回收请求误删新出货饮品。
    /// 2. 结合 IsProtectedFromPoolReclaim() 校验 pickup.IsHeld、currentPlayer、syncedIsHeld 及物体所有权，
    ///    防止远端刚拾取尚未同步 syncedIsHeld 时被误回收。
    /// 3. 联动站台垃圾回收箱统计已回收数量 syncedRecycledCount。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class VendingMachineController : UdonSharpBehaviour
    {
        [Header("Authoritative Pool & Spawn")]
        public VRCObjectPool drinkPool;
        public Transform dispensePoint;
        public VendingDrinkItem[] pooledDrinks;

        [Header("Visual & Audio Feedback")]
        public Text statusDisplayText;
        public Renderer dispenseLampRenderer;
        public Material lampReadyMat;
        public Material lampBusyMat;
        public LocalAudioSettings audioSettings;
        public StationRecycleBin recycleBin;

        [Header("Config")]
        public float dispenseCooldownSeconds = 1.8f;

        [UdonSynced] public int syncedLastDrinkIndex = -1;
        [UdonSynced] public int syncedDispenseCount = 0;
        [UdonSynced] public int syncedRecycledCount = 0;
        [UdonSynced] public int syncedGenerationCounter = 0;
        [UdonSynced] public double syncedCooldownUntil = 0.0;
        [UdonSynced] public bool syncedLastPoolFull = false;

        private float _nextUiTick = 0f;

        void Start()
        {
            RefreshDisplay();
        }

        void Update()
        {
            if (Time.time < _nextUiTick) return;
            _nextUiTick = Time.time + 0.5f;
            RefreshDisplay();
        }

        // ---- 购买请求（经 SDK 3.10.7 [NetworkCallable] 统一汇聚至权威所有者） ----
        public void RequestDispense(int drinkIndex)
        {
            int clamped = Mathf.Clamp(drinkIndex, 0, 3);
            if (audioSettings != null) audioSettings.PlayUiClick();
            if (Networking.IsOwner(gameObject))
            {
                OwnerDispense(clamped);
            }
            else
            {
                SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(NetDispenseVariant), clamped);
            }
        }

        [NetworkCallable]
        public void NetDispenseVariant(int drinkIndex)
        {
            if (!Networking.IsOwner(gameObject)) return;
            OwnerDispense(Mathf.Clamp(drinkIndex, 0, 3));
        }

        // ---- 带生成代次的权威回收请求（防止槽位复用后旧请求误删新物品） ----
        public void RequestReturnSlot(int slotIndex, int expectedGeneration, bool fromRecycleBin)
        {
            if (Networking.IsOwner(gameObject))
            {
                OwnerReturnSlot(slotIndex, expectedGeneration, fromRecycleBin);
                return;
            }
            SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(NetReturnSlotWithGen), slotIndex, expectedGeneration, fromRecycleBin);
        }

        [NetworkCallable]
        public void NetReturnSlotWithGen(int slotIndex, int expectedGeneration, bool fromRecycleBin)
        {
            if (!Networking.IsOwner(gameObject)) return;
            OwnerReturnSlot(slotIndex, expectedGeneration, fromRecycleBin);
        }

        public void RequestResetAllDrinks()
        {
            if (Networking.IsOwner(gameObject)) OwnerReturnAllDrinks(false);
            else SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(NetResetAllDrinks));
        }

        [NetworkCallable]
        public void NetResetAllDrinks()
        {
            if (Networking.IsOwner(gameObject)) OwnerReturnAllDrinks(false);
        }

        private int GetPoolOwnerPlayerId()
        {
            VRCPlayerApi owner = Networking.GetOwner(gameObject);
            return (owner != null && owner.IsValid()) ? owner.playerId : -1;
        }

        private void OwnerDispense(int drinkIndex)
        {
            double now = Networking.GetServerTimeInSeconds();
            if (now < syncedCooldownUntil) return;
            if (drinkPool == null || dispensePoint == null) return;

            if (drinkPool.gameObject != gameObject && !Networking.IsOwner(drinkPool.gameObject))
            {
                Networking.SetOwner(Networking.LocalPlayer, drinkPool.gameObject);
            }

            int poolOwnerId = GetPoolOwnerPlayerId();
            GameObject spawned = drinkPool.TryToSpawn();
            if (spawned == null && pooledDrinks != null)
            {
                // 池已满（4 罐/瓶）：仅回收未被任何玩家持有或新近拾取的旧物品，优先回收空瓶/空罐
                int candidateIdx = -1;
                for (int i = 0; i < pooledDrinks.Length; i++)
                {
                    VendingDrinkItem item = pooledDrinks[i];
                    if (item == null || !item.gameObject.activeSelf) continue;
                    if (item.IsProtectedFromPoolReclaim(poolOwnerId, false)) continue;
                    if (item.syncedConsumeStage >= VendingDrinkItem.STAGE_EMPTY)
                    {
                        candidateIdx = i;
                        break;
                    }
                    if (candidateIdx < 0) candidateIdx = i;
                }

                if (candidateIdx >= 0)
                {
                    ResetDrinkPhysicsAndReturn(pooledDrinks[candidateIdx]);
                    spawned = drinkPool.TryToSpawn();
                }
            }

            if (spawned == null)
            {
                syncedLastPoolFull = true;
                syncedCooldownUntil = now + 1.0;
                RequestSerialization();
                RefreshDisplay();
                return;
            }

            if (!Networking.IsOwner(spawned))
                Networking.SetOwner(Networking.LocalPlayer, spawned);

            spawned.transform.position = dispensePoint.position;
            spawned.transform.rotation = dispensePoint.rotation;

            Rigidbody rb = spawned.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.velocity = dispensePoint.forward * 0.42f;
                rb.angularVelocity = Vector3.zero;
            }

            syncedGenerationCounter++;
            VendingDrinkItem drinkComp = spawned.GetComponent<VendingDrinkItem>();
            if (drinkComp != null)
            {
                drinkComp.ResetForDispense(drinkIndex, syncedGenerationCounter);
            }

            syncedLastPoolFull = false;
            syncedLastDrinkIndex = drinkIndex;
            syncedDispenseCount++;
            syncedCooldownUntil = now + dispenseCooldownSeconds;
            RequestSerialization();
            RefreshDisplay();

            if (audioSettings != null) audioSettings.PlayVendingDispense();
        }

        private void OwnerReturnSlot(int slotIndex, int expectedGeneration, bool fromRecycleBin)
        {
            if (drinkPool == null || pooledDrinks == null) return;
            if (slotIndex < 0 || slotIndex >= pooledDrinks.Length) return;
            VendingDrinkItem item = pooledDrinks[slotIndex];
            if (item == null || !item.gameObject.activeSelf) return;

            // 代次校验：拒绝槽位复用后到达的过期回收请求
            if (expectedGeneration > 0 && item.syncedGeneration != expectedGeneration)
            {
                Debug.Log("[TokyoVending] Ignored stale recycle request for slot " + slotIndex +
                          " (expectedGen=" + expectedGeneration + ", currentGen=" + item.syncedGeneration + ").");
                return;
            }

            int poolOwnerId = GetPoolOwnerPlayerId();
            if (!fromRecycleBin && item.IsProtectedFromPoolReclaim(poolOwnerId, false))
            {
                return;
            }

            ResetDrinkPhysicsAndReturn(item);

            if (fromRecycleBin)
            {
                syncedRecycledCount++;
                syncedLastPoolFull = false;
                RequestSerialization();
                if (audioSettings != null) audioSettings.PlayRecycleChime();
                if (recycleBin != null) recycleBin.NotifyRecycledCountChanged(syncedRecycledCount);
            }
            RefreshDisplay();
        }

        private void OwnerReturnAllDrinks(bool forceEvenIfHeld)
        {
            if (drinkPool == null || pooledDrinks == null) return;
            int poolOwnerId = GetPoolOwnerPlayerId();
            for (int i = 0; i < pooledDrinks.Length; i++)
            {
                VendingDrinkItem item = pooledDrinks[i];
                if (item == null || !item.gameObject.activeSelf) continue;
                if (!forceEvenIfHeld && item.IsProtectedFromPoolReclaim(poolOwnerId, false)) continue;
                item.ForceDropIfHeld();
                ResetDrinkPhysicsAndReturn(item);
            }
            syncedLastPoolFull = false;
            RequestSerialization();
            RefreshDisplay();
        }

        private void ResetDrinkPhysicsAndReturn(VendingDrinkItem item)
        {
            if (item == null || drinkPool == null) return;
            Rigidbody rb = item.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            // 推进该槽位代次并归池，防止同代次残留消息生效
            if (Networking.IsOwner(item.gameObject))
            {
                item.syncedGeneration = ++syncedGenerationCounter;
                item.syncedIsHeld = false;
                item.syncedHolderPlayerId = -1;
            }
            drinkPool.Return(item.gameObject);
        }

        public void OnEraLeaving2026()
        {
            if (pooledDrinks != null)
            {
                for (int i = 0; i < pooledDrinks.Length; i++)
                {
                    if (pooledDrinks[i] != null)
                        pooledDrinks[i].ForceDropIfHeld();
                }
            }
            if (Networking.IsOwner(gameObject))
            {
                OwnerReturnAllDrinks(true);
            }
        }

        public override void OnPlayerLeft(VRCPlayerApi player)
        {
            if (!Networking.IsOwner(gameObject) || pooledDrinks == null) return;
            for (int i = 0; i < pooledDrinks.Length; i++)
            {
                VendingDrinkItem item = pooledDrinks[i];
                if (item != null && item.gameObject.activeSelf && item.transform.position.y < item.recycleHeightY)
                {
                    ResetDrinkPhysicsAndReturn(item);
                }
            }
        }

        public override void OnDeserialization()
        {
            RefreshDisplay();
            if (recycleBin != null) recycleBin.NotifyRecycledCountChanged(syncedRecycledCount);
        }

        public int GetActiveDrinkCount()
        {
            if (pooledDrinks == null) return 0;
            int n = 0;
            for (int i = 0; i < pooledDrinks.Length; i++)
            {
                if (pooledDrinks[i] != null && pooledDrinks[i].gameObject.activeSelf) n++;
            }
            return n;
        }

        private void RefreshDisplay()
        {
            bool busy = Networking.GetServerTimeInSeconds() < syncedCooldownUntil;
            if (dispenseLampRenderer != null)
                dispenseLampRenderer.sharedMaterial = busy ? lampBusyMat : lampReadyMat;

            if (statusDisplayText != null)
            {
                if (syncedLastPoolFull)
                {
                    statusDisplayText.text = "VENDING 2026 | POOL FULL (4/4 HELD)";
                    return;
                }
                string drinkName = "READY";
                if (syncedLastDrinkIndex == 0) drinkName = "GREEN TEA";
                else if (syncedLastDrinkIndex == 1) drinkName = "BLACK COFFEE";
                else if (syncedLastDrinkIndex == 2) drinkName = "CIDER";
                else if (syncedLastDrinkIndex == 3) drinkName = "MINERAL WATER";

                statusDisplayText.text = busy
                    ? ("DISPENSING: " + drinkName)
                    : ("VENDING 2026 | " + drinkName + " (#" + syncedDispenseCount + " / REC:" + syncedRecycledCount + ")");
            }
        }
    }
}
