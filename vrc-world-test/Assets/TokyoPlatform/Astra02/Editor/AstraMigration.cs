using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TokyoPlatform.Udon;
using Obj=UnityEngine.Object;

public static class AstraMigration {
 const string B="Assets/TokyoPlatform/", Prefix="TokyoPlatform/Astra02/";
 static void Guard(bool ok,string why){if(!ok)throw new InvalidOperationException("ASTRA02 "+why);}
 static string Sha(byte[] b){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant();}
 static string Source(){
    var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,"-astraSource");
    var p=i<0?B+"Scenes/TokyoPlatformXR.unity":a[i+1];
    Guard(Application.isBatchMode && p.StartsWith(B,StringComparison.Ordinal)&&p.EndsWith(".unity")&&!p.Contains("..")&&File.Exists(p),"须在 Batch Mode 选择项目内场景");
    return p;
 }
 static Texture3D Field(int y,string dir){
    var f=AssetDatabase.LoadAssetAtPath<Texture3D>(B+"WP06R/F"+y+".asset");
    string hash=y==2026?"859572fc02513abfa239f2126035351f40158ee4fd4f12771a7514730295ed11":"1f5e1f796e08a78904189a3ca536f17cfc826b84f1acf5c91c50340094c28811";
    if(!f){
        byte[] b=File.ReadAllBytes(Path.GetFullPath(Application.dataPath+"/../../handover/ASTRA-02/generated/F"+y+".rgba16f"));
        Guard(b.Length==4128768&&Sha(b)==hash,"光场输入");
        f=new Texture3D(192,12,224,TextureFormat.RGBAHalf,false);
        f.wrapMode=TextureWrapMode.Clamp;f.filterMode=FilterMode.Bilinear;
        f.SetPixelData(b,0);f.Apply(false,false);
        AssetDatabase.CreateAsset(f,dir+"/F"+y+".asset");
    }
    Guard(f.isReadable&&f.width==192&&f.height==12&&f.depth==224&&f.format==TextureFormat.RGBAHalf&&
          f.mipmapCount==1&&f.wrapMode==TextureWrapMode.Clamp&&f.filterMode==FilterMode.Bilinear&&
          Sha(f.GetPixelData<byte>(0).ToArray())==hash,"光场校验 "+y);
    return f;
 }
 static Material Clone(Material m,string dst,Texture3D field,int y,Matrix4x4 x){
    Shader sh=Shader.Find(Prefix+m.shader.name.Substring("TokyoPlatform/Standard".Length));
    Guard(sh && sh.isSupported && !ShaderUtil.ShaderHasError(sh),"着色器 "+m.name);
    var n=new Material(sh);
    for(int j=0;j<ShaderUtil.GetPropertyCount(sh);j++){
        string k=ShaderUtil.GetPropertyName(sh,j);if(!m.HasProperty(k))continue;
        switch(ShaderUtil.GetPropertyType(sh,j)){
        case ShaderUtil.ShaderPropertyType.TexEnv:
            n.SetTexture(k,m.GetTexture(k));n.SetTextureOffset(k,m.GetTextureOffset(k));n.SetTextureScale(k,m.GetTextureScale(k));break;
        case ShaderUtil.ShaderPropertyType.Color:n.SetColor(k,m.GetColor(k));break;
        case ShaderUtil.ShaderPropertyType.Vector:n.SetVector(k,m.GetVector(k));break;
        default:n.SetFloat(k,m.GetFloat(k));break;
        }
    }
    n.renderQueue=m.renderQueue;n.enableInstancing=m.enableInstancing;
    n.doubleSidedGI=m.doubleSidedGI;n.globalIlluminationFlags=m.globalIlluminationFlags;
    n.SetTexture("_StationField",field);n.SetFloat("_EraGain",y==2026?1f:1.28f);
    n.SetVector("_StationX",x.GetRow(0));n.SetVector("_StationY",x.GetRow(1));n.SetVector("_StationZ",x.GetRow(2));
    n.SetFloat("_LeafTransmission",0);
    AssetDatabase.CreateAsset(n,dst);return n;
 }
 static string Key(Obj o){
    if(!o)return "-";
    if(EditorUtility.IsPersistent(o))return GlobalObjectId.GetGlobalObjectIdSlow(o).ToString();
    var tr=o is Component c?c.transform:(o as GameObject)?.transform;
    string s=o.GetType().FullName+":"+o.name;
    if(o is Component cc)s+="#"+Array.IndexOf(cc.GetComponents<Component>(),cc);
    while(tr){s=tr.GetSiblingIndex()+"/"+s;tr=tr.parent;}
    return s;
 }
 static string Signature(Scene sc){
    var b=new StringBuilder();
    foreach(var root in sc.GetRootGameObjects())
    foreach(var t in root.GetComponentsInChildren<Transform>(true)){
        b.AppendLine(Key(t.gameObject));
        foreach(var c in t.GetComponents<Component>()){
            Guard(c!=null,"缺脚本 "+t.name);
            b.AppendLine(Key(c));
            if(c is Transform || c is Renderer)continue;
            using(var so=new SerializedObject(c)){
                var it=so.GetIterator();
                while(it.Next(true))if(it.propertyType==SerializedPropertyType.ObjectReference)
                    b.Append(it.propertyPath).Append('=').AppendLine(Key(it.objectReferenceValue));
            }
        }
    }
    return Sha(Encoding.UTF8.GetBytes(b.ToString()));
 }
 static TokyoEraController Ctrl(Scene sc){
    return sc.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<TokyoEraController>(true)).Single();
 }
 static void Preview(TokyoEraController c,bool now){
    Guard(c.mainDirectionalLight&&c.skybox2026&&c.skybox2126,"天空绑定");
    var l=c.mainDirectionalLight;
    Vector3 dir=now?new Vector3(.55f,-.245f,.8f):new Vector3(.729f,-1f,-.534f);
    l.transform.rotation=Quaternion.LookRotation(dir.normalized,Vector3.up);
    l.intensity=now?1.25f:.95f;
    l.color=now?new Color(1,.85f,.7f):new Color(.76f,.84f,.8f);
    RenderSettings.skybox=now?c.skybox2026:c.skybox2126;
    RenderSettings.ambientSkyColor=now?new Color(.44f,.48f,.58f):new Color(.36f,.43f,.41f);
    RenderSettings.ambientEquatorColor=now?new Color(.46f,.41f,.38f):new Color(.32f,.36f,.33f);
    RenderSettings.ambientGroundColor=now?new Color(.20f,.19f,.19f):new Color(.14f,.17f,.14f);
    RenderSettings.fogColor=now?new Color(.5f,.45f,.42f):new Color(.37f,.42f,.4f);
    RenderSettings.fogDensity=now ? .0022f : .0032f;
 }
 public static void Run(){
    string src=Source();string before=Sha(File.ReadAllBytes(src));
    Guard(QualitySettings.activeColorSpace==ColorSpace.Linear&&!UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline&&SystemInfo.supports3DTextures,"需 Built-in Linear 3D");
    var dir=AssetDatabase.GenerateUniqueAssetPath(B+"Astra02Candidate");
    string guid=AssetDatabase.CreateFolder(B.TrimEnd('/'),Path.GetFileName(dir));
    Guard(AssetDatabase.GUIDToAssetPath(guid)==dir,"新目录");
    string scene=dir+"/Candidate.unity";
    try{
        var sc=EditorSceneManager.OpenScene(src);string reference=Signature(sc);
        Guard(EditorSceneManager.SaveScene(sc,scene,true),"副本");
        sc=EditorSceneManager.OpenScene(scene);
        var ctrl=Ctrl(sc);var world=sc.GetRootGameObjects().Single(g=>g.name=="WorldRoot").transform;
        Guard((world.lossyScale-Vector3.one).sqrMagnitude<1e-8f&&world.localToWorldMatrix.determinant>0,"仅静态单位尺度根");
        var tr=Matrix4x4.Scale(new Vector3(-1,1,1))*world.worldToLocalMatrix;
        bool sun=Environment.GetCommandLineArgs().Contains("-astraSun");
        if(sun){
            Guard(Quaternion.Angle(world.rotation,Quaternion.identity)<.001f,"太阳需无旋转根");
            var prop=typeof(TokyoEraController).GetField("useStationSun");
            Guard(prop!=null,"先在实验工程应用 sky.patch");
            prop.SetValue(ctrl,true);EditorUtility.SetDirty(ctrl);Preview(ctrl,ctrl.era2026Root.activeSelf);
        }
        var totals=new int[2];var fields=new string[2];
        string[] allowed={"TokyoPlatform/StandardOpaque","TokyoPlatform/StandardCutout","TokyoPlatform/StandardTransparent"};
        for(int e=0;e<2;e++){
            int y=e==0?2026:2126;
            var group=e==0?ctrl.era2026Root:ctrl.era2126Root;
            Guard(group&&group.transform==world.Find("Era"+y),"时代根");
            var f=Field(y,dir);fields[e]=AssetDatabase.GetAssetPath(f);
            var map=new Dictionary<Material,Material>();
            foreach(var renderer in group.GetComponentsInChildren<MeshRenderer>(true)){
                var a=renderer.sharedMaterials;bool changed=false;
                for(int j=0;j<a.Length;j++){
                    var m=a[j];if(!m||!m.shader||!allowed.Contains(m.shader.name))continue;
                    if(!map.TryGetValue(m,out var n)){
                        Guard(EditorUtility.IsPersistent(m),"非持久材质");
                        n=Clone(m,dir+"/M"+y+"_"+Sha(Encoding.UTF8.GetBytes(Key(m)))+".mat",f,y,tr);
                        map.Add(m,n);
                    }
                    a[j]=n;changed=true;totals[e]++;
                }
                if(changed){renderer.sharedMaterials=a;EditorUtility.SetDirty(renderer);}
            }
            Guard(totals[e]>0,"空迁移");
            Debug.Log("ASTRA02 era="+y+" materials="+map.Count+" slots="+totals[e]);
        }
        AssetDatabase.SaveAssets();Guard(EditorSceneManager.SaveScene(sc,scene),"保存");
        sc=EditorSceneManager.OpenScene(scene);Guard(reference==Signature(sc),"非渲染引用或层级改变");
        ctrl=Ctrl(sc);
        if(sun)Guard((bool)typeof(TokyoEraController).GetField("useStationSun").GetValue(ctrl),"太阳开关丢失");
        var deps=AssetDatabase.GetDependencies(scene,true);
        Guard(!deps.Any(p=>p.Contains("/WP06O2/")||p.Contains("/WP06O-2/")||(p.Contains("/WP06R/")&&!fields.Contains(p))),"实验依赖");
        for(int e=0;e<2;e++){
            var f=AssetDatabase.LoadAssetAtPath<Texture3D>(fields[e]);
            var ms=(e==0?ctrl.era2026Root:ctrl.era2126Root).GetComponentsInChildren<MeshRenderer>(true)
                .SelectMany(r=>r.sharedMaterials).Where(m=>m&&m.shader.name.StartsWith(Prefix)).ToArray();
            Guard(ms.Length==totals[e]&&deps.Contains(fields[e]),"引用数量");
            foreach(var m in ms.Distinct()){
                Guard(!ShaderUtil.ShaderHasError(m.shader)&&m.GetTexture("_StationField")==f&&
                      Mathf.Abs(m.GetFloat("_EraGain")-(e==0?1f:1.28f))<.0001f,"材质 "+m.name);
                Guard(File.ReadAllText(AssetDatabase.GetAssetPath(m)).Contains(AssetDatabase.AssetPathToGUID(fields[e])),"未序列化光场");
            }
        }
        Guard(Sha(File.ReadAllBytes(src))==before,"源场景变动");
        Debug.Log("ASTRA02 VERIFIED "+scene+" original="+before+" refs="+reference);
    }catch{
        EditorSceneManager.OpenScene(src);Debug.LogError("ASTRA02 回滚，禁止使用 "+dir);throw;
    }
 }
 public static void Rollback(){EditorSceneManager.OpenScene(Source());}
}
