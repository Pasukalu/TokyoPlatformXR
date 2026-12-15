using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Koenji.Editor
{
    [InitializeOnLoad]
    public static class V55Proof
    {
        const string RunKey="V55.proof", Root="V55.proof.root", Photos="V55.shots";
        static int step,run,frame;
        static int Phase {
            get {
                var args=Environment.GetCommandLineArgs(); int slot=Array.IndexOf(args,"-v55phase");
                return slot<0?0:int.Parse(args[slot+1]);
            }
        }
        static string DiskRoot {
            get {
                string id=Environment.GetEnvironmentVariable("V55_SESSION");
                if(!Guid.TryParseExact(id,"N",out var tag)) throw new Exception("Supply unique V55_SESSION");
                return Path.Combine(Application.temporaryCachePath,"V55-"+tag.ToString("N")+(Phase>3?"-b":"-a"));
            }
        }
        static float after;
        static readonly int[] Routes={1,2,2,1};
        static double start;
        static V55Proof() { EditorApplication.update+=Tick; start=EditorApplication.timeSinceStartup; }
        static void Require(bool ok,string what) { if(!ok) throw new Exception(what); Debug.Log("V55PROOF "+what+" OK"); }
        static void Storage()
        {
            string folder=Path.Combine(Application.temporaryCachePath,"fault-"+Guid.NewGuid().ToString("N"));
            var store=new JourneyStore(folder,false);
            store.SetInt("memory",511); Require(store.Commit(),"first commit");
            store.SetInt("memory",1023); Require(store.Commit(),"second commit");
            File.WriteAllText(Path.Combine(folder,"a.json.tmp"),"interrupted");
            Require(new JourneyStore(folder,false).GetInt("memory")==1023,"interrupted staging");
            string path=Path.Combine(folder,"b.json");
            File.WriteAllText(path,File.ReadAllText(path).Replace("1023","1022"));
            store=new JourneyStore(folder,false);
            Require(store.Recovered && store.GetInt("memory")==511 && store.Commit(),"bad digest fallback");
            File.WriteAllText(path,"{");
            Require(new JourneyStore(folder,false).GetInt("memory")==511,"truncated generation fallback");
        }
        static void Inputs()
        {
            foreach(int fps in new[]{30,60,72,90,120}) {
                var h=new HandSignal(); int begin=0,end=0;
                void Feed(int n,bool valid,bool closed) {
                    for(int j=0;j<n;j++) {
                        h.Sample(valid,new Ray(Vector3.zero,Vector3.forward),closed?.93f:0,closed,closed?.014f:.057f,1f/fps);
                        if(h.Began) begin++; if(h.Released) end++;
                    }
                }
                Feed(16,true,true); Feed(10,true,false); Feed(1,true,true); Feed(10,true,false);
                Require(begin==0 && end==0,"no ghost or spike "+fps);
                Feed(12,true,true); Feed(2,false,true); Feed(12,true,true); Feed(10,true,false);
                Require(begin==1 && end==0,"loss while closed "+fps);
                Feed(20,true,true); Feed(16,true,false);
                Require(begin==2 && end==1,"clean click "+fps);
            }
            var click=new ReleaseClick();
            bool Press(string key,int id)=>click.Step(key,id,true,false,true,.016f);
            bool Release(string key,int id)=>click.Step(key,id,false,true,false,.016f);
            Require(!Press("a",1) && !Release("b",1) && !Press("a",2) && !Release("a",1),"cancel and handoff");
            Require(!Press("menu",3) && Release("menu",3) && !Release("menu",3),"controller pointer simulation");
        }
        static void NewSlot()=>SessionState.SetString(Root,Path.Combine(Application.temporaryCachePath,"journey-"+Guid.NewGuid().ToString("N")));
        public static void Run()
        {
            if(!Application.isBatchMode) throw new Exception("Batch only");
            Storage(); Inputs();
            var dir=Path.GetFullPath("../builds/V55/Editor");
            Directory.CreateDirectory(dir); SessionState.SetString(Photos,dir);
            if(Phase==0) NewSlot();
            else {
                if(Phase<1 || Phase>6 || ((Phase%3==1)==Directory.Exists(DiskRoot))) throw new Exception("Bad phase or reused QA session");
                SessionState.SetString(Root,DiskRoot);
            }
            EditorSceneManager.OpenScene(StationAssembly.Scene);
            SessionState.SetBool(RunKey,true); EditorApplication.EnterPlaymode();
        }
        static void Finish(int result) {
            SessionState.EraseBool(RunKey); SessionState.EraseString(Root); SessionState.EraseString(Photos);
            EditorApplication.Exit(result);
        }
        static void Tick()
        {
            if(!SessionState.GetBool(RunKey,false)) return;
            try {
                if(EditorApplication.timeSinceStartup-start>210) throw new TimeoutException("step="+step+" run="+run);
                if(!EditorApplication.isPlaying || EditorApplication.isCompiling || Time.frameCount<frame || Time.time<after) return;
                var g=UnityEngine.Object.FindFirstObjectByType<StationGame>();
                if(!g || !g.Ready) return;
                if(frame==0 && Phase>0) {
                    run=(Phase>3?2:0)+(Phase%3==0?1:0);
                    step=Phase%3==1?0:11;
                    Debug.Log("V55PROOF process="+System.Diagnostics.Process.GetCurrentProcess().Id+" phase="+Phase);
                }
                var post=g.PostOffice;
                var eye=g.view.transform.position;
                void Shot(string name)=>PlayCheck.Capture(g,name,eye,eye,true);
                void Tap(string name)=>g.Touch(g.FindSite(name));
                int route=Routes[run];
                frame=Time.frameCount+2; after=Time.time+.45f;
                switch(step++) {
                    case 0:
                        if(run==0) {
                            foreach(int generation in new[]{50,52,54}) { g.VerifyLegacy(generation); Debug.Log("V55PROOF legacy fixture "+generation+" OK"); }
                            g.CheckStartChoose(); Shot("title");
                        }
                        g.SkipStartGate(); g.SkipTutorial(true);
                        Require(!g.Future && g.Memories==0,"fresh isolated journey");
                        if(run==0) { g.CheckPanel(4); g.Command(5); g.Command(5); g.Command(13); }
                        g.CheckPanel(5); Shot("quick"); g.Command(5); Shot("tasks"); g.Command(13);
                        Tap("Item_Ticket_2026"); Tap("CardReaderFacility_2026"); g.ResetItems();
                        Tap("Item_Newspaper_2026"); g.UseItem(); g.ResetItems();
                        Tap("Btn_Drink_Coffee"); g.UseItem(); g.UseItem(); Tap("RecycleBinInteractive_2026");
                        Tap("Prop_OrigamiCrane_2026"); Tap("StationStampDesk_2026");
                        g.CheckTrainAt(15.2f); Tap("Seat_2026_North_West"); g.TickAtmosphere(.1f); g.Stand(); g.Home();
                        Tap("Item_Flashlight"); g.UseItem(); g.CheckLong(); g.BeginTransit(); g.TickAtmosphere(15);
                        Tap("DamagedVendingTrigger"); g.ResetItems();
                        Tap("Item_OldPhoto_2126"); g.UseItem(); g.ResetItems();
                        Tap("Prop_WindChime_2126"); Require(g.MemoryCount==9,"nine echoes");
                        Require(g.Place(post.transform.TransformPoint(new Vector3(0,0,-2.06f))),"approach"); break;
                    case 1:
                        Require(post.page==0,"locked"); Tap("Prop_TimeCapsule_2126"); break;
                    case 2:
                        Require(post.page==1 && g.Memories==1023 && post.center.enabled,"unlocked");
                        V55GestureProof.PostClick(g,post.center,run<2?1:2); break;
                    case 3:
                        Require(post.page==2,"letter"); V55GestureProof.PostClick(g,post.center,run<2?1:2); break;
                    case 4:
                        Require(post.page==3 && post.waves.enabled && post.wheels.enabled && !post.center.enabled,"choice");
                        if(run<2) {
                            g.CheckPanel(6); if(run==0) Shot("reply");
                            g.Command(route==1?16:5);
                        } else V55GestureProof.PostClick(g,route==1?post.waves:post.wheels,2);
                        break;
                    case 5:
                        Require(post.page==3+route,"fold "+route);
                        g.VerifyChapterFile();
                        post.Drive(false,true,0,50,1,1); post.Drive(true,true,0,2,1,1);
                        Require(post.page==3+route && post.center.enabled,"return from distance");
                        V55GestureProof.PostClick(g,post.center,run<2?1:2); break;
                    case 6:
                        Require(post.page==6,"sail"); g.VerifyChapterFile(); g.CheckPanel(5);
                        float at=post.Beat; post.Drive(true,true,0,2,1,1,true);
                        Require(at==post.Beat,"menu freezes score"); g.Command(13); break;
                    case 7:
                        if(post.page<7) {step--;break;}
                        Require(post.page==7,"voyage"); break;
                    case 8:
                        if(post.page<8) {step--;break;}
                        Require(post.page==7+route && g.EchoRingHeard && !post.center.enabled,"reunion");
                        PlayCheck.Capture(g,"reunion-"+route,post.transform.TransformPoint(new Vector3(0,1.6f,-2.1f)),post.transform.position+Vector3.up*1.55f); break;
                    case 9:
                        if(post.page<10) {step--;break;}
                        Require(post.page==10 && post.center.enabled,"archive ready"); V55GestureProof.PostClick(g,post.center,run<2?1:2);
                        Require(post.page==1 && g.ArchivedRoutes==(run%2==0?route:3),"archive committed"); break;
                    case 10:
                        if(Phase!=0) { Debug.Log("V55PROOF exit archived route="+route); Finish(0); return; }
                        Debug.Log("V55PROOF reloading scene route="+route);
                        EditorSceneManager.LoadSceneInPlayMode(StationAssembly.Scene,new LoadSceneParameters(LoadSceneMode.Single)); break;
                    case 11:
                        g.VerifyResume(run%2==0?route:3,route);
                        Require(g.Future && g.Memories==1023 && g.EchoRingHeard,"reloaded "+run+" reply="+route);
                        g.CheckPanel(6); g.Command(5); Shot("album"); g.Command(13);
                        if(Phase!=0 && Phase%3==0) { Debug.Log("V55PROOF COLD ORDER PASS "+Phase); Finish(0); return; }
                        run++;
                        if(run==4) { Debug.Log("V55PROOF BOTH ORDERS PASS"); Finish(0); return; }
                        if(run==2) { NewSlot(); EditorSceneManager.LoadSceneInPlayMode(StationAssembly.Scene,new LoadSceneParameters(LoadSceneMode.Single)); step=0; }
                        else step=2;
                        break;
                }
            } catch(Exception e) { Debug.LogException(e); Finish(1); }
        }
    }
}
