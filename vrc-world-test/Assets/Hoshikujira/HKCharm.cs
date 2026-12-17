using UnityEngine;
using UdonSharp;
using VRC.SDKBase;
using VRC.SDK3.Components;

namespace Hoshi
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class HKCharm : UdonSharpBehaviour
    {
        public VRCPickup token;
        public VRCObjectSync motion;
        public HKRoom room;
        public GameObject star;
        public Vector3 nest;
        private float due,check,ready;
        public override void OnPickup(){due=0;}
        public override void OnPickupUseDown()
        {
            if(!token.IsHeld||Time.time<ready)return;
            ready=Time.time+.42f;
            star.SetActive(!star.activeSelf);
            room._Chime(6);
        }
        public override void OnDrop()
        {
            due=Time.time+25f;
            star.SetActive(false);
        }
        private void Update()
        {
            if(Time.time<check)return;
            check=Time.time+.48f;
            if(token.IsHeld||!Networking.IsOwner(gameObject))return;
            float d=Vector3.Distance(transform.position,nest);
            if(d<.12f){due=0;return;}
            if(due==0)due=Time.time+25f;
            if(Time.time>=due||transform.position.y<-.73f||d>40){
                star.SetActive(false);
                motion.Respawn();
                due=0;
            }
        }
    }
}
