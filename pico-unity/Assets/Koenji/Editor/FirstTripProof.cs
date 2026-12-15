using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Reflection;

namespace Koenji.Editor
{
    [InitializeOnLoad]
    public static class FirstTripProof
    {
        const string Key="V55.first.phase";
        const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
        static T Field<T>(object obj,string name)=>(T)obj.GetType().GetField(name,Flags).GetValue(obj);
        static object Call(object obj,string name,params object[] args)=>obj.GetType().GetMethod(name,Flags).Invoke(obj,args);
        static void Check(bool ok,string message) {if(!ok)throw new Exception("V55FIRST failed "+message);Debug.Log("V55FIRST OK "+message);}
        static FirstTripProof(){EditorApplication.update+=Tick;}
        public static void Run(){
            if(!Application.isBatchMode)throw new Exception("Batch only");
            string phase=Environment.GetEnvironmentVariable("FIRST_PHASE")??"baseline";
            string dir=Path.GetFullPath("../builds/V55First/"+phase);
            Directory.CreateDirectory(dir);
            SessionState.SetString("V55.shots",dir);
            string id=Environment.GetEnvironmentVariable("V55_SESSION");
            if(Guid.TryParseExact(id,"N",out var token))
                SessionState.SetString("V55.proof.root",Path.Combine(Application.temporaryCachePath,"first-"+token.ToString("N")));
            EditorSceneManager.OpenScene(StationAssembly.Scene);
            SessionState.SetString(Key,phase); EditorApplication.EnterPlaymode();
        }
        static void Tick(){
            var phase=SessionState.GetString(Key,"");
            if(phase=="" || !EditorApplication.isPlaying || Time.frameCount<6)return;
            var g=UnityEngine.Object.FindFirstObjectByType<StationGame>();
            if(!g || !g.Ready)return;
            SessionState.EraseString(Key);
            try{
                var cam=g.view.transform;
                var board=Field<RailBoard>(g,"board");
                var input=Field<RailInput>(g,"input");
                int Step()=>Field<int>(g,"tutorialStep");
                void Frame(){Call(g,"TickExperience",.016f);Call(g,"TickTutorialFocus");Call(g,"TickEchoRing",.016f);}
                void Shot(string name)=>PlayCheck.Capture(g,name,cam.position,cam.position,true);
                var coffee=g.FindSite("Btn_Drink_Coffee");
                g.CheckStartChoose();Canvas.ForceUpdateCanvases();
                Vector3 Center(UnityEngine.UI.Image button)=>button.rectTransform.TransformPoint(button.rectTransform.rect.center);
                Pinch(Center(Field<UnityEngine.UI.Image>(board,"startPrimary")),gate:true);
                Check(!Field<bool>(g,"atStartGate"),"pinch start or resume");Frame();
                Debug.Log("V55FIRST coffee="+coffee.bounds.center+" button="+coffee.bounds.size+" spawn="+cam.position+" parent="+coffee.transform.parent.position+" ticket="+g.FindSite("Item_Ticket_2026").bounds.center);
                void Pinch(Vector3 point,bool lose=false,bool gate=false) {
                    var signal=new HandSignal{tuning=g.gestureSettings};
                    var src=cam.position+cam.forward*.14f-cam.up*.14f;
                    var ray=new Ray(src,point-src);
                    input.hand=true;input.gaze=false;input.pointer=1;input.nearValid=false;
                    for(int n=0;n<31;n++){
                        bool closed=n>=8 && n<21;
                        signal.Sample(!(lose && n>=15 && n<=19),ray,closed?.92f:0,closed,closed?.014f:.06f,1f/90);
                        input.began=signal.Began;input.pressed=signal.Down;input.released=input.select=signal.Released;
                        input.ray=ray;
                        if(gate)Call(g,"TickStartGate",1f/90);
                        else if(!(bool)Call(g,"SampleHands",1f/90)){
                            int before=Step();
                            Frame();
                            if(before==Step() || !input.select)Call(g,"PointAndAct",ray,1f/90);
                        }
                        if(input.released) break;
                    }
                    input.began=input.pressed=input.released=input.select=false;
                }
                void Button(string key,bool lose=false) {
                    Frame();Canvas.ForceUpdateCanvases();
                    Check(board.GuideVisible && Field<object>(g,"shownAction").ToString()==key,"card "+key);
                    Check(board.ChipPoint(new Ray(cam.position,board.GuidePoint-cam.position),out _)==2,"visible target");
                    Pinch(board.GuidePoint,lose);
                }
                void FinishTrip(bool toFuture){
                    Check(g.Crossing,"transition started");
                    Frame();Check(!board.GuideVisible,"hide during transit");
                    g.TickAtmosphere(15f);Frame();Frame();
                    Check(!g.Crossing && g.Future==toFuture,"transition complete");
                }
                void StartGuide(bool detour,bool stay=false){
                    Check(Step()==0,"fresh guide");
                    Pinch(cam.position+cam.forward);
                    Check(Step()==1,"release");
                    Pinch(board.MenuChipWorld);Frame();
                    Check(g.MenuOpen && Step()==2,"quick menu");Canvas.ForceUpdateCanvases();
                    var keys=Field<UnityEngine.UI.Image[]>(board,"keys");
                    Pinch(Center(keys[detour?0:9]));Frame();
                    Check(!g.MenuOpen,"single hand quick command");
                    if(detour)FinishTrip(true);
                    if(stay){Button("Stay");Frame();Check(Step()==4,"stationary guide");return;}
                    Check(g.Place(new Vector3(-2.36f,0,7.15f)),"safe floor");
                    Frame();Check(Step()==3,"moved");
                    g.rig.RotateAround(cam.position,Vector3.up,26f);Frame();Frame();Check(Step()==4,"turned");
                }
                void Complete() {
                    Button("Drop");Frame();Check(!g.HasItem && Step()==6,"explicit release");
                    Button("Travel");FinishTrip(true);Check(Step()==8,"final cue");
                    Pinch(cam.position+cam.forward);
                    Check(!g.TutorialActive && g.TutorialCompleted && g.Future,"guide complete");
                }
                if(phase=="baseline"){
                    g.CheckTutorialSet(2);g.BeginTransit();g.TickAtmosphere(15f);Frame();
                    g.CheckTutorialSet(4);Frame();
                    Check(g.Future && Step()==4 && !coffee.gameObject.activeInHierarchy,"reproduced coffee step without active target");
                    Shot("before");
                }
                else if(phase=="early"){
                    Call(g,"ToggleSeated");StartGuide(true);
                    Check(!coffee.gameObject.activeInHierarchy && !Field<GameObject>(g,"tutorialFocus").activeSelf,"no phantom target");
                    Shot("return");Button("Return",true);Frame();
                    Check(!g.Crossing && Step()==4,"tracking loss cancels return");
                    Call(g,"OnApplicationPause",true);
                } else if(phase=="resume"){
                    Check(g.Future && Step()==4 && Field<bool>(g,"seatedMode"),"cold restore seated detour");
                    Button("Return");FinishTrip(false);
                    Check(coffee.gameObject.activeInHierarchy && Step()==4,"available again");Shot("approach");
                    Button("Approach");Frame();Shot("coffee");Button("Coffee");Frame();
                    Check(g.HasItem && Step()==5,"received real drink");Shot("drop");
                    var previous=g.view.transform.position;
                    g.BeginTransit();FinishTrip(true);
                    Check(Step()==4 && !g.HasItem,"automatic item restore is not a drop");
                    Button("Return");FinishTrip(false);
                    Check(Vector3.Distance(previous,g.view.transform.position)<.05f,"same place in both eras");
                    Button("Coffee");Frame();Complete();
                } else if(phase=="normal"){
                    StartGuide(false);
                    Button("Approach");Frame();
                    Check(Vector3.Distance(cam.position,coffee.bounds.center)<2.6f,"within reach");
                    cam.rotation=Quaternion.LookRotation(coffee.bounds.center-cam.position,Vector3.up);
                    Frame();
                    var ring=Field<GameObject>(g,"tutorialFocus").GetComponent<LineRenderer>();
                    var edge=ring.transform.TransformPoint(ring.GetPosition(8))-ring.transform.position;
                    Check(ring.gameObject.activeInHierarchy && Mathf.Abs(Vector3.Dot(edge.normalized,cam.forward))<.01f &&
                        Mathf.Abs(Vector3.Dot(edge.normalized,cam.up))>.99f,"coffee ring faces viewer");
                    Shot("direct");Pinch(coffee.bounds.center);Frame();
                    Check(g.HasItem && Step()==5 && Field<Transform>(g,"held").name.StartsWith("DrinkCan_"),"direct coffee selection");
                    Complete();
                } else if(phase=="still" || phase=="overlap"){
                    var start=cam.position;var facing=cam.rotation;
                    StartGuide(false,true);
                    if(phase=="overlap"){
                        Check(g.Place(new Vector3(-1.9f,0,4.55f)),"manual approach within future footprint");
                        Frame();Button("Coffee");Frame();
                        var at=cam.position;g.BeginTransit();Frame();
                        Check(!g.Crossing && g.HasItem && Step()==5 && Vector3.Distance(at,cam.position)<.001f,"unsafe crossing refused in place");
                        Button("Drop");Frame();Button("ClearAisle");Frame();
                        Check(Step()==6 && !g.Crossing && Quaternion.Angle(cam.rotation,facing)<.01f,"opt-in clear aisle");
                        Button("Travel");FinishTrip(true);
                    } else {
                        Shot("stay");
                        for(int l=0;l<3;l++){
                            Check(board.ChipPoint(new Ray(cam.position,board.HerePoint-cam.position),out _)==3,"stationary target");
                            g.CycleLanguage();Frame();
                        }
                        Pinch(board.HerePoint);Frame();
                        Check(Step()==5 && g.HasItem,"stationary coffee");
                        Complete();
                        Check(Vector3.Distance(start,cam.position)<.001f && Quaternion.Angle(facing,cam.rotation)<.01f,"no forced move or rotation");
                    }
                } else if(phase=="completed"){
                    Check(!g.TutorialActive && g.TutorialCompleted && g.Future,"cold restore after tutorial");
                } else throw new Exception("unknown phase");
                Debug.Log("V55FIRST PASS "+phase);EditorApplication.Exit(0);
            }catch(Exception ex){Debug.LogException(ex);EditorApplication.Exit(1);}
        }
    }
}
