using UdonSharp;
using UnityEngine;

namespace Hoshi
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class HKSound : UdonSharpBehaviour
    {
        public AudioSource wash,concert,call,keys,panel,phonograph,rolling;
        public AudioSource[] layers,taps;
        public AudioClip[] cylinders,suite,sounding,touch,notes,stories;
        public AudioClip completed,click,legacy;
        private int[] voices=new int[3];
        private bool[] aSide=new bool[3];
        private float[] gain=new float[6];
        private int playing=-1;
        private int previous=-1;
        private float check;
        public float level=.68f;
        private float duck;
        private float fade;

        private void Start()
        {
            wash.volume=0;wash.Play();rolling.volume=0;rolling.Play();
        }
        public void _Level(int mode)
        {
            level=mode==0?.68f:mode==1?.32f:0;
            for(int i=0;i<4;i++)taps[i].volume=.59f*level;
            keys.volume=.47f*level;
            panel.volume=.31f*level;
            phonograph.volume=.93f*level;
            call.volume=.43f*level;
        }
        public void _Press(int channel)
        {
            taps[channel].PlayOneShot(touch[channel]);
            if(channel==3)taps[channel].PlayOneShot(legacy,.32f);
        }
        public void _Note(int n){keys.PlayOneShot(notes[n]);duck=Time.time+1.27f;}
        public void _Bell(){panel.PlayOneShot(click,.29f);}
        public void _Reward(){keys.PlayOneShot(completed,.83f);}
        public void _Page(int page)
        {
            phonograph.Stop();
            if(page==0)return;
            phonograph.clip=stories[page-1];
            phonograph.Play();
        }
        private void StartAt(AudioSource source,AudioClip clip,float time)
        {
            source.Stop();source.clip=clip;source.volume=0;
            source.time=Mathf.Clamp(time,0,clip.length-.045f);source.Play();
        }
        private void KeepTime(AudioSource source,float t,float length)
        {
            if(!source.isPlaying||length-t<.17f)return;
            float difference=Mathf.Abs(source.time-t);
            if(difference>.142f && (!source.loop || length-difference>.142f))
                source.time=Mathf.Clamp(t,0,length-.045f);
        }
        public void _Mix(int score,bool live,bool onward,int revision,float elapsed,float moment,float night)
        {
            bool main=live&&moment>=0&&moment<58.6f;
            float at=main?moment:elapsed;
            float now=Mathf.Repeat(Mathf.Max(at,0),14.65f);
            bool resync=Time.time>=check;
            float dt=Mathf.Min(.076f,Time.deltaTime);
            if(resync)check=Time.time+3.78f;
            if(previous!=revision||main!=(playing>=0)){
                if(main && playing!=revision){
                    playing=revision;
                    StartAt(concert,suite[onward?0:1],moment);
                    if(moment<7.61f){
                        StartAt(call,sounding[onward?0:1],moment);
                        call.volume=.42f*level;
                    }
                }
                else if(!main && playing>=0){playing=-1;concert.Stop();}
                for(int i=0;i<3;i++){
                    int n=(score>>(2*i))&3;
                    bool swap=n!=voices[i]||main;
                    if(!swap)continue;
                    aSide[i]=!aSide[i];voices[i]=n;
                    int j=i*2+(aSide[i]?1:0);
                    gain[j]=0;
                    if(n!=0)StartAt(layers[j],cylinders[i*3+n-1],now);
                }
                previous=revision;
            }
            if(main&&resync)KeepTime(concert,moment,58.6f);
            fade=Mathf.MoveTowards(fade,Time.time<duck||phonograph.isPlaying?.35f:1,dt*1.76f);
            float music=level*fade;
            wash.volume=(.168f-.041f*night)*level;
            rolling.volume=(.17f-.061f*night)*level;
            concert.volume=main?music*.539f:0;
            float layersMix=(main?.113f:.308f)*music;
            if(main&&moment>49)layersMix*=Mathf.Clamp01((55-moment)/6f);
            for(int j=0;j<6;j++){
                int idx=j/2;
                bool play=voices[idx]!=0&&aSide[idx]==((j&1)!=0);
                if(!play&&gain[j]==0)continue;
                gain[j]=Mathf.MoveTowards(gain[j],play?1:0,dt*4.8f);
                layers[j].volume=gain[j]*layersMix;
                if(!play && gain[j]==0)layers[j].Stop();
                if(play && resync)KeepTime(layers[j],now,14.65f);
            }
        }
    }
}
