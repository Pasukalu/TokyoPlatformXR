using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Reflection;
using UnityEngine.UI;

namespace Koenji.Editor
{
    // Synthetic rays and joint distances exercise production picking and release logic.
    // This never claims hardware gesture detection or device timings.
    [InitializeOnLoad]
    public static class V55InputProof
    {
        const string Key="V55.hand.test";
        const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
        static V55InputProof() { EditorApplication.update+=Tick; }
        static T Field<T>(object obj,string name)=>(T)obj.GetType().GetField(name,Flags).GetValue(obj);
        static object Invoke(object obj,string name,params object[] args)=>obj.GetType().GetMethod(name,Flags).Invoke(obj,args);
        static void Test(bool pass,string label) {
            if(!pass) throw new Exception("V55INPUT failed "+label);
            Debug.Log("V55INPUT "+label+" OK");
        }
        public static void Run() {
            if(!Application.isBatchMode) throw new Exception("Batch only");
            EditorSceneManager.OpenScene(StationAssembly.Scene);
            Directory.CreateDirectory(Path.GetFullPath("../builds/V55/Editor"));
            SessionState.SetString("V55.shots",Path.GetFullPath("../builds/V55/Editor"));
            SessionState.SetBool(Key,true); EditorApplication.EnterPlaymode();
        }
        static void Tick() {
            if(!SessionState.GetBool(Key,false) || !EditorApplication.isPlaying || Time.frameCount<5) return;
            var g=UnityEngine.Object.FindFirstObjectByType<StationGame>();
            if(!g || !g.Ready) return;
            SessionState.EraseBool(Key);
            try {
                var board=Field<RailBoard>(g,"board");
                var input=Field<RailInput>(g,"input");
                var cam=g.view.transform;
                Ray RayTo(Vector3 point) {
                    var from=cam.position+cam.forward*.16f-cam.up*.14f;
                    return new Ray(from,point-from);
                }
                Ray Button(Image image)=>RayTo(image.rectTransform.TransformPoint(image.rectTransform.rect.center));
                void Shot(string name)=>PlayCheck.Capture(g,name,cam.position,cam.position,true);
                g.CheckStartChoose(); Canvas.ForceUpdateCanvases();
                Test(board.StartPoint(Button(Field<Image>(board,"startPrimary")))==0 &&
                    board.StartPoint(Button(Field<Image>(board,"startSecondary")))==1,"start card");
                g.SkipStartGate();
                g.CheckTutorialSet(0);
                Invoke(g,"TickTutorial",.016f);
                var hands=Field<HandVisuals>(g,"handVis");
                hands.Render(input,false,false,false,false,cam.position+cam.forward,"",true,cam);
                Shot("demonstration"); hands.Render(input,true,false,false,false,default,"");
                g.CheckTutorialSet(2);
                typeof(StationGame).GetField("tutorialStepAt",Flags).SetValue(g,Time.unscaledTime-20f);
                Invoke(g,"TickTutorial",.016f);
                Test(Field<int>(g,"tutorialStep")==2,"idle cannot pass movement");
                Shot("tutorial-move");
                g.CheckPlaceGazeChips(); board.ShowMenuChip(true);
                Test(board.ChipPoint(RayTo(board.MenuChipWorld),out _)==0,"one hand menu");
                Test(board.ChipPoint(RayTo(board.SkipChipWorld),out _)==1,"one hand skip");
                g.SkipTutorial(); g.CheckPanel(5);
                var buttons=Field<Image[]>(board,"keys");
                for(int lang=0;lang<3;lang++) {
                    g.CheckPanel(5); Canvas.ForceUpdateCanvases();
                    for(int j=0;j<10;j++) Test(board.Point(Button(buttons[j]),out _)==(j==0?16:j+4),"quick "+lang+" key "+j);
                    board.Point(new Ray(cam.position,-cam.forward),out _);
                    Shot("quick-"+lang); g.CycleLanguage();
                }
                g.Command(13);
                g.CheckPanel(4); g.Command(5); g.Command(13);
                g.CheckPanel(5);
                Test(board.Point(Button(buttons[1]),out _)==5,"seated task target");
                g.Command(13);
                g.CheckEchoRing();
                var post=g.PostOffice;
                g.Place(post.transform.TransformPoint(new Vector3(0,0,-2.06f)));
                input.hand=true; input.nearValid=false; input.gaze=false;
                void Pick(BoxCollider target,int pointer) {
                    Physics.SyncTransforms();
                    var ray=RayTo(target.bounds.center);
                    var hit=Invoke(g,"Pick",ray,ray.GetPoint(1.7f)) as Collider;
                    Test(hit==target,"ray "+target.name+" actual="+(hit?hit.name:"none"));
                    var h=new HandSignal(); int fired=0;
                    for(int frame=0; frame<31;frame++){
                        bool pinch=frame>=9 && frame<20;
                        h.Sample(true,ray,pinch?.86f:0,pinch,pinch?.016f:.060f,1f/90);
                        input.pointer=pointer; input.began=h.Began; input.released=h.Released; input.pressed=h.Down;
                        if((bool)Invoke(g,"ReleasedOn",hit.name)) fired++;
                    }
                    Test(fired==1,"release "+pointer);
                }
                Pick(post.center,1);
                post.Restore(3,false,1); post.Drive(true,true,0,2,1,1);
                Pick(post.waves,1); Pick(post.wheels,2);
                post.Restore(4,false,1); post.Drive(true,true,0,2,1,1);
                Pick(post.center,2);
                post.Restore(10,false,21); post.Drive(true,true,0,2,1,1);
                Pick(post.center,1);
                Invoke(g,"OnApplicationPause",true);
                Invoke(g,"OnApplicationPause",false);
                Test(post.page==10,"pause callback retains stage");
                V55GestureProof.Run(g,board,input);
                Debug.Log("V55INPUT PASS simulated only");
                EditorApplication.Exit(0);
            } catch(Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
    }
}
