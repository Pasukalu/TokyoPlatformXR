// WP-06P 增量场景装配、统一物品/生活化设施构建、WP-06UI 遗留修复联调、幂等审计与实拍截图脚本。
// 严格遵循：
// 1. 不重新导入车站网格、不重新转换 GLB、不重设计既有菜单。
// 2. 连续执行两次 100% 幂等，不产生重复 UI / UdonBehaviour / 材质 / 道具 / 设施。
// 3. 所有截图严格区分 Editor 预览与运行时性能采样（绝不写入伪造的 90 FPS 数值）。
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.Udon;
using TokyoPlatform.Udon;

public static class WP06PSceneAssembler
{
    const string RootDir = "Assets/TokyoPlatform";
    const string ScenePath = RootDir + "/Scenes/TokyoPlatformXR.unity";
    const string MatDir = RootDir + "/Materials";
    const string ItemMeshDir = RootDir + "/Meshes/Items";
    const string ItemTexDir = RootDir + "/Textures/Items";
    const string AudioDir = RootDir + "/Audio";
    const string LogDir = @"E:\TokyoPlatformXR\logs\WP-06P";
    const string ShotDir = @"E:\TokyoPlatformXR\logs\WP-06P\screenshots";

    static readonly string[] AllProjectUdonScripts =
    {
        RootDir + "/Scripts/MinimalInteractButton.cs",
        RootDir + "/Scripts/TokyoEraController.cs",
        RootDir + "/Scripts/EraSwitchInteractable.cs",
        RootDir + "/Scripts/SpawnRecoveryController.cs",
        RootDir + "/Scripts/CinematicTimelineStub.cs",
        RootDir + "/Scripts/LocalizationManager.cs",
        RootDir + "/Scripts/LocalAudioSettings.cs",
        RootDir + "/Scripts/PerformanceController.cs",
        RootDir + "/Scripts/LocalSettingsController.cs",
        RootDir + "/Scripts/StationTerminalController.cs",
        RootDir + "/Scripts/TerminalActionButton.cs",
        RootDir + "/Scripts/PersonalMenuController.cs",
        RootDir + "/Scripts/StationSeatController.cs",
        RootDir + "/Scripts/VendingMachineController.cs",
        RootDir + "/Scripts/VendingSelectButton.cs",
        RootDir + "/Scripts/VendingDrinkItem.cs",
        RootDir + "/Scripts/BrokenVendingInteractable.cs",
        RootDir + "/Scripts/StationInteractableItem.cs",
        RootDir + "/Scripts/StationRecycleBin.cs",
        RootDir + "/Scripts/StationCardReaderFacility.cs",
        RootDir + "/Scripts/StationItemRegistry.cs",
    };

    static readonly string[] ItemTextures =
    {
        "can_greentea.png", "can_coffee.png", "can_cider.png", "bottle_water.png",
        "ticket_front.png", "ticket_back.png", "ic_card_front.png", "ic_card_back.png",
        "newspaper_2026.png", "old_photo_front.png", "old_photo_back.png",
        "vending_signage_2026_v2.png", "ic_reader_panel.png"
    };

