// WP-06O-2 仅 Editor 的盲道实例化/LOD/合批探针。正式世界场景不改。
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using Unity.Profiling;
using Newtonsoft.Json;

public static class WP06O2Probe {
    const string DST="Assets/TokyoPlatform/WP06O2/";
    const string ScenePath=DST+"Probe.unity";
    static readonly string Root=Path.GetFullPath(Application.dataPath+"/../../");
    static string LogDir=Root+"logs/WP-06O-2/vrc/";
    class Inst { public string id,side,region; public float[] position; }
    class Data { public int count; public List<Inst> instances; public List<Region> regions; }
    class Region { public string id; public float zMin,zMax; public int count; }
    static Data Load(){
        var p=Root+"tools/wp06o2/tactile-instances.json";
        var d=JsonConvert.DeserializeObject<Data>(File.ReadAllText(p));
        if(d==null||d.count!=18300)throw new Exception("instance data count "+(d==null?-1:d.count));
        return d;
    }
    static Mesh StudMesh(int sides,string name){
        var mesh=new Mesh{name=name};
        var verts=new List<Vector3>(); var tris=new List<int>();
        float rTop=.0105f,rBot=.013f,h=.0055f;
        for(int i=0;i<sides;i++){
            float a0=i*Mathf.PI*2/sides,a1=(i+1)*Mathf.PI*2/sides;
            Vector3 b0=new Vector3(Mathf.Cos(a0)*rBot,-h/2,Mathf.Sin(a0)*rBot);
            Vector3 b1=new Vector3(Mathf.Cos(a1)*rBot,-h/2,Mathf.Sin(a1)*rBot);
            Vector3 t0=new Vector3(Mathf.Cos(a0)*rTop, h/2,Mathf.Sin(a0)*rTop);
            Vector3 t1=new Vector3(Mathf.Cos(a1)*rTop, h/2,Mathf.Sin(a1)*rTop);
            int k=verts.Count; verts.Add(b0);verts.Add(b1);verts.Add(t1);verts.Add(t0);
            tris.Add(k);tris.Add(k+1);tris.Add(k+2); tris.Add(k);tris.Add(k+2);tris.Add(k+3);
            int c=verts.Count; verts.Add(Vector3.zero);verts.Add(t0);verts.Add(t1);
            tris.Add(c);tris.Add(c+1);tris.Add(c+2);
            int d=verts.Count; verts.Add(Vector3.zero);verts.Add(b1);verts.Add(b0);
            tris.Add(d);tris.Add(d+1);tris.Add(d+2);
        }
        mesh.SetVertices(verts);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
        var path=DST+name+".asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(existing){AssetDatabase.DeleteAsset(path);}
        AssetDatabase.CreateAsset(mesh,path);
        return AssetDatabase.LoadAssetAtPath<Mesh>(path);
    }
    static Material Mat(){
        var path=DST+"Probe.mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,path);}
        m.color=new Color(.93f,.515f,.037f);m.SetFloat("_Glossiness",.42f);m.SetFloat("_Metallic",.12f);
        m.enableInstancing=true;EditorUtility.SetDirty(m);return m;
    }
    static GameObject Parent(Transform p,string name){var g=new GameObject(name);g.transform.SetParent(p,false);return g;}
    static GameObject Expanded(Transform parent,Data d,List<Inst> list,Mesh mesh,Material mat,string name){
        var g=Parent(parent,name);
        for(int i=0;i<list.Count;i++){
            var c=new GameObject("stud_"+i);c.transform.SetParent(g.transform,false);
            c.transform.localPosition=V(list[i].position);c.transform.localRotation=Quaternion.identity;
            c.AddComponent<MeshFilter>().sharedMesh=mesh;var r=c.AddComponent<MeshRenderer>();
            r.sharedMaterial=mat;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
        }
        return g;
    }
    static GameObject Combined(Transform parent,Data d,List<Inst> list,Mesh mesh,Material mat,string name){
        var g=Parent(parent,name);var combine=new List<CombineInstance>();
        foreach(var i in list){combine.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(V(i.position),Quaternion.identity,Vector3.one)});}
        var m=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};m.CombineMeshes(combine.ToArray(),true,false);m.RecalculateBounds();
        var path=DST+name+".asset";if(AssetDatabase.LoadAssetAtPath<Mesh>(path))AssetDatabase.DeleteAsset(path);AssetDatabase.CreateAsset(m,path);
        g.AddComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
        return g;
    }
    static LODGroup Lod(Transform parent,Data d,List<Inst> list,Mesh[] meshes,Material mat,string name){
        var g=Parent(parent,name);var lods=new LOD[3];float[] th={0.6f,0.25f,0.06f};
        for(int l=0;l<3;l++){var c=Combined(g.transform,d,list,meshes[l],mat,name+"_L"+l);lods[l]=new LOD(th[l],new Renderer[]{c.GetComponent<Renderer>()});}
        var lg=g.AddComponent<LODGroup>();lg.SetLODs(lods);lg.RecalculateBounds();return lg;
    }
    static Vector3 V(float[] a)=>new Vector3(a[0],a[1],a[2]);
    static void Metric(Camera cam,string label,GameObject group,string file){
        bool active=group!=null&&group.activeSelf;
        var recDraw=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls");
        var recSet=ProfilerRecorder.StartNew(ProfilerCategory.Render,"SetPass Calls");
        var recTri=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles");
        double total=0;for(int i=0;i<8;i++){var w=System.Diagnostics.Stopwatch.StartNew();cam.Render();w.Stop();total+=w.Elapsed.TotalMilliseconds;}
        var renderers=group?group.GetComponentsInChildren<MeshRenderer>(true):new MeshRenderer[0];
        long tris=0;foreach(var r in renderers){var mf=r.GetComponent<MeshFilter>();if(mf&&mf.sharedMesh)tris+=mf.sharedMesh.triangles.Length/3;}
        var row=new{label,renderers=renderers.Length,triangles=tris,camRenderMs=total,drawCalls=recDraw.LastValue,setPassCalls=recSet.LastValue,profilerTriangles=recTri.LastValue,unityStatsDraws=UnityStats.drawCalls,unityStatsBatches=UnityStats.batches};
        File.AppendAllText(LogDir+"probe.jsonl",JsonConvert.SerializeObject(row)+"\n");
        recDraw.Dispose();recSet.Dispose();recTri.Dispose();
    }
    public static void Run(){
        Directory.CreateDirectory(LogDir);var d=Load();
        var rs=d.instances.Where(i=>i.region=="R_06"||i.region=="R_07").ToList();
        if(rs.Count<=0)throw new Exception("sample empty");
        var mesh10=StudMesh(10,"Stud10");var mesh6=StudMesh(6,"Stud6");var mesh4=StudMesh(4,"Stud4");
        var mat=Mat();
        var sc=EditorSceneManager.OpenScene("Assets/TokyoPlatform/Scenes/WP06B-MinimalTest.unity");
        File.WriteAllText(LogDir+"probe.jsonl","");
        var root=Parent(null,"WP06O2ProbeRoot");
        var cam=new GameObject("WP06O2Camera").AddComponent<Camera>();cam.enabled=false;cam.nearClipPlane=.045f;cam.farClipPlane=200;cam.fieldOfView=61;cam.aspect=16f/9f;
        cam.transform.position=new Vector3(2.36f,1.563f,10.26f);cam.transform.LookAt(new Vector3(2f,1.45f,-5f),Vector3.up);
        // 两区域样板：展开 1335、合批 2、实例化 512
        var expanded=Expanded(root.transform,d,rs,mesh10,mat,"ExpandedSample");
        var combined06=Combined(root.transform,d,rs.Where(i=>i.region=="R_06").ToList(),mesh10,mat,"Combined_R_06");
        var combined07=Combined(root.transform,d,rs.Where(i=>i.region=="R_07").ToList(),mesh10,mat,"Combined_R_07");
        var instanced=Expanded(root.transform,d,rs.Take(512).ToList(),mesh10,mat,"InstancedSample");
        // 全量 28 区域 ×3 LODGroup
        var full=Parent(root.transform,"FullLodRegions");var groups=d.instances.GroupBy(i=>i.region);
        int regionCount=0;foreach(var g in groups){Lod(full.transform,d,g.ToList(),new[]{mesh10,mesh6,mesh4},mat,"Region_"+g.Key);regionCount++;}
        var fullGroup=Parent(root.transform,"FullCombinedSample");
        foreach(var g in groups){Combined(fullGroup.transform,d,g.ToList(),mesh10,mat,"Full_"+g.Key);}
        // 仅用于对比的展开基线与实例化组关闭
        expanded.SetActive(false);instanced.SetActive(false);combined06.SetActive(false);combined07.SetActive(false);fullGroup.SetActive(false);
        full.SetActive(true);
        var rt=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,1);cam.targetTexture=rt;
        Metric(cam,"full_lod",full,LogDir);
        full.SetActive(false);combined06.SetActive(true);combined07.SetActive(true);Metric(cam,"sample_combined",combined06,LogDir);combined06.SetActive(false);combined07.SetActive(false);
        expanded.SetActive(true);Metric(cam,"sample_expanded",expanded,LogDir);expanded.SetActive(false);
        instanced.SetActive(true);Metric(cam,"sample_instanced",instanced,LogDir);instanced.SetActive(false);
        full.SetActive(true);
        var img=new Texture2D(1280,720,TextureFormat.RGB24,false);RenderTexture.active=rt;cam.Render();img.ReadPixels(new Rect(0,0,1280,720),0,0);img.Apply();
        File.WriteAllBytes(LogDir+"probe.png",img.EncodeToPNG());UnityEngine.Object.DestroyImmediate(img);cam.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);
        // 保存正式探针场景，删除临时对比组
        UnityEngine.Object.DestroyImmediate(expanded);UnityEngine.Object.DestroyImmediate(instanced);UnityEngine.Object.DestroyImmediate(combined06);UnityEngine.Object.DestroyImmediate(combined07);UnityEngine.Object.DestroyImmediate(fullGroup);
        UnityEngine.Object.DestroyImmediate(cam.gameObject);
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory(DST);
        if(!EditorSceneManager.SaveScene(sc,ScenePath,true))throw new Exception("scene save");
        Debug.Log("O2 VRC regions="+regionCount+" sample="+rs.Count+" full="+d.count);
        WP06BBuildGate.RunBuildForScene(ScenePath,LogDir+"sdk-o2.log",false);
        Debug.Log("O2 VRC BUILD DONE");
    }
}
