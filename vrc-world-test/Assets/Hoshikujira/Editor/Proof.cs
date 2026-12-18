using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.Core;
using VRC.Udon;
using UdonSharp;
using UdonSharpEditor;
using Newtonsoft.Json;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;

namespace Hoshi
{
    public partial class Studio
    {
        const int terrain=1|(1<<11);
        const float resolution=.168f;
        static bool Walk(Vector3 xz,out Vector3 result)
        {
            result=Vector3.zero;
            if(!Physics.Raycast(xz+Y*1.1f,-Y,out var hit,1.28f,terrain,QueryTriggerInteraction.Ignore))return false;
            if(hit.collider.gameObject.layer!=0||hit.normal.y<.94f)return false;
            result=hit.point;
            return !Physics.CheckCapsule(result+Y*.294f,result+Y*1.585f,.236f,terrain,QueryTriggerInteraction.Ignore);
        }
        static List<Vector3> Routes(Vector3 spawn)
        {
            int n=240;int start=120*n+120;
            List<Vector3> area=new List<Vector3>();
            bool[] seen=new bool[n*n];
            Queue<int> queue=new Queue<int>();
            int[] offsets={1,-1,n,-n};
            queue.Enqueue(start);seen[start]=true;
            while(queue.Count>0){
                int q=queue.Dequeue();
                var plane=V(spawn.x+(q%n-120)*resolution,0,spawn.z+(q/n-120)*resolution);
                if(!Walk(plane,out var p))continue;
                area.Add(p);
                foreach(int offset in offsets){
                    int j=q+offset;
                    if(j<0||j>=seen.Length||seen[j]||Abs(j%n-q%n)>1)continue;
                    seen[j]=true;queue.Enqueue(j);
                }
            }
            return area;
        }
        internal static void AssertScene()
        {
            var all=Object.FindObjectsOfType<Transform>(true).Where(t=>t.gameObject.scene==SceneManager.GetActiveScene()).ToArray();
            int missing=all.Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            Check(missing==0,"Missing scripts "+missing);
            var desc=Object.FindObjectsOfType<VRCSceneDescriptor>(true);
            Check(desc.Length==1 && desc[0].spawns.Length>0,"Single world, valid spawn");
            Check(string.IsNullOrEmpty(desc[0].GetComponent<PipelineManager>().blueprintId),"Must be unlinked");
            Check(Object.FindObjectsOfType<Camera>(true).Length==0,"Unexpected world camera");
            Check(Object.FindObjectsOfType<HKRoom>(true).Length==1 && Object.FindObjectsOfType<HKConductor>(true).Length==1,"Missing conductor");
            var values=Object.FindObjectsOfType<UdonSharpBehaviour>(true);
            foreach(var p in values) {
                var program=UdonSharpEditorUtility.GetBackingUdonBehaviour(p);
                Check(program&&program.programSource,"Lost Udon backing "+p.name);
                var code=program.programSource.SerializedProgramAsset.RetrieveProgram();
                Check(code!=null&&code.ByteCode.Length>0,"Empty backing "+p.name);
                if(p is HKKey || p is TokyoPlatform.Udon.StationSeatController){
                    var so=new SerializedObject(program);
                    Check(so.FindProperty("interactText").stringValue!="Use","Default prompt on "+p.name);
                }
            }
            var room=Object.FindObjectOfType<HKRoom>();
            Check(room.whale&&room.calves&&room.train&&room.sound&&room.record&&room.orrery&&room.prize&&room.crank&&room.portrait,"Rig not wired");
            Check(room.conductor&&room.wheels.Length==3&&room.mirror&&!room.mirror.activeSelf&&!room.souvenir.activeSelf,"Cabinets");
            Check(room.sound.suite.Length==2 && room.sound.cylinders.Length==9 && room.sound.notes.Length==7,"Sound banks incomplete");
            foreach(var clip in room.sound.cylinders) Check(Abs(clip.length-14.65f)<.008f,"Stem duration "+clip.length);
            foreach(var clip in room.sound.suite) Check(Abs(clip.length-58.6f)<.008f,"Suite duration "+clip.length);
            var renderers=Object.FindObjectsOfType<MeshRenderer>(true);
            foreach(var r in renderers){
                var m=r.sharedMaterial;
                Check(m!=null&&m.shader!=null&&m.shader.isSupported&&!ShaderUtil.ShaderHasError(m.shader),"Material "+r.name);
                Check(r.GetComponent<MeshFilter>().sharedMesh,"Missing mesh "+r.name);
            }
            var keys=Object.FindObjectsOfType<HKKey>(true);
            Check(keys.Select(k=>k.code).Distinct().Count()==19&&keys.All(k=>k.room==room),"Missing interactions");
            Check(Object.FindObjectsOfType<VRCPickup>(true).Length==2,"Pickup count");
            Check(Object.FindObjectsOfType<VRC.SDK3.Components.VRCStation>(true).Length==14,"Station count");
            var invalid=all.SelectMany(t=>t.GetComponents<MonoBehaviour>()).Where(o=>o.GetType().Assembly.GetName().Name=="Assembly-CSharp"
                && !(o is UdonSharpBehaviour)).ToArray();
            Check(invalid.Length==0,"Custom runtime MonoBehaviour");
            var deps=AssetDatabase.GetDependencies(SceneManager.GetActiveScene().path);
            Check(!deps.Any(p=>p.Contains("TideCandidate.unity")||p.Contains("TokyoPlatform/Scenes")||p.Contains("NorthLetters.unity")),"Old scene dependency");
            Report("Validation nodes="+all.Length+" renderers="+renderers.Length+" programs="+values.Length+
                " triangles (includes all secondaries)="+renderers.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));
        }
        static int ReachCount(List<Vector3> pts,Collider target,float eye,float reach,out Vector3 best)
        {
            int count=0;best=O;float min=99;
            Vector3 aim=target.bounds.center;
            foreach(var p in pts){
                var view=p+Y*eye;
                var ray=aim-view;float d=ray.magnitude;
                if(d>reach||d<.64f||Abs(ray.y)/d>.88f)continue;
                if(!Physics.Raycast(view,ray/d,out var hit,d+.07f,~0,QueryTriggerInteraction.Collide)||hit.collider!=target)continue;
                count++;
                float weight=Abs(1.43f-d);
                if(weight<min){best=p;min=weight;}
            }
            return count;
        }
        public static void Proof()
        {
            var scene=EditorSceneManager.OpenScene(ScenePath);
            Physics.SyncTransforms();
            AssertScene();
            var desc=Object.FindObjectOfType<VRCSceneDescriptor>();
            var failures=new List<string>();
            var points=Routes(desc.spawns[0].position);
            // Expand again from the stage centre. Both grids share a large
            // overlap verified below; the seaward edge lies beyond the first.
            var inner=Routes(V(2,0,2));
            bool connected=points.Any(p=>Vector3.Distance(p,V(2,0,2))<.25f);
            if(!connected)failures.Add("Disconnected entrance");
            points=points.Where(p=>p.z<1f).Concat(inner.Where(p=>p.z>=1f)).ToList();
            foreach(var pos in new[]{V(0,0,13.68f),V(14,.55f,0),V(-14,.55f,0),V(0,0,-13.5f)}){
                if(!points.Any(p=>Vector3.Distance(pos,p)<.33f))failures.Add("Not connected "+pos);
            }
            var rows=new List<object>();
            List<Collider> targets=new List<Collider>();
            foreach(var key in Object.FindObjectsOfType<HKKey>())targets.Add(key.GetComponent<Collider>());
            foreach(var seat in Object.FindObjectsOfType<VRC.SDK3.Components.VRCStation>()){
                targets.Add(seat.GetComponent<Collider>());
                var p=seat.stationExitPlayerLocation.position;
                if(!points.Any(q=>Vector3.Distance(q,p)<.27f))failures.Add("Seat exit obstructed "+p.ToString("F2"));
            }
            foreach(var hand in Object.FindObjectsOfType<VRCPickup>())targets.Add(hand.GetComponent<Collider>());
            int tests=0;float[] eyes={1.04f,1.62f,2.03f};
            foreach(var target in targets.OrderBy(c=>c.name)){
                var program=target.GetComponent<UdonBehaviour>();
                float reach=program?new SerializedObject(program).FindProperty("proximity").floatValue:1.84f;
                var count=new List<int>();
                var positions=new List<string>();
                foreach(float h in eyes){
                    int n=ReachCount(points,target,h,reach,out var best);
                    if(n==0)failures.Add("Zero sightline "+target.name+" "+h.ToString("F2")+" at "+target.bounds.center);
                    count.Add(n);positions.Add(best.ToString("F2"));tests++;
                }
                rows.Add(new {name=target.name,position=target.bounds.center.ToString("F2"),reach,visible=count,examples=positions});
            }
            int boundaryGaps=0;
            // A horizontal ray below the raised east and west floors is meaningless.
            // Start just outside each part of the outline and cast inward at local
            // shin and waist height. Ignore the central furniture and other rails.
            int samples=0;
            for(int j=0;j<4;j++){
                var orientation=Yaw(90*j);
                bool ramp=(j&1)!=0;
                float len=ramp?17.14f:j==0?14.6f:15.5f;
                void Edge(Vector3 pos,Vector3 outward){
                    foreach(float h in new[]{.32f,.736f}){
                        samples++;
                        var origin=orientation*(pos+Y*h+outward*.32f);
                        if(Physics.SphereCast(origin,.096f,orientation*(-outward),out var hit,.638f,1<<11,QueryTriggerInteraction.Ignore))continue;
                        boundaryGaps++;
                        if(boundaryGaps<5)failures.Add("Open balustrade at "+origin);
                    }
                }
                for(int i=0;i<=160;i++){
                    float a=PI*.125f+PI*.25f*i/160;
                    Edge(P(a,Radius),D(a));
                    float z=Lerp(Shoulder,len,i/160f);
                    float elevation=ramp?EastHeight*InverseLerp(Shoulder,11.16f,z):0;
                    for(int s=-1;s<=1;s+=2)Edge(V(s*Width,elevation,z),X*s);
                    Edge(V(Lerp(.105f-Width,Width-.105f,i/160f),ramp?EastHeight:0,len),Z);
                }
            }
            var assets=AssetDatabase.GetDependencies(scene.path).Where(p=>p.StartsWith("Assets/")).OrderBy(p=>p).ToArray();
            File.WriteAllLines(LogDir+"/dependencies.txt",assets);
            Report("Navigation floor="+points.Count+" cells~"+RoundToInt(points.Count*resolution*resolution)+"m2 viewpoints="+tests+" boundary samples="+samples+" gaps="+boundaryGaps);
            var cam=TempCamera();
            var r=Object.FindObjectOfType<HKRoom>();
            FilmState(19,1,.93f,Vector4.one,13);
            foreach(int s in new[]{-1,1})
                Shot(cam,LogDir+"/Stereo"+s,V(s*.032f,1.55f,-3.3f),V(s*.032f,3,6),77,1408,1408,4);
            // Sample the exact flight equation used in Udon, with calm active too.
            float minimum=999,drift=0,step=0;
            for(int k=0;k<2;k++){
                Vector3 prior=O;
                for(int j=0;j<=1172;j++){
                    r._Pose(j*.05f,k,31.3f);
                    if(j>0)step=Max(step,(r.whale.localPosition-prior).magnitude);
                    prior=r.whale.localPosition;
                    if(k==0)drift=Max(drift,Abs(prior.x));
                    if(prior.z<14)minimum=Min(minimum,prior.y);
                }
            }
            if(step>1.9f||minimum<9||drift>3.3f)failures.Add("Unbounded whale path");
            Report("Choreography min sea-deck altitude="+minimum+" max 50ms displacement="+step+" calm offset="+drift);
            Object.DestroyImmediate(cam.gameObject);
            var report=new {scene=ScenePath,spawn=desc.spawns[0].position.ToString("F2"),connected,cells=points.Count,
                resolution,heights=eyes,tests,boundarySamples=samples,boundaryGaps,minimum,step,drift,targets=rows,failures};
            File.WriteAllText(LogDir+"/proof.json",JsonConvert.SerializeObject(report,Formatting.Indented));
            foreach(var msg in failures)Report("FAIL "+msg);
            Check(failures.Count==0,"See proof.json");
            Report("Proof passed");
        }
    }
}
