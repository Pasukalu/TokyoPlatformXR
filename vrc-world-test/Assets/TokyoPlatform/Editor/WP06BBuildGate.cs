// WP-06B-1 工具链硬门槛：最小测试世界（含 UdonSharp 互动按钮）+ VRChat Worlds SDK 3.10.7 官方本地构建。
// 严格遵循官方 VRCSdkControlPanelWorldBuilder.Build() 内部调用序列，不修改 SDK 校验，不绕过许可保护。
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.Core;
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.SDKBase.Editor;
using VRC.SDKBase.Editor.BuildPipeline;
using TokyoPlatform.Udon;

public static class WP06BBuildGate
{
    const string RootDir = "Assets/TokyoPlatform";
    const string SceneDir = RootDir + "/Scenes";
    const string MatDir = RootDir + "/Materials";
    const string ScenePath = SceneDir + "/WP06B-MinimalTest.unity";
    const string LogDir = @"E:\TokyoPlatformXR\logs\WP-06B";

    static StreamWriter _log;

    static void Log(string s)
    {
        var line = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + s;
        Debug.Log("[WP06B-Gate] " + s);
        if (_log != null) { _log.WriteLine(line); _log.Flush(); }
    }

    static void EnsureFolders()
    {
        string[] subs = { "Editor", "Scenes", "Scripts", "Prefabs", "Materials", "Textures", "Meshes" };
        if (!AssetDatabase.IsValidFolder(RootDir))
            AssetDatabase.CreateFolder("Assets", "TokyoPlatform");
        foreach (var s in subs)
        {
            var full = RootDir + "/" + s;
            if (!AssetDatabase.IsValidFolder(full))
                AssetDatabase.CreateFolder(RootDir, s);
        }
    }

