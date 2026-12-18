using UnityEngine;

namespace Koenji
{
    // Inspector defaults are starting points for headset trials. Distances in metres, times in seconds.
    [System.Serializable]
    public sealed class GestureTuning
    {
        public float indexClose=.021f, indexAssist=.035f, indexOpen=.043f, downTime=.032f, upTime=.038f;
        public float cutoff=2.6f, positionBeta=14, directionBeta=9;
        public float chordClose=.027f, chordOpen=.046f, engage=.115f, release=.065f, cooldown=.25f;
        public float facing=.54f, upwards=.46f, palmHold=.52f, ringWait=.42f, ringShift=.084f, ringRadius=.045f;
        public float wristSettle=.15f,wristMotion=.028f,wristMaxDepth=.62f,grabSlack=.036f,grabGrace=.055f;
        public float reach=.103f, touch=.029f, pushTime=.12f, fistRatio=.86f, openRatio=1.25f;
        public float deadZone=.028f, fullStroke=.118f, snapStroke=.072f, turnRate=57f;
        public float gain=1.32f, response=23f, clickGrace=.085f, lostHold=.45f;
    }

    public struct HandPose55
    {
        public bool valid, spread, fist, pointing, facing, upward, grabOnly;
        public Vector3 palm,wrist,index,thumb,middle,little;
        public float midGap, pinkGap, indexGap;
        public static HandPose55 Read(Vector3[] p,bool tracked,bool left,Vector3 eye,GestureTuning t,int mask=0)
        {
            // An occluded thumb cannot confirm a click. The palm and three curled
            // fingertips can still maintain an already armed near grab.
            const int core=(1<<0)|(1<<1)|(1<<3)|(1<<4)|(1<<7)|(1<<8);
            if(p.Length<9 || !tracked && ((mask&core)!=core || (mask&96)==0))return default;
            Vector3 across=p[7]-p[8], along=(p[7]+p[8])*.5f-p[0];
            var normal=Vector3.Cross(across,along)*(left?1:-1);
            if(normal.sqrMagnitude<.0000001f || (p[1]-eye).sqrMagnitude>1.5f) return default;
            normal.Normalize();
            float size=Mathf.Clamp(across.magnitude,.052f,.091f);
            float a=(p[3]-p[1]).magnitude/size,b=(p[4]-p[1]).magnitude/size;
            float c=(p[5]-p[1]).magnitude/size,d=(p[6]-p[1]).magnitude/size;
            if(!tracked) {
                bool curl=a<t.fistRatio && b<t.fistRatio && ((mask&32)==0 || c<t.fistRatio) && ((mask&64)==0 || d<t.fistRatio);
                return new HandPose55{valid=true,palm=p[1],wrist=p[0],grabOnly=true,fist=curl};
            }
            return new HandPose55 {
                valid=true,palm=p[1],wrist=p[0],thumb=p[2],index=p[3],middle=p[4],little=p[6],
                midGap=(p[2]-p[4]).magnitude,pinkGap=(p[2]-p[6]).magnitude,indexGap=(p[2]-p[3]).magnitude,
                facing=Vector3.Dot(normal,(eye-p[1]).normalized)>t.facing,upward=normal.y>t.upwards,
                spread=a>t.openRatio && b>t.openRatio && c>t.openRatio && d>t.openRatio*.8f,
                fist=a<t.fistRatio && b<t.fistRatio && c<t.fistRatio && d<t.fistRatio,
                pointing=a>t.openRatio && b<1.18f && c<1.18f
            };
        }
    }

    public enum HandAction55 { None, Wrist, Palm, Preview, Push, Grab, Carry, Move, Turn, Contact }
    public enum HandEvent55 { None, Main, Quick, Close, Take, Drop, Touch }
    public struct HandContext55
    {
        public bool menu, ui, held, snap, motion, training;
        public int nearLeft,nearRight,touchLeft,touchRight;
        public Vector3 eye,right,forward;
        public bool indexDown;
        public int pointingHand;
    }

