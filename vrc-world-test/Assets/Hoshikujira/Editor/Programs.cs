using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UdonSharp;
using UdonSharpEditor;
using VRC.Udon;
using UnityEngine;

namespace Hoshi
{
    internal static class NetworkCheck
    {
        internal static void Attach()
        {
            var t=new GameObject("Local QA only");
            var probe=t.AddUdonSharpComponent<HKCheck>();
            probe.room=UnityEngine.Object.FindObjectOfType<HKRoom>();
            probe.master=probe.room.conductor;
            var controls=UnityEngine.Object.FindObjectsOfType<HKKey>();
            probe.keys=Enumerable.Range(0,19).Select(i=>controls.First(a=>a.code==i)).ToArray();
            UdonSharpEditorUtility.CopyProxyToUdon(probe);
            Studio.Report("Network instrumentation active in QA slot only");
        }
    }
    public partial class Studio
    {
        internal static readonly string[] BehaviourTypes={"HKRoom","HKKey","HKSound","HKConductor","HKCharm","HKCheck"};
        partial void Programs()
        {
            foreach(string n in BehaviourTypes){
                string path=Dir+n+".asset";
                if(AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(path))continue;
                var template=ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
                template.sourceCsScript=Load<MonoScript>(Dir+n+".cs");
                AssetDatabase.CreateAsset(template,path);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            UdonSharp.Compiler.UdonSharpCompilerV1.CompileSync();
            AssetDatabase.SaveAssets();
            foreach(string n in BehaviourTypes){
                var program=Load<UdonSharpProgramAsset>(Dir+n+".asset");
                var compiled=program.SerializedProgramAsset.RetrieveProgram();
                Check(compiled!=null && compiled.ByteCode!=null && compiled.ByteCode.Length>0,"No Udon bytecode for "+n);
                Report(n+" instructions bytes="+compiled.ByteCode.Length);
            }
            Report("Compiled "+BehaviourTypes.Length+" UdonSharp behaviours");
        }
        public static void Inspect()
        {
            new Studio().Programs();
            Report("Client path configured="+File.Exists(VRC.SDKBase.Editor.VRC_SdkBuilder.VRCPath));
        }
    }
}
