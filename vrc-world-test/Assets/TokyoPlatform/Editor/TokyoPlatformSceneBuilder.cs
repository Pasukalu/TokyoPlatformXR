// WP-06B-1 正式核心场景生成、固定机位截图采集与资源统计脚本。
// 严格遵循架构规范：WorldRoot 9 大子系统、glTF->Unity 坐标系转换（X 取反）、
// 基于 WP-05 manifest obstacles 生成简化碰撞体、绝不对数千渲染网格逐一挂载 MeshCollider。
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using VRC.Core;
using VRC.SDK3.Components;
using VRC.SDKBase;
using TokyoPlatform.Udon;

public static class TokyoPlatformSceneBuilder
{
    const string RootDir = "Assets/TokyoPlatform";
    const string ScenePath = RootDir + "/Scenes/TokyoPlatformXR.unity";
    const string Prefab2026 = RootDir + "/Prefabs/Era2026.prefab";
    const string Prefab2126 = RootDir + "/Prefabs/Era2126.prefab";
    const string MatDir = RootDir + "/Materials";
    const string Manifest2026 = @"E:\TokyoPlatformXR\reports\WP-05-full\2026\2026-manifest.json";
    const string Manifest2126 = @"E:\TokyoPlatformXR\reports\WP-05-full\2126\2126-manifest.json";
    const string LogDir = @"E:\TokyoPlatformXR\logs\WP-06B";
    const string ShotDir = @"E:\TokyoPlatformXR\logs\WP-06B\screenshots";

    static void EnsureUdonAsset(string scriptPath)
    {
        var assetPath = Path.ChangeExtension(scriptPath, ".asset");
        if (AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(assetPath) != null) return;
        var ms = AssetDatabase.LoadAssetAtPath<MonoScript>(scriptPath);
        if (ms == null) throw new InvalidOperationException("Missing MonoScript: " + scriptPath);
        var prog = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
        prog.sourceCsScript = ms;
        AssetDatabase.CreateAsset(prog, assetPath);
    }

    public static void PrepareUdonAssets()
    {
        EnsureUdonAsset(RootDir + "/Scripts/TokyoEraController.cs");
        EnsureUdonAsset(RootDir + "/Scripts/EraSwitchInteractable.cs");
        EnsureUdonAsset(RootDir + "/Scripts/SpawnRecoveryController.cs");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        UdonSharpProgramAsset.CompileAllCsPrograms(true);
        Debug.Log("[TokyoSceneBuilder] UdonSharp program assets prepared & compiled.");
    }

