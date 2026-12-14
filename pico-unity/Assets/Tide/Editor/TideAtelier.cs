using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
#if UNITY_6000_0_OR_NEWER
using Koenji;
#else
using UdonSharp;
using UdonSharpEditor;
using TokyoPlatform.Udon;
#endif

// Authoring only. The headset and the world read baked meshes and materials.
public static class TideAtelier {
    const string source=@"E:\TokyoPlatformXR\shared-assets\Tide";
    const string folder="Assets/Tide/";
    const string dest=folder+"Edition/";
    const string media=folder+"Media/";
    static readonly Dictionary<string,Material> cache=new Dictionary<string,Material>();
    static T Keep<T>(T obj,string path) where T:Object {
        var old=AssetDatabase.LoadAssetAtPath<T>(path);
        if(old) {
            EditorUtility.CopySerialized(obj,old); EditorUtility.SetDirty(old);
            Object.DestroyImmediate(obj);
            return old;
        }
        AssetDatabase.CreateAsset(obj,path);return obj;
    }
    static Material Paper(string id,int page=0) {
        string k=id+"_"+page;
        if(cache.ContainsKey(k))return cache[k];
        var shader=AssetDatabase.LoadAssetAtPath<Shader>(folder+"Tide.shader");
        if (!shader || ShaderUtil.ShaderHasError(shader)) throw new Exception("Tide shader failed");
        string asset=(id=="sky"||id=="sea"?"tide":id);
        var mat=new Material(shader){name=k};
        if (id!="mail") {
            mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(media+asset+".png");
            if(!mat.mainTexture)throw new Exception("Missing print "+asset);
        }
        mat.SetFloat("_Mode",id=="lacquer"?0:id=="sea"?2:id=="sky"?3:id=="mail"?4:1);
        mat.SetFloat("_Page",page);
        return cache[k]=Keep(mat,dest+k+".mat");
    }
    static Transform Node(Transform parent,string name) {
        var n=parent.Find(name);
        if(!n) {n=new GameObject(name).transform;n.SetParent(parent,false);}
        return n;
    }
    static BoxCollider Button(Transform parent,string id,Vector3 c,Vector3 size) {
        var ob=id=="EchoRing"?parent:Node(parent,id);
        var b=ob.gameObject.AddComponent<BoxCollider>(); b.center=c;b.size=size;b.isTrigger=true;
#if UNITY_6000_0_OR_NEWER
        ob.gameObject.layer=8;
#endif
        return b;
    }
    static AudioSource Speaker(Transform root,string name,float blend) {
        var s=Node(root,name).gameObject.AddComponent<AudioSource>();
        s.transform.localPosition=new Vector3(0,1.46f,0);
        s.playOnAwake=false;s.loop=false;s.dopplerLevel=0;s.spatialBlend=blend;
        s.rolloffMode=AudioRolloffMode.Linear;s.minDistance=1.5f;s.maxDistance=6.5f;
        return s;
    }
    static void Load(TidePost p) {
        var root=p.transform;
        p.cabinet=Node(root,"Automaton");
        using(var r=new BinaryReader(File.OpenRead(Path.Combine(source,"atelier.bin")))) {
            int count=r.ReadInt32();
            for(int i=0;i<count;i++){
                string id=r.ReadString(), finish=r.ReadString(); int n=r.ReadInt32();
                var mesh=new Mesh{name=id+"_"+finish};
                var xyz=new Vector3[n];var uv=new Vector2[n];var rgb=new Color32[n];var tris=new int[n];
                for(int j=0;j<n;j++){
                    xyz[j]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    uv[j]=new Vector2(r.ReadSingle(),r.ReadSingle());
                    rgb[j]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());tris[j]=j;
                }
                mesh.vertices=xyz;mesh.uv=uv;mesh.colors32=rgb;mesh.triangles=tris;
                mesh.RecalculateNormals();mesh.RecalculateBounds();
                if(id=="Mail")mesh.bounds=new Bounds(Vector3.zero,new Vector3(2.7f,1.8f,1));
                var obj=Node(Node(p.cabinet,id),finish).gameObject;
                obj.AddComponent<MeshFilter>().sharedMesh=Keep(mesh,dest+mesh.name+".asset");
                var mr=obj.AddComponent<MeshRenderer>(); mr.shadowCastingMode=ShadowCastingMode.Off;
                mr.receiveShadows=false;mr.reflectionProbeUsage=ReflectionProbeUsage.Off;mr.lightProbeUsage=LightProbeUsage.Off;
                if(finish=="letter")p.letter=mr;else mr.sharedMaterial=Paper(finish);
            }
            if(r.BaseStream.Position!=r.BaseStream.Length)throw new Exception("atelier.bin size");
        }
        p.pages=new Material[33];
        for(int i=0;i<33;i++)p.pages[i]=Paper("letter"+(i/11),i%11+1);
        p.hands=p.cabinet.Find("Hands");p.hands.localPosition=new Vector3(0,2.608f,-.196f);
        p.train=p.cabinet.Find("Rapid"); p.mio=p.cabinet.Find("Mio");p.aoi=p.cabinet.Find("Aoi");
        p.photo=p.cabinet.Find("Print");p.ticket=p.cabinet.Find("Ticket");p.boat=p.cabinet.Find("Boat");
        p.stamp=p.cabinet.Find("Stamp");p.mail=p.cabinet.Find("Mail");
        p.center=Button(root,"EchoRing",new Vector3(0,1.425f,-.31f),new Vector3(1.42f,1.15f,.22f));
        p.waves=Button(root,"TideSea",new Vector3(-.692f,1.07f,-.369f),new Vector3(.59f,.42f,.19f));
        p.wheels=Button(root,"TideRail",new Vector3(.692f,1.07f,-.369f),new Vector3(.59f,.42f,.19f));
        p.music=Speaker(root,"Reprise",.12f);p.foley=Speaker(root,"Recorder",.84f);
        var names=new[]{"punch","fold","mio","aoi","shore","rail","return"};
        p.score=new AudioClip[names.Length];
        for(int j=0;j<names.Length;j++){
            p.score[j]=AssetDatabase.LoadAssetAtPath<AudioClip>(media+names[j]+".wav");
            if(!p.score[j]) throw new Exception(names[j]);
        }
        p.Pose(0,0,false,0);
    }
    static void Preview(TidePost p,string path) {
        var c=new GameObject("Proof").AddComponent<Camera>();
        c.backgroundColor=new Color(.037f,.057f,.094f);c.clearFlags=CameraClearFlags.SolidColor;
        c.nearClipPlane=.035f;c.allowHDR=false;
        var prev=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(1680,1050,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,4);
        var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        c.targetTexture=rt;
        foreach(int i in new[]{1,3,5,7,8}) {
            bool full=i==1;
            p.Pose(i,i==8?14.3f:i==7?8f:2f,i==5,0);
            var tr=p.transform;
            c.fieldOfView=full?42:47;
            c.transform.position=tr.TransformPoint(full?new Vector3(-.96f,1.86f,-4.04f):new Vector3(i==5?.32f:-.06f,1.61f,-2.01f));
            c.transform.LookAt(tr.TransformPoint(new Vector3(0,full?1.41f:1.515f,0)));
            c.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
            File.WriteAllBytes(Path.Combine(path,"Frame"+i+".png"),tex.EncodeToPNG());
        }
        p.Pose(0,0,false,0); c.targetTexture=null;RenderTexture.active=prev;
        RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(c.gameObject);
    }
    public static void Proof() {
#if UNITY_6000_0_OR_NEWER
        EditorSceneManager.OpenScene(folder+"Atelier.unity");
        var p=Object.FindFirstObjectByType<TidePost>();
        Preview(p,@"E:\TokyoPlatformXR\builds\Tide");
#else
        EditorSceneManager.OpenScene(folder+"TideCandidate.unity");
        var p=Object.FindObjectOfType<TidePost>(true);
        var e=Object.FindObjectOfType<TokyoEraController>(true);
        var env=Object.FindObjectOfType<StationEnvironmentController>(true);
        if (!p || !p.era || !p.archive || !p.cabinet || p.pages.Length!=33 ||
             !p.waves.GetComponent<TideKey>().post || !p.wheels.GetComponent<TideKey>().post)
            throw new Exception("Tide Udon links after reload");
        Astra02Render.SetEnv(e,env,true,0,Vector4.zero,Vector4.zero);
        p.cabinet.gameObject.SetActive(true);
        var path=@"E:\TokyoPlatformXR\builds\Tide\VR";
        Directory.CreateDirectory(path); Preview(p,path);
#endif
        Debug.Log("TIDE RELOAD PROOF PASS "+p.name);
    }
    public static void Bind() {
        cache.Clear();
        Directory.CreateDirectory(dest);AssetDatabase.Refresh();
        foreach(var f in Directory.GetFiles(media,"*.png")) {
            var imp=(TextureImporter)AssetImporter.GetAtPath(f.Replace('\\','/'));
            imp.npotScale=TextureImporterNPOTScale.None;imp.wrapMode=TextureWrapMode.Clamp;
            imp.maxTextureSize=f.Contains("letter")?4096:2048;imp.mipmapEnabled=true;
            imp.textureCompression=TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
        }
#if UNITY_6000_0_OR_NEWER
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var p=new GameObject("EchoRing").AddComponent<TidePost>();Load(p);
        var path=@"E:\TokyoPlatformXR\builds\Tide";
        Directory.CreateDirectory(path);Preview(p,path);
        // Let the actual game instantiate the cabinet under the original interactive root.
        PrefabUtility.SaveAsPrefabAsset(p.gameObject,"Assets/Resources/TidePost.prefab");
        EditorSceneManager.SaveScene(p.gameObject.scene,folder+"Atelier.unity");
        Debug.Log("TIDE PICO bound "+p.pages.Length+" plates");
#else
        foreach(string name in new[]{"TidePost","TideKey"}) {
            var asset=folder+name+".asset";
            if(AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(asset))continue;
            var prog=ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
            prog.sourceCsScript=AssetDatabase.LoadAssetAtPath<MonoScript>(folder+name+".cs");
            AssetDatabase.CreateAsset(prog,asset);
        }
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        UdonSharpProgramAsset.CompileAllCsPrograms(true);
        const string original="Assets/TokyoPlatform/Astra02Candidate/Candidate.unity";
        var scene=EditorSceneManager.OpenScene(original);
        var p=new GameObject("EchoRing").AddUdonSharpComponent<TidePost>();Load(p);
        p.transform.SetPositionAndRotation(new Vector3(-1.90f,.04f,4.6f),Quaternion.Euler(0,180,0));
        p.era=Object.FindObjectOfType<TokyoEraController>(true);
        p.archive=Object.FindObjectOfType<CenturyMemoryArchive>(true);
        p.loc=Object.FindObjectOfType<LocalizationManager>(true);
        p.sound=Object.FindObjectOfType<LocalAudioSettings>(true);
        if(!p.era || !p.archive || !p.loc || !p.sound)throw new Exception("Missing era/archive/audio/localization");
        p.InteractionText="潮汐郵便局  /  Tide Post";
        var body=Node(p.cabinet,"Body").gameObject.AddComponent<BoxCollider>();
        body.center=new Vector3(0,1.27f,.245f);body.size=new Vector3(2.16f,2.54f,.92f);
        foreach(var button in new[]{p.waves,p.wheels}) {
            var key=button.gameObject.AddUdonSharpComponent<TideKey>();
            key.side=button==p.waves?-1:1;key.post=p;
            key.InteractionText=key.side<0?"波音  /  海浪  /  Sea":"電車  /  列车  /  Train";
            UdonSharpEditorUtility.CopyProxyToUdon(key);
        }
        p.cabinet.gameObject.SetActive(false);p.center.enabled=false;
        UdonSharpEditorUtility.CopyProxyToUdon(p);
        if(!EditorSceneManager.SaveScene(scene,folder+"TideCandidate.unity",true))throw new Exception("Save copy failed");
        Debug.Log("TIDE VRCHAT bound "+p.pages.Length+" plates");
#endif
        AssetDatabase.SaveAssets();
    }
}
