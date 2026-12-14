#define PICO_STATION
// ASTRA-V4 | deterministic editor bake. No player script, camera hook or scene reserialization.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using Obj=UnityEngine.Object;
#if PICO_STATION
using Koenji;
#else
using TokyoPlatform.Udon;
#endif
public static class V4Baker
{
#if PICO_STATION
    const string Scene="Assets/Station.unity", Folder="Assets/Koenji/", Label="PICO", Prefix="_TP";
    const string Beam="Assets/Koenji/Sections/Craft_SunbeamShaft.asset";
    const int Size=2048;
    static StationGame game;
    static GameObject film, track;
#else
    const string Folder="Assets/TokyoPlatform/Astra02Candidate/", Scene=Folder+"Candidate.unity",Label="VRC",Prefix="_UdonTP";
    const string Beam=Folder+"VRC_SunbeamShaft.asset";
    const int Size=4096;
    static TokyoEraController era;
    static StationEnvironmentController env;
#endif
    const string Atlas=Folder+"V4StationAtlas.png";
    static string Output;
    static Camera cam;
    static Material water;
    static Light sun;
    static readonly Vector3 Start=new Vector3(-2.36f,1.563f,10.26f);
    static readonly Vector3 Forward=new Vector3(-2,1.45f,-5);
    static void Log(string s) => Debug.Log("V4 "+Label+" "+s);

    // Front faces give one integration per pixel. The cap rings use the same transformed -Y axis as V3.6.
    public static void Volume(Mesh m)
    {
        if (!m) throw new InvalidOperationException("Sunbeam mesh absent");
        int count=24;
        var v=new List<Vector3>{Vector3.zero,Vector3.down};
        var t=new List<int>();
        for(int i=0;i<count;i++){
            float a=i*2*Mathf.PI/count;
            var r=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*.85f;
            v.Add(r); v.Add(r+Vector3.down);
            int j=2+i*2,k=2+((i+1)%count)*2;
            t.AddRange(new[]{0,k,j,1,j+1,k+1,j,k,j+1,k,k+1,j+1});
        }
        m.Clear();m.SetVertices(v);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();
        EditorUtility.SetDirty(m);
    }
#if PICO_STATION
    static GameObject Plane(float level,float width,float length)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.transform.SetPositionAndRotation(new Vector3(0,level,0),Quaternion.Euler(90,0,0));
        go.transform.localScale=new Vector3(width,length,1);
        var r=go.GetComponent<MeshRenderer>(); r.sharedMaterial=water;r.shadowCastingMode=ShadowCastingMode.Off;
        return go;
    }
    static void Prepare()
    {
        game=Obj.FindFirstObjectByType<StationGame>();
        game.view.enabled=false;
        if(game.train) game.train.gameObject.SetActive(false);
        if(game.pool) game.pool.gameObject.SetActive(false);
        sun=game.sun;water=game.waterSurface;
        film=Plane(.008f,8.5f,108);track=Plane(-.5f,16.7f,354);
        RenderSettings.skybox=game.sky;RenderSettings.sun=sun;
        Shader.SetGlobalTexture("_Sky2026",game.sky2026);Shader.SetGlobalTexture("_Sky2126",game.sky2126);
        Shader.SetGlobalTexture("_Waves",game.waves);Shader.SetGlobalTexture("_Bank",game.bank);
        Shader.SetGlobalTexture("_Eddies",game.eddies);Shader.SetGlobalTexture("_Erosion",game.erosion);
        Shader.SetGlobalTexture("_Scuffs",game.scuffs);Shader.SetGlobalTexture("_Aggregate",game.aggregate);
        Shader.SetGlobalTexture("_Oxide",game.oxide);Shader.SetGlobalTexture("_Moss",game.moss);Shader.SetGlobalTexture("_Litter",game.litter);
    }