    static Material CreateOrLoadMat(string name, Color color)
    {
        var path = MatDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard")) { color = color };
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.color = color;
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    static UdonSharpProgramAsset EnsureUdonProgramAsset(string scriptAssetPath)
    {
        var assetPath = Path.ChangeExtension(scriptAssetPath, ".asset");
        var prog = AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(assetPath);
        if (prog == null)
        {
            var monoScript = AssetDatabase.LoadAssetAtPath<MonoScript>(scriptAssetPath);
            if (monoScript == null)
                throw new InvalidOperationException("找不到 MonoScript: " + scriptAssetPath);
            prog = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
            prog.sourceCsScript = monoScript;
            AssetDatabase.CreateAsset(prog, assetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        return prog;
    }

    public static void BuildMinimalWorld()
    {
        Directory.CreateDirectory(LogDir);
        EnsureFolders();
        EnsureUdonProgramAsset(RootDir + "/Scripts/MinimalInteractButton.cs");
        UdonSharpProgramAsset.CompileAllCsPrograms(true);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 1. 地面与碰撞体
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.position = Vector3.zero;
        ground.transform.localScale = new Vector3(4f, 1f, 4f);
        ground.GetComponent<MeshRenderer>().sharedMaterial = CreateOrLoadMat("MinimalGround", new Color(0.35f, 0.37f, 0.40f));

        // 2. 可切换目标物体
        var targetCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        targetCube.name = "ToggleTargetCube";
        targetCube.transform.position = new Vector3(0f, 1.0f, 4.5f);
        targetCube.GetComponent<MeshRenderer>().sharedMaterial = CreateOrLoadMat("MinimalTarget", new Color(0.25f, 0.55f, 0.85f));

        // 3. 实际可操作的 UdonSharp 互动按钮
        var btnGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        btnGo.name = "MinimalUdonButton";
        btnGo.transform.position = new Vector3(0f, 1.0f, 2.5f);
        btnGo.transform.localScale = new Vector3(0.45f, 0.45f, 0.25f);
        btnGo.GetComponent<MeshRenderer>().sharedMaterial = CreateOrLoadMat("MinimalButton", new Color(0.85f, 0.35f, 0.20f));

        var udonBtn = btnGo.AddUdonSharpComponent<MinimalInteractButton>();
        udonBtn.toggleTarget = targetCube;
        udonBtn.InteractionText = "Toggle Reference Cube";
        UdonSharpEditorUtility.CopyProxyToUdon(udonBtn);

        // 4. 方向光
        var lightGo = new GameObject("DirectionalLight");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.0f;
        light.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        // 5. 出生点
        var spawnGo = new GameObject("Spawn");
        spawnGo.transform.position = new Vector3(0f, 0.1f, 0f);
        spawnGo.transform.rotation = Quaternion.identity;

        // 6. VRC Scene Descriptor + PipelineManager
        var descGo = new GameObject("VRCWorld");
        var desc = descGo.AddComponent<VRCSceneDescriptor>();
        if (descGo.GetComponent<PipelineManager>() == null)
            descGo.AddComponent<PipelineManager>();
        desc.spawns = new[] { spawnGo.transform };
        desc.spawnRadius = 0.2f;
        desc.capacity = 16;
        desc.RespawnHeightY = -20f;
        desc.ObjectBehaviourAtRespawnHeight = VRC_SceneDescriptor.RespawnHeightBehaviour.Respawn;

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.5f, 0.55f, 0.65f);
        RenderSettings.ambientEquatorColor = new Color(0.4f, 0.4f, 0.42f);
        RenderSettings.ambientGroundColor = new Color(0.2f, 0.2f, 0.2f);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.Refresh();

        Log("最小测试世界已保存: " + ScenePath);
    }

    public static void RunGate()
    {
        RunBuildForScene(ScenePath, Path.Combine(LogDir, "build-gate.log"), true);
    }

    public static void RunBuildForScene(string targetScenePath, string logPath, bool rebuildMinimal)
    {
        Directory.CreateDirectory(LogDir);
        _log = new StreamWriter(logPath, false, System.Text.Encoding.UTF8);
        try
        {
            Log("=== WP-06B-1 VRChat SDK 本地构建开始 ===");
            Log("Unity 版本: " + Application.unityVersion);
            Log("编辑器路径: " + EditorApplication.applicationPath);
            Log("登录状态: " + (APIUser.IsLoggedIn ? ("已登录: " + APIUser.CurrentUser.displayName) : "未登录 (本地构建模式)"));

            if (rebuildMinimal)
                BuildMinimalWorld();

            EditorSceneManager.OpenScene(targetScenePath, OpenSceneMode.Single);
            Log("已打开场景: " + targetScenePath);

            // 确保 VRChat 官方 Layers 与 Collision Matrix 已配置
            if (!UpdateLayers.AreLayersSetup())
            {
                Log("配置 VRChat 官方 Layers...");
                UpdateLayers.SetupEditorLayers();
            }
            if (!UpdateLayers.IsCollisionLayerMatrixSetup())
            {
                Log("配置 VRChat 官方 Collision Layer Matrix...");
                UpdateLayers.SetupCollisionLayerMatrix();
            }
            Log("LayersSetup=" + UpdateLayers.AreLayersSetup() + " CollisionMatrixSetup=" + UpdateLayers.IsCollisionLayerMatrixSetup());

            // 触发官方 Build Pipeline 回调
            bool allow = VRCBuildPipelineCallbacks.OnVRCSDKBuildRequested(VRCSDKRequestedBuildType.Scene);
            Log("OnVRCSDKBuildRequested(Scene) = " + allow);
            if (!allow)
            {
                Log("失败: SDK Build Callback 阻止了构建");
                CloseLogAndExit(4);
                return;
            }

            EditorPrefs.SetBool("VRC.SDKBase_StripAllShaders", false);
            VRC_SdkBuilder.shouldBuildUnityPackage = false;
            VRC_SdkBuilder.PreBuildBehaviourPackaging();

            // 确保 SDK3 World Builder 已初始化（使用官方 VRC.SDK3.Editor.VRC_SdkBuilder 或 SDKBase）
            var sdk3BuilderType = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("VRC.SDK3.Editor.Builder.VRCWorldAssetExporter", false))
                .FirstOrDefault(t => t != null);
            Log("VRCWorldAssetExporter 类型: " + (sdk3BuilderType != null ? sdk3BuilderType.FullName : "null"));

            Log("调用 VRC_SdkBuilder.RunExportSceneResource() ...");
            bool ok = VRC_SdkBuilder.RunExportSceneResource();
            Log("RunExportSceneResource 返回: " + ok);

            // 检查临时目录最新产出的 .vrcw 文件
            var tempDir = Path.GetTempPath();
            var vrcwFiles = Directory.GetFiles(tempDir, "*.vrcw", SearchOption.AllDirectories)
                .Select(p => new FileInfo(p))
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .Take(3)
                .ToArray();
            foreach (var f in vrcwFiles)
                Log("发现 .vrcw 产物: " + f.FullName + " (" + f.Length + " bytes, " + f.LastWriteTime.ToString("HH:mm:ss") + ")");

            if (ok)
            {
                Log("=== VRChat SDK 3.10.7 本地世界构建通过 ===");
                CloseLogAndExit(0);
            }
            else
            {
                Log("=== 构建失败: RunExportSceneResource 返回 false ===");
                CloseLogAndExit(5);
            }
        }
        catch (Exception e)
        {
            Log("异常: " + e.GetType().FullName + ": " + e.Message + "\n" + e.StackTrace);
            CloseLogAndExit(9);
        }
    }

    static void CloseLogAndExit(int code)
    {
        if (_log != null) { _log.Flush(); _log.Dispose(); _log = null; }
        EditorApplication.Exit(code);
    }
}
