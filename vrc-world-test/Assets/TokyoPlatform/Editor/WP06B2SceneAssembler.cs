// WP-06B-2 增量核心场景装配、障碍物高度校正、静态审计与设施截图工具。
// 设计原则：
// 1. 不重新导入任何车站网格或材质，直接打开现有 TokyoPlatformXR.unity 增量装配。
// 2. 幂等且不破坏用户手动添加的其他场景对象：仅按固定节点名更新 WP-06B-2 托管子树，复用现有控制器组件。
// 3. 完整接入：多人手动同步时代状态机、日式车站信息终端、6 个原版候车长椅 VRCStation、
//    2026 有限对象池自动售货机 + 2126 损毁售货机、LocalSettings 与摄影模式、真实高度障碍物碰撞体。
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
using UnityEngine.UI;
using VRC.Core;
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.Udon;
using TokyoPlatform.Udon;

public static class WP06B2SceneAssembler
{
    const string RootDir = "Assets/TokyoPlatform";
    const string ScenePath = RootDir + "/Scenes/TokyoPlatformXR.unity";
    const string MatDir = RootDir + "/Materials";
    const string UiTexDir = RootDir + "/Textures/UI";
    const string Manifest2026 = @"E:\TokyoPlatformXR\reports\WP-05-full\2026\2026-manifest.json";
    const string Manifest2126 = @"E:\TokyoPlatformXR\reports\WP-05-full\2126\2126-manifest.json";
    const string LogDir = @"E:\TokyoPlatformXR\logs\WP-06B-2";
    const string ShotDir = @"E:\TokyoPlatformXR\logs\WP-06B-2\screenshots";

    static readonly string[] AllUdonScripts =
    {
        RootDir + "/Scripts/MinimalInteractButton.cs",
        RootDir + "/Scripts/TokyoEraController.cs",
        RootDir + "/Scripts/EraSwitchInteractable.cs",
        RootDir + "/Scripts/SpawnRecoveryController.cs",
        RootDir + "/Scripts/CinematicTimelineStub.cs",
        RootDir + "/Scripts/LocalSettingsController.cs",
        RootDir + "/Scripts/StationTerminalController.cs",
        RootDir + "/Scripts/TerminalActionButton.cs",
        RootDir + "/Scripts/StationSeatController.cs",
        RootDir + "/Scripts/VendingMachineController.cs",
        RootDir + "/Scripts/VendingSelectButton.cs",
        RootDir + "/Scripts/VendingDrinkItem.cs",
        RootDir + "/Scripts/BrokenVendingInteractable.cs",
    };