    public static void PrepareWP06PUdonAndAssets()
    {
        Directory.CreateDirectory(LogDir);
        Directory.CreateDirectory(Path.GetFullPath(ItemMeshDir));
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // 1. 导入 13 张原创物品与设施贴图（清晰、轻量、sRGB）
        foreach (var texName in ItemTextures)
        {
            var imp = AssetImporter.GetAtPath(ItemTexDir + "/" + texName) as TextureImporter;
            if (imp != null)
            {
                imp.sRGBTexture = true;
                imp.maxTextureSize = 1024;
                imp.textureCompression = TextureImporterCompression.CompressedHQ;
                imp.SaveAndReimport();
            }
        }

        // 2. 扩展跨语言 Windows / Proton Pan-CJK 系统字体回退链（不复制任何受版权保护系统字体文件）
        UpgradeCrossLocaleFontFallback();

        // 3. 生成持久化轻量级雕刻道具网格（易拉罐、矿泉水瓶、应急手电筒、柔光光锥）
        EnsureSculptedItemMeshes();

        // 4. 为所有项目 UdonSharp 脚本创建 .asset 并全量编译
        foreach (var scriptPath in AllProjectUdonScripts)
        {
            var assetPath = Path.ChangeExtension(scriptPath, ".asset");
            if (AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(assetPath) != null) continue;
            var ms = AssetDatabase.LoadAssetAtPath<MonoScript>(scriptPath);
            if (ms == null) throw new InvalidOperationException("Missing MonoScript: " + scriptPath);
            var prog = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
            prog.sourceCsScript = ms;
            AssetDatabase.CreateAsset(prog, assetPath);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        UdonSharp.Compiler.UdonSharpCompilerV1.CompileSync(new UdonSharp.Compiler.UdonSharpCompileOptions { IsEditorBuild = true });
        Debug.Log("[WP06P] All 21 UdonSharp program assets, sculpted meshes, textures & font fallback prepared and compiled.");
    }

    public static void AssembleWP06P()
    {
        Directory.CreateDirectory(LogDir);
        UdonSharp.Compiler.UdonSharpCompilerV1.CompileSync(new UdonSharp.Compiler.UdonSharpCompileOptions { IsEditorBuild = true });

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var worldRoot = GameObject.Find("WorldRoot");
        if (worldRoot == null) throw new InvalidOperationException("WorldRoot missing!");

        var worldCtrlGo = FindOrCreateChild(worldRoot, "WorldController");
        var spawnRecGo = FindOrCreateChild(worldRoot, "SpawnAndRecovery");
        var era2026Go = FindOrCreateChild(worldRoot, "Era2026");
        var era2126Go = FindOrCreateChild(worldRoot, "Era2126");
        var sharedGo = FindOrCreateChild(worldRoot, "SharedInteraction");
        var localSettingsGo = FindOrCreateChild(worldRoot, "LocalSettings");
        var audioGo = FindOrCreateChild(worldRoot, "AudioSystem");

        var eraCtrl = worldCtrlGo.GetComponentInChildren<TokyoEraController>(true);
        var recoveryCtrl = spawnRecGo.GetComponentInChildren<SpawnRecoveryController>(true);
        var audioCtrl = audioGo.GetComponentInChildren<LocalAudioSettings>(true);
        var locMgr = localSettingsGo.GetComponentInChildren<LocalizationManager>(true);
        var personalMenu = localSettingsGo.GetComponentInChildren<PersonalMenuController>(true);
        if (eraCtrl == null || recoveryCtrl == null || audioCtrl == null || locMgr == null || personalMenu == null)
            throw new InvalidOperationException("Missing core WP-06UI controllers! Run WP-06UI first.");

        // ---- 1. 修复 SpawnRecoveryController 备用安全位置与当前时代绑定 ----
        UpgradeSpawnRecoveryFallbacks(spawnRecGo, recoveryCtrl, eraCtrl);

        // ---- 2. 绑定 8 份 WP-06P 原创 CC0 音效至 LocalAudioSettings ----
        BindWP06PAudioClips(audioCtrl);

        // ---- 3. 升级 2026 自动售货机（新增第 4 款矿泉水瓶、雕刻网格与贴图、代次防过期池） ----
        var vendCtrl = UpgradeVendingMachineWP06P(era2026Go, audioCtrl);

        // ---- 4. 装配真实 2026 站台垃圾/回收箱（复用原版 RecycleBin (-0.258, 0, 5.57)） ----
        var recycleBin = BuildRecycleBin2026(era2026Go, vendCtrl, audioCtrl);
        vendCtrl.recycleBin = recycleBin;
        UdonSharpEditorUtility.CopyProxyToUdon(vendCtrl);

        // ---- 5. 装配 2026 站台交通卡/车票感应验票机（贴合原版 z=8.00 立柱侧面） ----
        var cardReader = BuildCardReaderFacility2026(era2026Go, audioCtrl, locMgr);

        // ---- 6. 在车站公共终端正面下方增设克制的 JR 不锈钢小件托盘 ----
        var trayTf = BuildTerminalItemTray(sharedGo);

        // ---- 7. 装配 5 件代表性独立道具（车票 / 交通卡 / 2026 报纸 / 2126 旧照 / 跨时代手电筒） ----
        var props2026Root = RecreateManagedChild(era2026Go, "Props_2026");
        var props2126Root = RecreateManagedChild(era2126Go, "Props_2126");
        var propsCrossRoot = RecreateManagedChild(sharedGo, "CrossEraProps");

        var ticketItem = BuildTicket2026(props2026Root.transform, trayTf, audioCtrl);
        var icCardItem = BuildIcCardCrossEra(propsCrossRoot.transform, trayTf, audioCtrl);
        var flashlightItem = BuildFlashlightCrossEra(propsCrossRoot.transform, trayTf, audioCtrl);
        var newspaperItem = BuildNewspaper2026(props2026Root.transform, audioCtrl);
        var oldPhotoItem = BuildOldPhoto2126(props2126Root.transform, trayTf, audioCtrl);

        // 联调读卡器与交通卡/车票引用
        cardReader.icCardItem = icCardItem;
        cardReader.ticketItem = ticketItem;
        UdonSharpEditorUtility.CopyProxyToUdon(cardReader);

        // ---- 8. 创建并绑定 StationItemRegistry，接入 TokyoEraController 与 PersonalMenuController ----
        var registry = GetOrAddUdon<StationItemRegistry>(sharedGo);
        registry.vending2026 = vendCtrl;
        registry.recycleBin2026 = recycleBin;
        registry.cardReader2026 = cardReader;
        registry.standaloneItems = new[] { ticketItem, icCardItem, flashlightItem, newspaperItem, oldPhotoItem };
        UdonSharpEditorUtility.CopyProxyToUdon(registry);

        eraCtrl.itemRegistry = registry;
        UdonSharpEditorUtility.CopyProxyToUdon(eraCtrl);

        personalMenu.itemRegistry = registry;
        personalMenu.vending2026 = vendCtrl;
        UdonSharpEditorUtility.CopyProxyToUdon(personalMenu);

        // 恢复默认 2026 状态
        era2026Go.SetActive(true);
        era2126Go.SetActive(false);

        // ---- 9. 官方 NetworkIDAssignment 清理失效/类型变更条目并重新分配校验 ----
        RefreshOfficialNetworkIDs();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.Refresh();
        Debug.Log("[WP06P] Incremental scene assembly saved successfully.");
    }

    public static void AuditWP06PAndCapture()
    {
        Directory.CreateDirectory(LogDir);
        Directory.CreateDirectory(ShotDir);

        AssembleWP06P();
        var s1 = CollectAuditSnapshot();
        AssembleWP06P();
        var s2 = CollectAuditSnapshot();

        bool idempotent =
            s1.totalGameObjects == s2.totalGameObjects &&
            s1.udonBehaviourCount == s2.udonBehaviourCount &&
            s1.vrcPickupCount == s2.vrcPickupCount &&
            s1.vrcObjectSyncCount == s2.vrcObjectSyncCount &&
            s1.vrcStationCount == s2.vrcStationCount &&
            s1.audioSourceCount == s2.audioSourceCount &&
            s1.materialAssetCount == s2.materialAssetCount;

        CaptureWP06PScreenshots();

        var report = new
        {
            generatedAt = DateTime.Now.ToString("o"),
            idempotentOnRerun = idempotent,
            run1 = s1,
            run2 = s2
        };
        File.WriteAllText(Path.Combine(LogDir, "wp06p-static-audit.json"),
            JsonConvert.SerializeObject(report, Formatting.Indented), Encoding.UTF8);

        Debug.Log($"[WP06P] Audit complete: idempotent={idempotent}, udon={s2.udonBehaviourCount}, " +
                  $"pickups={s2.vrcPickupCount}, objectSyncs={s2.vrcObjectSyncCount}, " +
                  $"vendingButtons={s2.vendingButtonCount}, fallbacksSafe2026={s2.emergencyFallbacksValid2026}, " +
                  $"fallbacksSafe2126={s2.emergencyFallbacksValid2126}, flashlightShadowsNone={s2.flashlightShadowsNone}, " +
                  $"nullRefs={s2.nullCriticalRefs.Length}, unsupportedMonos={s2.unsupportedCustomMonoBehaviours.Length}");

        if (!idempotent || s2.nullCriticalRefs.Length > 0 || s2.unsupportedCustomMonoBehaviours.Length > 0 ||
            s2.emergencyFallbacksValid2026 < 3 || s2.emergencyFallbacksValid2126 < 3 || !s2.flashlightShadowsNone ||
            !s2.vendingPoolCoLocated || s2.vendingButtonCount != 4)
        {
            throw new InvalidOperationException("WP06P Static Audit FAILED! Check wp06p-static-audit.json.");
        }
    }

    public static void BuildWP06PVrcw()
    {
        WP06BBuildGate.RunBuildForScene(ScenePath, Path.Combine(LogDir, "build-wp06p-world.log"), false);
    }

    // ==================== WP-06UI 遗留修复联调 ====================

    static void UpgradeCrossLocaleFontFallback()
    {
        const string fontPath = MatDir + "/TokyoUiOsFont.fontsettings";
        var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
        if (font == null) return;

        var so = new SerializedObject(font);
        var prop = so.FindProperty("m_FontNames");
        if (prop != null && prop.isArray)
        {
            string[] crossLocaleNames =
            {
                "Noto Sans CJK SC",
                "Noto Sans CJK JP",
                "Microsoft YaHei UI",
                "Microsoft YaHei",
                "Yu Gothic UI",
                "Meiryo",
                "MS UI Gothic",
                "SimHei",
                "Malgun Gothic",
                "Segoe UI",
                "Arial"
            };
            prop.arraySize = crossLocaleNames.Length;
            for (int i = 0; i < crossLocaleNames.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).stringValue = crossLocaleNames[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(font);
        }
    }

    static void UpgradeSpawnRecoveryFallbacks(GameObject spawnRecGo, SpawnRecoveryController recoveryCtrl, TokyoEraController eraCtrl)
    {
        var fallbackRoot = RecreateManagedChild(spawnRecGo, "VerifiedEmergencyFallbacks");
        Vector3[] coords =
        {
            new Vector3(-2.10f, 0.05f, 11.50f),
            new Vector3(-2.10f, 0.05f,  2.00f),
            new Vector3( 2.10f, 0.05f, 10.26f),
            new Vector3(-2.10f, 0.05f, 24.00f),
        };
        var tfs = new Transform[coords.Length];
        for (int i = 0; i < coords.Length; i++)
        {
            var pt = new GameObject($"EmergencyFallback_{i:D2}").transform;
            pt.SetParent(fallbackRoot.transform, false);
            pt.position = coords[i];
            pt.rotation = Quaternion.Euler(0f, 180f, 0f);
            tfs[i] = pt;
        }
        recoveryCtrl.eraController = eraCtrl;
        recoveryCtrl.verifiedEmergencyFallbacks = tfs;
        UdonSharpEditorUtility.CopyProxyToUdon(recoveryCtrl);
    }

    static void BindWP06PAudioClips(LocalAudioSettings audioCtrl)
    {
        audioCtrl.canOpenClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/sfx_can_open.wav");
        audioCtrl.bottleCapClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/sfx_bottle_cap.wav");
        audioCtrl.drinkSipClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/sfx_drink_sip.wav");
        audioCtrl.paperRustleClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/sfx_paper_rustle.wav");
        audioCtrl.flashlightClickClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/sfx_flashlight_click.wav");
        audioCtrl.icCardBeepClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/sfx_ic_card_beep.wav");
        audioCtrl.ticketPunchClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/sfx_ticket_punch.wav");
        audioCtrl.recycleChimeClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/sfx_recycle_chime.wav");
        UdonSharpEditorUtility.CopyProxyToUdon(audioCtrl);
    }

    // ==================== 设施装配 ====================

    static VendingMachineController UpgradeVendingMachineWP06P(GameObject era2026Go, LocalAudioSettings audioCtrl)
    {
        var vendTf = era2026Go.transform.Find("VendingInteractive_2026");
        if (vendTf == null) throw new InvalidOperationException("VendingInteractive_2026 missing!");
        var vendGo = vendTf.gameObject;
        var vendCtrl = vendGo.GetComponent<VendingMachineController>();
        if (vendCtrl == null) throw new InvalidOperationException("VendingMachineController missing!");

        // 1. 升级 4 款饮品看板贴图
        var stripTf = vendGo.transform.Find("VendingLabelStrip");
        if (stripTf != null)
        {
            var texV2 = AssetDatabase.LoadAssetAtPath<Texture2D>(ItemTexDir + "/vending_signage_2026_v2.png");
            var matV2 = GetOrCreateUnlitTexMat("Vend_Signage2026_V2Mat", texV2);
            stripTf.GetComponent<MeshRenderer>().sharedMaterial = matV2;
            stripTf.localPosition = new Vector3(-0.485f, 0.94f, 0.18f);
            stripTf.localScale = new Vector3(0.48f, 0.16f, 1f);
        }

        // 2. 重整 4 个饮品按键（绿茶 / 黑咖啡 / 汽水 / 天然矿泉水）
        string[] oldBtns = { "Btn_Drink_GreenTea", "Btn_Drink_Coffee", "Btn_Drink_Cider", "Btn_Drink_Water" };
        foreach (var bn in oldBtns)
        {
            var old = vendGo.transform.Find(bn);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        var btnTeaMat = GetOrCreatePbrMat("Vend_BtnTea", new Color(0.18f, 0.48f, 0.28f), 0.1f, 0.45f);
        var btnCofMat = GetOrCreatePbrMat("Vend_BtnCoffee", new Color(0.24f, 0.16f, 0.12f), 0.15f, 0.50f);
        var btnCidMat = GetOrCreatePbrMat("Vend_BtnCider", new Color(0.18f, 0.52f, 0.72f), 0.1f, 0.55f);
        var btnWatMat = GetOrCreatePbrMat("Vend_BtnWater", new Color(0.32f, 0.62f, 0.78f), 0.1f, 0.60f);

        CreateVendingButton(vendGo.transform, "Btn_Drink_GreenTea", new Vector3(-0.492f, 0.74f, 0.36f), btnTeaMat, 0, "煎茶 / 绿茶罐", vendCtrl);
        CreateVendingButton(vendGo.transform, "Btn_Drink_Coffee",   new Vector3(-0.492f, 0.74f, 0.24f), btnCofMat, 1, "珈琲 BLACK / 黑咖啡", vendCtrl);
        CreateVendingButton(vendGo.transform, "Btn_Drink_Cider",    new Vector3(-0.492f, 0.74f, 0.12f), btnCidMat, 2, "サイダー / 汽水罐", vendCtrl);
        CreateVendingButton(vendGo.transform, "Btn_Drink_Water",    new Vector3(-0.492f, 0.74f, 0.00f), btnWatMat, 3, "天然水 / 矿泉水瓶", vendCtrl);

        // 3. 升级对象池中的 4 个饮品物体为雕刻网格 + 原创包装材质 + 开罐/开盖视觉子件
        var canMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ItemMeshDir + "/ItemMesh_BeverageCan350.asset");
        var bottleMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ItemMeshDir + "/ItemMesh_WaterBottle500.asset");
        var matTea = GetOrCreateTexturedPbrMat("ItemMat_CanGreenTea", ItemTexDir + "/can_greentea.png", 0.55f, 0.65f);
        var matCof = GetOrCreateTexturedPbrMat("ItemMat_CanCoffee", ItemTexDir + "/can_coffee.png", 0.55f, 0.60f);
        var matCid = GetOrCreateTexturedPbrMat("ItemMat_CanCider", ItemTexDir + "/can_cider.png", 0.60f, 0.72f);
        var matWat = GetOrCreateTexturedPbrMat("ItemMat_BottleWater", ItemTexDir + "/bottle_water.png", 0.08f, 0.85f);
        var matAlum = GetOrCreatePbrMat("ItemMat_BrushedAluminum", new Color(0.78f, 0.80f, 0.82f), 0.82f, 0.72f);
        var matCapBlue = GetOrCreatePbrMat("ItemMat_WaterCapBlue", new Color(0.22f, 0.54f, 0.76f), 0.05f, 0.65f);
        var matEmptyRing = GetOrCreatePbrMat("ItemMat_EmptyIndicator", new Color(0.58f, 0.58f, 0.56f), 0.30f, 0.25f);

        var pool = vendGo.GetComponent<VRCObjectPool>();
        if (pool == null) pool = vendGo.AddComponent<VRCObjectPool>();
        vendCtrl.drinkPool = pool;

        var drinks = vendGo.GetComponentsInChildren<VendingDrinkItem>(true)
            .OrderBy(d => d.gameObject.name, StringComparer.Ordinal).ToArray();
        var poolObjs = new GameObject[drinks.Length];

        for (int i = 0; i < drinks.Length; i++)
        {
            var item = drinks[i];
            var canGo = item.gameObject;
            canGo.transform.localScale = Vector3.one;

            // 替换为规范 BoxCollider（统一物理尺寸，移除旧 CapsuleCollider）
            var oldCap = canGo.GetComponent<CapsuleCollider>();
            if (oldCap != null) UnityEngine.Object.DestroyImmediate(oldCap);
            var box = canGo.GetComponent<BoxCollider>();
            if (box == null) box = canGo.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.062f, 0f);
            box.size = new Vector3(0.066f, 0.124f, 0.066f);

            var rb = canGo.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.mass = 0.35f;
                rb.drag = 0.25f;
                rb.angularDrag = 0.6f;
                rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            }

            var mf = canGo.GetComponent<MeshFilter>();
            if (mf != null && canMesh != null) mf.sharedMesh = canMesh;
            var mr = canGo.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = matTea;

            // 清理并重建开封/瓶盖/空罐视觉子对象（保证幂等）
            var tabClosed = RecreateManagedChild(canGo, "CanTab_Closed");
            CreateBoxPart(tabClosed.transform, "TabFlat", new Vector3(0f, 0.123f, 0.006f), new Vector3(0.016f, 0.002f, 0.022f), matAlum);

            var tabOpened = RecreateManagedChild(canGo, "CanTab_Opened");
            var tabLifted = CreateBoxPart(tabOpened.transform, "TabLifted", new Vector3(0f, 0.128f, -0.004f), new Vector3(0.016f, 0.002f, 0.022f), matAlum);
            tabLifted.transform.localRotation = Quaternion.Euler(-48f, 0f, 0f);
            tabOpened.SetActive(false);

            var capClosed = RecreateManagedChild(canGo, "BottleCap_Closed");
            CreateCylinderPart(capClosed.transform, "CapMesh", new Vector3(0f, 0.197f, 0f), new Vector3(0.028f, 0.009f, 0.028f), matCapBlue);
            capClosed.SetActive(false);

            var capOpened = RecreateManagedChild(canGo, "BottleCap_Opened");
            CreateCylinderPart(capOpened.transform, "OpenNeckRing", new Vector3(0f, 0.184f, 0f), new Vector3(0.027f, 0.003f, 0.027f), matCapBlue);
            capOpened.SetActive(false);

            var emptyBadge = RecreateManagedChild(canGo, "EmptyBadge");
            CreateBoxPart(emptyBadge.transform, "EmptyTab", new Vector3(0f, 0.015f, 0.034f), new Vector3(0.024f, 0.010f, 0.003f), matEmptyRing);
            emptyBadge.SetActive(false);

            var pickup = canGo.GetComponent<VRCPickup>();
            if (pickup != null)
            {
                pickup.orientation = VRC_Pickup.PickupOrientation.Grip;
                pickup.AutoHold = VRC_Pickup.AutoHoldMode.No;
                pickup.allowManipulationWhenEquipped = true;
            }

            item.ownerVending = vendCtrl;
            item.audioSettings = audioCtrl;
            item.pickup = pickup;
            item.bodyMeshFilter = mf;
            item.bodyRenderer = mr;
            item.itemCollider = box;
            item.canBodyMesh = canMesh;
            item.bottleBodyMesh = bottleMesh;
            item.drinkTypeMaterials = new[] { matTea, matCof, matCid, matWat };
            item.canTabClosedObj = tabClosed;
            item.canTabOpenedObj = tabOpened;
            item.bottleCapClosedObj = capClosed;
            item.bottleCapOpenedObj = capOpened;
            item.emptyStateBadgeObj = emptyBadge;
            item.poolSlotIndex = i;
            item.recycleHeightY = -3.5f;
            UdonSharpEditorUtility.CopyProxyToUdon(item);

            canGo.SetActive(false);
            poolObjs[i] = canGo;
        }

