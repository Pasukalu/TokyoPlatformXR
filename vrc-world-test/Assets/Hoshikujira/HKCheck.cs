using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace Hoshi
{
    // This behaviour is added ONLY to the separately named, unlinked local QA
    // copy. The production descriptor, inputs and conductor have no test mode.
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class HKCheck : UdonSharpBehaviour
    {
        public HKRoom room;
        public HKConductor master;
        public HKKey[] keys;
        private float wait,poll,created;
        private int last=-1,previous=-1;
        private bool initial,first,guest,handed,done,haveRead;
        private int stage;
        private bool moving,tracked;
        private Vector3 firstHead;

        private void Start(){created=Time.time;wait=created+2.55f;}
        private void Log(string action)
        {
            Debug.Log("HOSHI QA "+action+" n="+VRCPlayerApi.GetPlayerCount()+" role="+(first?1:2)+
                " own="+Networking.IsOwner(master.gameObject)+" rev="+master.revision+" chord="+master.score+
                " live="+master.flight+" night="+master.night+" lang="+room.language+" lite="+room.lite+
                " sec="+(int)room.elapsed+" vr="+Networking.LocalPlayer.IsUserInVR()+" tracks="+tracked+" motion="+moving);
        }
        private void Update()
        {
            if(done||Time.time<poll||Time.time<wait)return;
            poll=Time.time+.24f;
            var me=Networking.LocalPlayer;
            if(!Utilities.IsValid(me))return;
            int n=VRCPlayerApi.GetPlayerCount();
            var head=me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
            if(!initial){
                first=Networking.IsOwner(master.gameObject);
                firstHead=head;initial=true;
                if(first)keys[4].Interact();
                else keys[6].Interact();
                Log("joined");
            }
            if(me.IsUserInVR()){
                var left=me.GetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand).position;
                var right=me.GetTrackingData(VRCPlayerApi.TrackingDataType.RightHand).position;
                if(Vector3.Distance(head,firstHead)>.028f)moving=true;
                float span=Vector3.Distance(left,right);
                tracked=span>.075f&&span<2.5f&&Vector3.Distance(left,head)>.065f&&Vector3.Distance(right,head)>.065f;
            }
            if(n!=previous || master.revision!=last){
                previous=n;last=master.revision;
                Log("observed");
                wait=Time.time+1.01f;
                return;
            }
            if(n>1)guest=true;
            if(master.flight){
                if(!first&&!handed&&room.elapsed>8f&&room.elapsed<40f&&n==2){
                    handed=true;Log("handoff-request");
                    Networking.SetOwner(me,master.gameObject);
                }
                if(room.elapsed>=stage*10f){
                    Log("sample");stage++;
                }
                return;
            }
            if(master.night){
                if(!haveRead){
                    haveRead=true;Log("finished");wait=Time.time+1.0f;return;
                }
                if(guest&&master.score==0&&first){keys[2].Interact();wait=Time.time+1.55f;return;}
                if(!guest||master.score==16){Log("end");done=true;}
                return;
            }
            if(master.score==0&&first){keys[0].Interact();wait=Time.time+1.68f;return;}
            if(Time.time-created<10.2f&&n<2)return;
            if((!first||n==1)&&master.score==1){keys[1].Interact();wait=Time.time+1.68f;return;}
            if(first&&master.score==5){keys[2].Interact();wait=Time.time+1.68f;return;}
            if((!first||n==1)&&master.score==21){keys[3].Interact();wait=Time.time+1.68f;}
        }
    }
}