    public static void PrepareAllUdonAssets()
    {
        Directory.CreateDirectory(LogDir);
        foreach (var scriptPath in AllUdonScripts)
        {
            var assetPath = Path.ChangeExtension(scriptPath, ".asset");
            if (AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(assetPath) != null) continue;
            var ms = AssetDatabase.LoadAssetAtPath<MonoScript>(scriptPath);
            if (ms == null) throw new InvalidOperationException("Missing MonoScript: " + scriptPath);
            var prog = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
            prog.sourceCsScript = ms;
            AssetDatabase.CreateAsset(prog, assetPath);
        }

        // 确保新建 UI 铭牌贴图为 sRGB 高清导入
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (var texName in new[] { "StationTerminalPlaque.png", "StationGuideBoard.png", "VendingSignage2026.png" })
        {
            var p = UiTexDir + "/" + texName;
            var imp = AssetImporter.GetAtPath(p) as TextureImporter;
            if (imp != null)
            {
                imp.sRGBTexture = true;
                imp.maxTextureSize = 2048;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = true;
                imp.SaveAndReimport();
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        UdonSharp.Compiler.UdonSharpCompilerV1.CompileSync(new UdonSharp.Compiler.UdonSharpCompileOptions { IsEditorBuild = true });
        Debug.Log("[WP06B2] All UdonSharp program assets created & compiled.");
    }

    public static void AssembleWP06B2()
    {
        Directory.CreateDirectory(LogDir);
        UdonSharp.Compiler.UdonSharpCompilerV1.CompileSync(new UdonSharp.Compiler.UdonSharpCompileOptions { IsEditorBuild = true });

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var worldRoot = GameObject.Find("WorldRoot");
        if (worldRoot == null)
            throw new InvalidOperationException("WorldRoot not found in TokyoPlatformXR.unity!");

        var worldControllerGo = FindOrCreateChild(worldRoot, "WorldController");
        var spawnRecoveryGo = FindOrCreateChild(worldRoot, "SpawnAndRecovery");
        var era2026Go = FindOrCreateChild(worldRoot, "Era2026");
        var era2126Go = FindOrCreateChild(worldRoot, "Era2126");
        var sharedInteractionGo = FindOrCreateChild(worldRoot, "SharedInteraction");
        var localSettingsGo = FindOrCreateChild(worldRoot, "LocalSettings");
        var cinematicGo = FindOrCreateChild(worldRoot, "CinematicController");
        var sun = GameObject.Find("DirectionalLight_Sun")?.GetComponent<Light>();

        // 清理 WP-06B-1 临时占位橙色立柱
        var oldPlaceholder = sharedInteractionGo.transform.Find("StationEraControlPanel");
        if (oldPlaceholder != null) UnityEngine.Object.DestroyImmediate(oldPlaceholder.gameObject);

        // ---- 1. 独立两时代天空盒材质 ----
        var sky2026 = GetOrCreateSkyboxMat("TokyoSky2026", 0.03f, 1.15f, new Color(0.46f, 0.50f, 0.58f), new Color(0.24f, 0.22f, 0.21f), 0.95f);
        var sky2126 = GetOrCreateSkyboxMat("TokyoSky2126", 0.015f, 1.45f, new Color(0.36f, 0.44f, 0.41f), new Color(0.15f, 0.17f, 0.15f), 0.78f);

        // ---- 2. 按真实物体高度更新 2026/2126 障碍物碰撞体 ----
        var obsCols2026 = RebuildHeightAccurateObstacles(era2026Go, "Colliders_2026", Manifest2026, "Obs2026");
        var obsCols2126 = RebuildHeightAccurateObstacles(era2126Go, "Colliders_2126", Manifest2126, "Obs2126");

        // ---- 3. 局部安全点 + SpawnRecoveryController ----
        var safePointsRoot = RecreateManagedChild(spawnRecoveryGo, "LocalSafePoints");
        var safeCoords = new[]
        {
            new Vector3(-2.36f, 0.05f, 10.26f),
            new Vector3(-2.10f, 0.05f, -4.00f),
            new Vector3( 2.10f, 0.05f, -4.00f),
            new Vector3(-2.10f, 0.05f, 20.33f),
            new Vector3( 2.10f, 0.05f, 20.33f),
            new Vector3(-2.10f, 0.05f, -26.0f),
            new Vector3( 2.10f, 0.05f, -26.0f),
            new Vector3(-2.10f, 0.05f, 38.0f),
        };
        var safeTransforms = new Transform[safeCoords.Length];
        for (int i = 0; i < safeCoords.Length; i++)
        {
            var sp = new GameObject($"SafePoint_{i:D2}");
            sp.transform.SetParent(safePointsRoot.transform, false);
            sp.transform.position = safeCoords[i];
            sp.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            safeTransforms[i] = sp.transform;
        }

        var spawnPointTf = spawnRecoveryGo.transform.Find("SpawnPoint");
        var recoveryCtrl = GetOrAddUdon<SpawnRecoveryController>(spawnRecoveryGo);
        recoveryCtrl.spawnPoint = spawnPointTf;
        recoveryCtrl.localSafePoints = safeTransforms;
        recoveryCtrl.era2026Obstacles = obsCols2026;
        recoveryCtrl.era2126Obstacles = obsCols2126;
        recoveryCtrl.minSafeX = -3.6f;
        recoveryCtrl.maxSafeX = 3.6f;
        recoveryCtrl.minSafeZ = -53.6f;
        recoveryCtrl.maxSafeZ = 53.6f;
        recoveryCtrl.fallRespawnY = -4.5f;
        UdonSharpEditorUtility.CopyProxyToUdon(recoveryCtrl);

        // ---- 4. CinematicTimelineStub (WP-07A 接口预留) ----
        var cineStub = GetOrAddUdon<CinematicTimelineStub>(cinematicGo);
        cineStub.isCinematicImplemented = false;
        UdonSharpEditorUtility.CopyProxyToUdon(cineStub);

        // ---- 5. 获取/复用核心控制器（暂存引用，随后统一绑定） ----
        var eraCtrl = GetOrAddUdon<TokyoEraController>(worldControllerGo);
        var localSettings = GetOrAddUdon<LocalSettingsController>(localSettingsGo);

        // ---- 6. 原版候车长椅 VRCStation 座椅（2026 4 座 + 2126 2 座 = 6 座） ----
        var seats2026Root = RecreateManagedChild(era2026Go, "Seats_2026");
        var seats2026List = new List<StationSeatController>
        {
            CreateBenchSeat(seats2026Root.transform, "Seat_2026_South_West", 2026, new Vector3(-0.32f, 0.43f, -4.00f), new Vector3(-1.18f, 0.05f, -4.00f), -90f),
            CreateBenchSeat(seats2026Root.transform, "Seat_2026_South_East", 2026, new Vector3( 0.32f, 0.43f, -4.00f), new Vector3( 1.18f, 0.05f, -4.00f),  90f),
            CreateBenchSeat(seats2026Root.transform, "Seat_2026_North_West", 2026, new Vector3(-0.32f, 0.43f, 20.33f), new Vector3(-1.18f, 0.05f, 20.33f), -90f),
            CreateBenchSeat(seats2026Root.transform, "Seat_2026_North_East", 2026, new Vector3( 0.32f, 0.43f, 20.33f), new Vector3( 1.18f, 0.05f, 20.33f),  90f),
        };

        var seats2126Root = RecreateManagedChild(era2126Go, "Seats_2126");
        var seats2126List = new List<StationSeatController>
        {
            CreateBenchSeat(seats2126Root.transform, "Seat_2126_North_West", 2126, new Vector3(-0.32f, 0.43f, 20.33f), new Vector3(-1.18f, 0.05f, 20.33f), -90f),
            CreateBenchSeat(seats2126Root.transform, "Seat_2126_North_East", 2126, new Vector3( 0.32f, 0.43f, 20.33f), new Vector3( 1.18f, 0.05f, 20.33f),  90f),
        };

        // ---- 7. 自动售货机互动：2026 正常工作（含有限对象池 4 罐）+ 2126 损毁反馈 ----
        var vending2026Ctrl = BuildVendingMachine2026(era2026Go);
        BuildBrokenVending2126(era2126Go);

        // ---- 8. 日式车站信息终端（替代橙色占位块，融入 JR 站台视觉语言） ----
        var terminalCtrl = BuildJapaneseStationTerminal(sharedInteractionGo, eraCtrl, localSettings, out var guideBoardGo, out var extraHintGos);

        // ---- 9. 绑定 LocalSettingsController ----
        localSettings.localGuideObjects = new[] { guideBoardGo };
        localSettings.photoModeExtraHints = extraHintGos;
        localSettings.spawnRecovery = recoveryCtrl;
        localSettings.terminalController = terminalCtrl;
        localSettings.photoModeEnabled = false;
        localSettings.showInstructions = true;
        localSettings.comfortPreference = 0;
        localSettings.languageIndex = 0;
        UdonSharpEditorUtility.CopyProxyToUdon(localSettings);

        // ---- 10. 绑定 TokyoEraController（手动同步多人状态机） ----
        eraCtrl.era2026Root = era2026Go;
        eraCtrl.era2126Root = era2126Go;
        eraCtrl.mainDirectionalLight = sun;
        eraCtrl.skybox2026 = sky2026;
        eraCtrl.skybox2126 = sky2126;
        eraCtrl.spawnRecovery = recoveryCtrl;
        eraCtrl.seats2026 = seats2026List.ToArray();
        eraCtrl.seats2126 = seats2126List.ToArray();
        eraCtrl.vendingMachine2026 = vending2026Ctrl;
        eraCtrl.terminalController = terminalCtrl;
        eraCtrl.cinematicController = cineStub;
        eraCtrl.fastTransitionDuration = 0.6f;
        eraCtrl.cooldownSeconds = 5.0f;
        eraCtrl.syncedCurrentEra = TokyoEraController.ERA_2026;
        eraCtrl.syncedTargetEra = TokyoEraController.ERA_2026;
        eraCtrl.syncedTransitionState = TokyoEraController.STATE_IDLE;
        eraCtrl.syncedSequenceId = 0;
        UdonSharpEditorUtility.CopyProxyToUdon(eraCtrl);

        // 确保默认进入 2026
        era2026Go.SetActive(true);
        era2126Go.SetActive(false);
        RenderSettings.skybox = sky2026;

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.Refresh();

        Debug.Log("[WP06B2] Incremental scene assembly completed & saved: " + ScenePath);
    }

    // ---- 静态审计 + 幂等性验证 + 设施与合影机位截图 ----
    public static void AuditIdempotencyAndCapture()
    {
        Directory.CreateDirectory(LogDir);
        Directory.CreateDirectory(ShotDir);

        // 1. 第一次装配后快照统计
        AssembleWP06B2();
        var snap1 = CollectSceneAuditSnapshot();

        // 2. 第二次重复装配，验证幂等性（不得产生重复座椅/控制器/材质/碰撞体/UdonBehaviour）
        AssembleWP06B2();
        var snap2 = CollectSceneAuditSnapshot();

        bool idempotent =
            snap1.totalGameObjects == snap2.totalGameObjects &&
            snap1.udonBehaviourCount == snap2.udonBehaviourCount &&
            snap1.vrcStationCount == snap2.vrcStationCount &&
            snap1.colliderCountTotal == snap2.colliderCountTotal &&
            snap1.materialAssetCount == snap2.materialAssetCount;

        // 3. 采集设施特写 + 摄影合影机位截图
        CaptureWP06B2Screenshots();

        var report = new
        {
            generatedAt = DateTime.Now.ToString("o"),
            idempotentOnRerun = idempotent,
            run1 = snap1,
            run2 = snap2
        };
        File.WriteAllText(Path.Combine(LogDir, "wp06b2-static-audit.json"),
            JsonConvert.SerializeObject(report, Formatting.Indented), Encoding.UTF8);
        Debug.Log($"[WP06B2] Static Audit complete: idempotent={idempotent}, udon={snap2.udonBehaviourCount}, " +
                  $"stations={snap2.vrcStationCount}, colliders={snap2.colliderCountTotal}, " +
                  $"unsupportedMonos={snap2.unsupportedCustomMonoBehaviours.Length}, nullCriticalRefs={snap2.nullCriticalRefs.Length}");

        if (!idempotent || snap2.unsupportedCustomMonoBehaviours.Length > 0 || snap2.nullCriticalRefs.Length > 0)
        {
            throw new InvalidOperationException("WP06B2 Static Audit FAILED! Check wp06b2-static-audit.json.");
        }
    }

    public static void BuildWP06B2Vrcw()
    {
        WP06BBuildGate.RunBuildForScene(ScenePath, Path.Combine(LogDir, "build-wp06b2-world.log"), false);
    }

    // ==================== 内部构建辅助 ====================

    static BoxCollider[] RebuildHeightAccurateObstacles(GameObject eraRoot, string childName, string manifestPath, string prefix)
    {
        var colRoot = RecreateManagedChild(eraRoot, childName);
        if (!File.Exists(manifestPath)) return Array.Empty<BoxCollider>();
        var root = JObject.Parse(File.ReadAllText(manifestPath, Encoding.UTF8));
        var obs = root["obstacles"] as JArray;
        if (obs == null) return Array.Empty<BoxCollider>();

        var result = new List<BoxCollider>();
        int idx = 0;
        foreach (JObject o in obs)
        {
            float gx = o.Value<float>("x");
            float gz = o.Value<float>("z");
            float w = o.Value<float>("w");
            float d = o.Value<float>("d");

            // 按 WP-05 / 上游 station.ts 真实结构尺寸匹配高度（取代统一 3.0m）
            string cat;
            float height;
            if (d > 3.0f) { cat = "StairStruct"; height = 3.20f; }
            else if (Mathf.Abs(w - 0.355f) < 0.05f && Mathf.Abs(d - 0.360f) < 0.05f) { cat = "Column"; height = 4.20f; }
            else if (Mathf.Abs(w - 0.464f) < 0.05f) { cat = "Vending"; height = 1.90f; }
            else if (Mathf.Abs(w - 0.640f) < 0.05f) { cat = "Bench"; height = 0.88f; }
            else if (Mathf.Abs(w - 0.275f) < 0.05f && d > 0.70f) { cat = "AdDisplay"; height = 2.35f; }
            else if (Mathf.Abs(w - 0.288f) < 0.05f && d < 0.50f) { cat = "RecycleBin"; height = 0.95f; }
            else { cat = "Obstacle"; height = 2.00f; }

            var go = new GameObject($"{prefix}_{idx:D2}_{cat}");
            go.transform.SetParent(colRoot.transform, false);
            go.transform.position = new Vector3(-gx, height * 0.5f, gz);
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(Mathf.Max(0.15f, w), height, Mathf.Max(0.15f, d));
            result.Add(box);
            idx++;
        }
        return result.ToArray();
    }

    static StationSeatController CreateBenchSeat(Transform parent, string name, int era, Vector3 seatPos, Vector3 exitPos, float facingYawDeg)
    {
        var seatGo = new GameObject(name);
        seatGo.transform.SetParent(parent, false);
        seatGo.transform.position = seatPos;
        seatGo.transform.rotation = Quaternion.Euler(0f, facingYawDeg, 0f);

        // 交互触发碰撞盒（覆盖单人座面，isTrigger=true 不阻碍邻近行走）
        var triggerCol = seatGo.AddComponent<BoxCollider>();
        triggerCol.isTrigger = true;
        triggerCol.center = new Vector3(0f, 0.12f, 0f);
        triggerCol.size = new Vector3(0.46f, 0.35f, 0.48f);

        var enterTf = new GameObject("SeatEnterPoint").transform;
        enterTf.SetParent(seatGo.transform, false);
        enterTf.localPosition = Vector3.zero;
        enterTf.localRotation = Quaternion.identity;

        var exitTf = new GameObject("SeatExitPoint").transform;
        exitTf.SetParent(seatGo.transform, false);
        exitTf.position = exitPos;
        exitTf.rotation = Quaternion.Euler(0f, facingYawDeg, 0f);

        var station = seatGo.AddComponent<VRC.SDK3.Components.VRCStation>();
        station.PlayerMobility = VRC.SDKBase.VRCStation.Mobility.Immobilize;
        station.seated = true;
        station.disableStationExit = false;
        station.canUseStationFromStation = false;
        station.stationEnterPlayerLocation = enterTf;
        station.stationExitPlayerLocation = exitTf;

        var ctrl = seatGo.AddUdonSharpComponent<StationSeatController>();
        ctrl.vrcStation = station;
        ctrl.seatEra = era;
        ctrl.InteractionText = era == 2026 ? "座る / 就座 (2026)" : "座る / 就座 (2126)";
        UdonSharpEditorUtility.CopyProxyToUdon(ctrl);
        return ctrl;
    }

    static StationTerminalController BuildJapaneseStationTerminal(
        GameObject sharedInteractionGo,
        TokyoEraController eraCtrl,
        LocalSettingsController localSettings,
        out GameObject guideBoardGo,
        out GameObject[] extraHintGos)
    {
        var root = RecreateManagedChild(sharedInteractionGo, "StationInfoTerminal");
        // 位于出生点 (-2.36, 10.26) 前方开阔处，+Z 正面朝向出生点与站台通道
        root.transform.position = new Vector3(-1.55f, 0f, 8.20f);
        root.transform.rotation = Quaternion.Euler(0f, -18f, 0f);

        var darkMetal = GetOrCreatePbrMat("JR_TerminalFrame", new Color(0.16f, 0.18f, 0.20f), 0.72f, 0.55f);
        var lightTrim = GetOrCreatePbrMat("JR_TerminalTrim", new Color(0.72f, 0.75f, 0.78f), 0.65f, 0.65f);
        var jrGreen = GetOrCreatePbrMat("JR_GreenStripe", new Color(0.14f, 0.46f, 0.28f), 0.10f, 0.45f);
        var glassScreen = GetOrCreatePbrMat("JR_ScreenGlass", new Color(0.08f, 0.10f, 0.12f), 0.10f, 0.85f);
        var btn2026Mat = GetOrCreatePbrMat("JR_Btn2026", new Color(0.16f, 0.48f, 0.30f), 0.15f, 0.40f);
        var btn2126Mat = GetOrCreatePbrMat("JR_Btn2126", new Color(0.28f, 0.40f, 0.34f), 0.15f, 0.38f);
        var btnUtilMat = GetOrCreatePbrMat("JR_BtnUtil", new Color(0.26f, 0.30f, 0.34f), 0.25f, 0.45f);
        var lampOn2026 = GetOrCreateEmissiveMat("JR_LampOn2026", new Color(0.20f, 0.78f, 0.42f), 1.3f);
        var lampOn2126 = GetOrCreateEmissiveMat("JR_LampOn2126", new Color(0.78f, 0.58f, 0.24f), 1.2f);
        var lampOff = GetOrCreatePbrMat("JR_LampOff", new Color(0.18f, 0.20f, 0.20f), 0.1f, 0.3f);

        // 机身底座、双立柱、上机箱（真实日式站台信息终端比例：宽 0.92m × 高 1.82m × 厚 0.24m）
        CreateBoxMesh(root.transform, "BasePlinth", new Vector3(0f, 0.04f, 0f), new Vector3(0.96f, 0.08f, 0.42f), darkMetal, true);
        CreateBoxMesh(root.transform, "LeftLeg", new Vector3(-0.38f, 0.55f, 0f), new Vector3(0.09f, 0.98f, 0.16f), darkMetal, false);
        CreateBoxMesh(root.transform, "RightLeg", new Vector3(0.38f, 0.55f, 0f), new Vector3(0.09f, 0.98f, 0.16f), darkMetal, false);
        CreateBoxMesh(root.transform, "MainCabinet", new Vector3(0f, 1.34f, 0f), new Vector3(0.92f, 0.96f, 0.20f), darkMetal, true);
        CreateBoxMesh(root.transform, "TopTrimBar", new Vector3(0f, 1.83f, 0f), new Vector3(0.94f, 0.04f, 0.22f), lightTrim, false);
        CreateBoxMesh(root.transform, "JRAccentStrip", new Vector3(0f, 1.78f, 0.105f), new Vector3(0.90f, 0.035f, 0.015f), jrGreen, false);
        CreateBoxMesh(root.transform, "ScreenBezel", new Vector3(0f, 1.44f, 0.098f), new Vector3(0.84f, 0.46f, 0.015f), glassScreen, false);

        // 时代状态指示灯（克制柔和，非廉价霓虹）
        var lamp2026 = CreateBoxMesh(root.transform, "Lamp_2026", new Vector3(-0.34f, 1.72f, 0.105f), new Vector3(0.14f, 0.025f, 0.015f), lampOn2026, false);
        var lamp2126 = CreateBoxMesh(root.transform, "Lamp_2126", new Vector3(-0.16f, 1.72f, 0.105f), new Vector3(0.14f, 0.025f, 0.015f), lampOff, false);

        // 日中双语主信息铭牌贴图面板
        var plaqueTex = AssetDatabase.LoadAssetAtPath<Texture2D>(UiTexDir + "/StationTerminalPlaque.png");
        var plaqueMat = GetOrCreateUnlitTexMat("JR_TerminalPlaqueMat", plaqueTex);
        var plaqueQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        plaqueQuad.name = "BilingualLegendPlaque";
        UnityEngine.Object.DestroyImmediate(plaqueQuad.GetComponent<Collider>());
        plaqueQuad.transform.SetParent(root.transform, false);
        plaqueQuad.transform.localPosition = new Vector3(0f, 1.44f, 0.112f);
        plaqueQuad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        plaqueQuad.transform.localScale = new Vector3(0.80f, 0.40f, 1f);
        plaqueQuad.GetComponent<MeshRenderer>().sharedMaterial = plaqueMat;

        // 动态状态 WorldSpace Canvas（显示 ERA / SYNC # / COOLDOWN / LOCAL 状态）
        var canvasGo = new GameObject("StatusCanvas");
        canvasGo.transform.SetParent(root.transform, false);
        canvasGo.transform.localPosition = new Vector3(0f, 1.15f, 0.112f);
        canvasGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        canvasGo.transform.localScale = new Vector3(0.001f, 0.001f, 0.001f);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var rt = canvasGo.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(820f, 140f);

        var bgImg = new GameObject("StatusBg").AddComponent<Image>();
        bgImg.transform.SetParent(canvasGo.transform, false);
        bgImg.color = new Color(0.07f, 0.09f, 0.11f, 0.96f);
        bgImg.rectTransform.anchorMin = Vector2.zero;
        bgImg.rectTransform.anchorMax = Vector2.one;
        bgImg.rectTransform.offsetMin = Vector2.zero;
        bgImg.rectTransform.offsetMax = Vector2.zero;

        var eraTxt = CreateUiText(canvasGo.transform, "EraStatusText", new Vector2(0f, 38f), new Vector2(790f, 38f), 26, new Color(0.95f, 0.97f, 0.98f), "ERA: 2026 [MODERN]");
        var syncTxt = CreateUiText(canvasGo.transform, "SyncStatusText", new Vector2(0f, 0f), new Vector2(790f, 32f), 20, new Color(0.70f, 0.85f, 0.78f), "SYNC #0 | READY | STORY 14.65s: WP-07A");
        var localTxt = CreateUiText(canvasGo.transform, "LocalStatusText", new Vector2(0f, -36f), new Vector2(790f, 30f), 18, new Color(0.76f, 0.80f, 0.86f), "LOCAL | PHOTO:OFF | GUIDE:ON | COMFORT:STD");

        // 物理按键栏（7 个按钮：2026 / 2126 / 回出生点 / 摄影模式 / 说明开关 / 舒适度 / 语言）
        CreateTerminalButton(root.transform, "Btn_Era2026", new Vector3(-0.30f, 0.99f, 0.115f), new Vector3(0.24f, 0.085f, 0.03f), btn2026Mat, 0, "2026年へ切替 / 切换至 2026", eraCtrl, localSettings);
        CreateTerminalButton(root.transform, "Btn_Era2126", new Vector3( 0.00f, 0.99f, 0.115f), new Vector3(0.24f, 0.085f, 0.03f), btn2126Mat, 1, "2126年へ切替 / 切换至 2126", eraCtrl, localSettings);
        CreateTerminalButton(root.transform, "Btn_Respawn", new Vector3( 0.30f, 0.99f, 0.115f), new Vector3(0.24f, 0.085f, 0.03f), btnUtilMat, 2, "初期地点へ戻る / 返回出生点", eraCtrl, localSettings);

        CreateTerminalButton(root.transform, "Btn_PhotoMode", new Vector3(-0.31f, 0.89f, 0.115f), new Vector3(0.18f, 0.07f, 0.03f), btnUtilMat, 3, "写真モード / 摄影模式 (本地)", eraCtrl, localSettings);
        CreateTerminalButton(root.transform, "Btn_GuideToggle", new Vector3(-0.10f, 0.89f, 0.115f), new Vector3(0.18f, 0.07f, 0.03f), btnUtilMat, 4, "操作ガイド / 开关说明 (本地)", eraCtrl, localSettings);
        CreateTerminalButton(root.transform, "Btn_Comfort", new Vector3( 0.10f, 0.89f, 0.115f), new Vector3(0.18f, 0.07f, 0.03f), btnUtilMat, 5, "快適設定 / 舒适度偏好 (本地)", eraCtrl, localSettings);
        CreateTerminalButton(root.transform, "Btn_Language", new Vector3( 0.31f, 0.89f, 0.115f), new Vector3(0.18f, 0.07f, 0.03f), btnUtilMat, 6, "言語切替 / Language (本地)", eraCtrl, localSettings);

        // 本地可隐藏操作说明侧板（进入摄影模式后隐藏，不影响其他玩家）
        guideBoardGo = new GameObject("LocalGuideSideBoard");
        guideBoardGo.transform.SetParent(root.transform, false);
        guideBoardGo.transform.localPosition = new Vector3(0.92f, 1.32f, 0.04f);
        guideBoardGo.transform.localRotation = Quaternion.Euler(0f, -14f, 0f);
        CreateBoxMesh(guideBoardGo.transform, "GuideBacking", Vector3.zero, new Vector3(0.84f, 0.39f, 0.02f), darkMetal, false);
        var guideTex = AssetDatabase.LoadAssetAtPath<Texture2D>(UiTexDir + "/StationGuideBoard.png");
        var guideMat = GetOrCreateUnlitTexMat("JR_GuideBoardMat", guideTex);
        var guideQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        guideQuad.name = "GuideTextSurface";
        UnityEngine.Object.DestroyImmediate(guideQuad.GetComponent<Collider>());
        guideQuad.transform.SetParent(guideBoardGo.transform, false);
        guideQuad.transform.localPosition = new Vector3(0f, 0f, 0.014f);
        guideQuad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        guideQuad.transform.localScale = new Vector3(0.80f, 0.35f, 1f);
        guideQuad.GetComponent<MeshRenderer>().sharedMaterial = guideMat;

        extraHintGos = new[] { canvasGo };

        var termCtrl = root.AddUdonSharpComponent<StationTerminalController>();
        termCtrl.eraController = eraCtrl;
        termCtrl.localSettings = localSettings;
        termCtrl.statusEraText = eraTxt;
        termCtrl.statusSyncText = syncTxt;
        termCtrl.statusLocalText = localTxt;
        termCtrl.lamp2026Renderer = lamp2026.GetComponent<MeshRenderer>();
        termCtrl.lamp2126Renderer = lamp2126.GetComponent<MeshRenderer>();
        termCtrl.lampOn2026Mat = lampOn2026;
        termCtrl.lampOn2126Mat = lampOn2126;
        termCtrl.lampOffMat = lampOff;
        UdonSharpEditorUtility.CopyProxyToUdon(termCtrl);
        return termCtrl;
    }

    static void CreateTerminalButton(
        Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat,
        int actionId, string interactText, TokyoEraController eraCtrl, LocalSettingsController localSettings)
    {
        var go = CreateBoxMesh(parent, name, localPos, scale, mat, true);
        var btn = go.AddUdonSharpComponent<TerminalActionButton>();
        btn.actionId = actionId;
        btn.eraController = eraCtrl;
        btn.localSettings = localSettings;
        btn.InteractionText = interactText;
        UdonSharpEditorUtility.CopyProxyToUdon(btn);
    }

    static VendingMachineController BuildVendingMachine2026(GameObject era2026Go)
    {
        // 挂载在真实 2026 自动售货机位置 Unity=(-0.28, 0, 4.55) 朝向 -X（出生点一侧）
        var root = RecreateManagedChild(era2026Go, "VendingInteractive_2026");
        root.transform.position = new Vector3(-0.28f, 0f, 4.55f);

        var btnTeaMat = GetOrCreatePbrMat("Vend_BtnTea", new Color(0.20f, 0.52f, 0.26f), 0.1f, 0.45f);
        var btnCoffeeMat = GetOrCreatePbrMat("Vend_BtnCoffee", new Color(0.24f, 0.16f, 0.12f), 0.15f, 0.50f);
        var btnCiderMat = GetOrCreatePbrMat("Vend_BtnCider", new Color(0.20f, 0.56f, 0.78f), 0.1f, 0.55f);
        var lampReady = GetOrCreateEmissiveMat("Vend_LampReady", new Color(0.25f, 0.80f, 0.45f), 1.2f);
        var lampBusy = GetOrCreateEmissiveMat("Vend_LampBusy", new Color(0.90f, 0.55f, 0.15f), 1.4f);

        var canMatTea = GetOrCreatePbrMat("DrinkCan_GreenTea", new Color(0.22f, 0.56f, 0.28f), 0.65f, 0.70f);
        var canMatCoffee = GetOrCreatePbrMat("DrinkCan_Coffee", new Color(0.22f, 0.15f, 0.11f), 0.70f, 0.65f);
        var canMatCider = GetOrCreatePbrMat("DrinkCan_Cider", new Color(0.25f, 0.62f, 0.85f), 0.70f, 0.75f);

        // 售货机正面按键条与状态屏（贴合原版售货机前表面 x = -0.49 偏移，位于 IC 读卡器左侧不遮挡商品窗）
        var vendTex = AssetDatabase.LoadAssetAtPath<Texture2D>(UiTexDir + "/VendingSignage2026.png");
        var vendPlaqueMat = GetOrCreateUnlitTexMat("Vend_Signage2026Mat", vendTex);
        var signageQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        signageQuad.name = "VendingLabelStrip";
        UnityEngine.Object.DestroyImmediate(signageQuad.GetComponent<Collider>());
        signageQuad.transform.SetParent(root.transform, false);
        signageQuad.transform.localPosition = new Vector3(-0.485f, 0.93f, 0.20f);
        signageQuad.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        signageQuad.transform.localScale = new Vector3(0.42f, 0.14f, 1f);
        signageQuad.GetComponent<MeshRenderer>().sharedMaterial = vendPlaqueMat;

        var lamp = CreateBoxMesh(root.transform, "DispenseLamp", new Vector3(-0.485f, 0.83f, 0.39f), new Vector3(0.02f, 0.028f, 0.05f), lampReady, false);

        // 状态显示小屏
        var canvasGo = new GameObject("VendingStatusCanvas");
        canvasGo.transform.SetParent(root.transform, false);
        canvasGo.transform.localPosition = new Vector3(-0.488f, 0.83f, 0.16f);
        canvasGo.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        canvasGo.transform.localScale = new Vector3(0.00075f, 0.00075f, 0.00075f);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasGo.GetComponent<RectTransform>().sizeDelta = new Vector2(460f, 56f);
        var bg = new GameObject("Bg").AddComponent<Image>();
        bg.transform.SetParent(canvasGo.transform, false);
        bg.color = new Color(0.06f, 0.08f, 0.10f, 0.94f);
        bg.rectTransform.anchorMin = Vector2.zero;
        bg.rectTransform.anchorMax = Vector2.one;
        bg.rectTransform.offsetMin = Vector2.zero;
        bg.rectTransform.offsetMax = Vector2.zero;
        var statusText = CreateUiText(canvasGo.transform, "VendingStatusText", Vector2.zero, new Vector2(440f, 44f), 20, new Color(0.85f, 0.96f, 0.88f), "VENDING 2026 | READY");

        // 出货点（位于取货口前方安全位置）
        var dispensePt = new GameObject("DispensePoint").transform;
        dispensePt.SetParent(root.transform, false);
        dispensePt.localPosition = new Vector3(-0.62f, 0.48f, 0.16f);
        dispensePt.localRotation = Quaternion.Euler(0f, -90f, 0f);

        // 有限对象池（固定 4 罐可拾取饮料样板，绝不无限生成）
        var poolRoot = new GameObject("DrinkObjectPool");
        poolRoot.transform.SetParent(root.transform, false);
        var poolComp = poolRoot.AddComponent<VRCObjectPool>();
        var vendCtrl = root.AddUdonSharpComponent<VendingMachineController>();

        const int poolSize = 4;
        var poolObjs = new GameObject[poolSize];
        var drinkItems = new VendingDrinkItem[poolSize];
        for (int i = 0; i < poolSize; i++)
        {
            var can = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            can.name = $"DrinkCan_{i:D2}";
            can.transform.SetParent(poolRoot.transform, false);
            can.transform.localPosition = new Vector3(-0.62f, 0.48f, 0.16f);
            can.transform.localScale = new Vector3(0.066f, 0.062f, 0.066f); // 标准 350ml 易拉罐尺寸 (66mm x 124mm)
            can.GetComponent<MeshRenderer>().sharedMaterial = canMatTea;

            var rb = can.AddComponent<Rigidbody>();
            rb.mass = 0.35f;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            var pickup = can.AddComponent<VRCPickup>();
            pickup.InteractionText = "手に取る / 拾取饮料";
            pickup.UseText = "飲む / 饮用";
            pickup.AutoHold = VRC_Pickup.AutoHoldMode.No;

            can.AddComponent<VRCObjectSync>();

            var item = can.AddUdonSharpComponent<VendingDrinkItem>();
            item.ownerVending = vendCtrl;
            item.pickup = pickup;
            item.bodyRenderer = can.GetComponent<MeshRenderer>();
            item.drinkTypeMaterials = new[] { canMatTea, canMatCoffee, canMatCider };
            item.poolSlotIndex = i;
            item.recycleHeightY = -3.5f;
            UdonSharpEditorUtility.CopyProxyToUdon(item);

            can.SetActive(false); // 池对象初始未激活
            poolObjs[i] = can;
            drinkItems[i] = item;
        }
        poolComp.Pool = poolObjs;

        // 3 个饮料按键（齐平于原版售货机前表面 x = -0.49）
        CreateVendingButton(root.transform, "Btn_Drink_GreenTea", new Vector3(-0.492f, 0.74f,  0.34f), btnTeaMat, 0, "緑茶 / 绿茶", vendCtrl);
        CreateVendingButton(root.transform, "Btn_Drink_Coffee",   new Vector3(-0.492f, 0.74f,  0.19f), btnCoffeeMat, 1, "珈琲 BLACK / 黑咖啡", vendCtrl);
        CreateVendingButton(root.transform, "Btn_Drink_Cider",    new Vector3(-0.492f, 0.74f,  0.04f), btnCiderMat, 2, "サイダー / 汽水", vendCtrl);

        vendCtrl.drinkPool = poolComp;
        vendCtrl.dispensePoint = dispensePt;
        vendCtrl.pooledDrinks = drinkItems;
        vendCtrl.statusDisplayText = statusText;
        vendCtrl.dispenseLampRenderer = lamp.GetComponent<MeshRenderer>();
        vendCtrl.lampReadyMat = lampReady;
        vendCtrl.lampBusyMat = lampBusy;
        vendCtrl.dispenseCooldownSeconds = 2.0f;
        UdonSharpEditorUtility.CopyProxyToUdon(vendCtrl);

        return vendCtrl;
    }

    static void CreateVendingButton(Transform parent, string name, Vector3 localPos, Material mat, int idx, string text, VendingMachineController ctrl)
    {
        var go = CreateBoxMesh(parent, name, localPos, new Vector3(0.03f, 0.06f, 0.13f), mat, true);
        var btn = go.AddUdonSharpComponent<VendingSelectButton>();
        btn.vendingController = ctrl;
        btn.drinkIndex = idx;
        btn.InteractionText = text;
        UdonSharpEditorUtility.CopyProxyToUdon(btn);
    }

    static void BuildBrokenVending2126(GameObject era2126Go)
    {
        var root = RecreateManagedChild(era2126Go, "BrokenVending_2126");
        root.transform.position = new Vector3(-0.28f, 0f, 4.55f);

        var interactZone = new GameObject("DamagedVendingTrigger");
        interactZone.transform.SetParent(root.transform, false);
        interactZone.transform.localPosition = new Vector3(-0.50f, 1.15f, 0f);
        var col = interactZone.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(0.14f, 0.60f, 0.65f);

        var canvasGo = new GameObject("BrokenFeedbackCanvas");
        canvasGo.transform.SetParent(root.transform, false);
        canvasGo.transform.localPosition = new Vector3(-0.52f, 1.48f, 0f);
        canvasGo.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        canvasGo.transform.localScale = new Vector3(0.0009f, 0.0009f, 0.0009f);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasGo.GetComponent<RectTransform>().sizeDelta = new Vector2(440f, 90f);

        var txt = CreateUiText(canvasGo.transform, "BrokenFeedbackText", Vector2.zero, new Vector2(420f, 80f), 22, new Color(0.92f, 0.72f, 0.45f), "OUT OF ORDER (2126)");
        txt.gameObject.SetActive(false);

        var broken = interactZone.AddUdonSharpComponent<BrokenVendingInteractable>();
        broken.feedbackText = txt;
        broken.InteractionText = "故障中・停電 / 售货机已损毁 (2126)";
        UdonSharpEditorUtility.CopyProxyToUdon(broken);
    }

    // ==================== 审计与截图 ====================

    class SceneAuditSnapshot
    {
        public int totalGameObjects;
        public int udonBehaviourCount;
        public int vrcStationCount;
        public int colliderCountTotal;
        public int colliderCountActive2026;
        public int materialAssetCount;
        public int vendingPoolCapacity;
        public string eraControllerSyncMode;
        public string localSettingsSyncMode;
        public string[] obstacleHeightSummary;
        public string[] unsupportedCustomMonoBehaviours;
        public string[] nullCriticalRefs;
    }

    static SceneAuditSnapshot CollectSceneAuditSnapshot()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var allTransforms = UnityEngine.Object.FindObjectsOfType<Transform>(true);
        var udonBehavs = UnityEngine.Object.FindObjectsOfType<UdonBehaviour>(true);
        var stations = UnityEngine.Object.FindObjectsOfType<VRC.SDK3.Components.VRCStation>(true);
        var allCols = UnityEngine.Object.FindObjectsOfType<Collider>(true);
        var activeCols = UnityEngine.Object.FindObjectsOfType<Collider>(false);
        var pools = UnityEngine.Object.FindObjectsOfType<VRCObjectPool>(true);

        var nullRefs = new List<string>();
        var eraCtrl = UnityEngine.Object.FindObjectsOfType<TokyoEraController>(true).FirstOrDefault();
        var localCtrl = UnityEngine.Object.FindObjectsOfType<LocalSettingsController>(true).FirstOrDefault();
        var vendCtrl = UnityEngine.Object.FindObjectsOfType<VendingMachineController>(true).FirstOrDefault();
        var termCtrl = UnityEngine.Object.FindObjectsOfType<StationTerminalController>(true).FirstOrDefault();

        if (eraCtrl == null) nullRefs.Add("TokyoEraController missing");
        else
        {
            if (eraCtrl.era2026Root == null) nullRefs.Add("eraCtrl.era2026Root");
            if (eraCtrl.era2126Root == null) nullRefs.Add("eraCtrl.era2126Root");
            if (eraCtrl.spawnRecovery == null) nullRefs.Add("eraCtrl.spawnRecovery");
            if (eraCtrl.seats2026 == null || eraCtrl.seats2026.Length < 4) nullRefs.Add("eraCtrl.seats2026 < 4");
            if (eraCtrl.seats2126 == null || eraCtrl.seats2126.Length < 2) nullRefs.Add("eraCtrl.seats2126 < 2");
            if (eraCtrl.vendingMachine2026 == null) nullRefs.Add("eraCtrl.vendingMachine2026");
            if (eraCtrl.terminalController == null) nullRefs.Add("eraCtrl.terminalController");
            if (eraCtrl.cinematicController == null) nullRefs.Add("eraCtrl.cinematicController");
        }
        if (localCtrl == null) nullRefs.Add("LocalSettingsController missing");
        if (vendCtrl == null || vendCtrl.drinkPool == null) nullRefs.Add("VendingMachineController/drinkPool missing");
        if (termCtrl == null || termCtrl.statusEraText == null) nullRefs.Add("StationTerminalController/statusEraText missing");

        foreach (var st in stations)
        {
            if (st.stationEnterPlayerLocation == null || st.stationExitPlayerLocation == null)
                nullRefs.Add("VRCStation missing Enter/Exit: " + st.name);
        }

        // 核对障碍物高度分布（确认不再统一为 3.0m）
        var obsHeights = allCols
            .OfType<BoxCollider>()
            .Where(c => c.name.StartsWith("Obs2026_"))
            .GroupBy(c => Math.Round(c.size.y, 2))
            .OrderBy(g => g.Key)
            .Select(g => $"{g.Key:F2}m x {g.Count()}")
            .ToArray();

        var unsupported = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true)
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

        int matCount = Directory.GetFiles(Path.GetFullPath(MatDir), "*.mat", SearchOption.AllDirectories).Length;

        return new SceneAuditSnapshot
        {
            totalGameObjects = allTransforms.Length,
            udonBehaviourCount = udonBehavs.Length,
            vrcStationCount = stations.Length,
            colliderCountTotal = allCols.Length,
            colliderCountActive2026 = activeCols.Length,
            materialAssetCount = matCount,
            vendingPoolCapacity = pools.FirstOrDefault()?.Pool?.Length ?? 0,
            eraControllerSyncMode = eraCtrl != null ? UdonSharpEditorUtility.GetBackingUdonBehaviour(eraCtrl)?.SyncMethod.ToString() : "null",
            localSettingsSyncMode = localCtrl != null ? UdonSharpEditorUtility.GetBackingUdonBehaviour(localCtrl)?.SyncMethod.ToString() : "null",
            obstacleHeightSummary = obsHeights,
            unsupportedCustomMonoBehaviours = unsupported,
            nullCriticalRefs = nullRefs.ToArray()
        };
    }