        pool.Pool = poolObjs;
        vendCtrl.pooledDrinks = drinks;
        vendCtrl.audioSettings = audioCtrl;
        vendCtrl.dispenseCooldownSeconds = 1.8f;
        UdonSharpEditorUtility.CopyProxyToUdon(vendCtrl);
        return vendCtrl;
    }

    static void CreateVendingButton(Transform parent, string name, Vector3 localPos, Material mat, int idx, string text, VendingMachineController ctrl)
    {
        var go = CreateBoxPart(parent, name, localPos, new Vector3(0.03f, 0.056f, 0.095f), mat, true);
        var btn = go.AddUdonSharpComponent<VendingSelectButton>();
        btn.vendingController = ctrl;
        btn.drinkIndex = idx;
        btn.InteractionText = text;
        UdonSharpEditorUtility.CopyProxyToUdon(btn);
    }

    static StationRecycleBin BuildRecycleBin2026(GameObject era2026Go, VendingMachineController vendCtrl, LocalAudioSettings audioCtrl)
    {
        // 直接复用原版 2026 站台 RecycleBin 位置 (-0.258, 0, 5.57)
        var root = RecreateManagedChild(era2026Go, "RecycleBinInteractive_2026");
        root.transform.position = new Vector3(-0.258f, 0f, 5.57f);

        var darkFrame = GetOrCreatePbrMat("Fac_RecycleFrame", new Color(0.14f, 0.17f, 0.19f), 0.55f, 0.48f);
        var lampIdle = GetOrCreateEmissiveMat("Fac_RecycleLampIdle", new Color(0.18f, 0.52f, 0.36f), 0.7f);
        var lampActive = GetOrCreateEmissiveMat("Fac_RecycleLampActive", new Color(0.28f, 0.92f, 0.52f), 1.6f);

        // 顶部克制指示灯条（贴合原版 0.95m 回收箱顶部）
        CreateBoxPart(root.transform, "RecycleCollar", new Vector3(-0.145f, 0.96f, 0f), new Vector3(0.03f, 0.045f, 0.30f), darkFrame);
        var lamp = CreateBoxPart(root.transform, "RecycleLamp", new Vector3(-0.162f, 0.96f, 0.10f), new Vector3(0.012f, 0.022f, 0.045f), lampIdle);

        // 紧凑计数器 WorldSpace Canvas（位于回收箱 -X 正面上沿）
        var canvasGo = new GameObject("RecycleCounterCanvas");
        canvasGo.transform.SetParent(root.transform, false);
        canvasGo.transform.localPosition = new Vector3(-0.166f, 0.89f, 0f);
        canvasGo.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        canvasGo.transform.localScale = new Vector3(0.00072f, 0.00072f, 0.00072f);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasGo.GetComponent<RectTransform>().sizeDelta = new Vector2(360f, 48f);
        var bg = new GameObject("Bg").AddComponent<Image>();
        bg.transform.SetParent(canvasGo.transform, false);
        bg.color = new Color(0.08f, 0.11f, 0.13f, 0.94f);
        bg.rectTransform.anchorMin = Vector2.zero; bg.rectTransform.anchorMax = Vector2.one;
        bg.rectTransform.offsetMin = Vector2.zero; bg.rectTransform.offsetMax = Vector2.zero;
        var counterTxt = AddUiText(canvasGo.transform, "CounterText", Vector2.zero, new Vector2(344f, 38f), 17, new Color(0.84f, 0.94f, 0.88f), "CAN / PET RECYCLE | TOTAL: 0");

        // 投递触发区 + 桌面快捷点击碰撞盒
        var trig = root.AddComponent<BoxCollider>();
        trig.isTrigger = true;
        trig.center = new Vector3(-0.08f, 0.88f, 0f);
        trig.size = new Vector3(0.46f, 0.56f, 0.44f);

        var binCtrl = root.AddUdonSharpComponent<StationRecycleBin>();
        binCtrl.vending2026 = vendCtrl;
        binCtrl.audioSettings = audioCtrl;
        binCtrl.counterText = counterTxt;
        binCtrl.indicatorLampRenderer = lamp.GetComponent<MeshRenderer>();
        binCtrl.lampIdleMat = lampIdle;
        binCtrl.lampActiveMat = lampActive;
        UdonSharpEditorUtility.CopyProxyToUdon(binCtrl);
        return binCtrl;
    }

    static StationCardReaderFacility BuildCardReaderFacility2026(GameObject era2026Go, LocalAudioSettings audioCtrl, LocalizationManager locMgr)
    {
        // 贴合原版 z=8.00 站台立柱的 -X 侧面，完全不占据站台行走通道
        var root = RecreateManagedChild(era2026Go, "CardReaderFacility_2026");
        root.transform.position = new Vector3(-0.205f, 1.12f, 8.00f);
        root.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

        var bodyMat = GetOrCreatePbrMat("Fac_ReaderMetal", new Color(0.15f, 0.18f, 0.20f), 0.70f, 0.55f);
        var trimMat = GetOrCreatePbrMat("Fac_ReaderTrim", new Color(0.72f, 0.75f, 0.78f), 0.65f, 0.65f);
        var ledIdle = GetOrCreateEmissiveMat("Fac_ReaderLedIdle", new Color(0.24f, 0.58f, 0.78f), 0.8f);
        var ledOk = GetOrCreateEmissiveMat("Fac_ReaderLedOk", new Color(0.24f, 0.90f, 0.48f), 1.7f);
        var padTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ItemTexDir + "/ic_reader_panel.png");
        var padMat = GetOrCreateUnlitTexMat("Fac_ReaderPadMat", padTex);

        // 紧凑型立柱壁挂机箱（厚 0.06m × 高 0.30m × 宽 0.22m）
        CreateBoxPart(root.transform, "ReaderBody", new Vector3(0f, 0f, 0f), new Vector3(0.06f, 0.30f, 0.22f), bodyMat);
        CreateBoxPart(root.transform, "TopTrim", new Vector3(-0.004f, 0.152f, 0f), new Vector3(0.064f, 0.012f, 0.224f), trimMat);
        var led = CreateBoxPart(root.transform, "StatusLed", new Vector3(-0.032f, 0.125f, 0.065f), new Vector3(0.008f, 0.018f, 0.055f), ledIdle);

        // 感应面板 Quad（面向 -X 通道侧）
        var padQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        padQuad.name = "SensorPadQuad";
        UnityEngine.Object.DestroyImmediate(padQuad.GetComponent<Collider>());
        padQuad.transform.SetParent(root.transform, false);
        padQuad.transform.localPosition = new Vector3(-0.033f, 0.015f, 0f);
        padQuad.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        padQuad.transform.localScale = new Vector3(0.18f, 0.18f, 1f);
        padQuad.GetComponent<MeshRenderer>().sharedMaterial = padMat;

        // 紧凑状态屏幕 Canvas
        var canvasGo = new GameObject("ReaderScreenCanvas");
        canvasGo.transform.SetParent(root.transform, false);
        canvasGo.transform.localPosition = new Vector3(-0.035f, -0.112f, 0f);
        canvasGo.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        canvasGo.transform.localScale = new Vector3(0.00052f, 0.00052f, 0.00052f);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasGo.GetComponent<RectTransform>().sizeDelta = new Vector2(390f, 76f);
        var bg = new GameObject("Bg").AddComponent<Image>();
        bg.transform.SetParent(canvasGo.transform, false);
        bg.color = new Color(0.07f, 0.10f, 0.12f, 0.96f);
        bg.rectTransform.anchorMin = Vector2.zero; bg.rectTransform.anchorMax = Vector2.one;
        bg.rectTransform.offsetMin = Vector2.zero; bg.rectTransform.offsetMax = Vector2.zero;
        var screenTxt = AddUiText(canvasGo.transform, "ReaderScreenText", Vector2.zero, new Vector2(372f, 68f), 17, new Color(0.88f, 0.95f, 0.90f), "IC / 车票感应机 | 请贴近 KOENJI PASS 或车票");

        // 感应触发区（覆盖面板前方 20cm，同时支持桌面点击 Interact）
        var trig = root.AddComponent<BoxCollider>();
        trig.isTrigger = true;
        trig.center = new Vector3(-0.11f, 0f, 0f);
        trig.size = new Vector3(0.24f, 0.34f, 0.28f);

        var ctrl = root.AddUdonSharpComponent<StationCardReaderFacility>();
        ctrl.audioSettings = audioCtrl;
        ctrl.loc = locMgr;
        ctrl.readerScreenText = screenTxt;
        ctrl.statusLedRenderer = led.GetComponent<MeshRenderer>();
        ctrl.ledIdleMat = ledIdle;
        ctrl.ledOkMat = ledOk;
        UdonSharpEditorUtility.CopyProxyToUdon(ctrl);
        return ctrl;
    }

    static Transform BuildTerminalItemTray(GameObject sharedGo)
    {
        var termTf = sharedGo.transform.Find("StationInfoTerminal");
        if (termTf == null) return null;
        var tray = RecreateManagedChild(termTf.gameObject, "TerminalItemTray");
        var steel = GetOrCreatePbrMat("JR_TerminalTraySteel", new Color(0.56f, 0.60f, 0.62f), 0.78f, 0.62f);
        var darkRim = GetOrCreatePbrMat("JR_TerminalFrame", new Color(0.16f, 0.18f, 0.20f), 0.72f, 0.55f);

        // 位于终端物理按键下方 y=0.805m 的不锈钢小件托盘（供车票/IC卡/手电筒/2126旧照稳妥摆放）
        CreateBoxPart(tray.transform, "TrayDeck", new Vector3(0f, 0.805f, 0.21f), new Vector3(0.86f, 0.022f, 0.22f), steel, true);
        CreateBoxPart(tray.transform, "TrayFrontLip", new Vector3(0f, 0.822f, 0.315f), new Vector3(0.86f, 0.016f, 0.012f), darkRim, true);
        CreateBoxPart(tray.transform, "BracketL", new Vector3(-0.34f, 0.755f, 0.14f), new Vector3(0.03f, 0.09f, 0.14f), darkRim);
        CreateBoxPart(tray.transform, "BracketR", new Vector3( 0.34f, 0.755f, 0.14f), new Vector3(0.03f, 0.09f, 0.14f), darkRim);
        return tray.transform;
    }

    // ==================== 5 件代表性统一道具装配 ====================

    static StationInteractableItem BuildTicket2026(Transform parent, Transform trayTf, LocalAudioSettings audioCtrl)
    {
        var worldPos = trayTf != null ? trayTf.TransformPoint(new Vector3(-0.27f, 0.822f, 0.215f)) : new Vector3(-1.82f, 0.838f, 8.35f);
        var worldRot = trayTf != null ? trayTf.rotation * Quaternion.Euler(0f, 180f, 0f) : Quaternion.Euler(0f, 162f, 0f);
        var go = CreateBaseItemGo(parent, "Item_Ticket_2026", worldPos, worldRot, new Vector3(0.098f, 0.008f, 0.060f), 0.025f);

        var matFront = GetOrCreateUnlitTexMat("ItemMat_TicketFront", AssetDatabase.LoadAssetAtPath<Texture2D>(ItemTexDir + "/ticket_front.png"));
        var matBack = GetOrCreateUnlitTexMat("ItemMat_TicketBack", AssetDatabase.LoadAssetAtPath<Texture2D>(ItemTexDir + "/ticket_back.png"));
        var matEdge = GetOrCreatePbrMat("ItemMat_PaperEdge", new Color(0.84f, 0.88f, 0.85f), 0f, 0.18f);
        var matStamp = GetOrCreatePbrMat("ItemMat_TicketStamp", new Color(0.76f, 0.22f, 0.18f), 0f, 0.25f);

        var stateA = BuildDoubleSidedFlatCard(go.transform, "StateFront", 0.095f, 0.058f, 0.0025f, matFront, matBack, matEdge, false);
        var stateB = BuildDoubleSidedFlatCard(go.transform, "StateBack", 0.095f, 0.058f, 0.0025f, matFront, matBack, matEdge, true);
        stateB.SetActive(false);

        var stampMark = CreateBoxPart(go.transform, "TicketValidatedStamp", new Vector3(0.030f, 0.003f, -0.015f), new Vector3(0.018f, 0.002f, 0.018f), matStamp);
        stampMark.SetActive(false);

        var item = ConfigureItemComponent(go, "item_ticket_2026", StationInteractableItem.KIND_TICKET,
            StationInteractableItem.ERA_2026_ONLY, true, "mem_2026_01_ticket", audioCtrl, worldPos, worldRot);
        item.visualStateA = stateA;
        item.visualStateB = stateB;
        item.ticketValidatedMark = stampMark;
        UdonSharpEditorUtility.CopyProxyToUdon(item);
        return item;
    }

    static StationInteractableItem BuildIcCardCrossEra(Transform parent, Transform trayTf, LocalAudioSettings audioCtrl)
    {
        var worldPos = trayTf != null ? trayTf.TransformPoint(new Vector3(0.00f, 0.822f, 0.215f)) : new Vector3(-1.58f, 0.838f, 8.27f);
        var worldRot = trayTf != null ? trayTf.rotation * Quaternion.Euler(0f, 180f, 0f) : Quaternion.Euler(0f, 162f, 0f);
        var go = CreateBaseItemGo(parent, "Item_ICCard", worldPos, worldRot, new Vector3(0.100f, 0.008f, 0.064f), 0.03f);

        var matFront = GetOrCreateUnlitTexMat("ItemMat_IcCardFront", AssetDatabase.LoadAssetAtPath<Texture2D>(ItemTexDir + "/ic_card_front.png"));
        var matBack = GetOrCreateUnlitTexMat("ItemMat_IcCardBack", AssetDatabase.LoadAssetAtPath<Texture2D>(ItemTexDir + "/ic_card_back.png"));
        var matEdge = GetOrCreatePbrMat("ItemMat_PlasticEdge", new Color(0.86f, 0.89f, 0.88f), 0.05f, 0.65f);

        var stateA = BuildDoubleSidedFlatCard(go.transform, "StateFront", 0.098f, 0.062f, 0.0028f, matFront, matBack, matEdge, false);
        var stateB = BuildDoubleSidedFlatCard(go.transform, "StateBack", 0.098f, 0.062f, 0.0028f, matFront, matBack, matEdge, true);
        stateB.SetActive(false);

        var item = ConfigureItemComponent(go, "item_ic_card", StationInteractableItem.KIND_IC_CARD,
            StationInteractableItem.ERA_CROSS, false, "", audioCtrl, worldPos, worldRot);
        item.visualStateA = stateA;
        item.visualStateB = stateB;
        UdonSharpEditorUtility.CopyProxyToUdon(item);
        return item;
    }

    static StationInteractableItem BuildFlashlightCrossEra(Transform parent, Transform trayTf, LocalAudioSettings audioCtrl)
    {
        var worldPos = trayTf != null ? trayTf.TransformPoint(new Vector3(0.25f, 0.844f, 0.215f)) : new Vector3(-1.32f, 0.858f, 8.18f);
        var worldRot = trayTf != null ? trayTf.rotation * Quaternion.Euler(0f, 82f, 0f) : Quaternion.Euler(0f, 72f, 0f);
        var go = CreateBaseItemGo(parent, "Item_Flashlight", worldPos, worldRot, new Vector3(0.056f, 0.056f, 0.220f), 0.32f);

        var bodyMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ItemMeshDir + "/ItemMesh_FlashlightBody.asset");
        var beamMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ItemMeshDir + "/ItemMesh_FlashlightBeamCone.asset");

        var matBody = GetOrCreatePbrMat("ItemMat_FlashlightMetal", new Color(0.18f, 0.21f, 0.24f), 0.78f, 0.58f);
        var matGrip = GetOrCreatePbrMat("ItemMat_FlashlightGrip", new Color(0.11f, 0.13f, 0.15f), 0.15f, 0.25f);
        var matLensOff = GetOrCreatePbrMat("ItemMat_FlashlightLensOff", new Color(0.45f, 0.48f, 0.50f), 0.10f, 0.85f);
        var matLensOn = GetOrCreateEmissiveMat("ItemMat_FlashlightLensOn", new Color(1.0f, 0.94f, 0.80f), 2.2f);
        var matBeam = GetOrCreateBeamMat("ItemMat_FlashlightBeam");

        var meshGo = new GameObject("FlashlightHousing");
        meshGo.transform.SetParent(go.transform, false);
        meshGo.AddComponent<MeshFilter>().sharedMesh = bodyMesh;
        meshGo.AddComponent<MeshRenderer>().sharedMaterial = matBody;

        // 按钮开关凸起装饰
        CreateBoxPart(go.transform, "SwitchButton", new Vector3(0f, 0.022f, 0.025f), new Vector3(0.012f, 0.008f, 0.024f), matGrip);

        // 前端镜片
        var lensGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        lensGo.name = "FlashlightLens";
        UnityEngine.Object.DestroyImmediate(lensGo.GetComponent<Collider>());
        lensGo.transform.SetParent(go.transform, false);
        lensGo.transform.localPosition = new Vector3(0f, 0f, 0.102f);
        lensGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        lensGo.transform.localScale = new Vector3(0.040f, 0.003f, 0.040f);
        var lensMr = lensGo.GetComponent<MeshRenderer>();
        lensMr.sharedMaterial = matLensOff;

        // 聚光灯（严格关闭实时阴影 LightShadows.None 以保护 VR 帧率）
        var lightGo = new GameObject("FlashlightSpotLight");
        lightGo.transform.SetParent(go.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 0f, 0.112f);
        var spot = lightGo.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.color = new Color(1.0f, 0.95f, 0.84f);
        spot.intensity = 2.6f;
        spot.range = 16.0f;
        spot.spotAngle = 46f;
        spot.shadows = LightShadows.None;
        spot.enabled = false;

        // 柔和体积光锥网格
        var beamGo = new GameObject("FlashlightBeamCone");
        beamGo.transform.SetParent(go.transform, false);
        beamGo.transform.localPosition = new Vector3(0f, 0f, 0.106f);
        beamGo.AddComponent<MeshFilter>().sharedMesh = beamMesh;
        var beamMr = beamGo.AddComponent<MeshRenderer>();
        beamMr.sharedMaterial = matBeam;
        beamMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        beamMr.receiveShadows = false;
        beamGo.SetActive(false);

        var item = ConfigureItemComponent(go, "item_flashlight", StationInteractableItem.KIND_FLASHLIGHT,
            StationInteractableItem.ERA_CROSS, false, "", audioCtrl, worldPos, worldRot);
        item.flashlightSpotLight = spot;
        item.flashlightBeamMesh = beamGo;
        item.flashlightLensRenderer = lensMr;
        item.lensOffMat = matLensOff;
        item.lensOnMat = matLensOn;
        UdonSharpEditorUtility.CopyProxyToUdon(item);
        return item;
    }

    static StationInteractableItem BuildNewspaper2026(Transform parent, LocalAudioSettings audioCtrl)
    {
        // 摆放在 2026 原版南侧候车长椅座面平整前缘 (避免与弧形靠背穿插)
        var worldPos = new Vector3(-0.46f, 0.475f, -3.72f);
        var worldRot = Quaternion.Euler(0f, 92f, 0f);
        var go = CreateBaseItemGo(parent, "Item_Newspaper_2026", worldPos, worldRot, new Vector3(0.24f, 0.016f, 0.30f), 0.14f);

        var newsTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ItemTexDir + "/newspaper_2026.png");
        var matUnfolded = GetOrCreateUnlitTexMat("ItemMat_NewspaperFull", newsTex);
        var matFolded = GetOrCreateUnlitTexMat("ItemMat_NewspaperFolded", newsTex);
        matFolded.mainTextureScale = new Vector2(0.5f, 1f);
        matFolded.mainTextureOffset = new Vector2(0.5f, 0f); // 右半头版
        EditorUtility.SetDirty(matFolded);
        var matPaper = GetOrCreatePbrMat("ItemMat_NewsprintBack", new Color(0.86f, 0.84f, 0.78f), 0f, 0.12f);

        var folded = BuildDoubleSidedFlatCard(go.transform, "Newspaper_Folded", 0.235f, 0.295f, 0.008f, matFolded, matPaper, matPaper, false);
        var unfolded = BuildDoubleSidedFlatCard(go.transform, "Newspaper_Unfolded", 0.455f, 0.295f, 0.004f, matUnfolded, matPaper, matPaper, false);
        unfolded.SetActive(false);

        var item = ConfigureItemComponent(go, "item_newspaper_2026", StationInteractableItem.KIND_NEWSPAPER,
            StationInteractableItem.ERA_2026_ONLY, true, "mem_2026_02_newspaper", audioCtrl, worldPos, worldRot);
        item.visualStateA = folded;
        item.visualStateB = unfolded;
        UdonSharpEditorUtility.CopyProxyToUdon(item);
        return item;
    }

    static StationInteractableItem BuildOldPhoto2126(Transform parent, Transform trayTf, LocalAudioSettings audioCtrl)
    {
        // 在 2126 时代摆放在站台终端托盘左侧（呼应 2026 车票位置，形成跨百年视觉对比）
        var worldPos = trayTf != null ? trayTf.TransformPoint(new Vector3(-0.24f, 0.822f, 0.215f)) : new Vector3(-1.80f, 0.838f, 8.34f);
        var worldRot = trayTf != null ? trayTf.rotation * Quaternion.Euler(0f, 174f, 0f) : Quaternion.Euler(0f, 172f, 0f);
        var go = CreateBaseItemGo(parent, "Item_OldPhoto_2126", worldPos, worldRot, new Vector3(0.168f, 0.008f, 0.120f), 0.03f);

        var matFront = GetOrCreateUnlitTexMat("ItemMat_OldPhotoFront", AssetDatabase.LoadAssetAtPath<Texture2D>(ItemTexDir + "/old_photo_front.png"));
        var matBack = GetOrCreateUnlitTexMat("ItemMat_OldPhotoBack", AssetDatabase.LoadAssetAtPath<Texture2D>(ItemTexDir + "/old_photo_back.png"));
        var matEdge = GetOrCreatePbrMat("ItemMat_OldPhotoEdge", new Color(0.80f, 0.76f, 0.67f), 0f, 0.15f);

        var stateA = BuildDoubleSidedFlatCard(go.transform, "StateFrontPhoto", 0.165f, 0.118f, 0.0028f, matFront, matBack, matEdge, false);
        var stateB = BuildDoubleSidedFlatCard(go.transform, "StateBackNote", 0.165f, 0.118f, 0.0028f, matFront, matBack, matEdge, true);
        stateB.SetActive(false);

        var item = ConfigureItemComponent(go, "item_old_photo_2126", StationInteractableItem.KIND_OLD_PHOTO,
            StationInteractableItem.ERA_2126_ONLY, true, "mem_2126_01_old_photo", audioCtrl, worldPos, worldRot);
        item.visualStateA = stateA;
        item.visualStateB = stateB;
        UdonSharpEditorUtility.CopyProxyToUdon(item);
        return item;
    }

    static GameObject CreateBaseItemGo(Transform parent, string name, Vector3 worldPos, Quaternion worldRot, Vector3 colSize, float massKg)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;
        go.transform.rotation = worldRot;

        var box = go.AddComponent<BoxCollider>();
        box.size = colSize;

        var rb = go.AddComponent<Rigidbody>();
        rb.mass = massKg;
        rb.drag = 0.45f;
        rb.angularDrag = 1.0f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        var pickup = go.AddComponent<VRCPickup>();
        pickup.orientation = VRC_Pickup.PickupOrientation.Grip;
        pickup.AutoHold = VRC_Pickup.AutoHoldMode.No;
        pickup.allowManipulationWhenEquipped = true;

        go.AddComponent<VRCObjectSync>();
        return go;
    }

    static StationInteractableItem ConfigureItemComponent(
        GameObject go, string itemId, int kind, int eraScope, bool isCollectible, string memId,
        LocalAudioSettings audioCtrl, Vector3 homePos, Quaternion homeRot)
    {
        var item = go.AddUdonSharpComponent<StationInteractableItem>();
        item.itemId = itemId;
        item.itemKind = kind;
        item.eraScope = eraScope;
        item.isCollectible = isCollectible;
        item.reservedMemoryId = memId;
        item.pickup = go.GetComponent<VRCPickup>();
        item.itemRigidbody = go.GetComponent<Rigidbody>();
        item.itemCollider = go.GetComponent<BoxCollider>();
        item.audioSettings = audioCtrl;
        item.homePosition = homePos;
        item.homeRotation = homeRot;
        item.recycleHeightY = -3.5f;
        return item;
    }

    static GameObject BuildDoubleSidedFlatCard(Transform parent, string name, float width, float depth, float thickness, Material topMat, Material bottomMat, Material edgeMat, bool flipUpsideDown)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        CreateBoxPart(root.transform, "CorePlate", Vector3.zero, new Vector3(width, thickness, depth), edgeMat);

        var topQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        topQuad.name = "TopFace";
        UnityEngine.Object.DestroyImmediate(topQuad.GetComponent<Collider>());
        topQuad.transform.SetParent(root.transform, false);
        topQuad.transform.localPosition = new Vector3(0f, thickness * 0.5f + 0.0005f, 0f);
        topQuad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        topQuad.transform.localScale = new Vector3(width, depth, 1f);
        topQuad.GetComponent<MeshRenderer>().sharedMaterial = flipUpsideDown ? bottomMat : topMat;

        var botQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        botQuad.name = "BottomFace";
        UnityEngine.Object.DestroyImmediate(botQuad.GetComponent<Collider>());
        botQuad.transform.SetParent(root.transform, false);
        botQuad.transform.localPosition = new Vector3(0f, -thickness * 0.5f - 0.0005f, 0f);
        botQuad.transform.localRotation = Quaternion.Euler(-90f, 180f, 0f);
        botQuad.transform.localScale = new Vector3(width, depth, 1f);
        botQuad.GetComponent<MeshRenderer>().sharedMaterial = flipUpsideDown ? topMat : bottomMat;
        return root;
    }

    // ==================== 持久化程序化雕刻道具网格 ====================

    static void EnsureSculptedItemMeshes()
    {
        // 1. 350ml 日式饮料罐（带收口瓶底、圆柱罐身、斜肩与顶部微凹沿）
        var canProfile = new Vector2[]
        {
            new Vector2(0.000f, 0.000f),
            new Vector2(0.026f, 0.000f),
            new Vector2(0.032f, 0.008f),
            new Vector2(0.033f, 0.015f),
            new Vector2(0.033f, 0.106f),
            new Vector2(0.031f, 0.114f),
            new Vector2(0.028f, 0.122f),
            new Vector2(0.026f, 0.124f),
            new Vector2(0.024f, 0.121f),
            new Vector2(0.000f, 0.121f),
        };
        SaveLatheMesh(ItemMeshDir + "/ItemMesh_BeverageCan350.asset", "ItemMesh_BeverageCan350", canProfile, 24, 0.124f, false);

        // 2. 500ml 天然矿泉水 PET 瓶（带微收腰、流线肩部与瓶颈环）
        var bottleProfile = new Vector2[]
        {
            new Vector2(0.000f, 0.000f),
            new Vector2(0.030f, 0.000f),
            new Vector2(0.033f, 0.014f),
            new Vector2(0.033f, 0.062f),
            new Vector2(0.031f, 0.088f),
            new Vector2(0.033f, 0.116f),
            new Vector2(0.032f, 0.138f),
            new Vector2(0.024f, 0.160f),
            new Vector2(0.015f, 0.178f),
            new Vector2(0.016f, 0.184f),
            new Vector2(0.013f, 0.194f),
            new Vector2(0.000f, 0.194f),
        };
        SaveLatheMesh(ItemMeshDir + "/ItemMesh_WaterBottle500.asset", "ItemMesh_WaterBottle500", bottleProfile, 24, 0.194f, false);

        // 3. 金属应急手电筒（沿 +Z 指向，含尾部帽、防滑机身与前端喇叭灯头）
        var flashProfile = new Vector2[]
        {
            new Vector2(0.000f, -0.105f),
            new Vector2(0.016f, -0.105f),
            new Vector2(0.017f, -0.095f),
            new Vector2(0.016f,  0.035f),
            new Vector2(0.023f,  0.062f),
            new Vector2(0.025f,  0.098f),
            new Vector2(0.023f,  0.105f),
            new Vector2(0.019f,  0.100f),
            new Vector2(0.000f,  0.100f),
        };
        SaveLatheMesh(ItemMeshDir + "/ItemMesh_FlashlightBody.asset", "ItemMesh_FlashlightBody", flashProfile, 20, 0.21f, true);

        // 4. 手电筒柔光体积光锥（沿 +Z 展开 2.4m）
        var beamProfile = new Vector2[]
        {
            new Vector2(0.020f, 0.000f),
            new Vector2(0.460f, 2.400f),
        };
        SaveLatheMesh(ItemMeshDir + "/ItemMesh_FlashlightBeamCone.asset", "ItemMesh_FlashlightBeamCone", beamProfile, 20, 2.4f, true);
    }

    static void SaveLatheMesh(string assetPath, string meshName, Vector2[] profile, int segs, float heightSpan, bool alongZ)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        if (existing != null) AssetDatabase.DeleteAsset(assetPath);

        var mesh = new Mesh { name = meshName };
        int rings = profile.Length;
        var verts = new List<Vector3>(rings * (segs + 1));
        var uvs = new List<Vector2>(rings * (segs + 1));
        var tris = new List<int>((rings - 1) * segs * 6);

        float minAxis = profile[0].y;
        for (int r = 0; r < rings; r++)
        {
            float rad = profile[r].x;
            float h = profile[r].y;
            float v = Mathf.Clamp01((h - minAxis) / Mathf.Max(0.001f, heightSpan));
            for (int s = 0; s <= segs; s++)
            {
                float u = (float)s / segs;
                float ang = u * Mathf.PI * 2f;
                float cx = Mathf.Cos(ang) * rad;
                float sy = Mathf.Sin(ang) * rad;
                verts.Add(alongZ ? new Vector3(cx, sy, h) : new Vector3(cx, h, sy));
                uvs.Add(new Vector2(1f - u, v));
            }
        }

        int stride = segs + 1;
        for (int r = 0; r < rings - 1; r++)
        {
            for (int s = 0; s < segs; s++)
            {
                int i0 = r * stride + s;
                int i1 = i0 + 1;
                int i2 = (r + 1) * stride + s;
                int i3 = i2 + 1;
                if (alongZ)
                {
                    tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    tris.Add(i1); tris.Add(i2); tris.Add(i3);
                }
                else
                {
                    tris.Add(i0); tris.Add(i1); tris.Add(i2);
                    tris.Add(i1); tris.Add(i3); tris.Add(i2);
                }
            }
        }

        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, assetPath);
    }

    // ==================== 静态审计与截图 ====================

    class WP06PAuditSnapshot
    {
        public int totalGameObjects;
        public int udonBehaviourCount;
        public int vrcPickupCount;
        public int vrcObjectSyncCount;
        public int vrcStationCount;
        public int audioSourceCount;
        public int materialAssetCount;
        public int networkIdCount;
        public bool vendingPoolCoLocated;
        public int vendingPoolCap;
        public int vendingButtonCount;
        public int standaloneItemCount;
        public int emergencyFallbacksValid2026;
        public int emergencyFallbacksValid2126;
        public bool flashlightShadowsNone;
        public int fontFallbackCount;
        public string[] unsupportedCustomMonoBehaviours;
        public string[] nullCriticalRefs;
    }

    static WP06PAuditSnapshot CollectAuditSnapshot()
    {
        var udonBehavs = UnityEngine.Object.FindObjectsOfType<UdonBehaviour>(true);
        var pickups = UnityEngine.Object.FindObjectsOfType<VRCPickup>(true);
        var objSyncs = UnityEngine.Object.FindObjectsOfType<VRCObjectSync>(true);
        var stations = UnityEngine.Object.FindObjectsOfType<VRC.SDK3.Components.VRCStation>(true);
        var audioSources = UnityEngine.Object.FindObjectsOfType<AudioSource>(true);
        var sceneDesc = UnityEngine.Object.FindObjectOfType<VRCSceneDescriptor>(true);

        var vendCtrl = UnityEngine.Object.FindObjectsOfType<VendingMachineController>(true).FirstOrDefault();
        var recoveryCtrl = UnityEngine.Object.FindObjectsOfType<SpawnRecoveryController>(true).FirstOrDefault();
        var registry = UnityEngine.Object.FindObjectsOfType<StationItemRegistry>(true).FirstOrDefault();
        var eraCtrl = UnityEngine.Object.FindObjectsOfType<TokyoEraController>(true).FirstOrDefault();
        var audioCtrl = UnityEngine.Object.FindObjectsOfType<LocalAudioSettings>(true).FirstOrDefault();
        var personalMenu = UnityEngine.Object.FindObjectsOfType<PersonalMenuController>(true).FirstOrDefault();
        var cardReader = UnityEngine.Object.FindObjectsOfType<StationCardReaderFacility>(true).FirstOrDefault();
        var recycleBin = UnityEngine.Object.FindObjectsOfType<StationRecycleBin>(true).FirstOrDefault();
        var allItems = UnityEngine.Object.FindObjectsOfType<StationInteractableItem>(true);

        var nullRefs = new List<string>();
        if (vendCtrl == null) nullRefs.Add("VendingMachineController");
        else
        {
            if (vendCtrl.drinkPool == null) nullRefs.Add("vendCtrl.drinkPool");
            if (vendCtrl.recycleBin == null) nullRefs.Add("vendCtrl.recycleBin");
            if (vendCtrl.pooledDrinks == null || vendCtrl.pooledDrinks.Length != 4) nullRefs.Add("vendCtrl.pooledDrinks!=4");
            else
            {
                for (int i = 0; i < vendCtrl.pooledDrinks.Length; i++)
                {
                    var d = vendCtrl.pooledDrinks[i];
                    if (d == null || d.canBodyMesh == null || d.bottleBodyMesh == null || d.drinkTypeMaterials == null || d.drinkTypeMaterials.Length != 4)
                        nullRefs.Add("pooledDrink_" + i + "_Incomplete");
                }
            }
        }
        if (recoveryCtrl == null || recoveryCtrl.eraController == null) nullRefs.Add("recoveryCtrl.eraController");
        if (registry == null || registry.standaloneItems == null || registry.standaloneItems.Length < 5) nullRefs.Add("itemRegistry.standaloneItems");
        if (eraCtrl == null || eraCtrl.itemRegistry == null) nullRefs.Add("eraCtrl.itemRegistry");
        if (personalMenu == null || personalMenu.itemRegistry == null) nullRefs.Add("personalMenu.itemRegistry");
        if (cardReader == null || cardReader.icCardItem == null || cardReader.ticketItem == null) nullRefs.Add("cardReader.items");
        if (recycleBin == null || recycleBin.vending2026 == null) nullRefs.Add("recycleBin.vending2026");
        if (audioCtrl == null || audioCtrl.canOpenClip == null || audioCtrl.bottleCapClip == null ||
            audioCtrl.drinkSipClip == null || audioCtrl.paperRustleClip == null || audioCtrl.flashlightClickClip == null ||
            audioCtrl.icCardBeepClip == null || audioCtrl.ticketPunchClip == null || audioCtrl.recycleChimeClip == null)
            nullRefs.Add("audioCtrl.wp06pClips");

        // 在两时代激活状态下分别静态校验全部备用安全点
        int valid2026 = 0, valid2126 = 0;
        var worldRoot = GameObject.Find("WorldRoot");
        var era2026Go = worldRoot != null ? worldRoot.transform.Find("Era2026")?.gameObject : null;
        var era2126Go = worldRoot != null ? worldRoot.transform.Find("Era2126")?.gameObject : null;
        if (recoveryCtrl != null && recoveryCtrl.verifiedEmergencyFallbacks != null && era2026Go != null && era2126Go != null)
        {
            era2026Go.SetActive(true); era2126Go.SetActive(false); Physics.SyncTransforms();
            foreach (var tf in recoveryCtrl.verifiedEmergencyFallbacks)
                if (tf != null && recoveryCtrl.IsPositionSafeInEra(tf.position, 2026)) valid2026++;

            era2026Go.SetActive(false); era2126Go.SetActive(true); Physics.SyncTransforms();
            foreach (var tf in recoveryCtrl.verifiedEmergencyFallbacks)
                if (tf != null && recoveryCtrl.IsPositionSafeInEra(tf.position, 2126)) valid2126++;

            era2026Go.SetActive(true); era2126Go.SetActive(false); Physics.SyncTransforms();
        }

        var flashlight = allItems.FirstOrDefault(x => x.itemKind == StationInteractableItem.KIND_FLASHLIGHT);
        bool flashShadowsNone = flashlight != null && flashlight.flashlightSpotLight != null && flashlight.flashlightSpotLight.shadows == LightShadows.None;

        var font = AssetDatabase.LoadAssetAtPath<Font>(MatDir + "/TokyoUiOsFont.fontsettings");
        int fontNamesCount = (font != null && font.fontNames != null) ? font.fontNames.Length : 0;

        var unsupported = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true)
            .Where(mb => mb != null)
            .Select(mb => mb.GetType().FullName)
            .Where(fn => !fn.StartsWith("UnityEngine.") && !fn.StartsWith("VRC.") && !fn.StartsWith("TMPro.") && !fn.StartsWith("TokyoPlatform.Udon."))
            .Distinct().ToArray();

        int vendBtnCount = vendCtrl != null ? vendCtrl.GetComponentsInChildren<VendingSelectButton>(true).Length : 0;

        return new WP06PAuditSnapshot
        {
            totalGameObjects = UnityEngine.Object.FindObjectsOfType<Transform>(true).Length,
            udonBehaviourCount = udonBehavs.Length,
            vrcPickupCount = pickups.Length,
            vrcObjectSyncCount = objSyncs.Length,
            vrcStationCount = stations.Length,
            audioSourceCount = audioSources.Length,
            materialAssetCount = Directory.GetFiles(Path.GetFullPath(MatDir), "*.mat", SearchOption.AllDirectories).Length,
            networkIdCount = sceneDesc?.NetworkIDCollection?.Count ?? 0,
            vendingPoolCoLocated = vendCtrl != null && vendCtrl.drinkPool != null && vendCtrl.drinkPool.gameObject == vendCtrl.gameObject,
            vendingPoolCap = vendCtrl?.drinkPool?.Pool?.Length ?? 0,
            vendingButtonCount = vendBtnCount,
            standaloneItemCount = allItems.Length,
            emergencyFallbacksValid2026 = valid2026,
            emergencyFallbacksValid2126 = valid2126,
            flashlightShadowsNone = flashShadowsNone,
            fontFallbackCount = fontNamesCount,
            unsupportedCustomMonoBehaviours = unsupported,
            nullCriticalRefs = nullRefs.ToArray()
        };
    }

    static void CaptureWP06PScreenshots()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var worldRoot = GameObject.Find("WorldRoot");
        var era2026Go = worldRoot != null ? worldRoot.transform.Find("Era2026")?.gameObject : null;
        var era2126Go = worldRoot != null ? worldRoot.transform.Find("Era2126")?.gameObject : null;
        var vendCtrl = UnityEngine.Object.FindObjectsOfType<VendingMachineController>(true).First();
        var menuCtrl = UnityEngine.Object.FindObjectsOfType<PersonalMenuController>(true).First();
        var locMgr = UnityEngine.Object.FindObjectsOfType<LocalizationManager>(true).First();
        var perfCtrl = UnityEngine.Object.FindObjectsOfType<PerformanceController>(true).First();
        var allItems = UnityEngine.Object.FindObjectsOfType<StationInteractableItem>(true);

        var camGo = new GameObject("__WP06P_CaptureCam");
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.04f;
        cam.farClipPlane = 1200f;
        cam.allowHDR = true;
        cam.allowMSAA = true;

        try
        {
            era2026Go.SetActive(true);
            era2126Go.SetActive(false);

            // 1. 车站终端不锈钢托盘特写（2026 车票 + KOENJI PASS 交通卡 + 雕刻应急手电筒）
            var trayTf = GameObject.Find("WorldRoot/SharedInteraction/StationInfoTerminal/TerminalItemTray")?.transform;
            var trayCenter = trayTf != null ? trayTf.TransformPoint(new Vector3(0f, 0.83f, 0.215f)) : new Vector3(-1.62f, 0.83f, 8.40f);
            var trayCamPos = trayTf != null ? trayTf.TransformPoint(new Vector3(0f, 1.24f, 0.72f)) : new Vector3(-1.76f, 1.24f, 8.92f);
            RenderShot(cam, trayCamPos, trayCenter, 44f,
                Path.Combine(ShotDir, "props-tray-2026.png"));

            // 2. 2026 售货机（4款饮品）+ 雕刻绿茶罐/矿泉水瓶 + 紧邻原版回收箱
            if (vendCtrl.pooledDrinks != null && vendCtrl.pooledDrinks.Length >= 2)
            {
                var d0 = vendCtrl.pooledDrinks[0];
                var d1 = vendCtrl.pooledDrinks[1];
                d0.gameObject.SetActive(true);
                d0.syncedDrinkType = VendingDrinkItem.VARIANT_GREENTEA;
                d0.syncedConsumeStage = VendingDrinkItem.STAGE_OPENED;
                d0.transform.position = new Vector3(-0.32f, 0.96f, 5.48f);
                d0.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                d0.bodyMeshFilter.sharedMesh = d0.canBodyMesh;
                d0.bodyRenderer.sharedMaterial = d0.drinkTypeMaterials[0];
                if (d0.canTabClosedObj != null) d0.canTabClosedObj.SetActive(false);
                if (d0.canTabOpenedObj != null) d0.canTabOpenedObj.SetActive(true);

                d1.gameObject.SetActive(true);
                d1.syncedDrinkType = VendingDrinkItem.VARIANT_WATER_BOTTLE;
                d1.syncedConsumeStage = VendingDrinkItem.STAGE_SEALED;
                d1.transform.position = new Vector3(-0.32f, 0.96f, 5.66f);
                d1.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                d1.bodyMeshFilter.sharedMesh = d1.bottleBodyMesh;
                d1.bodyRenderer.sharedMaterial = d1.drinkTypeMaterials[3];
                if (d1.bottleCapClosedObj != null) d1.bottleCapClosedObj.SetActive(true);
                if (d1.canTabClosedObj != null) d1.canTabClosedObj.SetActive(false);
            }
            Canvas.ForceUpdateCanvases();
            RenderShot(cam, new Vector3(-1.78f, 1.26f, 5.38f), new Vector3(-0.32f, 0.98f, 5.10f), 50f,
                Path.Combine(ShotDir, "vending-recycle-2026.png"));
            if (vendCtrl.pooledDrinks != null && vendCtrl.pooledDrinks.Length >= 2)
            {
                vendCtrl.pooledDrinks[0].gameObject.SetActive(false);
                vendCtrl.pooledDrinks[1].gameObject.SetActive(false);
            }

            // 3. 原版 z=8.00 立柱壁挂式 IC 卡 / 车票感应验票机特写
            RenderShot(cam, new Vector3(-1.05f, 1.24f, 8.22f), new Vector3(-0.20f, 1.12f, 8.00f), 45f,
                Path.Combine(ShotDir, "card-reader-pillar-2026.png"));

            // 4. 2026 原版南侧候车长椅上的展开报纸特写
            var paper = allItems.FirstOrDefault(x => x.itemKind == StationInteractableItem.KIND_NEWSPAPER);
            if (paper != null)
            {
                if (paper.visualStateA != null) paper.visualStateA.SetActive(false);
                if (paper.visualStateB != null) paper.visualStateB.SetActive(true);
            }
            RenderShot(cam, new Vector3(-0.88f, 0.98f, -3.72f), new Vector3(-0.46f, 0.48f, -3.72f), 48f,
                Path.Combine(ShotDir, "newspaper-bench-2026.png"));

            // 5. 2126 百年废墟：遗留旧照片（正面）+ 跨时代应急手电筒开启照明实拍
            era2026Go.SetActive(false);
            era2126Go.SetActive(true);
            var sun = GameObject.Find("DirectionalLight_Sun")?.GetComponent<Light>();
            if (sun != null) { sun.color = new Color(0.84f, 0.92f, 0.88f); sun.intensity = 0.72f; }
            var flash = allItems.FirstOrDefault(x => x.itemKind == StationInteractableItem.KIND_FLASHLIGHT);
            if (flash != null)
            {
                if (flash.flashlightSpotLight != null) flash.flashlightSpotLight.enabled = true;
                if (flash.flashlightBeamMesh != null) flash.flashlightBeamMesh.SetActive(true);
                if (flash.flashlightLensRenderer != null && flash.lensOnMat != null) flash.flashlightLensRenderer.sharedMaterial = flash.lensOnMat;
            }
            var era2126CamPos = trayTf != null ? trayTf.TransformPoint(new Vector3(-0.25f, 1.32f, 0.96f)) : new Vector3(-2.12f, 1.28f, 9.05f);
            RenderShot(cam, era2126CamPos, trayCenter, 48f,
                Path.Combine(ShotDir, "era2126-photo-flashlight.png"));

            // 6. 个人菜单「多人」页 UI 预览（严格显示「待运行采样 (-- FPS)」，绝不伪造 90 FPS）
            era2026Go.SetActive(true);
            era2126Go.SetActive(false);
            if (sun != null) { sun.color = new Color(1.0f, 0.85f, 0.70f); sun.intensity = 1.25f; }
            var panel = menuCtrl.menuPanelRoot;
            panel.transform.position = new Vector3(-2.36f, 1.50f, 8.92f);
            panel.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            panel.SetActive(true);
            perfCtrl.currentFps = 0f; // 明确区分 Editor UI 预览与运行时真实采样
            perfCtrl.currentFrameTimeMs = 0f;
            locMgr.SetLanguage(0);
            menuCtrl.SelectTab(PersonalMenuController.TAB_MULTI);
            Canvas.ForceUpdateCanvases();
            RenderShot(cam, new Vector3(-2.36f, 1.50f, 9.88f), new Vector3(-2.36f, 1.50f, 8.92f), 48f,
                Path.Combine(ShotDir, "menu-multiplayer-wp06p-preview.png"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(camGo);
            // 不保存临时截图摆放状态
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
    }

    static void RefreshOfficialNetworkIDs()
    {
        var sceneDesc = UnityEngine.Object.FindObjectOfType<VRCSceneDescriptor>(true);
        if (sceneDesc == null) return;
        if (sceneDesc.NetworkIDCollection != null)
        {
            sceneDesc.NetworkIDCollection.RemoveAll(pair =>
            {
                if (pair == null || pair.gameObject == null) return true;
                var currentTypes = VRC.SDKBase.Network.NetworkIDAssignment.GetSerializedTypes(pair.gameObject);
                if (pair.SerializedTypeNames == null || currentTypes == null) return true;
                if (pair.SerializedTypeNames.Count != currentTypes.Count) return true;
                for (int k = 0; k < currentTypes.Count; k++)
                    if (pair.SerializedTypeNames[k] != currentTypes[k]) return true;
                return false;
            });
        }
        VRC.SDKBase.Network.NetworkIDAssignment.ConfigureNetworkIDs(
            sceneDesc, out List<VRC.SDKBase.Network.NetworkIDAssignment.SetErrorLocation> netErrors);
        if (netErrors != null && netErrors.Count > 0)
        {
            foreach (var ne in netErrors) Debug.LogError("[WP06P] NetworkID error: " + ne);
            throw new InvalidOperationException("NetworkIDAssignment reported " + netErrors.Count + " error(s).");
        }
        EditorUtility.SetDirty(sceneDesc);
        Debug.Log("[WP06P] Official NetworkIDAssignment succeeded cleanly. Total NetworkIDs=" + (sceneDesc.NetworkIDCollection?.Count ?? 0));
    }

    // ==================== 通用辅助 ====================

    static GameObject CreateBoxPart(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool withCollider = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        if (!withCollider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    static GameObject CreateCylinderPart(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    static Text AddUiText(Transform parent, string name, Vector2 pos, Vector2 size, int fontSize, Color color, string text)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        var font = AssetDatabase.LoadAssetAtPath<Font>(MatDir + "/TokyoUiOsFont.fontsettings");
        t.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = fontSize;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = color;
        t.text = text;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        var rt = t.rectTransform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return t;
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

    static T GetOrAddUdon<T>(GameObject go) where T : UdonSharpBehaviour
    {
        var existing = go.GetComponent<T>();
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

    static Material GetOrCreatePbrMat(string name, Color col, float metallic, float gloss)
    {
        var p = MatDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (mat == null) { mat = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(mat, p); }
        mat.color = col;
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Glossiness", gloss);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material GetOrCreateTexturedPbrMat(string name, string texPath, float metallic, float gloss)
    {
        var p = MatDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (mat == null) { mat = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(mat, p); }
        mat.color = Color.white;
        mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Glossiness", gloss);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material GetOrCreateEmissiveMat(string name, Color col, float intensity)
    {
        var p = MatDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (mat == null) { mat = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(mat, p); }
        mat.color = col;
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", col * intensity);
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

    static Material GetOrCreateBeamMat(string name)
    {
        var p = MatDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (mat == null) { mat = new Material(Shader.Find("Sprites/Default")); AssetDatabase.CreateAsset(mat, p); }
        mat.color = new Color(1.0f, 0.96f, 0.84f, 0.085f);
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
