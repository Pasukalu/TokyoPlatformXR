using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// WP-06UI 精简可靠版原版候车长椅 VRCStation 座椅控制器。
    /// - 优先依赖 VRChat 原生 VRCStation 多人占用与竞争处理，不叠床架屋额外网络同步。
    /// - 支持本地玩家的「座椅互动开关」：仅设置本地 DisableInteractive，绝不禁用公共 VRCStation 或影响其他玩家。
    /// - 时代切换前对本地正在就座的玩家安全退出至离开点，避免被禁用物体困住。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class StationSeatController : UdonSharpBehaviour
    {
        public VRC.SDK3.Components.VRCStation vrcStation;
        public StationTrainController trainController;
        public int seatEra = 2026;

        private bool _isLocalSeated = false;
        private bool _localInteractEnabled = true;
        private int _localObservedOccupantId = -1;

        public override void Interact()
        {
            if (!_localInteractEnabled) return;
            VRCPlayerApi local = Networking.LocalPlayer;
            if (local == null || !local.IsValid() || vrcStation == null) return;

            // 若本客户端已知另一名玩家正占用，避免无意义触发；最终竞争仍由 VRChat 原生 Station 仲裁
            if (_localObservedOccupantId >= 0 && _localObservedOccupantId != local.playerId) return;

            vrcStation.UseStation(local);
        }

        public override void OnStationEntered(VRCPlayerApi player)
        {
            if (player == null || !player.IsValid()) return;
            _localObservedOccupantId = player.playerId;
            if (player.isLocal)
            {
                _isLocalSeated = true;
                if (trainController != null && seatEra == 2026) trainController.SetLocalSeatedState(true);
            }
        }

        public override void OnStationExited(VRCPlayerApi player)
        {
            if (player != null && player.isLocal)
            {
                _isLocalSeated = false;
                if (trainController != null) trainController.SetLocalSeatedState(false);
            }
            if (player == null || player.playerId == _localObservedOccupantId)
            {
                _localObservedOccupantId = -1;
            }
        }

        public override void OnPlayerLeft(VRCPlayerApi player)
        {
            if (player != null && player.playerId == _localObservedOccupantId)
            {
                _localObservedOccupantId = -1;
            }
        }

        /// <summary>
        /// 仅影响本地玩家是否显示座椅交互提示及可点击坐下，绝不禁用 VRCStation 组件或影响他人。
        /// </summary>
        public void SetLocalSeatInteractionEnabled(bool enabled)
        {
            _localInteractEnabled = enabled;
            DisableInteractive = !enabled;
        }

        public void ForceSafeExitLocalPlayer()
        {
            if (!_isLocalSeated || vrcStation == null) return;
            VRCPlayerApi local = Networking.LocalPlayer;
            if (local != null && local.IsValid())
            {
                Debug.Log("[TokyoSeat] Safely exiting local player from seat before era swap: " + gameObject.name);
                vrcStation.ExitStation(local);
            }
            _isLocalSeated = false;
            _localObservedOccupantId = -1;
            if (trainController != null) trainController.SetLocalSeatedState(false);
        }
    }
}
