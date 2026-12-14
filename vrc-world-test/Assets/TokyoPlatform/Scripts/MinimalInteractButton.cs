using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// WP-06B-1 最小测试世界 UdonSharp 互动按钮：
    /// 桌面键鼠点击或 VR 手柄扳机触发 Interact()，切换目标物体显隐并记录日志。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class MinimalInteractButton : UdonSharpBehaviour
    {
        public GameObject toggleTarget;
        public int interactCount;

        public override void Interact()
        {
            interactCount++;
            if (toggleTarget != null)
            {
                toggleTarget.SetActive(!toggleTarget.activeSelf);
            }
            Debug.Log("[TokyoPlatform] MinimalInteractButton triggered, count=" + interactCount);
        }
    }
}