    public static void BuildCoreScene()
    {
        Directory.CreateDirectory(LogDir);
        UdonSharp.Compiler.UdonSharpCompilerV1.CompileSync(new UdonSharp.Compiler.UdonSharpCompileOptions { IsEditorBuild = true });
        Debug.Log("[TokyoSceneBuilder] UdonSharpCompilerV1.CompileSync completed.");

        var pf2026 = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab2026);
        var pf2126 = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab2126);
        if (pf2026 == null || pf2126 == null)
            throw new InvalidOperationException("Missing Era2026.prefab or Era2126.prefab. Run full import first.");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---- 1. WorldRoot 及 9 大架构子系统 ----
        var worldRoot = new GameObject("WorldRoot");
        var worldControllerGo = CreateChild(worldRoot, "WorldController");
        var spawnRecoveryGo = CreateChild(worldRoot, "SpawnAndRecovery");
        var era2026Go = CreateChild(worldRoot, "Era2026");
        var era2126Go = CreateChild(worldRoot, "Era2126");
        var sharedInteractionGo = CreateChild(worldRoot, "SharedInteraction");
        CreateChild(worldRoot, "LocalSettings");
        CreateChild(worldRoot, "AudioSystem");
        CreateChild(worldRoot, "CinematicController");
        CreateChild(worldRoot, "PerformanceController");

        // ---- 2. 挂载两个时代的原生 Prefab 与各自简化障碍物碰撞体 ----
        var inst2026 = (GameObject)PrefabUtility.InstantiatePrefab(pf2026, era2026Go.transform);
        inst2026.name = "StationGeometry_2026";
        var col2026 = CreateChild(era2026Go, "Colliders_2026");
        int obs2026Count = BuildObstacleCollidersFromManifest(Manifest2026, col2026.transform, "Obs2026");

        var inst2126 = (GameObject)PrefabUtility.InstantiatePrefab(pf2126, era2126Go.transform);
        inst2126.name = "StationGeometry_2126";
        var col2126 = CreateChild(era2126Go, "Colliders_2126");
        int obs2126Count = BuildObstacleCollidersFromManifest(Manifest2126, col2126.transform, "Obs2126");

        // 默认进入 2026，禁用 2126 主渲染与碰撞
        era2026Go.SetActive(true);
        era2126Go.SetActive(false);

        // ---- 3. 出生点、站台地面碰撞体与移动边界（已执行 glTF -> Unity X 取反转换） ----
        // 原版 glTF spawn: x=2.36, z=10.26 -> Unity: x=-2.36, y=0.05, z=10.26
        // 原版 glTF walkBounds: x in [-3.433, 3.433], z in [-53.34, 53.34] -> Unity 同范围
        var spawnPointGo = CreateChild(spawnRecoveryGo, "SpawnPoint");
        spawnPointGo.transform.position = new Vector3(-2.36f, 0.05f, 10.26f);
        // 面向站台内部（-Z 方向，对应原版初始视角）
        spawnPointGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

        // 站台主地面碰撞体（覆盖整个站台宽 6.866m x 长 106.68m，顶部齐平 Y=0）
        var floorColGo = CreateChild(spawnRecoveryGo, "PlatformFloorCollider");
        floorColGo.transform.position = new Vector3(0f, -0.25f, 0f);
        var floorBox = floorColGo.AddComponent<BoxCollider>();
        floorBox.size = new Vector3(7.2f, 0.5f, 107.2f);

        // 四周隐形安全边界碰撞体（防止玩家掉下轨道或走出边界）
        var boundsRoot = CreateChild(spawnRecoveryGo, "WalkBoundaryWalls");
        CreateBoundaryWall(boundsRoot.transform, "Wall_East_PosX", new Vector3(3.433f + 0.15f, 1.5f, 0f), new Vector3(0.3f, 3.5f, 107.4f));
        CreateBoundaryWall(boundsRoot.transform, "Wall_West_NegX", new Vector3(-3.433f - 0.15f, 1.5f, 0f), new Vector3(0.3f, 3.5f, 107.4f));
        CreateBoundaryWall(boundsRoot.transform, "Wall_North_PosZ", new Vector3(0f, 1.5f, 53.34f + 0.15f), new Vector3(7.4f, 3.5f, 0.3f));
        CreateBoundaryWall(boundsRoot.transform, "Wall_South_NegZ", new Vector3(0f, 1.5f, -53.34f - 0.15f), new Vector3(7.4f, 3.5f, 0.3f));

        var recoveryCtrl = spawnRecoveryGo.AddUdonSharpComponent<SpawnRecoveryController>();
        recoveryCtrl.spawnPoint = spawnPointGo.transform;
        UdonSharpEditorUtility.CopyProxyToUdon(recoveryCtrl);

        // ---- 4. 基础方向光、环境光与天空（2026 日式车站黄昏基准，无廉价霓虹/过饱和） ----
        var lightGo = new GameObject("DirectionalLight_Sun");
        var sun = lightGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1.0f, 0.85f, 0.70f);
        sun.intensity = 1.25f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.75f;
        lightGo.transform.rotation = Quaternion.Euler(26f, -38f, 0f);

        var skyMatPath = MatDir + "/TokyoDuskSky.mat";
        var skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyMatPath);
        if (skyMat == null)
        {
            skyMat = new Material(Shader.Find("Skybox/Procedural"));
            AssetDatabase.CreateAsset(skyMat, skyMatPath);
        }
        skyMat.SetFloat("_SunSize", 0.03f);
        skyMat.SetFloat("_SunSizeConvergence", 6f);
        skyMat.SetFloat("_AtmosphereThickness", 1.15f);
        skyMat.SetColor("_SkyTint", new Color(0.46f, 0.50f, 0.58f, 1f));
        skyMat.SetColor("_GroundColor", new Color(0.24f, 0.22f, 0.21f, 1f));
        skyMat.SetFloat("_Exposure", 0.95f);
        EditorUtility.SetDirty(skyMat);

        RenderSettings.skybox = skyMat;
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.44f, 0.48f, 0.58f);
        RenderSettings.ambientEquatorColor = new Color(0.46f, 0.41f, 0.38f);
        RenderSettings.ambientGroundColor = new Color(0.20f, 0.19f, 0.19f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.50f, 0.45f, 0.42f);
        RenderSettings.fogDensity = 0.0022f;

        // ---- 5. 共享时代控制器（不随时代切换被禁用） ----
        var eraCtrl = worldControllerGo.AddUdonSharpComponent<TokyoEraController>();
        eraCtrl.era2026Root = era2026Go;
        eraCtrl.era2126Root = era2126Go;
        eraCtrl.mainDirectionalLight = sun;
        eraCtrl.syncedCurrentEra = 2026;
        UdonSharpEditorUtility.CopyProxyToUdon(eraCtrl);

        // ---- 6. 站台时代切换控制面板（日式车站简洁立柱，位于出生点左前方可见位置） ----
        var panelRoot = CreateChild(sharedInteractionGo, "StationEraControlPanel");
        panelRoot.transform.position = new Vector3(-1.55f, 0f, 8.20f);
        panelRoot.transform.rotation = Quaternion.Euler(0f, 20f, 0f);

        var postMat = GetOrCreateSimpleMat("StationPanelPost", new Color(0.18f, 0.20f, 0.22f), 0.4f, 0.5f);
        var btnMat = GetOrCreateSimpleMat("StationPanelButton", new Color(0.82f, 0.44f, 0.14f), 0.1f, 0.45f);

        var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
        post.name = "StandPost";
        post.transform.SetParent(panelRoot.transform, false);
        post.transform.localPosition = new Vector3(0f, 0.65f, 0f);
        post.transform.localScale = new Vector3(0.14f, 1.30f, 0.14f);
        post.GetComponent<MeshRenderer>().sharedMaterial = postMat;

        var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        board.name = "EraSwitchButton";
        board.transform.SetParent(panelRoot.transform, false);
        board.transform.localPosition = new Vector3(0f, 1.28f, -0.09f);
        board.transform.localScale = new Vector3(0.46f, 0.30f, 0.06f);
        board.GetComponent<MeshRenderer>().sharedMaterial = btnMat;

        var eraInteract = board.AddUdonSharpComponent<EraSwitchInteractable>();
        eraInteract.eraController = eraCtrl;
        eraInteract.InteractionText = "Switch Era (2026 / 2126)";
        UdonSharpEditorUtility.CopyProxyToUdon(eraInteract);

        // ---- 7. VRCWorld (VRCSceneDescriptor + PipelineManager) ----
        var vrcWorldGo = new GameObject("VRCWorld");
        var desc = vrcWorldGo.AddComponent<VRCSceneDescriptor>();
        if (vrcWorldGo.GetComponent<PipelineManager>() == null)
            vrcWorldGo.AddComponent<PipelineManager>();
        desc.spawns = new[] { spawnPointGo.transform };
        desc.spawnOrder = VRC_SceneDescriptor.SpawnOrder.First;
        desc.spawnOrientation = VRC_SceneDescriptor.SpawnOrientation.AlignPlayerWithSpawnPoint;
        desc.spawnRadius = 0.25f;
        desc.capacity = 20;
        desc.RespawnHeightY = -5f;
        desc.ObjectBehaviourAtRespawnHeight = VRC_SceneDescriptor.RespawnHeightBehaviour.Respawn;

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.Refresh();

        Debug.Log($"[TokyoSceneBuilder] Core scene saved to {ScenePath}. obs2026={obs2026Count}, obs2126={obs2126Count}");
    }

    public static void CaptureFixedShotsAndStats()
    {
        Directory.CreateDirectory(LogDir);
        Directory.CreateDirectory(ShotDir);

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var worldRoot = GameObject.Find("WorldRoot");
        var era2026 = worldRoot.transform.Find("Era2026").gameObject;
        var era2126 = worldRoot.transform.Find("Era2126").gameObject;
        var sun = GameObject.Find("DirectionalLight_Sun")?.GetComponent<Light>();

        // 临时渲染相机（拍完销毁，不保存进场景）
        var camGo = new GameObject("__WP06B_CaptureCam");
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.08f;
        cam.farClipPlane = 1200f;
        cam.allowHDR = true;
        cam.allowMSAA = true;

        try
        {
            // ---- 2026 固定机位（对齐 tools/wp05-poses-2026.json，glTF->Unity X 取反） ----
            era2026.SetActive(true);
            era2126.SetActive(false);
            if (sun != null) { sun.color = new Color(1.0f, 0.85f, 0.70f); sun.intensity = 1.25f; }

            RenderPoseLookAt(cam, new Vector3(-2.36f, 1.563f, 10.26f), new Vector3(-2.0f, 1.45f, -5.0f), 60f, Path.Combine(ShotDir, "2026-01-spawn-initial.png"));
            RenderPoseLookAt(cam, new Vector3(-2.36f, 1.563f, 10.26f), new Vector3(1.5f, 2.7f, 6.0f), 55f, Path.Combine(ShotDir, "2026-02-signs-detail.png"));
            RenderPoseLookAt(cam, new Vector3(0f, 1.7f, -46f), new Vector3(0f, 1.9f, 0f), 55f, Path.Combine(ShotDir, "2026-03-platform-long.png"));
            RenderPoseLookAt(cam, new Vector3(0f, 95f, 155f), new Vector3(0f, 2f, 0f), 45f, Path.Combine(ShotDir, "2026-04-aerial-overview.png"));

            // ---- 2126 固定机位 ----
            era2026.SetActive(false);
            era2126.SetActive(true);
            if (sun != null) { sun.color = new Color(0.76f, 0.84f, 0.80f); sun.intensity = 0.95f; }

            RenderPoseLookAt(cam, new Vector3(-2.36f, 1.563f, 10.26f), new Vector3(-2.0f, 1.45f, -5.0f), 60f, Path.Combine(ShotDir, "2126-01-spawn-initial.png"));
            RenderPoseLookAt(cam, new Vector3(0f, 1.7f, -46f), new Vector3(0f, 1.9f, 0f), 55f, Path.Combine(ShotDir, "2126-02-platform-long.png"));
            RenderPoseLookAt(cam, new Vector3(0f, 1.6f, 22f), new Vector3(0f, 4.2f, 0f), 55f, Path.Combine(ShotDir, "2126-03-canopy-overgrown.png"));
            RenderPoseLookAt(cam, new Vector3(0f, 95f, 155f), new Vector3(0f, 2f, 0f), 45f, Path.Combine(ShotDir, "2126-04-aerial-overview.png"));

            // 恢复 2026 默认状态
            era2026.SetActive(true);
            era2126.SetActive(false);
            if (sun != null) { sun.color = new Color(1.0f, 0.85f, 0.70f); sun.intensity = 1.25f; }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(camGo);
        }

        // ---- 收集完整场景与资产统计 ----
        var r2026 = era2026.GetComponentsInChildren<MeshRenderer>(true);
        var r2126 = era2126.GetComponentsInChildren<MeshRenderer>(true);
        var allColliders = worldRoot.GetComponentsInChildren<Collider>(true);
        var activeColliders2026 = worldRoot.GetComponentsInChildren<Collider>(false);
        var udonBehavs = UnityEngine.Object.FindObjectsOfType<VRC.Udon.UdonBehaviour>(true);

        // 检查运行时是否存在不受支持的普通自定义 MonoBehaviour（应为 0）
        var allMonos = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true);
        var unsupportedMonos = allMonos
            .Where(m => m != null)
            .Select(m => m.GetType())
            .Where(t =>
                !(t.Namespace ?? "").StartsWith("UnityEngine") &&
                !(t.Namespace ?? "").StartsWith("VRC") &&
                !(t.Namespace ?? "").StartsWith("UdonSharp") &&
                !(t.Namespace ?? "").StartsWith("TMPro") &&
                !(t.Namespace ?? "").StartsWith("TokyoPlatform.Udon"))
            .Select(t => t.FullName)
            .Distinct()
            .ToArray();

        long assetsBytes = Directory.GetFiles(Path.GetFullPath(RootDir), "*", SearchOption.AllDirectories)
            .Sum(f => new FileInfo(f).Length);
        int texFiles = Directory.GetFiles(Path.GetFullPath(RootDir + "/Textures"), "*", SearchOption.AllDirectories)
            .Count(f => !f.EndsWith(".meta"));
        int matFiles = Directory.GetFiles(Path.GetFullPath(RootDir + "/Materials"), "*.mat", SearchOption.AllDirectories).Length;
        int meshChunkFiles = Directory.GetFiles(Path.GetFullPath(RootDir + "/Meshes"), "*.asset", SearchOption.AllDirectories).Length;

        var stats = new
        {
            scenePath = ScenePath,
            sceneFileBytes = new FileInfo(Path.GetFullPath(ScenePath)).Length,
            era2026ActiveByDefault = era2026.activeSelf,
            era2126ActiveByDefault = era2126.activeSelf,
            renderersEra2026 = r2026.Length,
            renderersEra2126 = r2126.Length,
            visibleRenderersDefault = r2026.Length + 2, // + StandPost & EraSwitchButton
            collidersTotal = allColliders.Length,
            collidersActiveIn2026 = activeColliders2026.Length,
            udonBehaviourCount = udonBehavs.Length,
            unsupportedCustomMonoBehaviours = unsupportedMonos,
            nativeMeshChunkAssets = meshChunkFiles,
            nativeMaterialAssets = matFiles,
            nativeTextureAssets = texFiles,
            tokyoPlatformAssetsMB = Math.Round(assetsBytes / (1024.0 * 1024.0), 2)
        };

        File.WriteAllText(Path.Combine(LogDir, "scene-stats.json"),
            JsonConvert.SerializeObject(stats, Formatting.Indented), Encoding.UTF8);
        Debug.Log("[TokyoSceneBuilder] Screenshots & scene-stats.json written successfully.");
    }

    public static void BuildTokyoWorldVrcw()
    {
        WP06BBuildGate.RunBuildForScene(ScenePath, Path.Combine(LogDir, "build-tokyo-world.log"), false);
    }

    static void RenderPoseLookAt(Camera cam, Vector3 pos, Vector3 target, float fov, string outPng)
    {
        cam.transform.position = pos;
        cam.transform.LookAt(target, Vector3.up);
        cam.fieldOfView = fov;
        const int w = 1280, h = 720;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var prev = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(outPng, tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = prev;
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
    }

    static int BuildObstacleCollidersFromManifest(string manifestPath, Transform parent, string prefix)
    {
        if (!File.Exists(manifestPath)) return 0;
        var root = JObject.Parse(File.ReadAllText(manifestPath, Encoding.UTF8));
        var obs = root["obstacles"] as JArray;
        if (obs == null) return 0;
        int idx = 0;
        foreach (JObject o in obs)
        {
            float gx = o.Value<float>("x");
            float gz = o.Value<float>("z");
            float w = o.Value<float>("w");
            float d = o.Value<float>("d");
            // glTF -> Unity: X 取反
            var go = new GameObject($"{prefix}_{idx:D2}");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(-gx, 1.5f, gz);
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(Mathf.Max(0.15f, w), 3.0f, Mathf.Max(0.15f, d));
            idx++;
        }
        return idx;
    }

    static void CreateBoundaryWall(Transform parent, string name, Vector3 pos, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var box = go.AddComponent<BoxCollider>();
        box.size = size;
    }

    static GameObject CreateChild(GameObject parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        return go;
    }

    static Material GetOrCreateSimpleMat(string name, Color color, float metallic, float smoothness)
    {
        var path = MatDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.color = color;
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Glossiness", smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
