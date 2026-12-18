using UnityEngine;
using UnityEngine.UI;
using System;
using System.Reflection;

namespace Koenji.Editor
{
    // Deterministic samples only. No claims about the PICO optical tracker.
    public static class V55GestureProof
    {
        const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
        static T Read<T>(object o,string name)=>(T)o.GetType().GetField(name,Flags).GetValue(o);
        static object Call(object o,string name,params object[] args)=>o.GetType().GetMethod(name,Flags).Invoke(o,args);
        static void Check(bool ok,string label) { if(!ok) throw new Exception("V55GESTURE failed "+label); }
        static void Palm(Vector3[] pts,bool left,Vector3 center,Vector3 x,Vector3 y,bool fist=false)
        {
            var across=left?-x:x;
            pts[0]=center-y*.052f;pts[1]=center;
            pts[2]=center+across*(fist?.02f:.079f);
            for(int j=0;j<4;j++)pts[3+j]=center+across*((1.5f-j)*.016f)+y*(fist?.024f:.114f);
            pts[7]=center+across*.033f+y*.046f;pts[8]=center-across*.033f+y*.046f;
        }
        public static void PostClick(StationGame g,BoxCollider target,int hand)
        {
            var i=Read<RailInput>(g,"input");
            var cam=g.view.transform;
            Vector3 src=cam.position+cam.forward*.16f-cam.up*.14f;
            var ray=new Ray(src,target.bounds.center-src);
            var signal=new HandSignal{tuning=g.gestureSettings};
            i.hand=true;i.gaze=false;i.pointer=hand;i.nearValid=false;
            Physics.SyncTransforms();int fires=0;
            for(int frame=0;frame<35;frame++){
                bool pinch=frame>=8 && frame<24;
                signal.Sample(true,ray,pinch?.88f:0,pinch,pinch?.015f:.060f,1f/90f);
                i.began=signal.Began;i.released=signal.Released;i.pressed=signal.Down;
                var hit=Call(g,"Pick",signal.Aim,ray.GetPoint(1.2f)) as Collider;
                Check(hit==target,"hit "+target.name);
                if((bool)Call(g,"ReleasedOn",hit.name)){fires++;g.Touch(hit);break;}
            }
            Check(fires==1,"one action");
            i.began=i.pressed=i.released=false;
            Debug.Log("V55POSTSIM pointer="+hand+" target="+target.name+" page="+g.PostOffice.page);
        }
        public static void Run(StationGame g,RailBoard board,RailInput input)
        {
            g.CheckEra(2026);g.CloseEndingCheck();g.ResetItems();g.Home();g.SkipTutorial(true);
            var cam=g.view.transform;
            var x=cam.right;var y=Vector3.up;var at=cam.position+cam.forward*.34f-y*.11f;
            var m=Read<GestureIntent>(g,"intent");
            var t=g.gestureSettings;
            const float dt=1f/90f;
            void Frame() =>Call(g,"SampleHands",dt);
            void Shot(string label)=>PlayCheck.Capture(g,label,cam.position,cam.position,true);
            void BothOff(){
                input.leftTracked=input.rightTracked=false;
                for(int i=0;i<25;i++)Frame();
            }
            int falseHits=0,misses=0,opens=0,closes=0,takes=0,drops=0,clicks=0;
            int downAt=-1,upAt=-1,openAt=-1,takeAt=-1,dropAt=-1;
            for(int j=0;j<20;j++){
                // Ticket is dropped at the simulated hand. Clear it before testing the independent wrist gesture.
                g.ResetItems();
                bool left=j%2==0;
                input.leftTracked=left; input.rightTracked=!left;
                input.hand=true;input.gaze=false;input.pointer=left?1:2;
                input.ray=new Ray(cam.position,cam.forward);
                var p=left?input.leftPoints:input.rightPoints;
                var wrist=at+x*(left?-.1f:.1f);
                Palm(p,left,wrist,x,y);
                for(int n=0;n<56;n++)Frame();
                if(g.MenuOpen)falseHits++;
                if(j==0)Shot("wrist-key");
                Palm(p,left,wrist+x*(left?t.ringShift:-t.ringShift),x,y);
                for(int n=1;n<=29;n++){
                    bool before=g.MenuOpen;Frame();
                    if(!before && g.MenuOpen){opens++;openAt=n;}
                    if(before && !g.MenuOpen)falseHits++;
                }
                if(!g.MenuOpen){misses++;g.CheckPanel(0);}
                Canvas.ForceUpdateCanvases();
                var btn=Read<Image[]>(board,"keys")[9];
                var point=btn.rectTransform.TransformPoint(btn.rectTransform.rect.center);
                var ray=new Ray(cam.position,point-cam.position);
                var signal=new HandSignal{tuning=t};
                int cycle=0;
                for(int n=0;n<55;n++){
                    bool close=n>=8 && n<45;
                    signal.Sample(true,ray,close?.9f:0,close,close?.014f:.065f,dt);
                    if(signal.Began)downAt=n-7;if(signal.Released)upAt=n-44;
                    int hit=board.Point(signal.Aim,out _);
                    input.pressed=signal.Down;input.began=signal.Began;input.released=signal.Released;
                    bool fire=(bool)Call(g,"ReleasedOn",hit==13?"button13":"");
                    if(fire){cycle++;clicks++;if(n<45)falseHits++;g.Command(13);}
                }
                if(cycle==0 || g.MenuOpen)misses++;
                if(cycle>1)falseHits+=cycle-1;
                if(!g.MenuOpen)closes++;
                BothOff();
                g.ResetItems();var col=g.FindSite("Item_Ticket_2026");
                Check((at-col.bounds.center).magnitude>.25f,"reset clears hand space");
                col.transform.position+=at-col.bounds.center;Physics.SyncTransforms();
                Check((at-col.bounds.center).magnitude<.001f,"fixture ticket centre");
                input.leftTracked=left;input.rightTracked=!left;
                Palm(p,left,at,x,cam.forward);
                for(int n=0;n<10;n++)Frame();
                Palm(p,left,at,x,cam.forward,true);
                for(int n=1;n<30;n++){
                    bool before=g.HasItem;Frame(); if(!before && g.HasItem){takes++;takeAt=n;}
                    if(g.MenuOpen)falseHits++;
                }
                if(!g.HasItem)misses++;
                if(j==0) {
                    input.leftTracked=false;
                    for(int n=0;n<12;n++)Frame();
                    Check(g.HasItem && !m.gripValid,"brief loss keeps prop");
                    input.leftTracked=true; Frame();
                }
                Palm(p,left,at+x*.07f,x,cam.forward);
                for(int n=1;n<=20;n++){
                    bool before=g.HasItem;Frame();if(before && !g.HasItem){drops++;dropAt=n;}
                    if(!before && g.HasItem)falseHits++;
                }
                if(g.HasItem)misses++;
                BothOff();
            }
            g.ResetItems();
            Debug.Log("V55GESTURE simulated Hz=90 trials=20 opens="+opens+" closes="+closes+" UI="+clicks+" takes="+takes+" drops="+drops+" false="+falseHits+" miss="+misses+
                " framesAfterThreshold wrist="+openAt+" indexDown="+downAt+" indexUp="+upAt+" take="+takeAt+" drop="+dropAt);
            Check(opens==20 && closes==20 && clicks==20 && takes==20 && drops==20 && falseHits==0 && misses==0,"repeated interactions");
            // A passing palm, head sway, a closed hand returning to tracking and a competing
            // near object must not open a menu. Only an intentional inward stroke may open it.
            var wristTest=new GestureIntent();
            var sample=new Vector3[9];
            Palm(sample,true,at,x,y);
            var pose=HandPose55.Read(sample,true,true,cam.position,t);
            var space=new HandContext55{eye=cam.position,right=x,forward=cam.forward,pointingHand=1};
            void HoldFor(int n){
                for(int j=0;j<n;j++){
                    wristTest.Step(pose,default,space,t,dt);
                    if(wristTest.fired!=HandEvent55.None)throw new Exception("unexpected wrist event");
                }
            }
            HoldFor(10);Check(!wristTest.consumed,"brief palm");
            space.nearLeft=1; HoldFor(56);Check(!wristTest.consumed,"item before wrist");
            space.nearLeft=0;space.ui=true;HoldFor(60);Check(!wristTest.consumed,"UI before wrist");
            space.ui=false;HoldFor(65);Check(wristTest.ringVisible,"wrist armed");
            space.eye+=x*t.ringShift;pose.wrist+=x*t.ringShift;HoldFor(24);
            pose=default;HoldFor(1);Check(!wristTest.ringVisible,"wrist lost");
            var missingThumb=511 & ~(1<<2);
            Palm(sample,true,at,x,y,true);
            pose=HandPose55.Read(sample,false,true,cam.position,t,missingThumb);
            Check(pose.grabOnly && pose.fist && !pose.spread && !pose.facing,"limited pose");
            Check(!HandPose55.Read(sample,false,true,cam.position,t,missingThumb & ~(1<<1)).valid,"missing palm");
            space.nearLeft=1;HoldFor(50);Check(wristTest.action==HandAction55.None,"closed reentry");
            Palm(sample,true,at,x,y);
            pose=HandPose55.Read(sample,true,true,cam.position,t);HoldFor(14);
            Palm(sample,true,at,x,y,true);
            pose=HandPose55.Read(sample,false,true,cam.position,t,missingThumb);
            HoldFor(10);wristTest.Step(pose,default,space,t,dt);
            Check(wristTest.fired==HandEvent55.Take,"occluded thumb after open");
            Debug.Log("V55WRIST PASS short palm, near, UI, sway, loss, closed reentry and partial fist");
            var a=new GestureIntent();var ctx=new HandContext55{eye=cam.position,right=x,forward=cam.forward,motion=true,snap=true};
            var neutral=new HandPose55 {valid=true,indexGap=.068f,midGap=.077f,pinkGap=.11f,thumb=at,middle=at,palm=at};
            HandPose55 l=neutral,r=neutral;
            void Step(int n) { for(int i=0;i<n;i++)a.Step(l,r,ctx,t,dt); }
            Step(30);
            l.midGap=.012f;l.upward=true;Step(14);
            l.thumb+=cam.forward*.115f;l.middle+=cam.forward*.115f; Step(20);
            Check(a.move.y>.5f && a.turn==0,"left move");
            ctx.ui=true; Step(2); Check(a.move==default,"stop on UI");
            ctx.menu=true;ctx.ui=false;Step(35);Check(a.action==HandAction55.None,"no move in menu");
            ctx.menu=false;l=neutral; Step(30); r.midGap=.011f;Step(16);
            r.thumb+=x*.118f;r.middle+=x*.118f;int turns=0;
            for(int n=0;n<45;n++){Step(1);if(a.turn!=0)turns++;}
            Check(turns==1,"one snap"); r=default;Step(1);Check(a.move==default && a.turn==0,"loss stops turn");
            r=neutral;r.midGap=.014f;Step(40);Check(a.action==HandAction55.None,"closed on restore");
            r=neutral;Step(20);ctx.snap=false;r.midGap=.014f;Step(18);
            r.thumb-=x*.115f;r.middle-=x*.115f;Step(19);
            Check(a.turn<0 && a.turn>-1,"smooth turn");
            r=neutral;Step(35); r.pinkGap=.015f;r.facing=true;Step(18);
            Check(a.preview,"preview");r=default;Step(1);Check(!a.preview && a.fired==HandEvent55.None,"loss cancels preview");
            r=neutral;Step(36);r.pinkGap=.015f;r.facing=true;Step(18);
            r.pinkGap=.07f;Step(6);Check(a.fired==HandEvent55.Quick,"release places preview");
            ctx.menu=true;Step(30);r.pinkGap=.015f;Step(18);r.pinkGap=.065f;Step(6);
            Check(a.fired==HandEvent55.Close,"palm closes");
            ctx.menu=false;Step(36);l.facing=true;l.indexGap=.015f;Step(47);
            Check(a.fired==HandEvent55.Main,"palm pinch");
            l=neutral;Step(34);l.pointing=true;ctx.touchLeft=4;Step(11);
            Check(a.fired==HandEvent55.Touch && a.target==4,"direct contact");
            Step(50);Check(a.action==HandAction55.None,"single contact");
            g.CheckPanel(7);Shot("palm-actions");g.Command(16);Check(Time.timeScale==0,"pause");
            g.Command(13);Check(Time.timeScale>0 && !g.MenuOpen,"unpause");
            g.CheckPanel(4);g.Command(11);Call(g,"TickPractice");
            Check(Read<int>(g,"trainingStep")==0,"lesson entry");
            Shot("practice-start");
            Call(g,"NextLesson",4);Call(g,"TickPractice");Shot("practice-ticket");
            Call(g,"NextLesson",-1);Check(Read<int>(g,"trainingStep")==-1,"lesson exit");
            // Exercise the actual practice transitions without calling NextLesson to advance.
            int memories=g.Memories;
            Call(g,"BeginPractice");
            int Page()=>Read<int>(g,"trainingStep");
            Vector3[] lp=input.leftPoints,rp=input.rightPoints;
            void Practice(int count,int expected){
                for(int n=0;n<count && Page()==expected;n++) {
                    Frame();Call(g,"PracticeSample",dt);
                    input.began=input.released=false;
                }
            }
            void Advanced(int n) {Check(Page()==n,"expected lesson "+n+" actual "+Page()+" pose "+m.action);}
            input.hand=true; input.leftTracked=true;input.rightTracked=false;input.pointer=1;
            input.ray=new Ray(cam.position,cam.forward);input.pressed=input.began=input.released=false;
            Palm(lp,true,at,x,y);Practice(30,0);Advanced(1);
            for(int j=4;j<7;j++)lp[j]=at+y*.026f;
            void AimAtRing(){input.ray=new Ray(cam.position,Read<Vector3>(g,"practicePoint")-cam.position);}
            AimAtRing();Practice(30,1);Advanced(2);
            for(int n=2;n<=3;n++){
                AimAtRing();input.began=input.pressed=true;Practice(6,n);
                input.pressed=false;input.released=true;Practice(1,n);Advanced(n+1);
            }
            var ticket=Read<Vector3>(g,"practicePoint");
            Palm(lp,true,ticket,x,cam.forward);Practice(34,4);
            Palm(lp,true,ticket,x,cam.forward,true);Practice(16,4);Advanced(5);
            Palm(lp,true,ticket,x,cam.forward);Practice(12,5);Advanced(6);
            Palm(lp,true,at,x,cam.forward);
            Check(HandPose55.Read(lp,true,true,cam.position,t).upward,"left palm faces up");
            Practice(34,6);lp[2]=lp[4];Practice(14,6);
            lp[2]+=cam.forward*.10f;lp[4]=lp[2];Practice(28,6);Advanced(7);
            input.leftTracked=false;input.rightTracked=true;input.pointer=2;
            Palm(rp,false,at,x,cam.forward);Practice(34,7);
            rp[2]=rp[4];Practice(14,7);rp[2]+=x*.13f;rp[4]=rp[2];Practice(28,7);Advanced(8);
            Palm(rp,false,at,x,y);Practice(75,8);Palm(rp,false,at-x*t.ringShift,x,y);Practice(20,8);Advanced(9);
            Palm(rp,false,at,x,y);Practice(38,9);rp[2]=rp[6];Practice(20,9);
            Check(m.preview,"practice preview");Shot("practice-preview");
            Palm(rp,false,at,x,y);Practice(10,9);Advanced(-1);
            Check(g.MenuOpen && g.Memories==memories,"practice preserves journey");g.Command(13);
            Debug.Log("V55LESSON PASS 10 simulated steps, progress preserved");
            Debug.Log("V55GESTURE PASS simulated only. motion snap smooth preview close palm contact pause lesson loss recovery");
        }
    }
}