    // Independent of the input backend. A pose must return to neutral after cancellation.
    public sealed class GestureIntent
    {
        public HandAction55 action;
        public HandEvent55 fired;
        public int owner, target;
        public Vector3 socket, marker, placement, gripPoint;
        public Vector2 move;
        public float turn, fraction;
        public bool consumed, ringVisible, preview, gripValid;
        public int losses,recoveries;
        bool hadLeft,hadRight,armedLeft,armedRight,snapped,contactLock,gripLost;
        float wristL,wristR;
        Vector3 previousL,previousR,wristStart;
        float elapsed,offTime,cool,quietLeft,quietRight,lossTime;
        Vector3 origin,axisX,axisZ,stroke;
        public void Reset()
        {
            wristL=wristR=0;
            action=HandAction55.None; owner=target=0; elapsed=offTime=quietLeft=quietRight=0;
            armedLeft=armedRight=snapped=gripLost=false;
            move=default; turn=0; preview=ringVisible=gripValid=consumed=false; fired=HandEvent55.None;
        }
        void Stop(GestureTuning t,HandEvent55 e=HandEvent55.None)
        {
            int previous=target;
            Reset(); target=previous; fired=e; cool=t.cooldown; consumed=true;
        }
        void Start(HandAction55 next,int side,int id=0)
        {
            owner=side; target=id; action=next; elapsed=offTime=lossTime=0; snapped=gripLost=false;
        }
        void Neutral(HandPose55 p,ref bool ready,ref float idle,float dt,GestureTuning t)
        {
            if(!p.valid){ ready=false; idle=0; return; }
            if(p.midGap>t.chordOpen && p.pinkGap>t.chordOpen && p.indexGap>t.indexAssist && !p.fist) {
                idle+=dt; if(idle>=t.release) ready=true;
            } else idle=0;
        }
        static bool Chord(HandPose55 p,bool pink,GestureTuning t)
        {
            float gap=pink?p.pinkGap:p.midGap;
            return p.valid && !p.fist && gap<t.chordClose && gap+.009f<p.indexGap &&
                    gap+.006f<(pink?p.midGap:p.pinkGap);
        }
        static bool WristReady(HandPose55 p,HandContext55 c,GestureTuning t,int side,float dt,ref float time,ref Vector3 basePoint)
        {
            var delta=p.wrist-c.eye;
            bool candidate=p.valid && p.spread && p.facing && !p.upward && !p.grabOnly &&
                !c.ui && !c.menu && !c.held && !c.indexDown && (c.pointingHand==0 || c.pointingHand==side) &&
                (side==1?c.nearLeft:c.nearRight)==0 &&
                Vector3.Dot(delta,c.forward)>.12f && delta.sqrMagnitude<t.wristMaxDepth*t.wristMaxDepth;
            if(!candidate){time=0;return false;}
            if(time==0 || (basePoint-delta).sqrMagnitude>t.wristMotion*t.wristMotion){basePoint=delta;time=0;}
            time+=dt;return time>=t.wristSettle;
        }
        public void Step(HandPose55 l,HandPose55 r,HandContext55 c,GestureTuning t,float dt)
        {
            fired=HandEvent55.None; consumed=ringVisible=preview=gripValid=false; move=default;turn=fraction=0;
            if(dt>.15f || dt<=0){Stop(t);return;}
            dt=Mathf.Min(dt,.05f);
            if(hadLeft && !l.valid)losses++; if(hadRight && !r.valid)losses++;
            if(!hadLeft && l.valid)recoveries++; if(!hadRight && r.valid)recoveries++;
            hadLeft=l.valid;hadRight=r.valid;
            Neutral(l,ref armedLeft,ref quietLeft,dt,t); Neutral(r,ref armedRight,ref quietRight,dt,t);
            if(c.touchLeft==0 && c.touchRight==0 && (l.valid || r.valid)) contactLock=false;
            if(cool>0){cool-=dt;return;}
            bool wl=WristReady(l,c,t,1,dt,ref wristL,ref previousL);
            bool wr=WristReady(r,c,t,2,dt,ref wristR,ref previousR);
            if(action==HandAction55.None) {
                // Index clicks win on ordinary UI. The only menu chord is the right pinky close.
                bool a=armedLeft && l.valid,b=armedRight && r.valid;
                if(!c.menu && !c.ui && !c.held && a && l.fist && c.nearLeft!=0) Start(HandAction55.Grab,1,c.nearLeft);
                else if(!c.menu && !c.ui && !c.held && b && r.fist && c.nearRight!=0) Start(HandAction55.Grab,2,c.nearRight);
                else if(!c.held && !c.ui && b && r.facing && !c.indexDown && Chord(r,true,t))Start(HandAction55.Preview,2);
                else if(c.menu || c.ui || c.held)return;
                else if(!contactLock && !c.indexDown && a && l.pointing && c.touchLeft!=0)Start(HandAction55.Contact,1,c.touchLeft);
                else if(!contactLock && !c.indexDown && b && r.pointing && c.touchRight!=0)Start(HandAction55.Contact,2,c.touchRight);
                else if(a && (wl || l.facing && !l.fist && l.indexGap<t.indexAssist && !l.upward && c.nearLeft==0))
                    Start(l.indexGap<t.indexAssist?HandAction55.Palm:HandAction55.Wrist,1);
                else if(c.indexDown)return;
                else if(c.motion && a && l.upward && Chord(l,false,t))Start(HandAction55.Move,1);
                else if(c.motion && b && Chord(r,false,t))Start(HandAction55.Turn,2);
                else if(b && wr)Start(HandAction55.Wrist,2);
                else return;
                var initial=owner==1?l:r;
                axisX=c.right; axisZ=c.forward;
                if(action==HandAction55.Preview)placement=c.eye+c.forward*1.35f;
                if(action==HandAction55.Wrist){
                    wristStart=initial.wrist-c.eye;
                    socket=initial.wrist+axisX*(owner==1?t.ringShift:-t.ringShift);
                    elapsed=Mathf.Min(t.wristSettle,t.ringWait*.65f);
                }
                // Head-relative coordinates keep virtual locomotion out of the gesture signal.
                origin=(initial.thumb+initial.middle)*.5f-c.eye; stroke=Vector3.zero;
            }
            var p=owner==1?l:r;
            elapsed+=dt;
            if(action==HandAction55.Carry) {
                consumed=true;
                if(!c.held){Stop(t);return;}
                if(!p.valid) {gripLost=true; lossTime+=dt; offTime=0; if(lossTime>t.lostHold)Stop(t);return;}
                if(gripLost && !p.fist){Stop(t);return;}
                gripLost=false;lossTime=0;gripValid=true;gripPoint=p.palm;
                offTime=p.spread?offTime+dt:0;
                if(offTime>=t.release) Stop(t,HandEvent55.Drop);
                return;
            }
            if(p.grabOnly && action!=HandAction55.Grab){Stop(t);return;}
            if(!p.valid || (c.menu || c.ui || c.held) && action!=HandAction55.Preview){Stop(t);return;}
            consumed=true; fraction=Mathf.Clamp01(elapsed/Mathf.Max(t.engage,.01f));
            switch(action) {
                case HandAction55.Grab:
                    int nearby=owner==1?c.nearLeft:c.nearRight;
                    if(nearby!=target || p.spread){Stop(t);break;}
                    if(!p.fist){elapsed-=dt;offTime+=dt;if(offTime>t.grabGrace)Stop(t);break;}
                    offTime=0;
                    if(elapsed>=t.engage){ action=HandAction55.Carry; fired=HandEvent55.Take; gripPoint=p.palm; gripValid=true; }
                    break;
                case HandAction55.Contact:
                    if(!p.pointing || (owner==1?c.touchLeft:c.touchRight)!=target || c.indexDown){Stop(t);break;}
                    if(elapsed>=t.pushTime){contactLock=true;Stop(t,HandEvent55.Touch);}
                    break;
                case HandAction55.Wrist:
                    if((owner==1?c.nearLeft:c.nearRight)!=0 || c.pointingHand!=0 && c.pointingHand!=owner){Stop(t);break;}
                    if(owner==2 && p.facing && Chord(p,true,t) && !c.indexDown) {
                        Start(HandAction55.Preview,2);
                        placement=c.eye+c.forward*1.35f; break;
                    }
                    if(c.motion && (owner==2 || p.upward) && Chord(p,false,t) && !c.indexDown){
                        Start(owner==1?HandAction55.Move:HandAction55.Turn,owner);
                        origin=(p.thumb+p.middle)*.5f-c.eye; stroke=default;break;
                    }
                    if(!p.facing || p.upward || elapsed>t.ringWait+2.2f){Stop(t);break;}
                    if(owner==1 && p.indexGap<t.indexAssist){Start(HandAction55.Palm,1);break;}
                    if(!p.spread || c.indexDown){Stop(t);break;}
                    ringVisible=true; marker=p.wrist;fraction=Mathf.Clamp01(elapsed/t.ringWait);
                    if(elapsed<t.ringWait) wristStart=p.wrist-c.eye;
                    socket=c.eye+wristStart+axisX*(owner==1?t.ringShift:-t.ringShift);
                    var other=owner==1?r:l;
                    if(elapsed>=t.ringWait && other.valid && other.pointing && Vector3.Distance(other.index,p.wrist)<t.ringRadius) {
                        Start(HandAction55.Push,owner);break;
                    }
                    float inward=Vector3.Dot(marker-c.eye-wristStart,axisX)*(owner==1?1:-1);
                    bool aligned=inward>=t.ringShift*.53f && Vector3.Distance(marker,socket)<t.ringRadius;
                    offTime=elapsed>=t.ringWait && aligned?offTime+dt:0;
                    if(offTime>0)fraction=1f+offTime/t.engage;
                    if(offTime>=t.engage)Stop(t,HandEvent55.Main);
                    break;
                case HandAction55.Push:
                    var finger=owner==1?r:l;
                    if(!p.facing || !finger.valid || !finger.pointing || Vector3.Distance(finger.index,p.wrist)>t.ringRadius*1.45f){Stop(t);break;}
                    ringVisible=true;marker=socket=p.wrist;
                    if(elapsed>=t.pushTime)Stop(t,HandEvent55.Main);
                    break;
                case HandAction55.Palm:
                    if(!p.facing || p.fist || p.indexGap>t.indexOpen){Stop(t);break;}
                    marker=socket=p.wrist;ringVisible=true;fraction=Mathf.Clamp01(elapsed/t.palmHold);
                    if(elapsed>=t.palmHold)Stop(t,HandEvent55.Main);
                    break;
                case HandAction55.Preview:
                    if(!p.facing || p.fist || c.indexDown){Stop(t);break;}
                    if(p.pinkGap>=t.chordOpen && elapsed<t.engage){Stop(t);break;}
                    preview=elapsed>=t.engage;
                    if(p.pinkGap<t.chordOpen) {
                        var delta=p.palm-c.eye;
                        placement=c.eye+c.forward*1.35f+c.right*Mathf.Clamp(Vector3.Dot(delta,c.right)*1.4f,-.32f,.32f)
                            +Vector3.up*Mathf.Clamp(delta.y,-.22f,.16f);
                        offTime=0;
                    } else if((offTime+=dt)>=t.release) {
                        Stop(t,c.menu?HandEvent55.Close:HandEvent55.Quick);
                    }
                    break;
                case HandAction55.Move: case HandAction55.Turn:
                    bool walking=action==HandAction55.Move;
                    if(!c.motion || c.indexDown || p.fist || walking && !p.upward || p.midGap>t.chordOpen){Stop(t);break;}
                    marker=(p.thumb+p.middle)*.5f; socket=c.eye+origin;
                    ringVisible=true;
                    if(elapsed<t.engage)break;
                    stroke=Vector3.Lerp(stroke,marker-socket,1-Mathf.Exp(-t.response*dt));
                    float x=Vector3.Dot(stroke,axisX),z=Vector3.Dot(stroke,axisZ);
                    if(walking) {
                        var d=new Vector2(x,z);
                        move=d.normalized*Mathf.Pow(Mathf.InverseLerp(t.deadZone,t.fullStroke,d.magnitude),t.gain);
                    } else if(c.snap) {
                        if(Mathf.Abs(x)<t.deadZone) snapped=false;
                        if(!snapped && Mathf.Abs(x)>t.snapStroke){turn=30f*Mathf.Sign(x);snapped=true;}
                    } else turn=t.turnRate*dt*Mathf.Sign(x)*Mathf.InverseLerp(t.deadZone,t.fullStroke,Mathf.Abs(x));
                    break;
            }
        }
    }
}
