using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon.Common.Interfaces;

namespace Hoshi
{
    // One authority for the three cylinder selectors and the concert clock.
    // Players send an intent to the owner. No caller ever takes the score
    // away from another player in the interactive world.
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class HKConductor : UdonSharpBehaviour
    {
        [UdonSynced] public int score;
        [UdonSynced] public int revision;
        [UdonSynced] public int loopZero;
        [UdonSynced] public int flightZero;
        [UdonSynced] public bool flight;
        [UdonSynced] public bool night;

        private float[] again=new float[4];
        private float commonGate;
        private float nextPoll;
        private bool moved;

        public float _Seconds(int origin)
        {
            double ms=(double)Networking.GetServerTimeInMilliseconds()-(double)origin;
            if(ms<-2147483648.0)ms+=4294967296.0;
            if(ms>2147483647.0)ms-=4294967296.0;
            return (float)(ms*.001);
        }
        public bool _Ready()
        {
            return (score&3)>0 && (score&12)>0 && (score&48)>0;
        }
        public void _Request(int channel)
        {
            if(channel<0||channel>3||flight)return;
            if(Networking.IsOwner(gameObject))Select(channel);
            else if(channel==0)SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(Wind));
            else if(channel==1)SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(Track));
            else if(channel==2)SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(Tide));
            else SendCustomNetworkEvent(NetworkEventTarget.Owner,nameof(Ring));
        }
        public void Wind(){Select(0);}
        public void Track(){Select(1);}
        public void Tide(){Select(2);}
        public void Ring(){Select(3);}
        private void Select(int channel)
        {
            if(!Networking.IsOwner(gameObject)||flight||Time.time<again[channel]||Time.time<commonGate)return;
            if(channel==3){
                if(!_Ready())return;
                flightZero=Networking.GetServerTimeInMilliseconds();
                flight=true;
            }
            else {
                if(score==0)loopZero=Networking.GetServerTimeInMilliseconds();
                int shift=channel*2;
                int current=(score>>shift)&3;
                int next=1+current%3;
                score=(score&~(3<<shift))|(next<<shift);
            }
            again[channel]=Time.time+.48f;
            Commit();
        }
        private void Commit()
        {
            revision++;
            RequestSerialization();
            Debug.Log("HOSHI score commit rev="+revision+" chord="+score+" flight="+flight+" night="+night);
        }
        public override void OnDeserialization()
        {
            Debug.Log("HOSHI score receive rev="+revision+" chord="+score+" flight="+flight+" night="+night);
        }
        public override void OnOwnershipTransferred(VRCPlayerApi player)
        {
            // Do not overwrite the last authoritative state while the new owner
            // receives pending updates. The time origin stays unchanged.
            commonGate=Time.time+.55f;
            moved=true;
            Debug.Log("HOSHI score transfer owner="+Networking.IsOwner(gameObject)+" rev="+revision);
        }
        private void Update()
        {
            if((!flight&&!moved)||Time.time<nextPoll||Time.time<commonGate)return;
            nextPoll=Time.time+.12f;
            if(!Networking.IsOwner(gameObject)){moved=false;return;}
            if(flight&&_Seconds(flightZero)>=59.8f){
                flight=false;
                night=!night;
                score=0;
                commonGate=Time.time+.55f;
                Commit();
            }
            else if(moved)RequestSerialization();
            moved=false;
        }
    }
}