    static void CaptureWP06B2Screenshots()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var worldRoot = GameObject.Find("WorldRoot");
        var era2026 = worldRoot.transform.Find("Era2026").gameObject;
        var era2126 = worldRoot.transform.Find("Era2126").gameObject;
        var sun = GameObject.Find("DirectionalLight_Sun")?.GetComponent<Light>();
        var sky2026 = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/TokyoSky2026.mat");
        var sky2126 = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/TokyoSky2126.mat");

        var camGo = new GameObject("__WP06B2_CaptureCam");
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.08f;
        cam.farClipPlane = 1200f;
        cam.allowHDR = true;
        cam.allowMSAA = true;

        try
        {
            // ---- 2026 设施与自然合影机位 ----
            era2026.SetActive(true);
            era2126.SetActive(false);
            if (sun != null) { sun.color = new Color(1.0f, 0.85f, 0.70f); sun.intensity = 1.25f; sun.transform.rotation = Quaternion.Euler(26f, -38f, 0f); }
            if (sky2026 != null) RenderSettings.skybox = sky2026;

            // 1. 日式车站信息终端特写（看清主屏与侧边操作说明板）
            RenderShot(cam, new Vector3(-2.35f, 1.44f, 10.15f), new Vector3(-1.35f, 1.24f, 8.20f), 55f, Path.Combine(ShotDir, "terminal-kiosk-2026.png"));
            // 2. 2026 自动售货机特写（含原版商品窗与齐平交互按键条）
            RenderShot(cam, new Vector3(-2.15f, 1.12f, 4.95f), new Vector3(-0.55f, 0.96f, 4.65f), 52f, Path.Combine(ShotDir, "vending-machine-2026.png"));
            // 3. 2026 候车座椅特写
            RenderShot(cam, new Vector3(-2.45f, 1.35f, -1.60f), new Vector3(-0.10f, 0.55f, -4.00f), 50f, Path.Combine(ShotDir, "benches-seats-2026.png"));
            // 4. 2026 自然合影机位 A（高圆寺站牌 + 黄昏站台纵深）
            RenderShot(cam, new Vector3(-2.36f, 1.56f, 10.26f), new Vector3(-0.80f, 1.70f, 1.00f), 55f, Path.Combine(ShotDir, "photo-spot-2026-A.png"));
            // 5. 2026 自然合影机位 B（站台长轴 + 雨棚与轨道夕阳）
            RenderShot(cam, new Vector3(-1.80f, 1.55f, 24.00f), new Vector3(0.00f, 1.65f, 10.00f), 52f, Path.Combine(ShotDir, "photo-spot-2026-B.png"));

            // ---- 2126 设施与自然合影机位 ----
            era2026.SetActive(false);
            era2126.SetActive(true);
            if (sun != null) { sun.color = new Color(0.76f, 0.84f, 0.80f); sun.intensity = 0.95f; sun.transform.rotation = Quaternion.Euler(34f, -22f, 0f); }
            if (sky2126 != null) RenderSettings.skybox = sky2126;

            // 6. 2126 损毁售货机与藤蔓
            RenderShot(cam, new Vector3(-2.05f, 1.28f, 4.95f), new Vector3(-0.35f, 1.10f, 4.45f), 50f, Path.Combine(ShotDir, "vending-damaged-2126.png"));
            // 7. 2126 自然合影机位 A（歪斜站牌 + 废弃车厢 + 植被站台）
            RenderShot(cam, new Vector3(-2.36f, 1.56f, 10.26f), new Vector3(-0.80f, 1.70f, 1.00f), 55f, Path.Combine(ShotDir, "photo-spot-2126-A.png"));
            // 8. 2126 自然合影机位 B（北侧林荫雨棚 + 候车座椅）
            RenderShot(cam, new Vector3(-1.85f, 1.55f, 24.50f), new Vector3(0.10f, 1.40f, 16.00f), 52f, Path.Combine(ShotDir, "photo-spot-2126-B.png"));

            // 恢复 2026 默认
            era2026.SetActive(true);
            era2126.SetActive(false);
            if (sun != null) { sun.color = new Color(1.0f, 0.85f, 0.70f); sun.intensity = 1.25f; sun.transform.rotation = Quaternion.Euler(26f, -38f, 0f); }
            if (sky2026 != null) RenderSettings.skybox = sky2026;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(camGo);
        }
    }

    static void RenderShot(Camera cam, Vector3 pos, Vector3 target, float fov, string outPng)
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

    // ==================== 通用工具 ====================

    static T GetOrAddUdon<T>(GameObject go) where T : UdonSharpBehaviour
    {
        var existing = go.GetUdonSharpComponent<T>();
        return existing != null ? existing : go.AddUdonSharpComponent<T>();
    }

    static GameObject FindOrCreateChild(GameObject parent, string name)
    {
        var tf = parent.transform.Find(name);
        if (tf != null) return tf.gameObject;
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        return go;
    }

    static GameObject RecreateManagedChild(GameObject parent, string name)
    {
        var existing = parent.transform.Find(name);
        if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        return go;
    }

    static GameObject CreateBoxMesh(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        if (!keepCollider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static Text CreateUiText(Transform parent, string name, Vector2 anchoredPos, Vector2 size, int fontSize, Color color, string initialText)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var txt = go.AddComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = fontSize;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = color;
        txt.text = initialText;
        var r = txt.rectTransform;
        r.anchoredPosition = anchoredPos;
        r.sizeDelta = size;
        return txt;
    }

    static Material GetOrCreatePbrMat(string name, Color color, float metallic, float smoothness)
    {
        var p = MatDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (mat == null) { mat = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(mat, p); }
        mat.color = color;
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Glossiness", smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material GetOrCreateEmissiveMat(string name, Color emissiveColor, float intensity)
    {
        var p = MatDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (mat == null) { mat = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(mat, p); }
        mat.color = emissiveColor * 0.4f;
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", emissiveColor * intensity);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material GetOrCreateUnlitTexMat(string name, Texture2D tex)
    {
        var p = MatDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (mat == null) { mat = new Material(Shader.Find("Unlit/Texture")); AssetDatabase.CreateAsset(mat, p); }
        mat.mainTexture = tex;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material GetOrCreateSkyboxMat(string name, float sunSize, float atmo, Color skyTint, Color ground, float exp)
    {
        var p = MatDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (mat == null) { mat = new Material(Shader.Find("Skybox/Procedural")); AssetDatabase.CreateAsset(mat, p); }
        mat.SetFloat("_SunSize", sunSize);
        mat.SetFloat("_SunSizeConvergence", 6f);
        mat.SetFloat("_AtmosphereThickness", atmo);
        mat.SetColor("_SkyTint", skyTint);
        mat.SetColor("_GroundColor", ground);
        mat.SetFloat("_Exposure", exp);
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
