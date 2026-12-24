using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Persistence;

namespace Hoshi
{
    // None of the reading desk, the private melody, photo controls or accessibility
    // choices are synchronised. Only HKConductor and the native pickups go online.
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class HKRoom : UdonSharpBehaviour
    {
        public HKConductor conductor;
        public HKSound sound;
        public Transform whale,calves,train,orrery,record,prize,crank;
        public Transform[] wheels;
        public GameObject mirror,souvenir;
        public GameObject[] expensive,labels;
        public Light portrait;
        public int language,volume,page,answer,detail,guide;
        public bool calm,lite,photo,invited,visited;
        public float dusk,elapsed,height;
        private bool demo,autoLite,loaded;
        // Bits of the existing packed settings changed locally before restoration.
        private int pendingSettings;
        private int demoPoint;
        private float nextNote,litUntil,closeHint,slow;
        private int keyLit=-1;
        private int idTime,idKeys,idView,idRead,idStars,idNotes,idArc,idDesk,idGuide,idAuto;
        private float localTime,pace;
        private float motion=1f;
        private bool steering;
        private int[] tune=new int[]{0,4,0,4,3};
        private float[] spark=new float[4];
        private int observed=-1;
        private int current=-1;
        private float logAt;
        private bool started;
        private float feedback;

        private void Start()
        {
            idTime=VRCShader.PropertyToID("_UdonHKTime");
            idKeys=VRCShader.PropertyToID("_UdonHKKeys");
            idView=VRCShader.PropertyToID("_UdonHKView");
            idRead=VRCShader.PropertyToID("_UdonHKRead");
            idStars=VRCShader.PropertyToID("_UdonHKStars");
            idNotes=VRCShader.PropertyToID("_UdonHKNotes");
            idArc=VRCShader.PropertyToID("_UdonHKArc");
            idDesk=VRCShader.PropertyToID("_UdonHKDesk");
            idGuide=VRCShader.PropertyToID("_UdonHKGuide");
            idAuto=VRCShader.PropertyToID("_UdonHKAuto");
            sound._Level(volume);
            Preferences();
            started=true;
            Debug.Log("HOSHI hall ready 1.1");
        }
        // Language, volume, detail, motion and photo choices live in this player's
        // own PlayerData. They are never written to a synced variable. A key that
        // does not exist yet, or holds an unknown layout, keeps the defaults.
        public override void OnPlayerRestored(VRCPlayerApi player)
        {
            if(!Utilities.IsValid(player)||!player.isLocal||loaded)return;
            loaded=true;
            int saved;
            if(PlayerData.TryGetInt(player,"Hoshi.Settings",out saved)&&saved>=0&&saved<=255
                &&(saved&3)<3&&((saved>>2)&3)<3&&((saved>>4)&3)<3){
                // Keep the choices the player can already see, but restore the rest.
                int merged=(saved&~pendingSettings)|(Packed()&pendingSettings);
                language=merged&3;volume=(merged>>2)&3;detail=(merged>>4)&3;
                calm=(merged&64)!=0;photo=(merged&128)!=0;
            }
            if(pendingSettings!=0)Store();
            pendingSettings=0;
            // A visitor can finish the guide without ever touching a setting.
            bool wasVisited=PlayerData.GetBool(player,"Hoshi.Visited");
            if(visited&&!wasVisited)PlayerData.SetBool("Hoshi.Visited",true);
            visited=visited||wasVisited;
            if(started){sound._Level(volume);Preferences();}
        }
        private int Packed()
        {
            return language|(volume<<2)|(detail<<4)|(calm?64:0)|(photo?128:0);
        }
        private void Store()
        {
            PlayerData.SetInt("Hoshi.Settings",Packed());
        }
        private void Preferences()
        {
            lite=detail==1||(detail==2&&autoLite);
            for(int i=0;i<expensive.Length;i++)expensive[i].SetActive(!lite);
            for(int i=0;i<labels.Length;i++)labels[i].SetActive(!photo);
            if(lite)mirror.SetActive(false);
        }
        private void OnControl(int code)
        {
            int changed=code==4?3:code==5?12:code==6?48:code==7?64:code==8?128:0;
            if(code==4)language=(language+1)%3;
            if(code==5){volume=(volume+1)%3;sound._Level(volume);}
            // Detail has three positions: full, light, automatic. The first two
            // behave exactly as before; automatic only lowers detail by itself.
            if(code==6){detail=(detail+1)%3;autoLite=false;slow=0;}
            if(code==7){calm=!calm;steering=true;}
            if(code==8)photo=!photo;
            if(code==9){
                if(!mirror.activeSelf){changed=48;detail=0;autoLite=false;}
                mirror.SetActive(!mirror.activeSelf);
            }
            if(changed!=0){
                if(loaded)Store();else pendingSettings|=changed;
            }
            Preferences();
            sound._Bell();
        }
        public void _Chime(int number)
        {
            keyLit=number;litUntil=Time.time+.397f;
            sound._Note(number);
        }
        public void _Press(int code)
        {
            if(!started||code<0||code>18)return;
            if(code<4){
                if(conductor.flight)return;
                if(code==3&&!conductor._Ready()){
                    closeHint=Time.time+3.74f;
                    sound._Bell();return;
                }
                conductor._Request(code);return;
            }
            if(code<10){OnControl(code);return;}
            if(code==10){
                page=(page+1)%6;
                sound._Page(page);return;
            }
            if(code==11){
                answer=0;demoPoint=0;demo=true;nextNote=Time.time;feedback=0;
                return;
            }
            int key=code-12;
            if(demo){demo=false;answer=0;}
            _Chime(key);
            if(answer==5)answer=0;
            if(key==tune[answer]){
                answer++;
                feedback=0;
            }
            else{
                feedback=Time.time+.71f;
                answer=key==tune[0]?1:0;
            }
            if(answer==5){
                invited=true;
                souvenir.SetActive(true);
                sound._Reward();
            }
        }
        private void Personal()
        {
            if(demo&&Time.time>=nextNote){
                _Chime(tune[demoPoint]);demoPoint++;
                nextNote=Time.time+.65f;
                if(demoPoint>=5)demo=false;
            }
            if(Time.time>=litUntil)keyLit=-1;
            if(invited){
                prize.localPosition=new Vector3(0,1.82f+.084f*Mathf.Sin(localTime*1.22f),.22f);
                prize.localRotation=Quaternion.Euler(8f,localTime*14f,3f);
            }
            if(sound.phonograph.isPlaying)
                record.localRotation=Quaternion.Euler(0,localTime*84f,0);
            VRCShader.SetGlobalVector(idRead,new Vector4(language,page,volume,answer));
            VRCShader.SetGlobalVector(idView,new Vector4(calm?1:0,lite?1:0,photo?1:0,mirror.activeSelf?1:0));
            VRCShader.SetGlobalVector(idDesk,new Vector4(keyLit,invited?1:0,demo?1:0,Time.time<feedback?1:0));
            VRCShader.SetGlobalVector(idGuide,new Vector4(guide,0,0,0));
            VRCShader.SetGlobalVector(idAuto,new Vector4(detail==2?1:0,0,0,0));
        }
        public void _Pose(float tick,float movement,float clock)
        {
            float phase=clock*.06544985f;
            float homeX=-.62f+2.61f*Mathf.Cos(phase);
            float homeY=9.64f+Mathf.Sin(phase*3)*.597f;
            float homeZ=32+1.66f*Mathf.Sin(phase*2);
            float turn=Mathf.Sin(phase)*8.7f;
            float phi=phase*3;
            Vector3 home=new Vector3(homeX,homeY,homeZ);
            // A non-linear orbit takes the animal over the players. No write to a
            // player's Transform, tracking space, camera, field of view or controls.
            float u=Mathf.SmoothStep(0,1,(tick-10.15f)/43.2f);
            float angle=u*6.2831853f;
            float orbit=Mathf.SmoothStep(0,1,tick/14.2f)*(1-Mathf.SmoothStep(0,1,(tick-46.46f)/11.84f));
            orbit*=movement;
            float flyX=1.1f-16.2f*Mathf.Sin(angle);
            float flyY=10.45f+6.48f*(.5f-.5f*Mathf.Cos(angle))+.97f*Mathf.Sin(phi);
            float flyZ=14.62f+14.6f*Mathf.Cos(angle)-7.63f*Mathf.Sin(angle);
            float approach=Mathf.Sin(Mathf.Clamp01((tick-1.5f)/25f)*Mathf.PI);
            var route=new Vector3(flyX+approach*6.22f,flyY-approach*1.81f,flyZ-approach*5.62f);
            whale.localPosition=Vector3.Lerp(home,route,orbit);
            Quaternion target=Quaternion.Euler(
                Mathf.Sin(phi)*4.8f+Mathf.Sin(angle-1.1f)*orbit*13f,
                -angle*57.29578f+turn*(1-orbit)-orbit*14*Mathf.Cos(angle),
                2.6f+Mathf.Cos(phi)*3.3f-orbit*8.2f*Mathf.Sin(angle*2));
            if(calm||orbit<.001f)target=Quaternion.Euler(Mathf.Sin(phi)*4.8f,turn,2.6f+Mathf.Cos(phi)*3.3f);
            if(steering){
                whale.localRotation=Quaternion.RotateTowards(whale.localRotation,target,Time.deltaTime*24);
                if(Quaternion.Angle(whale.localRotation,target)<.1f)steering=false;
            }
            else whale.localRotation=target;
            calves.localPosition=new Vector3(2*Mathf.Cos(phi),1.94f*Mathf.Sin(phase*2)+orbit*3,-orbit*14);
            calves.localRotation=Quaternion.Euler(0,6*Mathf.Sin(phase)+orbit*66,0);
            float pos=(Mathf.Repeat(clock/48f+.37f,1)-.5f)*320;
            train.localPosition=new Vector3(pos,2.176f,79.5f+pos*.0524078f);
            orrery.localRotation=Quaternion.Euler(14,localTime*13f+tick*5f,18);
            crank.localRotation=Quaternion.Euler(0,0,-localTime*14f-tick*11f);
        }
        private void Update()
        {
            if(!started)return;
            float dt=Mathf.Min(.12f,Time.deltaTime);
            // Automatic detail: a sustained frame time under about 46 FPS lowers the
            // detail once. It never raises detail again on its own.
            if(detail==2&&!autoLite&&Time.time>12f){
                slow=dt>.0215f?slow+dt:Mathf.Max(0,slow-dt*.6f);
                if(slow>4.5f){autoLite=true;Preferences();sound._Bell();}
            }
            motion=Mathf.MoveTowards(motion,calm?0:1,dt*.46f);
            localTime+=dt*(.22f+.78f*motion);
            Personal();
            int bits=conductor.score;
            int wind=bits&3;
            int rail=(bits>>2)&3;
            int surf=(bits>>4)&3;
            bool ready=wind>0&&rail>0&&surf>0;
            bool flying=conductor.flight;
            elapsed=flying?Mathf.Clamp(conductor._Seconds(conductor.flightZero)-1.2f,-1.2f,58.6f):0;
            // First visit only: the directions plate lights the step the player is
            // on and the visit is remembered once the crossing has been seen.
            if(!visited&&flying&&elapsed>16f){visited=true;if(loaded)PlayerData.SetBool("Hoshi.Visited",true);}
            guide=visited?-1:flying?2:ready?1:0;
            float musicTime=bits==0?0:conductor._Seconds(conductor.loopZero);
            float clock=(float)(Networking.GetServerTimeInSeconds()%96.0);
            float tick=Mathf.Max(0,elapsed);
            float transition=Mathf.SmoothStep(0,1,tick/14.65f);
            dusk=conductor.night?1-transition:transition;
            float swell=Mathf.SmoothStep(0,1,tick/10f)*(1-Mathf.SmoothStep(0,1,(tick-43.95f)/14.65f));
            if(observed!=conductor.revision){
                for(int i=0;i<3;i++){
                    if(observed>=0&&!flying&&((current>>(2*i))&3)!=((bits>>(2*i))&3)&&bits>0){
                        sound._Press(i);spark[i]=1;
                    }
                }
                if(flying&&observed>=0&&elapsed<=.42f){sound._Press(3);spark[3]=1;}
                if(flying||ready)closeHint=0;
                observed=conductor.revision;current=bits;
            }
            sound._Mix(bits,flying,!conductor.night,observed,musicTime,elapsed,dusk);
            _Pose(tick,motion,clock);
            pace+=dt;
            if(pace>.042f){
                pace=0;
                portrait.color=Color.Lerp(new Color(1,.85f,.69f),new Color(.47f,.69f,1),dusk);
                portrait.intensity=.91f-.093f*dusk;
                for(int i=0;i<3;i++){
                    int k=(bits>>(i*2))&3;
                    if(k>0){
                        float ag=flying?tick:musicTime;
                        wheels[i].localRotation=Quaternion.Euler(0,0,-ag*(i==1?49.1468f:24.5734f)-k*28f);
                    }
                }
            }
            for(int i=0;i<4;i++)spark[i]=Mathf.Max(0,spark[i]-dt*.88f);
            float pulse=Mathf.Exp(-Mathf.Repeat((flying?tick:musicTime)*1.09215f,1)*5.3f);
            VRCShader.SetGlobalVector(idTime,new Vector4(tick,dusk,swell,localTime));
            VRCShader.SetGlobalVector(idKeys,new Vector4(wind>0?1:0,rail>0?1:0,surf>0?1:0,ready?1:0));
            VRCShader.SetGlobalVector(idStars,new Vector4(wind,rail,surf,flying?1:0));
            VRCShader.SetGlobalVector(idNotes,new Vector4(spark[0]+pulse,spark[1]+pulse,spark[2]+pulse,spark[3]+pulse));
            VRCShader.SetGlobalVector(idArc,new Vector4((Time.time<closeHint?1:0),conductor.night?1:0,ready?1:0,elapsed));
            if(logAt<2 && Time.time>5+logAt*17){
                var me=Networking.LocalPlayer;
                if(Utilities.IsValid(me)){
                    logAt++;
                    var head=me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
                    height=head.position.y-me.GetPosition().y;
                    Debug.Log("HOSHI local sample="+logAt+" vr="+me.IsUserInVR()+" room="+VRCPlayerApi.GetPlayerCount()+
                        " owner="+Networking.IsOwner(conductor.gameObject)+" headValid="+(height>.08f&&height<8)+" score="+bits+
                        " detail="+detail+" guide="+guide+" visited="+visited+" stored="+loaded);
                }
            }
        }
    }
}