#else
    // Copy just the three uncompressed linear reference fields, retaining all mip levels.
    // No Unity 6 YAML import into 2022 and no GPU readback / sRGB conversion.
    static Texture2D Field(string name,int width,int height,TextureFormat fmt, bool mip)
    {
        string path=Folder+"V4"+name+".asset";
        var data=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(data)return data;
        string source=Path.Combine(Environment.GetEnvironmentVariable("KOENJI_ROOT"),"pico-unity/Assets/Koenji/Port/TP_"+name+".asset");
        string hex=null;
        foreach(string line in File.ReadLines(source)) if(line.StartsWith("  _typelessdata:")){hex=line.Substring(line.IndexOf(':')+1).Trim();break;}
        if(string.IsNullOrEmpty(hex))throw new IOException("No raw data "+source);
        var bytes=new byte[hex.Length/2];
        int N(char c) => c<='9'?c-'0':(c|32)-'a'+10;
        for(int i=0;i<bytes.Length;i++) bytes[i]=(byte)((N(hex[2*i])<<4)|N(hex[2*i+1]));
        data=new Texture2D(width,height,fmt,mip,true){name="V4"+name,wrapMode=mip?TextureWrapMode.Repeat:TextureWrapMode.Clamp,filterMode=mip?FilterMode.Trilinear:FilterMode.Bilinear};
        if(data.GetRawTextureData().Length!=bytes.Length)throw new InvalidDataException(name+" size");
        data.LoadRawTextureData(bytes); data.Apply(false,false);
        AssetDatabase.CreateAsset(data,path);return data;
    }
    public static void AttachWaterMesh(GameObject go)
    {
        string path=Folder+"V4Flood.asset";
        Mesh m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool fresh=!m;if(fresh)m=new Mesh{name="V4Flood"};
        var points=new List<Vector3>();var tri=new List<int>();
        void Quad(float y,float x,float z)
        {
            int i=points.Count;
            foreach(var p in new[]{new Vector3(-x,y,-z),new Vector3(-x,y,z),new Vector3(x,y,z),new Vector3(x,y,-z)})
                points.Add(go.transform.InverseTransformPoint(p));
            tri.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
        }
        Quad(.008f,4.25f,54f); Quad(-.5f,8.35f,177f);
        m.Clear();m.SetVertices(points);m.SetTriangles(tri,0);m.RecalculateNormals();m.RecalculateBounds();
        if(fresh)AssetDatabase.CreateAsset(m,path);else EditorUtility.SetDirty(m);
        go.GetComponent<MeshFilter>().sharedMesh=m;
        Debug.Log("V4 VRC WATER_MESH "+AssetDatabase.AssetPathToGUID(path));
    }
    static void Prepare()
    {
        era=Obj.FindObjectOfType<TokyoEraController>(true);
        env=Obj.FindObjectOfType<StationEnvironmentController>(true);
        var train=Obj.FindObjectOfType<StationTrainController>(true);
        if(train && train.trainRoot)train.trainRoot.gameObject.SetActive(false);
        sun=era.mainDirectionalLight;
        water=env.puddlePlane.GetComponent<Renderer>().sharedMaterial;
        if(!water || water.shader.name!="Koenji/Rain")throw new Exception("Unexpected material on active weather root");
        AttachWaterMesh(env.puddlePlane);
        foreach(var mr in era.era2126Root.GetComponentsInChildren<MeshRenderer>(true))
            if(mr.name=="FAST01_2126_Puddle" && mr.gameObject!=env.puddlePlane)mr.enabled=false;
        var sky=env.sharedSkyMaterial;
        sky.SetTexture("_V4Eddies",Field("Eddies",256,256,TextureFormat.RGBA32,true));EditorUtility.SetDirty(sky);
        water.SetTexture("_Bank",Field("Bank",384,4096,TextureFormat.R8,false));
        water.SetTexture("_Waves",Field("Waves",384,384,TextureFormat.RGBA32,true));
    }
#endif
    static void State(bool future,int weather=0,bool bake=false,float sec=-1)
    {
        float night=sec<0?0:1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(12.17f,12.99f,sec));
        float disk=sec>2 && sec<11?1:0;
        float u=Mathf.InverseLerp(12.15f,14.65f,sec);
        var e=new Vector4(night,disk,sec,Start.z);
        var wave=new Vector4(-.88f,Start.x,-.48f,67*Mathf.SmoothStep(0,1,Mathf.InverseLerp(11.91f,14.65f,sec)));
#if PICO_STATION
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
        typeof(StationGame).GetField("future",flags).SetValue(game,future);
        typeof(StationGame).GetField("weather",flags).SetValue(game,weather);
        game.day.SetActive(!future||u>0);game.ruins.SetActive(future||u>0);
        game.ApplyWeatherVisuals();
        sun.intensity=Shader.GetGlobalVector("_TPSunCol").x/Mathf.Max(.01f,sun.color.r)*(1-.98f*night);
        Shader.SetGlobalVector("_TPEvent",e);Shader.SetGlobalVector("_TPWave",wave);
        Shader.SetGlobalVector("_TPTransit",new Vector4(sec,night,disk,Start.z));
        Shader.SetGlobalVector("_TPFront",new Vector4(u,u>0?1:0,sec,0));
        film.SetActive(!bake && (future || weather==1 || u>0));track.SetActive(!bake && (future||u>0));
#else
        Astra02Render.SetEnv(era,env,future,weather,e,wave);
        if(bake)env.puddlePlane.SetActive(false);
