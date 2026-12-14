using UnityEngine;
#if !UNITY_6000_0_OR_NEWER
using VRC.SDKBase;
using VRC.SDK3.Persistence;
using UdonSharp;
namespace TokyoPlatform.Udon {
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class TidePost : UdonSharpBehaviour {
    public CenturyMemoryArchive archive;
    public TokyoEraController era;
    public LocalizationManager loc;
    public LocalAudioSettings sound;
    public override void Interact() { Press(0); }
    private float poll;
    void Update() {
        var person = Networking.LocalPlayer;
        if (!Utilities.IsValid(person) || era == null || archive == null) return;
        if (page < 2 && Time.time < poll) return;
        bool here = era.GetDisplayedEra()==2126 && era.syncedTransitionState==0;
        float distance = Vector3.Distance(person.GetPosition(),transform.position);
        if (page < 2) poll = Time.time + (distance>7 ? .6f : .12f);
        float master = sound==null ? .7f : sound.masterVolume;
        float score = sound==null ? .75f : sound.cinematicVolume;
        float fx = sound==null ? .8f : sound.sfxVolume;
        Drive(here, archive.unlockedMask==1023,loc==null?0:loc.currentLanguage,distance,master*score,master*fx);
        if (delivered && archive.hasRestored) {
            PlayerData.SetInt("tp_tide_reply",rail?2:1);
            delivered=false;
        }
    }
#else
namespace Koenji {
public class TidePost : MonoBehaviour {
#endif
    public Transform cabinet, hands, train, mio, aoi, photo, ticket, boat, stamp, mail;
    public Renderer letter;
    public Material[] pages;
    public BoxCollider center, waves, wheels;
    public AudioSource music, foley;
    public AudioClip[] score;
    public int page;
    public bool delivered, rail;
    private float beat, pressed=-9f, clock;
    private int row=-1, language, lastPage=-1;
    private bool listening, suspended;
    public float Beat => beat;
    public bool Ready => listening && Time.time-pressed>=.26f;
    public void Restore(int step, bool express, float elapsed) {
        page=step; rail=express; delivered=false; pressed=-9f;
        float min=step==10?21f:step>=8?13.6f:step==7?6.8f:0f;
        float max=step>=8?21f:step==7?13.6f:step==6?6.8f:3f;
        beat=Mathf.Clamp(elapsed,min,max);
        listening=false; suspended=true;
        if(step>=6 && step<10) {
            music.clip=score[6]; music.time=Mathf.Min(beat,Mathf.Max(0,music.clip.length-.05f));
        }
    }
    // The player writes a reply by choosing one of the two acoustic keys.
    public void Press(int key) {
        if (!Ready || page==0) return;
        if (page==3 && key==0 || page!=3 && key!=0) return;
        if (page>=6 && page<10) return;
        pressed=Time.time;
        foley.PlayOneShot(score[0],.61f);
        if (page==1) { page=2; foley.PlayOneShot(score[2]); }
        else if (page==2) { page=3; foley.PlayOneShot(score[3]); }
        else if (page==3) {
            rail=key>0;
            page=rail?5:4;
            foley.PlayOneShot(score[1],.7f);
            foley.PlayOneShot(score[rail?5:4]);
        } else if (page==4 || page==5) {
            page=6; music.clip=score[6]; music.Play();
        } else if (page==10) { Cancel(); }
        beat=0f;
        Pose(page,beat,rail,language);
    }
    public void Cancel() {
        page=1; beat=0; delivered=false; suspended=false; music.Stop(); foley.Stop();
        pressed=-9f; listening=false;
        Pose(1,0,false,language);
    }
    public void Drive(bool here,bool unlocked,int lang,float dist,float song,float fx,bool pause=false) {
        bool visible=here && dist<23f;
        if(!unlocked && page>=2) Cancel();
        bool freeze=pause || !visible || dist>6f;
        if (freeze!=suspended) {
            suspended=freeze;
            if (freeze) { music.Pause(); foley.Pause(); }
            else {
                music.UnPause(); foley.UnPause();
                if(page>=6 && page<10 && !music.isPlaying) music.Play();
            }
        }
        if (cabinet.gameObject.activeSelf!=visible) cabinet.gameObject.SetActive(visible);
        listening=visible && dist<=4.5f && unlocked && !pause;
        if (!visible) { center.enabled=waves.enabled=wheels.enabled=false; lastPage=-1; return; }
        language=lang;
        if (page<2) page=unlocked?1:0;
        if (dist>6f && lastPage==page && row==lang*11+page) return;
        music.volume=song*.78f; foley.volume=fx;
        if (!suspended && page>=2) beat+=Mathf.Min(Time.deltaTime,.1f);
        if (!suspended && page>=6) {
            if (page==6 && beat>=6.8f) {
                page=7; foley.PlayOneShot(score[rail?5:4],.94f);
            }
            if (page==7 && beat>=13.6f) {
                page=rail?9:8; delivered=true; foley.PlayOneShot(score[0],.48f);
            }
            if (page<10 && beat>=21f) page=10;
        }
        clock=Time.time;
        Pose(page,beat,rail,lang);
    }
    private float Ease(float t) {
        t=Mathf.Clamp01(t);
        return t*t*(3f-2f*t);
    }
    // Analytic choreography in cabinet space. No head, tracking origin or player transforms.
    public void Pose(int p,float t,bool express,int lang) {
        int id=lang*11+p;
        if (row!=id) { letter.sharedMaterial=pages[id]; row=id; }
        if (lastPage!=p) {
            lastPage=p;
            waves.enabled=p==3; wheels.enabled=p==3;
        }
        bool enable=p!=3 && (p<6 || p==10);
        if (center.enabled!=enable) center.enabled=enable;
        bool ride=p>=6;
        float fold=p==4 || p==5 ? Ease(t/1.05f) : (ride?1f:0f);
        float outwards=ride?Ease((t-1.1f)/5.6f):0f;
        float home=ride?Ease((t-7.1f)/4.3f):0f;
        float lift=ride?Ease((t-10.6f)/3.0f):0f;
        float s=express?1f:-1f;
        float wave=Mathf.Sin(clock*2.1f);
        float rush=ride ? Ease((t-(express?1.5f:5.4f))/8f) : 0f;
        float travel=ride ? Mathf.Lerp(-.565f,.565f,rush) : Mathf.Sin(clock*.27f)*.56f;
        train.localPosition=new Vector3(travel,1.522f,.56f);
        hands.localRotation=Quaternion.Euler(0,0,6f-366f*(ride?Ease(t/9f):0));
        float strike=1f-Mathf.Clamp01((clock-pressed)*3f);
        stamp.localPosition=new Vector3(0,.969f,-.321f+.05f*Mathf.Sin(strike*3.14159f));
        float a=p==2?Ease(t/1.2f):(p>2?1f:0f);
        float b=p==3?Ease(t/1.2f):(p>3?1f:0f);
        float meet=(outwards-home)*.18f;
        float spacing=.676f-meet+.088f*lift;
        mio.gameObject.SetActive(p>=2);
        aoi.gameObject.SetActive(p>=3);
        mio.localPosition=new Vector3(-spacing,1.752f,-.114f-.084f*a);
        aoi.localPosition=new Vector3(spacing,1.752f,-.114f-.084f*b);
        mio.localRotation=Quaternion.Euler(0,-89+73*a,-4*a);
        aoi.localRotation=Quaternion.Euler(0,89-73*b,4*b);
        mio.localScale=Vector3.one*(.87f-.24f*lift);
        aoi.localScale=mio.localScale;
        ticket.gameObject.SetActive(fold<.998f);
        ticket.localPosition=new Vector3(0,1.49f+.016f*wave+.066f*fold,-.364f);
        ticket.localRotation=Quaternion.Euler(79*fold,0,-5+4*fold);
        ticket.localScale=new Vector3(1,1-fold,1);
        boat.gameObject.SetActive(fold>.002f && lift<.995f);
        float chord=Mathf.Sin(outwards*3.14159f);
        boat.localScale=Vector3.one*fold*(1-lift);
        boat.localPosition=new Vector3(s*(.41f*chord-.32f*Mathf.Sin(home*3.14159f)),1.381f+.014f*wave+.29f*chord+.28f*home,-.298f+.678f*outwards-.612f*home);
        boat.localRotation=Quaternion.Euler(4*wave,s*33*chord,5*wave);
        photo.gameObject.SetActive(lift>.001f);
        photo.localPosition=new Vector3(0,1.76f,-.305f-.056f*lift);
        photo.localScale=Vector3.one*lift;
        photo.localRotation=Quaternion.Euler(-17f*(1-lift),0,2f*(1-lift));
        mail.gameObject.SetActive(ride && t>1.5f && t<19);
        mail.localPosition=new Vector3(0,1.65f+.35f*home,-.16f);
        mail.localScale=Vector3.one*(.01f+Ease((t-1.5f)/3.6f)*(1-Ease((t-14)/5f))*(express?.86f:1.05f));
    }
}
}
