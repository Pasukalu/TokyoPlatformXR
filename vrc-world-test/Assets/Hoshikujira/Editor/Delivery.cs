using System;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Newtonsoft.Json;
using VRC.Core;
using VRC.SDK3.Editor;
using VRC.SDKBase.Editor;
using VRC.SDKBase.Editor.BuildPipeline;
using VRC.SDKBase;
using VRC.SDK3.Components;
using UnityEngine.Networking;
using Object=UnityEngine.Object;

namespace Hoshi
{
    public partial class Studio
    {
        public static void Export()=>LocalWorld.Run(false);
        public static void QAExport()=>LocalWorld.Run(true);
        public static void TestDesktop()=>LocalWorld.Launch(1,false);
        public static void TestDuo()=>LocalWorld.Launch(2,false);
        public static void TestJoin()=>LocalWorld.Launch(1,false);
        public static void TestVR()=>LocalWorld.Launch(1,true);
    }
    // This class calls only the SDK's local world export and test paths. The
    // build request is always presented to registered SDK validators first.
    static class LocalWorld
    {
        static double start;
        static bool completed,ok;
        static string scene;
        static bool qa;
        static bool wasStrip,hadStrip;
        static string Digest(string file)
        {
            using(var handle=File.OpenRead(file))
            using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(handle)).Replace("-","");
        }
        const string stripKey="VRC.SDKBase_StripAllShaders";
        static void Restore()
        {
            if(hadStrip)EditorPrefs.SetBool(stripKey,wasStrip);
            else EditorPrefs.DeleteKey(stripKey);
        }
        internal static void Run(bool test)
        {
            string dest=Studio.OutDir;
            Studio.Check(!string.IsNullOrEmpty(dest)&&!Directory.Exists(dest),"Select a fresh output folder");
            Studio.Check(EditorUserBuildSettings.activeBuildTarget==BuildTarget.StandaloneWindows64,"Windows only");
            qa=test;
            EditorSceneManager.OpenScene(Studio.ScenePath);
            Studio.AssertScene();
            Studio.Check(!Object.FindObjectOfType<HKCheck>(true),"No automatic actions in release");
            scene=qa?PrepareQA():Studio.ScenePath;
            Studio.Report("Local export scene="+scene+" build="+EditorUserBuildSettings.activeBuildTarget);
            Studio.Report("Local client configured="+File.Exists(EditorPrefs.GetString("VRC_installedClientPath")));
            Studio.Check(UpdateLayers.AreLayersSetup()&&UpdateLayers.IsCollisionLayerMatrixSetup(),"SDK layer validation blocked export");
            Studio.Check(VRCBuildPipelineCallbacks.OnVRCSDKBuildRequested(VRCSDKRequestedBuildType.Scene),"SDK build callback blocked export");
            Studio.Report("Layers, matrix, SDK callbacks OK");
            Directory.CreateDirectory(dest);
            hadStrip=EditorPrefs.HasKey(stripKey);wasStrip=EditorPrefs.GetBool(stripKey);
            start=EditorApplication.timeSinceStartup;
            try {
                EditorPrefs.SetBool(stripKey,false);
                VRC_SdkBuilder.shouldBuildUnityPackage=false;
                VRC_SdkBuilder.PreBuildBehaviourPackaging();
                // In SDK 3.10 the callback registration methods are internal.
                // Match their declared signatures, never edit the SDK assemblies.
                const BindingFlags all=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static;
                var builder=typeof(VRC_SdkBuilder);
                var set=builder.GetMethods(all).FirstOrDefault(q=>q.Name=="SetCurrentBuilder"&&q.IsGenericMethodDefinition&&q.GetParameters().Length==0);
                if(set!=null){
                    var b=AppDomain.CurrentDomain.GetAssemblies().Where(a=>a.GetName().Name.StartsWith("VRC"))
                        .SelectMany(a=>a.GetTypes()).FirstOrDefault(t=>t.Name=="ISDKWorldBuilder");
                    if(b!=null)set.MakeGenericMethod(b).Invoke(null,null);
                }
                builder.GetMethod("ClearCallbacks",all).Invoke(null,null);
                builder.GetMethod("RegisterBuildSuccessCallback",all).Invoke(null,new object[]{(EventHandler<(string,string)>)Success});
                builder.GetMethod("RegisterBuildErrorCallback",all).Invoke(null,new object[]{(EventHandler<string>)Fail});
                bool started=VRC_SdkBuilder.RunExportSceneResource();
                Studio.Report("RunExportSceneResource="+started);
                if(!started)Fail(null,"Local exporter did not start");
                EditorApplication.update+=Finish;
            }
            catch(Exception){Restore();throw;}
        }
        static string PrepareQA()
        {
            string slot=Studio.TestCopy();
            NetworkCheck.Attach();
            Studio.Check(EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),slot),"QA scene save");
            return slot;
        }
        static void Success(object sender,(string path,string hash) result)
        {
            try {
                string file=Path.Combine(Studio.OutDir,"Hoshikujira.vrcw");
                Studio.Check(File.Exists(result.path)&&!File.Exists(file),"SDK output missing or collision");
                File.Copy(result.path,file,false);
                long bytes=new FileInfo(file).Length;
                string sha=Digest(file);
                Studio.Check(bytes>1024&&Digest(result.path)==sha,"Export copy mismatch");
                string last=UnityWebRequest.UnEscapeURL(EditorPrefs.GetString("lastVRCPath"));
                File.WriteAllText(Studio.LogDir+"/local-path.txt",result.path);
                File.WriteAllText(Studio.OutDir+"/receipt.json",JsonConvert.SerializeObject(new {
                    scene,qa,version=Application.unityVersion,
                    target=EditorUserBuildSettings.activeBuildTarget.ToString(),
                    export="RunExportSceneResource",sdk="3.10.7",bytes,sha,
                    originalMatches=string.Equals(last,result.path,StringComparison.OrdinalIgnoreCase),
                    localOnly=true,utc=DateTime.UtcNow.ToString("O")
                },Formatting.Indented));
                Studio.Report("export OK qa="+qa+" bytes="+bytes+" sha="+sha);
                ok=true;
            }
            catch(Exception e){Fail(sender,e.ToString());}
            completed=true;
        }
        static void Fail(object sender,string message)
        {
            Debug.LogError("HOSHI export FAILED "+message);
            completed=true;ok=false;
        }
        static void Finish()
        {
            if(!completed&&EditorApplication.timeSinceStartup-start<560)return;
            EditorApplication.update-=Finish;
            Restore();
            if(!completed)Studio.Report("Export timeout");
            EditorApplication.Exit(ok?0:4);
        }
        internal static void Launch(int clients,bool headset)
        {
            string path=UnityWebRequest.UnEscapeURL(EditorPrefs.GetString("lastVRCPath"));
            string check=Environment.GetEnvironmentVariable("HK_SLOT");
            Studio.Check(!string.IsNullOrEmpty(check)&&check.Length==64,"Pass SHA256 as slot for a client test");
            Studio.Check(File.Exists(path)&&Digest(path)==check.ToUpperInvariant(),"Last SDK world differs from selected artifact");
            requestedClients=clients;requestedHeadset=headset;
            EditorSceneManager.OpenScene(Studio.ScenePath);
            Studio.Report("SDK Test Last Build clients="+clients+" vr="+headset+" digest="+check);
            start=EditorApplication.timeSinceStartup;
            EditorApplication.update+=WhenReady;
            if(!EditorApplication.ExecuteMenuItem("VRChat SDK/Show Control Panel")){
                EditorApplication.update-=WhenReady;
                throw new InvalidOperationException("SDK panel not available");
            }
        }
        static int requestedClients;
        static bool requestedHeadset;
        static void WhenReady()
        {
            bool panel=VRCSdkControlPanel.window!=null;
            bool account=APIUser.IsLoggedIn;
            if(EditorApplication.timeSinceStartup-start>37){
                Studio.Report("Test deferred. SDK panel="+panel+" SDK authenticated="+account);
                EditorApplication.update-=WhenReady;EditorApplication.Exit(6);return;
            }
            if(!panel||!account||!VRCSdkControlPanel.TryGetBuilder<IVRCSdkWorldBuilderApi>(out var api))return;
            EditorApplication.update-=WhenReady;
            string expected=Environment.GetEnvironmentVariable("HK_SLOT");
            string current=UnityWebRequest.UnEscapeURL(EditorPrefs.GetString("lastVRCPath"));
            if(!File.Exists(current)||Digest(current)!=expected.ToUpperInvariant()){
                Studio.Report("Test path changed");EditorApplication.Exit(8);return;
            }
            TestReady(api);
        }
        static async void TestReady(IVRCSdkWorldBuilderApi api)
        {
            int n=VRCSettings.NumClients;bool flat=VRCSettings.ForceNoVR;
            int rc=7;
            try{
                VRCSettings.NumClients=requestedClients;
                VRCSettings.ForceNoVR=!requestedHeadset;
                await api.TestLastBuild();
                Studio.Report("SDK test requested");rc=0;
            }catch(Exception e){Studio.Report("SDK test blocked "+e.GetType().Name);}
            finally{
                VRCSettings.NumClients=n;VRCSettings.ForceNoVR=flat;
                EditorApplication.Exit(rc);
            }
        }
    }
}
