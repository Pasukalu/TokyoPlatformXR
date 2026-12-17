using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.Core;
using Object=UnityEngine.Object;

namespace Hoshi
{
    public partial class Studio
    {
        Material submarine,reflection;
        Transform artRoot;
        Light keyLight;
        void Materials()
        {
            const string atlas=Tide+"Media/lacquer.png";
            const string grain=Tokyo+"Textures/Craft/Craft_HinokiWood.png";
            const string vault=Tide+"Media/tide.png";
            var channels=new[]{"_Current","Current","_Chart","Firmament","_Vault",vault};
            sky=Finish("High water","Sky",channels);
            sea=Finish("Midwater","Water",channels);
            glow=Finish("Argon","Halo");
            cetacean=Finish("Cloisonne","Porcelain","_Current","Current");
            brass=Finish("Wood and champleve","Relief","_Current","Current","_Grain",grain,"_Rose","Meridian","_Lacquer",atlas);
            shell=Finish("Distal","Relief","_Current","Current","_Grain",grain,"_Rose","Meridian","_Lacquer",atlas);
            submarine=Finish("Underside","Porcelain","_Current","Current");
            submarine.SetFloat("_Mirror",1);
            reflection=Finish("Echo","Relief","_Current","Current","_Grain",grain,"_Rose","Meridian","_Lacquer",atlas);
            reflection.SetFloat("_Mirror",1);
        }
        static void Imports()
        {
            foreach(string path in Directory.GetFiles(Dir+"Art","*.png").Select(p=>p.Replace('\\','/'))){
                string stem=Path.GetFileNameWithoutExtension(path);
                var i=(TextureImporter)AssetImporter.GetAtPath(path);
                bool data=stem=="Current"||stem=="Firmament"||stem=="Meridian";
                bool tree=stem=="Canopy";
                string version="HK4"+data;
                if(i.userData==version)continue;
                i.npotScale=TextureImporterNPOTScale.None;
                i.sRGBTexture=!data;
                i.maxTextureSize=4096;
                i.mipmapEnabled=true;i.anisoLevel=4;
                i.filterMode=FilterMode.Trilinear;
                i.alphaIsTransparency=tree;
                i.mipMapsPreserveCoverage=tree;
                i.alphaTestReferenceValue=.39f;
                i.alphaSource=(data||tree)?TextureImporterAlphaSource.FromInput:TextureImporterAlphaSource.None;
                i.wrapMode=stem=="Current"?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
                if(stem=="Firmament")i.wrapModeU=TextureWrapMode.Repeat;
                i.textureCompression=data?TextureImporterCompression.Uncompressed:TextureImporterCompression.CompressedHQ;
                i.userData=version;i.SaveAndReimport();
            }
        }
        Transform Reflection(Transform source,bool creature=false)
        {
            var t=Node(source,"Water image");
            var mesh=source.GetComponent<MeshFilter>().sharedMesh;
            var r=MeshObject(t,mesh,creature?submarine:reflection);
            var dimensions=mesh.bounds;
            dimensions.Expand(new Vector3(2,creature?95:32,2));
            r.localBounds=dimensions;
            return t;
        }
        static void Sounds()
        {
            int held=0,longform=0;
            foreach(string wav in Directory.GetFiles(Dir+"Sound","*.wav")){
                string path=wav.Replace('\\','/');
                var imp=(AudioImporter)AssetImporter.GetAtPath(path);
                if(imp.userData=="HKscore2") continue;
                var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                bool lengthy=clip!=null&&clip.length>=8f;
                var s=imp.defaultSampleSettings;
                s.compressionFormat=AudioCompressionFormat.Vorbis;
                s.quality=.72f;
                s.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
                // Beds, suites and stems stay compressed in memory, which keeps about
                // 38 MB of decoded audio out of every client. Short one-shots remain
                // decoded so their attacks are not delayed by a decode on first play.
                s.loadType=lengthy?AudioClipLoadType.CompressedInMemory:AudioClipLoadType.DecompressOnLoad;
                imp.defaultSampleSettings=s;imp.userData="HKscore2";
                imp.SaveAndReimport();
                if(lengthy)longform++;else held++;
            }
            Report("Sound load types decoded="+held+" compressedInMemory="+longform);
        }
        void OpenWater()
        {
            RenderSettings.skybox=sky;
            RenderSettings.fog=false;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=C(0xa5bdeb);
            RenderSettings.ambientEquatorColor=C(0xc39788);
            RenderSettings.ambientGroundColor=C(0x706779);
            RenderSettings.ambientIntensity=1;
            RenderSettings.reflectionIntensity=.54f;
            keyLight=Node(world,"Portrait light",V(0,9,-5)).gameObject.AddComponent<Light>();
            keyLight.type=LightType.Directional;
            keyLight.color=C(0xffdab6);keyLight.intensity=.91f;
            keyLight.transform.rotation=Quaternion.Euler(44,148,0);
            keyLight.shadows=LightShadows.None;
            RenderSettings.sun=keyLight;
            Face(-Y*1.22f,X*1250,Z*1250,White);
            Seal("Pacific",sea,world,0,false);
        }
        void World()
        {
            var go=Node(null,"VRCWorld").gameObject;
            var desc=go.AddComponent<VRCSceneDescriptor>();
            if(!go.GetComponent<PipelineManager>())go.AddComponent<PipelineManager>();
            desc.spawns=new[]{Node(go.transform,"Concert entrance",V(0,.06f,-10.45f))};
            desc.spawnOrder=VRC_SceneDescriptor.SpawnOrder.First;
            desc.spawnOrientation=VRC_SceneDescriptor.SpawnOrientation.AlignPlayerWithSpawnPoint;
            desc.spawnRadius=.25f;
            desc.capacity=16;desc.RespawnHeightY=-3.8f;
            desc.ObjectBehaviourAtRespawnHeight=VRC_SceneDescriptor.RespawnHeightBehaviour.Respawn;
            world=Node(null,"星鯨楽堂  |  The Whale Song Pavilion");
            physicsRoot=Node(world,"Walkable outline");
            dynamicRoot=Node(world,"Clockwork");
            artRoot=Node(world,"Cabinets");
        }
        partial void Landmarks();
        partial void Interior();
        partial void Installation();
        partial void Garden();
        partial void Score();
        partial void Bake();
        partial void Programs();
        partial void Air();
        void Create()
        {
            Check(EditorUserBuildSettings.activeBuildTarget==BuildTarget.StandaloneWindows64,"Build target must be Windows");
            Imports();Sounds();Programs();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            Materials();World();OpenWater();Whale();
            Landmarks();
            Interior();
            Garden();
            Installation();
            Air();
            if(halos.pos.Count>0)Seal("Light pools",glow,world,3,false,halos);
            Bake();Score();
            Check(frames.Count==0&&b.pos.Count==0,"Unclosed modelling batch");
            foreach(var mat in library.Values) EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            Check(EditorSceneManager.SaveScene(scene,ScenePath),"Scene write failed");
            Report("Saved "+ScenePath+" triangles (authored)="+triangles+
                " meshes="+world.GetComponentsInChildren<MeshRenderer>(true).Length+" colliders="+world.GetComponentsInChildren<Collider>(true).Length);
        }
        public static void Compose()
        {
            // Reopen in a fresh batch for stills. A Mesh copied in place can retain
            // its previous GPU vertex buffer until the next editor import.
            new Studio().Create();
        }
        internal static void FilmState(float t,float night,float swell,Vector4 keys,float clock=0)
        {
            Shader.SetGlobalVector("_UdonHKTime",new Vector4(t,night,swell,clock));
            Shader.SetGlobalVector("_UdonHKKeys",keys);
            Shader.SetGlobalVector("_UdonHKNotes",new Vector4(.62f,.33f,.18f,.66f));
            Shader.SetGlobalVector("_UdonHKView",Vector4.zero);
            Shader.SetGlobalVector("_UdonHKGuide",new Vector4(-1,0,0,0));
            Shader.SetGlobalVector("_UdonHKAuto",Vector4.zero);
        }
        static Camera TempCamera()
        {
            var cam=new GameObject("Editor still camera").AddComponent<Camera>();
            cam.clearFlags=CameraClearFlags.Skybox;cam.allowHDR=false;
            cam.nearClipPlane=.04f;cam.farClipPlane=770;cam.allowMSAA=true;
            cam.stereoTargetEye=StereoTargetEyeMask.None;cam.enabled=false;
            return cam;
        }
        internal static void Shot(Camera cam,string file,Vector3 eye,Vector3 target,float fov=62,int width=1552,int height=864,int msaa=4,bool png=false,float roll=0)
        {
            cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye,Y)*Quaternion.AngleAxis(roll,Z));
            cam.fieldOfView=fov;cam.aspect=width/(float)height;
            var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,msaa);
            var prev=RenderTexture.active;
            var buffer=new Texture2D(width,height,TextureFormat.RGB24,false,false);
            try{
                cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
                buffer.ReadPixels(new Rect(0,0,width,height),0,0,false);
                buffer.Apply(false);
                File.WriteAllBytes(file+(png?".png":".jpg"),png?buffer.EncodeToPNG():buffer.EncodeToJPG(94));
            }finally{
                cam.targetTexture=null;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(buffer);
            }
        }
        static partial void MoreStills(Camera cam);
        public static void Stills()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var cam=TempCamera();
            string id=Environment.GetEnvironmentVariable("HK_MODE");
            FilmState(0,0,0,Vector4.zero,2);
            Shot(cam,LogDir+"/Arrival",V(0,1.58f,-10.45f),V(0,3,7),62);
            Shot(cam,LogDir+"/Floor",V(2,1.54f,-4.65f),V(0,3.65f,6),66);
            Shot(cam,LogDir+"/Sea",V(-2.8f,1.39f,7.11f),V(-.2f,8.15f,32),52);
            FilmState(22,1,.78f,Vector4.one,12);
            Shot(cam,LogDir+"/Night",V(-2.5f,1.47f,-5),V(.25f,4.3f,7),64);
            MoreStills(cam);
            Object.DestroyImmediate(cam.gameObject);
            foreach(var name in AssetDatabase.FindAssets("t:Shader",new[]{Dir+"Shaders"})){
                var s=Load<Shader>(AssetDatabase.GUIDToAssetPath(name));
                foreach(var m in ShaderUtil.GetShaderMessages(s))Report(m.severity+" "+s.name+" "+m.line+" "+m.message);
                Check(!ShaderUtil.ShaderHasError(s),"Invalid "+s.name);
            }
            Report("Stills ready "+LogDir);
        }
    }
}
