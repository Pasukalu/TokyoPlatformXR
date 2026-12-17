using UnityEngine;
using UdonSharp;

namespace Hoshi
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class HKKey : UdonSharpBehaviour
    {
        public HKRoom room;
        public int code;
        private float ready;
        public override void Interact()
        {
            if(Time.time<ready)return;
            ready=Time.time+(code>=12&&code<19?.135f:code<4?.49f:.31f);
            room._Press(code);
        }
    }
}
