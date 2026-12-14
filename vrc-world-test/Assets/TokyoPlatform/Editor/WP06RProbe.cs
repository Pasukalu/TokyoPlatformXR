// 仅 Editor 使用。复制正式场景，新建材质，原 .unity 与原材质只读。
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using Newtonsoft.Json;
using Object=UnityEngine.Object;
using TokyoPlatform.Udon;
public static class WP06RProbe {
 const string dst="Assets/TokyoPlatform/WP06R/";
 const string scene=dst+"Probe.unity";
 static readonly string root=Path.GetFullPath(Application.dataPath+"/../../");
 static string log=root+"logs/WP-06R/";
 public class View {public string id; public int era; public float[] p,q;}
 static Vector3 V(float[] a)=>new Vector3(-a[0],a[1],a[2]);
 static Texture3D Field(int year){
    var path=dst+"F"+year+".asset";
    var tex=AssetDatabase.LoadAssetAtPath<Texture3D>(path);
    if(!tex) tex=new Texture3D(192,12,224,TextureFormat.RGBAHalf,false);
    var data=File.ReadAllBytes(root+"upstream/tokyo-platform/public/"+(year==2026?"daylight":"afterlight")+".bin");
    if(data.Length!=4128768)throw new Exception("field size");
    tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Bilinear;
    tex.SetPixelData(data,0);tex.Apply(false,false);
    if(!AssetDatabase.Contains(tex))AssetDatabase.CreateAsset(tex,path);
    EditorUtility.SetDirty(tex);return tex;
 }
 static void Sky(TokyoEraController c,bool now){
    var s=c.mainDirectionalLight;
    if(s){s.color=now?new Color(1,.85f,.7f):new Color(.76f,.84f,.8f);
      s.intensity=now?1.25f:.95f;s.transform.rotation=now?Quaternion.Euler(26,-38,0):Quaternion.Euler(34,-22,0);}
    var sky=now?c.skybox2026:c.skybox2126;if(sky) RenderSettings.skybox=sky;
    RenderSettings.ambientSkyColor=now?new Color(.44f,.48f,.58f):new Color(.36f,.43f,.41f);
    RenderSettings.ambientEquatorColor=now?new Color(.46f,.41f,.38f):new Color(.32f,.36f,.33f);
    RenderSettings.ambientGroundColor=now?new Color(.20f,.19f,.19f):new Color(.14f,.17f,.14f);
    RenderSettings.fogColor=now?new Color(.5f,.45f,.42f):new Color(.37f,.42f,.4f);
    RenderSettings.fogDensity=now?.0022f:.0032f;
 }
 static void Shot(Camera c,View v,string label){
    c.transform.position=V(v.p);c.transform.LookAt(V(v.q),Vector3.up);
    var rt=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,1);
    var prior=RenderTexture.active;
    c.targetTexture=rt;c.Render();c.Render();
    var ms=new List<double>();
    for(int i=0;i<24;i++){var w=System.Diagnostics.Stopwatch.StartNew();c.Render();w.Stop();ms.Add(w.Elapsed.TotalMilliseconds);}
    var img=new Texture2D(1280,720,TextureFormat.RGB24,false);
    RenderTexture.active=rt;img.ReadPixels(new Rect(0,0,1280,720),0,0);img.Apply();
    File.WriteAllBytes(log+"shots/"+label+"-"+v.id+".png",img.EncodeToPNG());
    File.AppendAllText(log+"evidence/unity.jsonl",JsonConvert.SerializeObject(new{label,v.id,camRenderWallMs=ms,usedBytes=Profiler.GetTotalAllocatedMemoryLong(),reportedBatches=UnityStats.batches,reportedDraws=UnityStats.drawCalls,reportedTris=UnityStats.triangles})+"\n");
    Object.DestroyImmediate(img); c.targetTexture=null;RenderTexture.active=prior; RenderTexture.ReleaseTemporary(rt);
 }
 public static void Run(){
    var sc=EditorSceneManager.OpenScene("Assets/TokyoPlatform/Scenes/TokyoPlatformXR.unity");
    if(!EditorSceneManager.SaveScene(sc,scene,true))throw new Exception("copy");
    sc=EditorSceneManager.OpenScene(scene);
    var views=JsonConvert.DeserializeObject<View[]>(File.ReadAllText(root+"tools/wp06r/views.json"));
    var sh=Shader.Find("TokyoPlatform/WP06R/Station");
    if(!sh || !sh.isSupported || ShaderUtil.ShaderHasError(sh))throw new Exception("Station shader");
    Debug.Log("R6 device="+SystemInfo.graphicsDeviceName+" API="+SystemInfo.graphicsDeviceType+" linear="+QualitySettings.activeColorSpace+" stereo="+PlayerSettings.stereoRenderingPath+" 3d="+SystemInfo.supports3DTextures+" instancing="+SystemInfo.supportsInstancing+" probes="+Object.FindObjectsOfType<ReflectionProbe>(true).Length+" lightmaps="+LightmapSettings.lightmaps.Length);
    var cam=new GameObject("WP06RCamera").AddComponent<Camera>();
    cam.enabled=false;cam.nearClipPlane=.045f;cam.farClipPlane=420;cam.fieldOfView=61;cam.aspect=16f/9;cam.allowHDR=true;cam.allowMSAA=false;cam.renderingPath=RenderingPath.Forward;
    var wr=GameObject.Find("WorldRoot").transform;
    var ctrl=Object.FindObjectOfType<TokyoEraController>(true);
    File.WriteAllText(log+"evidence/unity.jsonl","");
    foreach(int y in new[]{2026,2126}){
      wr.Find("Era2026").gameObject.SetActive(y==2026);wr.Find("Era2126").gameObject.SetActive(y==2126);Sky(ctrl,y==2026);
      var group=wr.Find("Era"+y);var renderers=group.GetComponentsInChildren<MeshRenderer>(true);
      foreach(var v in views.Where(p=>p.era==y))Shot(cam,v,"vrc");
      var f=Field(y);var map=new Dictionary<Material,Material>();int changed=0;
      foreach(var renderer in renderers){
        var mats=renderer.sharedMaterials;bool edit=false;
        for(int i=0;i<mats.Length;i++){
           var m=mats[i];if(!m||m.shader.name!="TokyoPlatform/StandardOpaque")continue;
           if(!map.TryGetValue(m,out var n)){
              string path=dst+"M"+y+"_"+map.Count+".mat";
              n=AssetDatabase.LoadAssetAtPath<Material>(path);
              if(!n)n=new Material(sh);
              if(!AssetDatabase.Contains(n))AssetDatabase.CreateAsset(n,path);
              // 仅复制匹配的字段，避免源材质的保存属性表覆盖新着色器的独有字段。
              n.shader=sh;
              for(int j=0;j<ShaderUtil.GetPropertyCount(sh);j++){
                  var key=ShaderUtil.GetPropertyName(sh,j);if(!m.HasProperty(key))continue;
                  switch(ShaderUtil.GetPropertyType(sh,j)){
                  case ShaderUtil.ShaderPropertyType.Color:n.SetColor(key,m.GetColor(key));break;
                  case ShaderUtil.ShaderPropertyType.Vector:n.SetVector(key,m.GetVector(key));break;
                  case ShaderUtil.ShaderPropertyType.TexEnv:n.SetTexture(key,m.GetTexture(key));n.SetTextureScale(key,m.GetTextureScale(key));n.SetTextureOffset(key,m.GetTextureOffset(key));break;
                  default:n.SetFloat(key,m.GetFloat(key));break;
                  }
              }
              n.enableInstancing=m.enableInstancing;
              n.SetTexture("_StationField",f);n.SetFloat("_EraGain",y==2026?1:1.28f);
              EditorUtility.SetDirty(n);map[m]=n;
           }
           mats[i]=n;edit=true;
        }
        if(edit){renderer.sharedMaterials=mats;changed++;}
      }
      Debug.Log("R6 era="+y+" count="+renderers.Length+" changed="+changed+" mats="+map.Count+" format="+f.graphicsFormat+" sky="+RenderSettings.skybox);
      if(changed==0)throw new Exception("no opaque");
      AssetDatabase.SaveAssets();
      string guid=AssetDatabase.AssetPathToGUID(dst+"F"+y+".asset");
      foreach(var n in map.Values){
          var path=AssetDatabase.GetAssetPath(n);
          string disk=File.ReadAllText(path);
          if(!disk.Contains(guid)||n.GetTexture("_StationField")!=f)throw new Exception("Missing field on disk "+path);
      }
      Debug.Log("R6 persistent "+y+" refs="+map.Count+" "+guid);
      foreach(var v in views.Where(p=>p.era==y))Shot(cam,v,"field");
      foreach(var msg in ShaderUtil.GetShaderMessages(sh))Debug.Log("R6 shader "+msg.message);
      if(ShaderUtil.ShaderHasError(sh))throw new Exception("shader error");
    }
    Object.DestroyImmediate(cam.gameObject);
    wr.Find("Era2026").gameObject.SetActive(true);wr.Find("Era2126").gameObject.SetActive(false);Sky(ctrl,true);
    AssetDatabase.SaveAssets();if(!EditorSceneManager.SaveScene(sc,scene))throw new Exception("save failed");
    EditorSceneManager.OpenScene(scene);
    string[] deps=AssetDatabase.GetDependencies(scene,true);
    foreach(int y in new[]{2026,2126}) {
      var field=AssetDatabase.LoadAssetAtPath<Texture3D>(dst+"F"+y+".asset");
      var mats=GameObject.Find("WorldRoot").transform.Find("Era"+y).GetComponentsInChildren<MeshRenderer>(true).SelectMany(m=>m.sharedMaterials).Where(m=>m&&m.shader==sh).Distinct().ToArray();
      if(!deps.Contains(dst+"F"+y+".asset")||mats.Length==0||mats.Any(m=>m.GetTexture("_StationField")!=field || Mathf.Abs(m.GetFloat("_EraGain")-(y==2026?1:1.28f))>.0001f))throw new Exception("dependency "+y);
      Debug.Log("R6 reopened "+y+" refs="+mats.Length+" checked");
    }
    Debug.Log("R6 build copy "+scene);
    WP06BBuildGate.RunBuildForScene(scene,log+"raw/sdk.log",false);
 }
}
