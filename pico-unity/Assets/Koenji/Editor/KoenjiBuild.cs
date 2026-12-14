using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SpatialTracking;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using ByteDance.PICO.XR;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Koenji.Editor
{
    public static class KoenjiBuild
    {
        const string Stage=StationAssembly.Scene;
        const string S="Assets/StationData/";
        public static readonly string Output=Path.GetFullPath("../builds/UNITY-XR");
        static Material Paint(string n)
        {
            string p="Assets/Koenji/"+n+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(p);
            if(!m)
            {
                var shader=Shader.Find("Koenji/"+n);
                if(!shader)throw new Exception("缺少着色器 "+n);
                m=new Material(shader){name=n};AssetDatabase.CreateAsset(m,p);
            }
            return m;
        }
        static Transform Child(string n,Transform p)
        {
            var t=new GameObject(n).transform;t.SetParent(p,false);return t;
        }
        static void Configure()
        {
            var cfg=AssetDatabase.LoadAssetAtPath<PXR_ProjectSetting>("Assets/Resources/PXR_ProjectSetting.asset");
            cfg.handTracking=true;cfg.handTrackingSupportType=HandTrackingSupport.ControllersAndHands;
            cfg.openMRC=false;cfg.portalInited=true;cfg.portalFirstSelected=2;
            EditorUtility.SetDirty(cfg);
            PlayerSettings.colorSpace=ColorSpace.Linear;
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            var settings=XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
            if(settings==null||settings.Manager==null||!settings.Manager.activeLoaders.Any(l=>l&&l.GetType().Name=="PXR_Loader"))
                throw new Exception("Android 没有激活 PXR_Loader");
            Debug.Log("KOENJI LOADER "+settings.Manager.activeLoaders.First().GetType().FullName+" init="+settings.InitManagerOnStart);
            settings.InitManagerOnStart=true;EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
        }
        [MenuItem("高円寺/2  配置游戏与头显")]
        public static void Wire()
        {
            Configure();
            var sc=EditorSceneManager.OpenScene(Stage);
            var world=GameObject.Find("WorldRoot").transform;
            var g=Object.FindFirstObjectByType<StationGame>();
            if(!g)
            {
                g=new GameObject("高円寺  /  旅の記憶").AddComponent<StationGame>();
                g.world=world;g.day=world.Find("Era2026").gameObject;g.ruins=world.Find("Era2126").gameObject;
                g.spawn=world.Find("SpawnAndRecovery/SpawnPoint");
                g.floor=world.Find("SpawnAndRecovery/PlatformFloorCollider").GetComponent<BoxCollider>();
                g.rig=Child("XR Origin",g.transform);
                g.rig.SetPositionAndRotation(new Vector3(-2.36f,0,10.26f),Quaternion.Euler(0,180,0));
                g.origin=Child("Tracking Space",g.rig);
                var cam=Child("Main Camera",g.origin);cam.tag="MainCamera";
                g.view=cam.gameObject.AddComponent<Camera>();
                g.view.nearClipPlane=.045f;g.view.farClipPlane=380;g.view.fieldOfView=64;
                g.view.renderingPath=RenderingPath.Forward;g.view.allowHDR=false;g.view.allowMSAA=true;
                g.view.clearFlags=CameraClearFlags.Skybox;
                cam.gameObject.AddComponent<AudioListener>();
                var track=cam.gameObject.AddComponent<TrackedPoseDriver>();
                track.SetPoseSource(TrackedPoseDriver.DeviceType.GenericXRDevice,TrackedPoseDriver.TrackedPose.Center);
                track.updateType=TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
                track.UseRelativeTransform=false;
                var pm=g.rig.gameObject.AddComponent<PXR_Manager>();
                pm.openMRC=false;pm.screenFade=false;
                g.sun=GameObject.Find("DirectionalLight_Sun").GetComponent<Light>();
                g.sun.cullingMask=~0;g.sun.enabled=true;
                g.pool=g.ruins.transform.Find("FAST01_2126_Puddle").GetComponent<Renderer>();
            }
            g.trainPaint=Paint("Car");g.trainPaint.enableInstancing=true;
            // 重建带站台侧平滑开关门与车厢内饰的 12 节中央线快速列车 + V3 叙事互动道具
            if(g.train) Object.DestroyImmediate(g.train.gameObject);
            var stray=GameObject.Find("中央線快速  /  東京");
            if(stray) Object.DestroyImmediate(stray);
            g.train=Rapid.Make(g.trainPaint,out g.trainDoorsL,out g.trainDoorsR);
            StoryPropsBuilder.Install(g.day.transform,g.ruins.transform);

            g.sky=Paint("Sky");g.water=Paint("Rain");g.overlay=Paint("Sign");
            g.skyDay=AssetDatabase.LoadAssetAtPath<Material>(S+"Materials/TokyoSky2026.mat");
            g.skyAfter=AssetDatabase.LoadAssetAtPath<Material>(S+"Materials/TokyoSky2126.mat");
            g.pool.sharedMaterial=g.water;
            g.type=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            g.clips=AssetDatabase.FindAssets("t:AudioClip",new[]{S+"Audio"}).Select(x=>AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(x))).ToArray();
            if(!g.skyDay||!g.skyAfter||g.clips.Length<28||!g.sun||!g.floor)throw new Exception("游戏引用不完整 clips="+g.clips.Length);
            var foliage=g.ruins.GetComponentsInChildren<Renderer>(true).Select(r=>r.sharedMaterial).Distinct()
                .Where(m=>m&&m.shader.name.EndsWith("/Cutout")&&m.GetFloat("_Cull")==0).ToList();
            foreach(var m in foliage){m.SetFloat("_LeafTransmission",.59f);EditorUtility.SetDirty(m);}
            Debug.Log("KOENJI CUTOUT "+foliage.Count);
            RenderSettings.sun=g.sun;RenderSettings.skybox=g.sky;
            g.sun.transform.rotation=Quaternion.LookRotation(new Vector3(.55f,-.245f,.8f));
            g.sun.intensity=1.43f;
            g.origin.localPosition=Vector3.up*1.60f;
            g.train.position=new Vector3(5.99f,0,116f);
            V35Setup.Apply(g);
            EditorUtility.SetDirty(g);EditorSceneManager.MarkSceneDirty(sc);
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(sc,Stage))throw new Exception("保存失败");
            foreach(var r in world.GetComponentsInChildren<MeshRenderer>(true))
                if(!r.sharedMaterial||!r.GetComponent<MeshFilter>().sharedMesh||!r.sharedMaterial.shader||r.sharedMaterial.shader.name.Contains("InternalError"))throw new Exception("缺失 "+r.name);
            Debug.Log("KOENJI WIRED "+world.GetComponentsInChildren<MeshRenderer>(true).Length+" / audio="+g.clips.Length+" / colliders="+world.GetComponentsInChildren<BoxCollider>(true).Length+" / doors="+(g.trainDoorsL&&g.trainDoorsR));
        }
        [MenuItem("高円寺/4  生成本地 Android APK")]
        public static void Apk()=>Build(false);
        [MenuItem("高円寺/5  导出独立 Android Gradle 工程")]
        public static void Export()=>Build(true);
        static void Build(bool export)
        {
            Configure();
            Directory.CreateDirectory(Output);
            string path=export?Path.Combine(Output,"Gradle"):Path.Combine(Output,"Koenji-XR.apk");
            if(export&&Directory.Exists(path))throw new Exception("请选择新的空导出目录，保护上次输出");
            var old=EditorUserBuildSettings.exportAsGoogleAndroidProject;
            var bundle=EditorUserBuildSettings.buildAppBundle;
            try
            {
                EditorUserBuildSettings.exportAsGoogleAndroidProject=export;
                EditorUserBuildSettings.buildAppBundle=false;
                var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Stage},target=BuildTarget.Android,
                    locationPathName=path,options=export?BuildOptions.AcceptExternalModificationsToPlayer:BuildOptions.None});
                Debug.Log("KOENJI ANDROID "+rep.summary.result+" bytes="+rep.summary.totalSize+" errors="+rep.summary.totalErrors);
                if(rep.summary.result!=BuildResult.Succeeded)throw new Exception("Android 构建未通过");
            }
            finally{EditorUserBuildSettings.exportAsGoogleAndroidProject=old;EditorUserBuildSettings.buildAppBundle=bundle;}
        }
    }
}