#endif
        sun.shadows=LightShadows.Soft;sun.shadowStrength=.76f;
        RenderSettings.sun=sun; RenderSettings.fog=!bake;RenderSettings.fogMode=FogMode.ExponentialSquared;
        Shader.SetGlobalFloat(Prefix+"LinearComposite",bake?1:0);
    }

    static void Bake()
    {
        int w=Size,h=w/8;
        cam.orthographic=true;cam.orthographicSize=8;cam.aspect=8;cam.allowHDR=true;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.48f,.57f,.665f);
        var target=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
        var slice=new Texture2D(w,h,TextureFormat.RGBAHalf,false,true);
        var map=new Texture2D(w,w,TextureFormat.RGBA32,false,true);
        var dir=new[]{Vector3.down,Vector3.up,Vector3.left,Vector3.right};
        var up=new[]{Vector3.left,Vector3.right,Vector3.up,Vector3.up};
        var eye=new[]{new Vector3(0,.31f,0),new Vector3(0,1.8f,0),new Vector3(-2.85f,5.5f,0),new Vector3(2.85f,5.5f,0)};
        cam.targetTexture=target;
        byte Encode(float c)=>(byte)(Mathf.Sqrt(Mathf.Clamp01(c*.25f))*255+.5f);
        try{
            for(int j=0;j<8;j++){
                int face=j%4;
                if(face==0)State(j>=4,0,true);
                cam.transform.SetPositionAndRotation(eye[face],Quaternion.LookRotation(dir[face],up[face]));
                cam.farClipPlane=face==0?3.6f:face==1?5f:45;
                cam.Render();
                RenderTexture.active=target;
                slice.ReadPixels(new Rect(0,0,w,h),0,0,false);
                var c=slice.GetPixels();
                var pixels=new Color32[c.Length];
                int pink=0;double luminance=0;
                int nonFinite=0, nan=0, inf=0, badR=0, badG=0, badB=0, badA=0;
                for(int k=0;k<c.Length;k++){
                    Color a=c[k];
                    bool nr=!float.IsFinite(a.r), ng=!float.IsFinite(a.g), nb=!float.IsFinite(a.b), na=!float.IsFinite(a.a);
                    if(nr||ng||nb||na){
                        nonFinite++; if(nr)badR++; if(ng)badG++; if(nb)badB++; if(na)badA++;
                        if(float.IsNaN(a.r)||float.IsNaN(a.g)||float.IsNaN(a.b)||float.IsNaN(a.a))nan++; else inf++;
                    }
                    if(a.r>.96f && a.g<.01f && a.b>.96f)pink++;
                    pixels[k]=new Color32(Encode(a.r),Encode(a.g),Encode(a.b),255);luminance+=a.g;
                }
                if(nonFinite>0)
                    Log($"PLATE {j} RGBA_NONFINITE n={nonFinite} NaN={nan} Inf={inf} R={badR} G={badG} B={badB} A={badA} linearG={luminance/c.Length:F4} magenta={pink}");
                else
                    Log($"PLATE {j} linearG={luminance/c.Length:F4} magenta={pink} nonFinite=0");
                if(nonFinite>0||double.IsNaN(luminance)||double.IsInfinity(luminance)||pink>c.Length/200||luminance<=0)
                    throw new Exception($"Invalid HDR plate {j}: nonFinite={nonFinite} (NaN={nan} Inf={inf}; R={badR} G={badG} B={badB} A={badA}) pink={pink}");
                map.SetPixels32(0,j*h,w,h,pixels);
            }
            map.Apply(false,false);
            File.WriteAllBytes(Atlas,map.EncodeToPNG());
        } finally {
            RenderTexture.active=null;cam.targetTexture=null;RenderTexture.ReleaseTemporary(target);
            Obj.DestroyImmediate(slice);Obj.DestroyImmediate(map);
            Shader.SetGlobalFloat(Prefix+"LinearComposite",0);
        }
        AssetDatabase.ImportAsset(Atlas,ImportAssetOptions.ForceSynchronousImport);
        var imp=(TextureImporter)AssetImporter.GetAtPath(Atlas);
        imp.sRGBTexture=false;imp.mipmapEnabled=true;imp.alphaSource=TextureImporterAlphaSource.None;
        imp.wrapMode=TextureWrapMode.Clamp;imp.filterMode=FilterMode.Trilinear;imp.maxTextureSize=Size;imp.isReadable=false;
        imp.textureCompression=TextureImporterCompression.CompressedHQ;
#if PICO_STATION
        var fmt=imp.GetPlatformTextureSettings("Android");fmt.name="Android";fmt.format=TextureImporterFormat.ASTC_6x6;
#else
        var fmt=imp.GetPlatformTextureSettings("Standalone");fmt.name="Standalone";fmt.format=TextureImporterFormat.BC7;
