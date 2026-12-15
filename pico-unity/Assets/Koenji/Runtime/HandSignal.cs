using UnityEngine;

namespace Koenji
{
    // One Euro low-pass with speed estimated before smoothing. Each hand owns a filter.
    public sealed class HandSignal
    {
        public GestureTuning tuning=new GestureTuning();
        struct LowPass
        {
            Vector3 raw, filtered, velocity;
            static float Blend(float hz,float dt) => 1f-1f/(1f+2f*Mathf.PI*hz*dt);
            public Vector3 Step(Vector3 value,float dt,float beta,bool reset,float cutoff)
            {
                if(reset) { velocity=Vector3.zero; return raw=filtered=value; }
                velocity=Vector3.Lerp(velocity,(value-raw)/dt,Blend(2.2f,dt));
                raw=value;
                float hz=Mathf.Min(36f,cutoff+beta*velocity.magnitude);
                return filtered=Vector3.Lerp(filtered,value,Blend(hz,dt));
            }
        }
        LowPass pos,dir;
        float stable,open,lastGap;
        bool armed;
        public bool Valid {get; private set;}
        public bool Down {get; private set;}
        public bool Began {get; private set;}
        public bool Released {get; private set;}
        public Ray Aim {get; private set;}
        public void Reset()
        {
            Valid=Down=Began=Released=armed=false;
            stable=open=0; lastGap=-1;
        }
        public void Sample(bool valid,Ray ray,float strength,bool flag,float gap,float delta)
        {
            Began=Released=false;
            if(!valid || delta>.15f || !(ray.direction.sqrMagnitude>.5f) || !(ray.origin.sqrMagnitude<100000f))
            { Reset(); return; }
            float dt=Mathf.Clamp(delta,.001f,.05f);
            Aim=new Ray(pos.Step(ray.origin,dt,tuning.positionBeta,!Valid,tuning.cutoff),dir.Step(ray.direction,dt,tuning.directionBeta,!Valid,tuning.cutoff).normalized);
            float closing=Valid && lastGap>=0 && gap>=0?(lastGap-gap)/dt:0;
            lastGap=gap; Valid=true;
            bool closed=gap>=0 ? (gap<tuning.indexClose || gap<tuning.indexAssist && (flag || strength>.58f)) : flag || strength>.66f;
            bool apart=gap>=0 ? (gap>tuning.indexOpen || gap>.030f && !flag && strength<.34f) : !flag && strength<.32f;
            open=apart?open+Mathf.Min(dt,.022f):0;
            if(open>=tuning.upTime) {
                Released=Down; Down=false; armed=true; stable=0;
            }
            if(Down || !armed) return;
            stable=closed && closing>-.35f?stable+Mathf.Min(dt,.018f):0;
            if(stable>=tuning.downTime) { Down=Began=true; armed=false; }
        }
    }

    // Capture includes the physical pointer, surface and action. Leaving the target
    // cancels a press; a new surface cannot receive the release that opened it.
    public sealed class ReleaseClick
    {
        public float grace=.085f;
        string captured;
        int owner;
        float miss;
        public bool Pressed => captured!=null;
        public bool Owns(string key,int pointer)=>owner==pointer && captured==key;
        public bool Cancelled {get; private set;}
        public void Cancel() { captured=null; miss=0; }
        public bool Step(string key,int pointer,bool began,bool released,bool held,float dt)
        {
            Cancelled=false;
            if(Pressed && (owner!=pointer || !held && !released)) { Cancel(); Cancelled=true; }
            if(began && !string.IsNullOrEmpty(key)) { captured=key; owner=pointer; miss=0; }
            if(!Pressed) return false;
            if(key!=captured) miss+=dt; else miss=0;
            if(miss>grace || key!=captured && released) { Cancel(); Cancelled=true; return false; }
            if(!released) return false;
            Cancel(); return true;
        }
    }
}
