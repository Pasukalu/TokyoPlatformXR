using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using VRC.SDKBase;
using VRC.SDKBase.Editor;
using VRC.SDK3.Components;
using VRC.Core;
using VRC.Editor;
using UdonSharpEditor;
using Object = UnityEngine.Object;

namespace Hoshi
{
    public partial class Studio
    {
        internal const string Dir = "Assets/Hoshikujira/";
        internal const string ScenePath = Dir + "Hoshikujira.unity";
        internal const string Tide = "Assets/Tide/";
        internal const string Tokyo = "Assets/TokyoPlatform/";
        internal static string LogDir => Environment.GetEnvironmentVariable("HK_LOG");
        internal static string OutDir => Environment.GetEnvironmentVariable("HK_DEST");
        internal static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }
        internal static void Report(string s) => Debug.Log("HOSHI " + s);
        internal static T Load<T>(string path) where T:Object
        {
            var obj=AssetDatabase.LoadAssetAtPath<T>(path);
            Check(obj,"No "+typeof(T).Name+" at "+path);
            return obj;
        }
        public static void Probe()
        {
            Report("editor="+Application.unityVersion+" "+EditorUserBuildSettings.activeBuildTarget+
                " "+QualitySettings.activeColorSpace+" "+SystemInfo.graphicsDeviceName);
            foreach (var name in new[]{"Aoi_portraits","Mio_portraits","Boat_lacquer","Rapid_lacquer","Hands_lacquer","Aoi_lacquer","Mio_lacquer","Stamp_lacquer","Ticket_lacquer","Print_duet"})
            {
                var mesh=Load<Mesh>(Tide+"Edition/"+name+".asset");
                Report(name+" "+mesh.vertexCount+" "+mesh.bounds.ToString("F3")+" u="+mesh.uv.Min(v=>v.x)+".."+mesh.uv.Max(v=>v.x));
            }
            foreach(var t in new[]{typeof(VRC_SdkBuilder),typeof(VRCSceneDescriptor),typeof(VRC.SDK3.Components.VRCSpatialAudioSource),typeof(VRCMirrorReflection),typeof(VRC.SDK3.Components.VRCPickup),typeof(VRCObjectSync),typeof(VRCPlayerApi)}) {
                var info=t.GetMembers(BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly)
                    .Where(k=> k.MemberType!=MemberTypes.Method||!((MethodInfo)k).IsSpecialName);
                File.AppendAllText(LogDir+"/api.txt",t.FullName+"\n"+string.Join("\n",info.Select(x=>x.ToString()))+"\n");
            }
            Report("Client path configured="+File.Exists(VRC_SdkBuilder.VRCPath));
            foreach(var asm in AppDomain.CurrentDomain.GetAssemblies().Where(a=>a.GetName().Name.StartsWith("VRC"))) {
                foreach(var t in asm.GetTypes().Where(x=>x.Name=="VRCSettings")){
                    Report("SDK settings "+t.FullName);
                    foreach(var k in t.GetProperties(BindingFlags.Public|BindingFlags.Static))
                        if(k.Name.Contains("Client")||k.Name.Contains("VR")||k.Name.Contains("WorldReload"))
                            Report(k.Name+" "+k.GetValue(null));
                }
            }
        }
    }
}