#endif
        fmt.overridden=true;fmt.maxTextureSize=Size;imp.SetPlatformTextureSettings(fmt);imp.SaveAndReimport();
        var atlas=AssetDatabase.LoadAssetAtPath<Texture2D>(Atlas);
        if(!atlas || atlas.width!=w)throw new Exception("Atlas import failed");
        water.SetTexture("_StationAtlas",atlas);water.SetFloat("_AtlasReady",1);
        water.SetFloat("_OpticalQuality",1);water.SetFloat("_Flooded",0);
        EditorUtility.SetDirty(water);
        Log($"BOUND {AssetDatabase.GetAssetPath(water)} {atlas.width} {atlas.format}");
    }
    static void Shot(string id,Vector3 p,Vector3 q,float eyeOffset=0)
    {
        int w=1440,h=810;
        cam.orthographic=false;cam.clearFlags=CameraClearFlags.Skybox;
        cam.fieldOfView=61;cam.aspect=(float)w/h;cam.farClipPlane=500;
        cam.allowHDR=false;cam.allowMSAA=true;
        cam.transform.SetPositionAndRotation(p,Quaternion.LookRotation(q-p));
        cam.transform.position+=cam.transform.right*eyeOffset;
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,2);
        var photo=new Texture2D(w,h,TextureFormat.RGB24,false);
        try{
            cam.targetTexture=rt; cam.Render();RenderTexture.active=rt;
            photo.ReadPixels(new Rect(0,0,w,h),0,0,false);photo.Apply(false,false);
            File.WriteAllBytes(Path.Combine(Output,id+".png"),photo.EncodeToPNG());
            Log("SHOT "+id);
        }finally{
            cam.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);Obj.DestroyImmediate(photo);
        }
    }
    static void Check()
    {
        var errors=new HashSet<string>();
        foreach(string id in AssetDatabase.FindAssets("t:Shader",new[]{"Assets"})){
            var path=AssetDatabase.GUIDToAssetPath(id);
            if(!path.EndsWith(".shader",StringComparison.OrdinalIgnoreCase))continue;
            if(!(path.Contains("/Koenji/Shaders/")||path.Contains("/Astra02/Shaders/")))continue;
            var sh=AssetDatabase.LoadAssetAtPath<Shader>(path);
            if(!sh || !sh.isSupported || ShaderUtil.ShaderHasError(sh)){
                errors.Add(path);
                if(sh)foreach(var msg in ShaderUtil.GetShaderMessages(sh))Debug.LogError(path+" "+msg.line+" "+msg.message);
            }
        }
        if(errors.Count!=0)throw new Exception("Shader validation: "+string.Join(",",errors));
    }
    public static void Run()
    {
        string root=Environment.GetEnvironmentVariable("KOENJI_ROOT");
        if(!Application.isBatchMode || string.IsNullOrEmpty(root))throw new InvalidOperationException("Use tools/astra-v4/Optics.ps1");
        Output=Path.Combine(root,"builds/ASTRA-V4",Label);
        Directory.CreateDirectory(Output);
        EditorSceneManager.OpenScene(Scene);
        Log($"BEGIN {Application.unityVersion} {SystemInfo.graphicsDeviceName} {QualitySettings.activeColorSpace}");
        Check();
        cam=new GameObject("V4 probe").AddComponent<Camera>();cam.enabled=false;
        cam.stereoTargetEye=StereoTargetEyeMask.None;cam.nearClipPlane=.028f;
        cam.renderingPath=RenderingPath.Forward;cam.useOcclusionCulling=false;
        QualitySettings.shadows=ShadowQuality.All;QualitySettings.shadowDistance=48;
        QualitySettings.shadowResolution=ShadowResolution.High;QualitySettings.shadowCascades=2;
        Prepare();Volume(AssetDatabase.LoadAssetAtPath<Mesh>(Beam));
        Bake();
        State(false);Shot("01-station",Start,Forward);
        State(true);Shot("02-garden",Start,Forward);
        var q=new Vector3(-2.1f,0,12.7f);
        Shot("03-water-L",Start,q,-.032f);Shot("04-water-R",Start,q,.032f);
        Shot("05-track",new Vector3(-3.61f,.81f,19),new Vector3(-5.1f,-.47f,26.1f));
        State(false,1);Shot("06-rain",new Vector3(-2.36f,.65f,10.26f),new Vector3(-1.14f,0,14.6f));
        var dusk=new Vector3(-3.12f,1.55f,-32);
        State(false,0,false,4.25f);Shot("07-eclipse",dusk,dusk+new Vector3(-.55f,.245f,-.8f));
        State(true,0,false,13.15f);Shot("08-erosion",Start,Forward);
        Check();
        AssetDatabase.SaveAssets();
        Log("PASS editor D3D11; parallel eye probes only");
    }
}
