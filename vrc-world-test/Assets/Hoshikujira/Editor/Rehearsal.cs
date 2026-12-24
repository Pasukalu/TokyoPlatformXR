using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UdonSharp;
using UdonSharpEditor;
using VRC.Udon;
using VRC.SDKBase;
using VRC.SDK3.Components;
using VRC.SDK3.Persistence;
using Newtonsoft.Json;
using Object=UnityEngine.Object;

namespace Hoshi
{
    public partial class Studio
    {
        public static void Sim()=>Rehearsal.Run();
        internal static string TestCopy()
        {
            string id=Environment.GetEnvironmentVariable("HK_SLOT");
            if(string.IsNullOrEmpty(id))id=Guid.NewGuid().ToString("N");
            Check(Guid.TryParseExact(id,"N",out _),"QA slot must be a new GUID");
            string scene=Dir+"QA_"+id+".unity";
            Check(!File.Exists(scene),"QA slot exists");
            Check(AssetDatabase.CopyAsset(ScenePath,scene),"Isolated scene copy failed");
            EditorSceneManager.OpenScene(scene);
            File.WriteAllText(LogDir+"/slot.txt",scene);
            return scene;
        }
    }

    // The real ClientSim VM receives Interact events. This editor driver is not
    // serialised into a scene. It does not change a player's client or settings.
    [InitializeOnLoad]
    static class Rehearsal
    {
        const string Token="Pasukalu.Hoshikujira.Sim";
        static Rehearsal()
        {
            EditorApplication.playModeStateChanged+=State;
            if(SessionState.GetBool(Token,false)) EditorApplication.update+=Tick;
        }
        static void State(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Token,false))return;
            if(state==PlayModeStateChange.EnteredEditMode){
                SessionState.SetBool(Token,false);
                EditorApplication.Exit(SessionState.GetInt(Token+".result",8));
            }
        }
        public static void Run()
        {
            Studio.TestCopy();
            Studio.AssertScene();
            SessionState.SetInt(Token+".result",7);
            SessionState.SetBool(Token,true);
            EditorApplication.EnterPlaymode();
        }
        static int step,phase;
        static float due,watchdog;
        static UdonBehaviour score,room,bus,boat;
        static HKRoom objects;
        static VRCPlayerApi me;
        static int taps;
        static readonly UdonBehaviour[] buttons=new UdonBehaviour[19];
        static readonly List<object> events=new List<object>();
        static UdonBehaviour Vm(UdonSharpBehaviour x)=>UdonSharpEditorUtility.GetBackingUdonBehaviour(x);
        static int Music=>score.GetProgramVariable<int>("score");
        static bool Flight=>score.GetProgramVariable<bool>("flight");
        static bool Night=>score.GetProgramVariable<bool>("night");
        static int Answer=>room.GetProgramVariable<int>("answer");
        static float T=>room.GetProgramVariable<float>("elapsed");
        static void Expect(bool state,string text)
        {
            if(!state)throw new Exception(text);
        }
        static void Press(int k)
        {
            Expect(buttons[k]&&buttons[k].isActiveAndEnabled,"Missing button "+k);
            buttons[k].Interact();taps++;
        }
        static void Finish(bool ok,string why)
        {
            EditorApplication.update-=Tick;
            SessionState.SetInt(Token+".result",ok?0:5);
            string s=(ok?"PASS ":"FAIL ")+"step="+step+" "+why;
            Studio.Report("ClientSim "+s);
            File.WriteAllText(Studio.LogDir+"/sim.json",JsonConvert.SerializeObject(
                new {ok,message=s,taps,events},Formatting.Indented));
            EditorApplication.ExitPlaymode();
        }
        static void Next(float delay=.51f)
        {
            var song=objects.sound.concert;
            var p=objects.whale.position;
            events.Add(new{step,clock=Time.time,revision=score.GetProgramVariable<int>("revision"),chord=Music,night=Night,
                playing=Flight,elapsed=T,dusk=room.GetProgramVariable<float>("dusk"),whale=p.ToString("F3"),
                answer=Answer,track=song.clip?song.clip.name:"",audible=song.isPlaying,seconds=song.time});
            Studio.Report("VM step="+step+" t="+Time.time.ToString("F2")+" chord="+Music+" flight="+Flight+" era="+(Night?2126:2026)+" playhead="+T.ToString("F2"));
            step++;due=Time.time+delay;
        }
        static void Frame(string id,Vector3 view,Vector3 focus,float fov=61)
        {
            var c=new GameObject("QA optics").AddComponent<Camera>();
            c.clearFlags=CameraClearFlags.Skybox;c.enabled=false;
            c.nearClipPlane=.04f;c.farClipPlane=770;c.stereoTargetEye=StereoTargetEyeMask.None;
            Studio.Shot(c,Studio.LogDir+"/"+id,view,focus,fov,1760,990);
            Object.DestroyImmediate(c.gameObject);
        }
        static void Go(float x,float y,float z)
        {
            me.TeleportTo(new Vector3(x,y+.062f,z),Quaternion.identity);
        }
        static void Tick()
        {
            if(!EditorApplication.isPlaying || EditorApplication.isCompiling || Time.time<due||Time.time<1.2f)return;
            try{
                if(Time.realtimeSinceStartup>283f)throw new Exception("sim timeout");
                if(step==0){
                    me=Networking.LocalPlayer;
                    if(!Utilities.IsValid(me))return;
                    objects=Object.FindObjectOfType<HKRoom>(true);
                    if(!objects)return;
                    room=Vm(objects);
                    score=Vm(objects.conductor);
                    bus=Vm(objects.sound);
                    if(!room.GetProgramVariable<bool>("started"))return;
                    foreach(var k in Object.FindObjectsOfType<HKKey>(true))buttons[k.code]=Vm(k);
                    boat=Vm(Object.FindObjectOfType<HKCharm>());
                    Expect(buttons.All(b=>b!=null),"Missing inputs");
                    Expect(Networking.IsOwner(score.gameObject)&&Music==0&&!Flight&&!Night,"Unexpected starting state");
                    Expect(Vector3.Distance(me.GetPosition(),new Vector3(0,0,-10.45f))<1.1f,"Spawn "+me.GetPosition());
                    Expect(room.GetProgramVariable<int>("guide")==0&&!room.GetProgramVariable<bool>("visited")&&
                        room.GetProgramVariable<int>("detail")==0,"First visit starts on step one");
                    Press(3);Expect(!Flight,"Started without score");
                    Press(4);Press(4);Press(5);Press(6);Press(7);Press(8);
                    Next(.69f);return;
                }
                if(step==1){
                    // Early interactions apply locally; writing their merged values waits
                    // for ClientSim's local restored event, not a fixed time after spawn.
                    if(!room.GetProgramVariable<bool>("loaded"))return;
                    Expect(room.GetProgramVariable<int>("language")==1 && room.GetProgramVariable<int>("volume")==1,"Local debounce");
                    Expect(room.GetProgramVariable<bool>("calm")&&!objects.labels[0].activeSelf&&
                        objects.expensive.All(x=>!x.activeSelf),"Personal toggles");
                    Expect(PlayerData.HasKey(me,"Hoshi.Settings"),"Settings not stored");
                    Press(8);Press(5);Press(9);
                    Frame("PhotoOff",new Vector3(1,1.6f,-5.42f),new Vector3(-.5f,3.7f,7));
                    Next(.7f);return;
                }
                if(step==2){
                    Expect(objects.mirror.activeSelf && !room.GetProgramVariable<bool>("lite"),"Mirror and detail");
                    Expect(bus.GetProgramVariable<float>("level")==0 && objects.sound.wash.volume<.001f,"Mute");
                    Press(9);Press(5);Press(7);
                    Frame("Japanese",new Vector3(-.23f,1.52f,-10.62f),new Vector3(-2,1.36f,-9.45f),53);
                    Press(4);
                    Go(-13.45f,.55f,0);Next(.71f);return;
                }
                if(step>=3&&step<9){
                    int page=step-3;
                    Expect(room.GetProgramVariable<int>("page")==page,"Record page");
                    if(step==6)Frame("English",new Vector3(-13.4f,2.09f,0),new Vector3(-15.48f,2.11f,0));
                    Press(10);Next(.47f);return;
                }
                if(step==9){
                    Expect(!objects.mirror.activeSelf && room.GetProgramVariable<int>("page")==0,"Record wrap and mirror closed");
                    Press(4);Go(13.52f,.55f,0);Press(11);Next(3.63f);return;
                }
                if(step==10){
                    Expect(!room.GetProgramVariable<bool>("demo"),"Hint stalled");
                    Press(13);Expect(Answer==0,"Wrong key accepted");
                    Press(12);Next(.27f);return;
                }
                if(step>=11&&step<=14){
                    Expect(Answer==step-10,"Five note phrase");
                    Press(new[]{16,12,16,15}[step-11]);Next(.34f);return;
                }
                if(step==15){
                    Expect(objects.souvenir.activeSelf && Answer==5,"Calf reward");
                    Frame("FifthNote",new Vector3(13.5f,1.96f,0),new Vector3(15.52f,1.82f,0),58);
                    Expect(score.GetProgramVariable<int>("revision")==0,"Local settings altered public state");
                    Go(-3.1f,0,.229f);Press(0);Press(0);Next(.68f);return;
                }
                if(step==16){
                    Expect(Music==1,"Harp debounce");
                    Expect(room.GetProgramVariable<int>("guide")==0,"Step one until all lamps glow");
                    Press(0);Next(.68f);return;
                }
                if(step==17){Expect(Music==2,"Harp change");Go(0,0,3.9f);Press(1);Next(.66f);return;}
                if(step==18){Expect(Music==6,"Two stems");Press(3);Expect(!Flight,"Missing third");Go(3,0,.12f);Press(2);Next(.72f);return;}
                if(step==19){
                    Expect(Music==22,"Third stem");
                    Expect(room.GetProgramVariable<int>("guide")==1,"Step two when all lamps glow");
                    Go(0,0,-2.08f);
                    Frame("Ready",new Vector3(0,1.55f,-2.08f),new Vector3(0,1.16f,.121f));
                    Press(3);Press(3);Next(1.96f);return;
                }
                if(step==20){
                    Expect(Flight && Music==22 && T>0,"Concert start");
                    Expect(room.GetProgramVariable<int>("guide")==2,"Step three during the crossing");
                    Press(2);Expect(Music==22,"Altered during concert");
                    Expect(objects.sound.concert.clip==objects.sound.suite[0],"Dusk score");
                    Go(-1.6f,0,-5.43f);Next(6.4f);return;
                }
                if(step==21){
                    float d=room.GetProgramVariable<float>("dusk");
                    Expect(Flight&&d>.19f&&d<.87f,"Midpoint "+d);
                    Frame("Between",new Vector3(-1.6f,1.48f,-5.43f),new Vector3(.5f,3.02f,7));
                    Next(8.3f);return;
                }
                if(step==22){
                    Expect(Flight&&room.GetProgramVariable<float>("dusk")>.98f,"Night at 14.65");
                    Frame("Tutti",new Vector3(-2.7f,1.53f,-4.91f),new Vector3(.44f,4.2f,7),67);
                    Go(0,0,11.92f);Next(5);return;
                }
                if(step==23){
                    Frame("Close",new Vector3(.9f,1.65f,10.13f),objects.whale.position,75);
                    Expect(boat.GetComponent<VRCPickup>()&&!boat.GetComponent<VRCPickup>().IsHeld,"Pickup unavailable");
                    Expect(room.GetProgramVariable<bool>("visited")&&room.GetProgramVariable<int>("guide")==-1,"First visit not remembered");
                    var body=boat.GetComponent<Rigidbody>();
                    body.position=new Vector3(0,-1.49f,9.61f);
                    body.velocity=Vector3.zero;
                    Next(2.42f);return;
                }
                if(step==24){
                    var pos=boat.transform.position;
                    Expect(Vector3.Distance(pos,boat.GetProgramVariable<Vector3>("nest"))<.54f,"Pickup rescue "+pos);
                    Go(-1.8f,0,-3.48f);Next(7.88f);return;
                }
                if(step==25){
                    Expect(Flight&&objects.whale.position.y>12,"Headroom");
                    Frame("Zenith",new Vector3(-1.8f,1.64f,-3.48f),objects.whale.position,81);
                    Next(13.7f);return;
                }
                if(step==26){
                    Expect(Flight&&T>40,"Finale clock");
                    Next(16.15f);return;
                }
                if(step==27){
                    Expect(!Flight&&Night&&Music==0,"Reset at 2126");
                    Expect(Answer==5&&objects.souvenir.activeSelf,"Personal reward reset");
                    Press(0);Press(1);Press(2);Next(.79f);return;
                }
                if(step==28){Expect(Music==21,"Independent same-frame parts");Press(3);Next(2.18f);return;}
                if(step==29){
                    Expect(Flight&&Night&&objects.sound.concert.clip==objects.sound.suite[1],"Wrong dawn score");
                    Next(14.32f);return;
                }
                if(step==30){
                    Expect(room.GetProgramVariable<float>("dusk")<.01f&&Flight,"Dawn transition");
                    Frame("Dawn",new Vector3(.875f,1.7f,-6.2f),new Vector3(.31f,4.11f,8));
                    Next(45.12f);return;
                }
                if(step==31){
                    Expect(!Flight&&!Night&&Music==0&&Answer==5,"Full round trip");
                    Expect(score.GetProgramVariable<int>("revision")==11,"Public mutations");
                    Expect(room.GetProgramVariable<int>("detail")==0&&!room.GetProgramVariable<bool>("lite"),"Detail back to full");
                    Next(.42f);return;
                }
                if(step==32){
                    Press(6);Next(.42f);return;
                }
                if(step==33){
                    Expect(room.GetProgramVariable<bool>("lite")&&room.GetProgramVariable<int>("detail")==1,"Light edition");
                    Expect(((PlayerData.GetInt(me,"Hoshi.Settings")>>4)&3)==1,"Stored detail");
                    Press(6);Next(.42f);return;
                }
                if(step==34){
                    Expect(room.GetProgramVariable<int>("detail")==2&&!room.GetProgramVariable<bool>("lite"),"Automatic detail armed");
                    Expect(((PlayerData.GetInt(me,"Hoshi.Settings")>>4)&3)==2,"Stored automatic detail");
                    Press(6);Next(.42f);return;
                }
                if(step==35){
                    Expect(room.GetProgramVariable<int>("detail")==0,"Detail cycle");
                    int stored=PlayerData.GetInt(me,"Hoshi.Settings");
                    Expect((stored&3)==room.GetProgramVariable<int>("language")&&((stored>>2)&3)==room.GetProgramVariable<int>("volume")&&
                        ((stored>>4)&3)==0,"Stored choices");
                    Finish(true,"two flights, controls, reward, boat rescue, first-visit guide, stored choices and detail cycle");return;
                }
            }catch(Exception e){Finish(false,e.ToString());}
        }
    }
}
