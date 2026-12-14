using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// WP-06P 修复版出生点、跌落恢复与按目标时代严格校验的安全恢复控制器。
    /// 修复 WP-06UI 遗留隐患：
    /// 1. RespawnLocalPlayer() 与跌落恢复始终以当前真实时代执行安全校验，不再默认 2026 或跳过校验。
    /// 2. 增设多处预先静态校验通过的备用安全点 verifiedEmergencyFallbacks。
    /// 3. FindNearestValidSafePoint() 绝不返回已判定不安全的 spawnPoint；若全部候选均失败则中止传送并记录告警。
    /// 4. 切时代时保留安全位置玩家的原有位置与水平朝向，绝不强制旋转视角或震动摄像机。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class SpawnRecoveryController : UdonSharpBehaviour
    {
        [Header("Era & Spawn References")]
        public TokyoEraController eraController;
        public Transform spawnPoint;
        public Transform[] localSafePoints;
        public Transform[] verifiedEmergencyFallbacks;

        [Header("Era Obstacle Colliders for Overlap Check")]
        public BoxCollider[] era2026Obstacles;
        public BoxCollider[] era2126Obstacles;

        [Header("Platform Walk Bounds (Unity Coords)")]
        public float minSafeX = -3.6f;
        public float maxSafeX = 3.6f;
        public float minSafeZ = -53.6f;
        public float maxSafeZ = 53.6f;
        public float fallRespawnY = -4.5f;
        public float obstacleMargin = 0.28f;

        private float _nextFallCheckTime = 0f;

        void Update()
        {
            if (Time.time < _nextFallCheckTime) return;
            _nextFallCheckTime = Time.time + 1.0f;

            VRCPlayerApi local = Networking.LocalPlayer;
            if (local == null || !local.IsValid()) return;

            Vector3 pos = local.GetPosition();
            if (pos.y < fallRespawnY)
            {
                int activeEra = GetCurrentActiveEra();
                Debug.Log("[TokyoSafety] Local player fell below threshold (" + pos.y.ToString("F2") + ") in era " + activeEra + ", recovering safely.");
                RespawnLocalPlayerInEra(activeEra, false);
            }
        }

        public int GetCurrentActiveEra()
        {
            if (eraController != null)
            {
                return (eraController.syncedCurrentEra == TokyoEraController.ERA_2126)
                    ? TokyoEraController.ERA_2126
                    : TokyoEraController.ERA_2026;
            }
            return TokyoEraController.ERA_2026;
        }

        public void RespawnLocalPlayer()
        {
            RespawnLocalPlayerInEra(GetCurrentActiveEra(), true);
        }

        public void RespawnLocalPlayerInEra(int targetEra, bool alignToSpawnRotation)
        {
            VRCPlayerApi local = Networking.LocalPlayer;
            if (local == null || !local.IsValid()) return;

            Transform target = null;
            if (spawnPoint != null && IsPositionSafeInEra(spawnPoint.position, targetEra))
            {
                target = spawnPoint;
            }
            else
            {
                Vector3 refPos = (spawnPoint != null) ? spawnPoint.position : local.GetPosition();
                target = FindNearestValidSafePoint(refPos, targetEra);
            }

            if (target == null)
            {
                Debug.LogWarning("[TokyoSafety] Respawn aborted: no validated safe point available in era " + targetEra);
                return;
            }

            Quaternion rot = alignToSpawnRotation ? target.rotation : local.GetRotation();
            local.TeleportTo(
                target.position,
                rot,
                VRC_SceneDescriptor.SpawnOrientation.Default,
                false);
        }

        public void EnsureLocalPlayerSafeAfterEraSwitch(int targetEra)
        {
            VRCPlayerApi local = Networking.LocalPlayer;
            if (local == null || !local.IsValid()) return;

            Vector3 pos = local.GetPosition();
            if (IsPositionSafeInEra(pos, targetEra))
            {
                // 玩家所在位置在目标时代仍然安全：完整保留原有位置与朝向
                return;
            }

            Transform best = FindNearestValidSafePoint(pos, targetEra);
            if (best == null)
            {
                Debug.LogWarning("[TokyoSafety] Era switch recovery skipped: no validated safe point in era " + targetEra);
                return;
            }

            Debug.Log("[TokyoSafety] Relocating local player from unsafe position to validated safe point: " + best.name);
            // 保持玩家原有水平朝向，避免强制旋转视角引起 VR 不适
            Quaternion keepRot = local.GetRotation();
            local.TeleportTo(
                best.position,
                keepRot,
                VRC_SceneDescriptor.SpawnOrientation.Default,
                false);
        }

        public bool IsPositionSafeInEra(Vector3 pos, int era)
        {
            // 1. 站台平面边界与合理高度检查
            if (pos.y < -0.45f || pos.y > 4.2f) return false;
            if (pos.x < minSafeX || pos.x > maxSafeX || pos.z < minSafeZ || pos.z > maxSafeZ) return false;

            // 2. 地面碰撞体检查（向下射线验证下方存在实体站台地面，排除 Trigger）
            Vector3 rayOrigin = new Vector3(pos.x, pos.y + 0.45f, pos.z);
            if (!Physics.Raycast(rayOrigin, Vector3.down, 1.8f, ~0, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            // 3. 目标时代障碍物碰撞体与安全间距检查
            BoxCollider[] list = (era == TokyoEraController.ERA_2126) ? era2126Obstacles : era2026Obstacles;
            if (list != null)
            {
                Vector3 probeLow = new Vector3(pos.x, pos.y + 0.35f, pos.z);
                Vector3 probeMid = new Vector3(pos.x, pos.y + 1.10f, pos.z);
                for (int i = 0; i < list.Length; i++)
                {
                    BoxCollider col = list[i];
                    if (col == null || !col.enabled || col.isTrigger || !col.gameObject.activeInHierarchy) continue;
                    Bounds b = col.bounds;
                    b.Expand(obstacleMargin * 2f);
                    if (b.Contains(probeLow) || b.Contains(probeMid))
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        public Transform FindNearestValidSafePoint(Vector3 pos, int targetEra)
        {
            Transform nearest = FindNearestValidInArray(localSafePoints, pos, targetEra);
            if (nearest != null) return nearest;

            // 校验主出生点
            if (spawnPoint != null && IsPositionSafeInEra(spawnPoint.position, targetEra))
            {
                return spawnPoint;
            }

            // 校验预先验证通过的紧急备用安全位置
            Transform backup = FindNearestValidInArray(verifiedEmergencyFallbacks, pos, targetEra);
            if (backup != null) return backup;

            // 绝不返回已判定不安全的位置
            return null;
        }

        private Transform FindNearestValidInArray(Transform[] candidates, Vector3 pos, int targetEra)
        {
            if (candidates == null) return null;
            Transform nearest = null;
            float bestDistSq = 999999f;
            for (int i = 0; i < candidates.Length; i++)
            {
                Transform t = candidates[i];
                if (t == null) continue;
                if (!IsPositionSafeInEra(t.position, targetEra)) continue;
                float d = (t.position - pos).sqrMagnitude;
                if (d < bestDistSq)
                {
                    bestDistSq = d;
                    nearest = t;
                }
            }
            return nearest;
        }
    }
}
