// WP-06UI 增量场景装配、回归修复联调、幂等静态审计与三语/多页/效果截图脚本。
// 严格遵循：
// 1. 不重新导入车站模型，不覆盖已有车站几何、座椅与售货机基础布局。
// 2. 增量升级：单一权威售货机对象池（VRCObjectPool 同物体）、饮料类型同步映射、
//    LocalAudioSettings + 原创 CC0 音频源、PerformanceController、LocalizationManager、
//    LocalSettingsController (PlayerData v1)、个人便携空间菜单 (WorldSpace Canvas + VRCUiShape)
//    及车站公共终端三语铭牌切换。
// 3. 连续执行两次 100% 幂等，不产生重复 UI / UdonBehaviour / 材质 / 控制器。
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using VRC.SDK3.Components;
using VRC.Udon;
using TokyoPlatform.Udon;

public static class WP06UISceneAssembler
{
    const string RootDir = "Assets/TokyoPlatform";
    const string ScenePath = RootDir + "/Scenes/TokyoPlatformXR.unity";
    const string MatDir = RootDir + "/Materials";
    const string UiTexDir = RootDir + "/Textures/UI";
    const string AudioDir = RootDir + "/Audio";
    const string LogDir = @"E:\TokyoPlatformXR\logs\WP-06UI";
    const string ShotDir = @"E:\TokyoPlatformXR\logs\WP-06UI\screenshots";

    static readonly string[] AllUdonScripts =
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
    };

    // 设计规范色彩（docs/UI-DESIGN-SYSTEM.md）
    static readonly Color C_SurfaceBase = Hex("#161B20", 0.96f);
    static readonly Color C_SurfaceCard = Hex("#1F262E", 0.96f);
    static readonly Color C_SurfaceControl = Hex("#28323C", 1.0f);
    static readonly Color C_SurfaceDisabled = Hex("#1B2127", 0.90f);
    static readonly Color C_AccentGreen = Hex("#2F7D57", 1.0f);
    static readonly Color C_AccentAmber = Hex("#C67D38", 1.0f);
    static readonly Color C_TextPrimary = Hex("#F2EFE9", 1.0f);
    static readonly Color C_TextSecondary = Hex("#AAB4BC", 1.0f);
    static readonly Color C_TextDisabled = Hex("#626C75", 1.0f);
    static readonly Color C_Border = Hex("#343F4A", 1.0f);

    static Font _cachedUiFont;

    static Font GetUiFont()
    {
        if (_cachedUiFont != null) return _cachedUiFont;
        const string fontAssetPath = MatDir + "/TokyoUiOsFont.fontsettings";
        var existing = AssetDatabase.LoadAssetAtPath<Font>(fontAssetPath);
        if (existing != null)
        {
            _cachedUiFont = existing;
            return _cachedUiFont;
        }

        // 创建持久化 OS 字体名称回退资产（仅记录系统字体名，不复制任何受版权保护字体文件）
        var osFont = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei UI", "Yu Gothic UI", "Meiryo", "Segoe UI", "Arial" }, 24);
        if (osFont != null)
        {
            osFont.hideFlags = HideFlags.None;
            AssetDatabase.CreateAsset(osFont, fontAssetPath);
            if (osFont.material != null && !AssetDatabase.Contains(osFont.material))
            {
                osFont.material.hideFlags = HideFlags.None;
                osFont.material.name = "TokyoUiOsFont_Mat";
                AssetDatabase.AddObjectToAsset(osFont.material, osFont);
                if (osFont.material.mainTexture != null && !AssetDatabase.Contains(osFont.material.mainTexture))
                {
                    osFont.material.mainTexture.hideFlags = HideFlags.None;
                    osFont.material.mainTexture.name = "TokyoUiOsFont_Atlas";
                    AssetDatabase.AddObjectToAsset(osFont.material.mainTexture, osFont);
                }
            }
            AssetDatabase.SaveAssets();
            _cachedUiFont = AssetDatabase.LoadAssetAtPath<Font>(fontAssetPath);
            if (_cachedUiFont != null) return _cachedUiFont;
        }
        _cachedUiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return _cachedUiFont;
    }

    public static void PrepareAllUdonAndMedia()
    {
        Directory.CreateDirectory(LogDir);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // 配置三语铭牌纹理
        string[] plaques =
        {
            "StationTerminalPlaque_zh.png", "StationTerminalPlaque_ja.png", "StationTerminalPlaque_en.png",
            "StationGuideBoard_zh.png", "StationGuideBoard_ja.png", "StationGuideBoard_en.png"
        };
        foreach (var pName in plaques)
        {
            var imp = AssetImporter.GetAtPath(UiTexDir + "/" + pName) as TextureImporter;
            if (imp != null)
            {
                imp.sRGBTexture = true;
                imp.maxTextureSize = 2048;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
        }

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

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        UdonSharp.Compiler.UdonSharpCompilerV1.CompileSync(new UdonSharp.Compiler.UdonSharpCompileOptions { IsEditorBuild = true });
        Debug.Log("[WP06UI] All 17 UdonSharp program assets & media prepared and compiled.");
    }

    public static void AssembleWP06UI()
    {
        Directory.CreateDirectory(LogDir);
        UdonSharp.Compiler.UdonSharpCompilerV1.CompileSync(new UdonSharp.Compiler.UdonSharpCompileOptions { IsEditorBuild = true });

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var worldRoot = GameObject.Find("WorldRoot");
        if (worldRoot == null) throw new InvalidOperationException("WorldRoot missing!");

        var worldControllerGo = FindOrCreateChild(worldRoot, "WorldController");
        var spawnRecoveryGo = FindOrCreateChild(worldRoot, "SpawnAndRecovery");
        var era2026Go = FindOrCreateChild(worldRoot, "Era2026");
        var era2126Go = FindOrCreateChild(worldRoot, "Era2126");
        var sharedInteractionGo = FindOrCreateChild(worldRoot, "SharedInteraction");
        var localSettingsGo = FindOrCreateChild(worldRoot, "LocalSettings");
        var audioSystemGo = FindOrCreateChild(worldRoot, "AudioSystem");
        var perfGo = FindOrCreateChild(worldRoot, "PerformanceController");
        var sun = GameObject.Find("DirectionalLight_Sun")?.GetComponent<Light>();

        // ---- 1. LocalizationManager（挂载在 LocalSettings 根） ----
        var locMgr = GetOrAddUdon<LocalizationManager>(localSettingsGo);
        locMgr.currentLanguage = LocalizationManager.LANG_ZH;
        UdonSharpEditorUtility.CopyProxyToUdon(locMgr);

        // ---- 2. LocalAudioSettings + 实际 CC0 程序化音源 ----
        var audioCtrl = BuildAudioSystem(audioSystemGo);

        // ---- 3. PerformanceController（真实阴影/雾效 + 平滑 FPS） ----
        var perfCtrl = GetOrAddUdon<PerformanceController>(perfGo);
        perfCtrl.mainDirectionalLight = sun;
        perfCtrl.qualityPresetIndex = PerformanceController.PRESET_HIGH;
        perfCtrl.shadowsEnabled = true;
        perfCtrl.fogEnabled = true;
        perfCtrl.showFpsHud = true;

        // ---- 4. 回归修复 2026 售货机单一权威对象池 + 饮料类型同步材质映射 ----
        var vendCtrl = UpgradeVending2026Authoritative(era2026Go, audioCtrl);

        // ---- 5. 获取现有核心控制器 ----
        var eraCtrl = worldControllerGo.GetUdonSharpComponent<TokyoEraController>();
        var localSettings = GetOrAddUdon<LocalSettingsController>(localSettingsGo);
        var recoveryCtrl = spawnRecoveryGo.GetUdonSharpComponent<SpawnRecoveryController>();

        // ---- 6. 升级个人便携空间菜单（WorldSpace Canvas + VRCUiShape + VR 手腕胶囊） ----
        var personalMenu = BuildPersonalPortableMenu(localSettingsGo, eraCtrl, localSettings, locMgr, audioCtrl, perfCtrl, vendCtrl);
        perfCtrl.personalMenu = personalMenu;
        UdonSharpEditorUtility.CopyProxyToUdon(perfCtrl);

        // ---- 7. 升级车站公共信息终端（真实三语铭牌切换 + 打开个人菜单按钮） ----
        var termCtrl = UpgradeStationTerminalTrilingual(sharedInteractionGo, eraCtrl, localSettings, locMgr, personalMenu, audioCtrl, out var guideBoardGo, out var extraHintGos);

        // ---- 8. 联调绑定 LocalSettingsController (PlayerData v1) ----
        localSettings.localization = locMgr;
        localSettings.audioSettings = audioCtrl;
        localSettings.performanceController = perfCtrl;
        localSettings.eraController = eraCtrl;
        localSettings.spawnRecovery = recoveryCtrl;
        localSettings.terminalController = termCtrl;
        localSettings.personalMenuController = personalMenu;
        localSettings.localGuideObjects = new[] { guideBoardGo };
        localSettings.photoModeExtraHints = extraHintGos;
        localSettings.languageIndex = LocalizationManager.LANG_ZH;
        localSettings.photoModeEnabled = false;
        localSettings.showInstructions = true;
        localSettings.comfortPreference = 0;
        localSettings.seatInteractionEnabled = true;
        UdonSharpEditorUtility.CopyProxyToUdon(localSettings);

        // ---- 9. 联调绑定 TokyoEraController ----
        eraCtrl.vendingMachine2026 = vendCtrl;
        eraCtrl.terminalController = termCtrl;
        eraCtrl.personalMenuController = personalMenu;
        eraCtrl.performanceController = perfCtrl;
        eraCtrl.audioSettings = audioCtrl;
        UdonSharpEditorUtility.CopyProxyToUdon(eraCtrl);

        // 恢复默认 2026 状态
        era2026Go.SetActive(true);
        era2126Go.SetActive(false);

        // ---- 10. 清理失效/类型变更的旧 NetworkID 并通过官方 NetworkIDAssignment 重新分配校验 ----
        var sceneDesc = UnityEngine.Object.FindObjectOfType<VRCSceneDescriptor>(true);
        if (sceneDesc != null)
        {
            if (sceneDesc.NetworkIDCollection != null)
            {
                // 移除因组件架构升级（如 VRCObjectPool 合并至同物体、新增本地控制器）导致失效或类型不匹配的旧条目
                sceneDesc.NetworkIDCollection.RemoveAll(pair =>
                {
                    if (pair == null || pair.gameObject == null) return true;
                    var currentTypes = VRC.SDKBase.Network.NetworkIDAssignment.GetSerializedTypes(pair.gameObject);
                    if (pair.SerializedTypeNames == null || currentTypes == null) return true;
                    if (pair.SerializedTypeNames.Count != currentTypes.Count) return true;
                    for (int k = 0; k < currentTypes.Count; k++)
                    {
                        if (pair.SerializedTypeNames[k] != currentTypes[k]) return true;
                    }
                    return false;
                });
            }
            VRC.SDKBase.Network.NetworkIDAssignment.ConfigureNetworkIDs(
                sceneDesc, out List<VRC.SDKBase.Network.NetworkIDAssignment.SetErrorLocation> netErrors);
            if (netErrors != null && netErrors.Count > 0)
            {
                foreach (var ne in netErrors) Debug.LogError("[WP06UI] NetworkID error: " + ne);
                throw new InvalidOperationException("NetworkIDAssignment reported " + netErrors.Count + " error(s).");
            }
            EditorUtility.SetDirty(sceneDesc);
            Debug.Log("[WP06UI] Official NetworkIDAssignment succeeded cleanly. Total NetworkIDs=" + (sceneDesc.NetworkIDCollection?.Count ?? 0));
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.Refresh();
        Debug.Log("[WP06UI] Incremental scene assembly saved successfully.");
    }

    public static void AuditIdempotencyAndCapture()
    {
        Directory.CreateDirectory(LogDir);
        Directory.CreateDirectory(ShotDir);

        // 两轮重复装配验证幂等性
        AssembleWP06UI();
        var s1 = CollectAuditSnapshot();
        AssembleWP06UI();
        var s2 = CollectAuditSnapshot();

        bool idempotent =
            s1.totalGameObjects == s2.totalGameObjects &&
            s1.udonBehaviourCount == s2.udonBehaviourCount &&
            s1.vrcUiShapeCount == s2.vrcUiShapeCount &&
            s1.vrcStationCount == s2.vrcStationCount &&
            s1.audioSourceCount == s2.audioSourceCount &&
            s1.materialAssetCount == s2.materialAssetCount;

        // 采集三语菜单截图、不同菜单页截图、以及实际设置效果截图（阴影关闭/性能档、摄影模式隐藏侧板）
        CaptureWP06UIScreenshots();

        var report = new
        {
            generatedAt = DateTime.Now.ToString("o"),
            idempotentOnRerun = idempotent,
            run1 = s1,
            run2 = s2
        };
        File.WriteAllText(Path.Combine(LogDir, "wp06ui-static-audit.json"),
            JsonConvert.SerializeObject(report, Formatting.Indented), Encoding.UTF8);

        Debug.Log($"[WP06UI] Audit complete: idempotent={idempotent}, udon={s2.udonBehaviourCount}, " +
                  $"uiShapes={s2.vrcUiShapeCount}, audioSources={s2.audioSourceCount}, " +
                  $"vendingPoolCoLocated={s2.vendingPoolCoLocatedWithController}, " +
                  $"nullRefs={s2.nullCriticalRefs.Length}, unsupportedMonos={s2.unsupportedCustomMonoBehaviours.Length}");

        if (!idempotent || s2.nullCriticalRefs.Length > 0 || s2.unsupportedCustomMonoBehaviours.Length > 0 || !s2.vendingPoolCoLocatedWithController)
        {
            throw new InvalidOperationException("WP06UI Static Audit FAILED! Check wp06ui-static-audit.json.");
        }
    }

    public static void BuildWP06UIVrcw()
    {
        WP06BBuildGate.RunBuildForScene(ScenePath, Path.Combine(LogDir, "build-wp06ui-world.log"), false);
    }

    // ==================== 子系统装配 ====================

    static LocalAudioSettings BuildAudioSystem(GameObject audioSystemGo)
    {
        var sourcesRoot = RecreateManagedChild(audioSystemGo, "ManagedAudioSources");

        var clipBreeze = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/amb_station_breeze.wav");
        var clipClick = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/sfx_ui_click.wav");
        var clipVend = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/sfx_vending_clunk.wav");
        var clipChime = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/sfx_era_chime.wav");

        var ambGo = new GameObject("Ambient_StationBreeze");
        ambGo.transform.SetParent(sourcesRoot.transform, false);
        var ambSrc = ambGo.AddComponent<AudioSource>();
        ambSrc.clip = clipBreeze;
        ambSrc.loop = true;
        ambSrc.playOnAwake = true;
        ambSrc.spatialBlend = 0f;
        ambSrc.volume = 0.85f * 0.75f;

        var sfxGo = new GameObject("SFX_Interaction");
        sfxGo.transform.SetParent(sourcesRoot.transform, false);
        var sfxSrc = sfxGo.AddComponent<AudioSource>();
        sfxSrc.playOnAwake = false;
        sfxSrc.spatialBlend = 0f;

        var cineGo = new GameObject("SFX_EraCinematic");
        cineGo.transform.SetParent(sourcesRoot.transform, false);
        var cineSrc = cineGo.AddComponent<AudioSource>();
        cineSrc.playOnAwake = false;
        cineSrc.spatialBlend = 0f;

        var audioCtrl = GetOrAddUdon<LocalAudioSettings>(audioSystemGo);
        audioCtrl.ambientSources = new[] { ambSrc };
        audioCtrl.sfxSource = sfxSrc;
        audioCtrl.cinematicSource = cineSrc;
        audioCtrl.uiClickClip = clipClick;
        audioCtrl.vendingDispenseClip = clipVend;
        audioCtrl.eraChimeClip = clipChime;
        audioCtrl.masterVolume = 0.85f;
        audioCtrl.ambientVolume = 0.75f;
        audioCtrl.sfxVolume = 0.80f;
        audioCtrl.cinematicVolume = 0.85f;
        UdonSharpEditorUtility.CopyProxyToUdon(audioCtrl);
        return audioCtrl;
    }

    static VendingMachineController UpgradeVending2026Authoritative(GameObject era2026Go, LocalAudioSettings audioCtrl)
    {
        var vendGo = era2026Go.transform.Find("VendingInteractive_2026")?.gameObject;
        if (vendGo == null) throw new InvalidOperationException("VendingInteractive_2026 missing in Era2026!");

        var vendCtrl = vendGo.GetUdonSharpComponent<VendingMachineController>();
        if (vendCtrl == null) throw new InvalidOperationException("VendingMachineController missing!");

        // 单一权威对象池：将 VRCObjectPool 直接挂在 VendingInteractive_2026 同物体上，共享唯一 Owner
        var oldPoolChild = vendGo.transform.Find("DrinkObjectPool");
        VRCObjectPool mainPool = vendGo.GetComponent<VRCObjectPool>();
        if (mainPool == null) mainPool = vendGo.AddComponent<VRCObjectPool>();

        var canMatTea = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/DrinkCan_GreenTea.mat");
        var canMatCoffee = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/DrinkCan_Coffee.mat");
        var canMatCider = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/DrinkCan_Cider.mat");
        var drinkMats = new[] { canMatTea, canMatCoffee, canMatCider };

        if (oldPoolChild != null)
        {
            var oldPoolComp = oldPoolChild.GetComponent<VRCObjectPool>();
            if (oldPoolComp != null) UnityEngine.Object.DestroyImmediate(oldPoolComp);
        }

        // 绑定 4 罐饮料的类型材质映射与 slotIndex（不同步 Material，仅同步 int syncedDrinkType）
        var poolObjs = new List<GameObject>();
        var items = new List<VendingDrinkItem>();
        if (vendCtrl.pooledDrinks != null)
        {
            for (int i = 0; i < vendCtrl.pooledDrinks.Length; i++)
            {
                var item = vendCtrl.pooledDrinks[i];
                if (item == null) continue;
                item.ownerVending = vendCtrl;
                item.drinkTypeMaterials = drinkMats;
                item.poolSlotIndex = i;
                item.syncedDrinkType = i % 3;
                item.syncedIsHeld = false;
                UdonSharpEditorUtility.CopyProxyToUdon(item);
                poolObjs.Add(item.gameObject);
                items.Add(item);
            }
        }

        mainPool.Pool = poolObjs.ToArray();
        vendCtrl.drinkPool = mainPool;
        vendCtrl.pooledDrinks = items.ToArray();
        vendCtrl.audioSettings = audioCtrl;
        UdonSharpEditorUtility.CopyProxyToUdon(vendCtrl);
        return vendCtrl;
    }

    static StationTerminalController UpgradeStationTerminalTrilingual(
        GameObject sharedInteractionGo,
        TokyoEraController eraCtrl,
        LocalSettingsController localSettings,
        LocalizationManager locMgr,
        PersonalMenuController personalMenu,
        LocalAudioSettings audioCtrl,
        out GameObject guideBoardGo,
        out GameObject[] extraHintGos)
    {
        var termGo = sharedInteractionGo.transform.Find("StationInfoTerminal")?.gameObject;
        if (termGo == null) throw new InvalidOperationException("StationInfoTerminal missing!");

        var termCtrl = termGo.GetUdonSharpComponent<StationTerminalController>();
        guideBoardGo = termGo.transform.Find("LocalGuideSideBoard")?.gameObject;
        var statusCanvas = termGo.transform.Find("StatusCanvas")?.gameObject;
        extraHintGos = statusCanvas != null ? new[] { statusCanvas } : Array.Empty<GameObject>();

        // 升级字体以支持动态中文/日文/英文文本
        var uiFont = GetUiFont();
        foreach (var t in termGo.GetComponentsInChildren<Text>(true))
        {
            t.font = uiFont;
        }

        // 准备三语高清主铭牌与操作说明板材质（0=ZH, 1=JA, 2=EN）
        var mainMats = new[]
        {
            GetOrCreateUnlitTexMat("JR_TerminalPlaque_zh", AssetDatabase.LoadAssetAtPath<Texture2D>(UiTexDir + "/StationTerminalPlaque_zh.png")),
            GetOrCreateUnlitTexMat("JR_TerminalPlaque_ja", AssetDatabase.LoadAssetAtPath<Texture2D>(UiTexDir + "/StationTerminalPlaque_ja.png")),
            GetOrCreateUnlitTexMat("JR_TerminalPlaque_en", AssetDatabase.LoadAssetAtPath<Texture2D>(UiTexDir + "/StationTerminalPlaque_en.png")),
        };
        var guideMats = new[]
        {
            GetOrCreateUnlitTexMat("JR_GuideBoard_zh", AssetDatabase.LoadAssetAtPath<Texture2D>(UiTexDir + "/StationGuideBoard_zh.png")),
            GetOrCreateUnlitTexMat("JR_GuideBoard_ja", AssetDatabase.LoadAssetAtPath<Texture2D>(UiTexDir + "/StationGuideBoard_ja.png")),
            GetOrCreateUnlitTexMat("JR_GuideBoard_en", AssetDatabase.LoadAssetAtPath<Texture2D>(UiTexDir + "/StationGuideBoard_en.png")),
        };

        var plaqueRenderer = termGo.transform.Find("BilingualLegendPlaque")?.GetComponent<MeshRenderer>();
        var guideRenderer = guideBoardGo?.transform.Find("GuideTextSurface")?.GetComponent<MeshRenderer>();
        if (plaqueRenderer != null) plaqueRenderer.sharedMaterial = mainMats[0];
        if (guideRenderer != null) guideRenderer.sharedMaterial = guideMats[0];

        // 重新映射终端底部按钮：将第 4 颗按钮改为「打开个人便携菜单」(actionId=7)，5=摄影, 6=说明, 7=三语切换
        RewireTermBtn(termGo, "Btn_Era2026",     0, "切换至 2026 / 2026年へ / Switch 2026", eraCtrl, localSettings, personalMenu, audioCtrl);
        RewireTermBtn(termGo, "Btn_Era2126",     1, "切换至 2126 / 2126年へ / Switch 2126", eraCtrl, localSettings, personalMenu, audioCtrl);
        RewireTermBtn(termGo, "Btn_Respawn",     2, "返回出生点 / 初期地点へ / Spawn",      eraCtrl, localSettings, personalMenu, audioCtrl);
        RewireTermBtn(termGo, "Btn_PhotoMode",   7, "个人便携菜单 / 個人メニュー / Menu",    eraCtrl, localSettings, personalMenu, audioCtrl);
        RewireTermBtn(termGo, "Btn_GuideToggle", 3, "摄影模式 / 写真モード / Photo Mode",   eraCtrl, localSettings, personalMenu, audioCtrl);
        RewireTermBtn(termGo, "Btn_Comfort",     4, "操作说明 / ガイド表示 / Guide",        eraCtrl, localSettings, personalMenu, audioCtrl);
        RewireTermBtn(termGo, "Btn_Language",    6, "三语切换 / 言語 / Language",           eraCtrl, localSettings, personalMenu, audioCtrl);

        termCtrl.eraController = eraCtrl;
        termCtrl.localSettings = localSettings;
        termCtrl.loc = locMgr;
        termCtrl.mainPlaqueRenderer = plaqueRenderer;
        termCtrl.mainPlaqueMats = mainMats;
        termCtrl.guideBoardRenderer = guideRenderer;
        termCtrl.guideBoardMats = guideMats;
        UdonSharpEditorUtility.CopyProxyToUdon(termCtrl);
        return termCtrl;
    }

    static void RewireTermBtn(
        GameObject termGo, string btnName, int actionId, string interactText,
        TokyoEraController eraCtrl, LocalSettingsController localSettings, PersonalMenuController personalMenu, LocalAudioSettings audioCtrl)
    {
        var t = termGo.transform.Find(btnName);
        if (t == null) return;
        var b = t.GetUdonSharpComponent<TerminalActionButton>();
        if (b == null) return;
        b.actionId = actionId;
        b.eraController = eraCtrl;
        b.localSettings = localSettings;
        b.personalMenu = personalMenu;
        b.audioSettings = audioCtrl;
        b.InteractionText = interactText;
        UdonSharpEditorUtility.CopyProxyToUdon(b);
    }

    // ==================== 个人便携空间菜单（10 大分类 + WorldSpace Canvas + VRCUiShape） ====================

    static PersonalMenuController BuildPersonalPortableMenu(
        GameObject localSettingsGo,
        TokyoEraController eraCtrl,
        LocalSettingsController localSettings,
        LocalizationManager locMgr,
        LocalAudioSettings audioCtrl,
        PerformanceController perfCtrl,
        VendingMachineController vendCtrl)
    {
        var menuHost = RecreateManagedChild(localSettingsGo, "PersonalPortableMenuSystem");
        var ctrl = menuHost.AddUdonSharpComponent<PersonalMenuController>();
        var backingUdon = UdonSharpEditorUtility.GetBackingUdonBehaviour(ctrl);

        // ---- 1. 主空间画布（980 x 620 @ scale 0.001 = 0.98m x 0.62m，官方 WorldSpace Canvas + VRCUiShape） ----
        var panelRoot = new GameObject("PersonalMenuCanvas");
        panelRoot.transform.SetParent(menuHost.transform, false);
        panelRoot.transform.position = new Vector3(-2.36f, 1.48f, 8.85f);
        panelRoot.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        panelRoot.transform.localScale = new Vector3(0.001f, 0.001f, 0.001f);

        var canvas = panelRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        panelRoot.AddComponent<GraphicRaycaster>();
        panelRoot.AddComponent<VRCUiShape>();

        var rootRt = panelRoot.GetComponent<RectTransform>();
        rootRt.sizeDelta = new Vector2(980f, 620f);

        // 外框描边 + 主底板
        AddPanelImage(panelRoot.transform, "OuterBorder", Vector2.zero, new Vector2(984f, 624f), C_Border);
        AddPanelImage(panelRoot.transform, "MainBg", Vector2.zero, new Vector2(980f, 620f), C_SurfaceBase);
        // 顶部日式铁路绿细饰条
        AddPanelImage(panelRoot.transform, "TopAccentLine", new Vector2(0f, 306f), new Vector2(980f, 8f), C_AccentGreen);

        // ---- 顶部状态栏 ----
        var headerBg = AddPanelImage(panelRoot.transform, "HeaderBar", new Vector2(0f, 272f), new Vector2(980f, 60f), C_SurfaceCard);
        var headerTitle = AddLabel(headerBg.transform, "HeaderTitle", new Vector2(-240f, 0f), new Vector2(460f, 44f), 24, FontStyle.Bold, TextAnchor.MiddleLeft, C_TextPrimary, "高圆寺站 · 个人菜单");
        var eraPillBg = AddPanelImage(headerBg.transform, "EraPill", new Vector2(115f, 0f), new Vector2(150f, 36f), C_AccentGreen);
        var headerEraPill = AddLabel(eraPillBg.transform, "EraPillTxt", Vector2.zero, new Vector2(142f, 32f), 18, FontStyle.Bold, TextAnchor.MiddleCenter, C_TextPrimary, "2026 现代");
        var headerFps = AddLabel(headerBg.transform, "HeaderFps", new Vector2(280f, 0f), new Vector2(165f, 36f), 17, FontStyle.Normal, TextAnchor.MiddleRight, C_TextSecondary, "90 FPS (11.1 ms)");
        var closeBtn = AddUiButton(headerBg.transform, "BtnClose", new Vector2(422f, 0f), new Vector2(110f, 38f), C_SurfaceControl, 17, "关闭 [M]", backingUdon, nameof(PersonalMenuController.CloseMenu), out var closeTxt);

        // ---- 左侧 10 项导航栏 ----
        var sideBg = AddPanelImage(panelRoot.transform, "Sidebar", new Vector2(-382f, -34f), new Vector2(216f, 548f), C_SurfaceCard);
        string[] tabEvents =
        {
            nameof(PersonalMenuController.OnTabExplore),
            nameof(PersonalMenuController.OnTabEnv),
            nameof(PersonalMenuController.OnTabGraphics),
            nameof(PersonalMenuController.OnTabAudio),
            nameof(PersonalMenuController.OnTabComfort),
            nameof(PersonalMenuController.OnTabPhoto),
            nameof(PersonalMenuController.OnTabArchive),
            nameof(PersonalMenuController.OnTabMulti),
            nameof(PersonalMenuController.OnTabSystem),
            nameof(PersonalMenuController.OnTabPerf),
        };
        string[] tabInitLabels = { "探索", "环境 [未开放]", "画质", "声音", "舒适度", "摄影", "图鉴 [未开放]", "多人", "系统", "性能" };
        var tabImgs = new Image[10];
        var tabTxts = new Text[10];
        for (int i = 0; i < 10; i++)
        {
            float y = 236f - i * 52f;
            var btn = AddUiButton(sideBg.transform, $"Tab_{i:D2}", new Vector2(0f, y), new Vector2(192f, 44f), i == 0 ? C_AccentGreen : C_SurfaceCard, 18, tabInitLabels[i], backingUdon, tabEvents[i], out tabTxts[i]);
            tabImgs[i] = btn.GetComponent<Image>();
            tabTxts[i].alignment = TextAnchor.MiddleLeft;
            tabTxts[i].rectTransform.anchoredPosition = new Vector2(10f, 0f);
            tabTxts[i].rectTransform.sizeDelta = new Vector2(170f, 40f);
            if (i == 1 || i == 6) tabTxts[i].color = C_TextDisabled;
        }

        // ---- 右侧主内容区（10 个独立页面） ----
        var contentContainer = new GameObject("ContentPages");
        contentContainer.transform.SetParent(panelRoot.transform, false);
        var contentRt = contentContainer.AddComponent<RectTransform>();
        contentRt.anchoredPosition = new Vector2(108f, -34f);
        contentRt.sizeDelta = new Vector2(736f, 548f);

        var pages = new GameObject[10];
        for (int i = 0; i < 10; i++)
        {
            var pg = new GameObject($"Page_{i:D2}");
            pg.transform.SetParent(contentContainer.transform, false);
            var prt = pg.AddComponent<RectTransform>();
            prt.anchoredPosition = Vector2.zero;
            prt.sizeDelta = new Vector2(736f, 548f);
            pg.SetActive(i == 0);
            pages[i] = pg;
        }

        // Page 0: Explore
        ctrl.exploreTitleText = AddPageHeader(pages[0].transform, "探索与时代切换");
        var expCard = AddPanelImage(pages[0].transform, "StatusCard", new Vector2(0f, 148f), new Vector2(696f, 96f), C_SurfaceCard);
        ctrl.exploreStatusText = AddLabel(expCard.transform, "ExploreStatus", Vector2.zero, new Vector2(656f, 80f), 20, FontStyle.Normal, TextAnchor.MiddleLeft, C_TextPrimary, "当前时代：2026 年");
        AddUiButton(pages[0].transform, "Btn2026", new Vector2(-178f, 46f), new Vector2(336f, 56f), C_AccentGreen, 19, "切换至 2026", backingUdon, nameof(PersonalMenuController.OnBtnSwitch2026), out ctrl.exploreBtn2026Text);
        AddUiButton(pages[0].transform, "Btn2126", new Vector2( 178f, 46f), new Vector2(336f, 56f), C_SurfaceControl, 19, "切换至 2126", backingUdon, nameof(PersonalMenuController.OnBtnSwitch2126), out ctrl.exploreBtn2126Text);
        AddUiButton(pages[0].transform, "BtnSpawn", new Vector2(0f, -26f), new Vector2(696f, 52f), C_SurfaceControl, 19, "返回出生点", backingUdon, nameof(PersonalMenuController.OnBtnReturnSpawn), out ctrl.exploreBtnSpawnText);
        var storyLocked = AddPanelImage(pages[0].transform, "StoryLocked", new Vector2(0f, -110f), new Vector2(696f, 62f), C_SurfaceDisabled);
        ctrl.exploreStoryLockedText = AddLabel(storyLocked.transform, "StoryLockedTxt", Vector2.zero, new Vector2(656f, 50f), 18, FontStyle.Normal, TextAnchor.MiddleLeft, C_TextDisabled, "故事模式 · 14.65s 演出（WP-07A 未开放）");

        // Page 1: Environment (Reserved)
        ctrl.envTitleText = AddPageHeader(pages[1].transform, "环境控制（WP-07B 未开放）");
        var envCard = AddPanelImage(pages[1].transform, "EnvCard", new Vector2(0f, 20f), new Vector2(696f, 320f), C_SurfaceDisabled);
        ctrl.envReservedDescText = AddLabel(envCard.transform, "EnvDesc", Vector2.zero, new Vector2(648f, 280f), 20, FontStyle.Normal, TextAnchor.UpperLeft, C_TextSecondary, "");

        // Page 2: Graphics
        ctrl.gfxTitleText = AddPageHeader(pages[2].transform, "本地画质设置");
        ctrl.gfxCurrentText = AddLabel(pages[2].transform, "GfxCur", new Vector2(0f, 178f), new Vector2(696f, 36f), 20, FontStyle.Bold, TextAnchor.MiddleLeft, C_TextPrimary, "当前配置：高画质");
        AddUiButton(pages[2].transform, "BtnGfxHigh", new Vector2(-236f, 114f), new Vector2(220f, 54f), C_AccentGreen, 17, "高画质", backingUdon, nameof(PersonalMenuController.OnBtnQualityHigh), out ctrl.gfxBtnHighText);
        AddUiButton(pages[2].transform, "BtnGfxBal",  new Vector2(   0f, 114f), new Vector2(220f, 54f), C_SurfaceControl, 17, "均衡", backingUdon, nameof(PersonalMenuController.OnBtnQualityBalanced), out ctrl.gfxBtnBalancedText);
        AddUiButton(pages[2].transform, "BtnGfxPerf", new Vector2( 236f, 114f), new Vector2(220f, 54f), C_SurfaceControl, 17, "性能", backingUdon, nameof(PersonalMenuController.OnBtnQualityPerf), out ctrl.gfxBtnPerfText);
        AddUiButton(pages[2].transform, "BtnShadows", new Vector2(-178f, 34f), new Vector2(336f, 52f), C_SurfaceControl, 18, "主方向光阴影：开", backingUdon, nameof(PersonalMenuController.OnBtnToggleShadows), out ctrl.gfxBtnShadowsText);
        AddUiButton(pages[2].transform, "BtnFog",     new Vector2( 178f, 34f), new Vector2(336f, 52f), C_SurfaceControl, 18, "站台大气雾效：开", backingUdon, nameof(PersonalMenuController.OnBtnToggleFog), out ctrl.gfxBtnFogText);
        var gfxNoteCard = AddPanelImage(pages[2].transform, "GfxNote", new Vector2(0f, -92f), new Vector2(696f, 130f), C_SurfaceDisabled);
        ctrl.gfxReservedNoteText = AddLabel(gfxNoteCard.transform, "GfxNoteTxt", Vector2.zero, new Vector2(656f, 108f), 17, FontStyle.Normal, TextAnchor.UpperLeft, C_TextSecondary, "");

        // Page 3: Audio (4 real sliders + test sound button)
        ctrl.audioTitleText = AddPageHeader(pages[3].transform, "本地声音设置");
        ctrl.sliderMaster = AddSliderRow(pages[3].transform, "RowMaster", 164f, "游戏总音量：85%", 0.85f, backingUdon, nameof(PersonalMenuController.OnSliderMasterChanged), out ctrl.audioMasterLabel);
        ctrl.sliderAmbient = AddSliderRow(pages[3].transform, "RowAmbient", 96f, "站台环境音：75%", 0.75f, backingUdon, nameof(PersonalMenuController.OnSliderAmbientChanged), out ctrl.audioAmbientLabel);
        ctrl.sliderSfx = AddSliderRow(pages[3].transform, "RowSfx", 28f, "交互音效：80%", 0.80f, backingUdon, nameof(PersonalMenuController.OnSliderSfxChanged), out ctrl.audioSfxLabel);
        ctrl.sliderCinematic = AddSliderRow(pages[3].transform, "RowCine", -40f, "时空提示音：85%", 0.85f, backingUdon, nameof(PersonalMenuController.OnSliderCinematicChanged), out ctrl.audioCinematicLabel);
        AddUiButton(pages[3].transform, "BtnTestAudio", new Vector2(0f, -110f), new Vector2(360f, 46f), C_AccentGreen, 18, "试听提示音", backingUdon, nameof(PersonalMenuController.OnBtnTestAudioChime), out ctrl.audioTestBtnText);
        var audioNoteCard = AddPanelImage(pages[3].transform, "AudioNote", new Vector2(0f, -186f), new Vector2(696f, 76f), C_SurfaceDisabled);
        ctrl.audioReservedNoteText = AddLabel(audioNoteCard.transform, "AudioNoteTxt", Vector2.zero, new Vector2(656f, 60f), 16, FontStyle.Normal, TextAnchor.MiddleLeft, C_TextSecondary, "");

        // Page 4: Comfort
        ctrl.comfortTitleText = AddPageHeader(pages[4].transform, "VR 舒适度与本地交互偏好");
        AddUiButton(pages[4].transform, "BtnComfort", new Vector2(0f, 146f), new Vector2(696f, 54f), C_SurfaceControl, 19, "转场舒适度偏好", backingUdon, nameof(PersonalMenuController.OnBtnCycleComfort), out ctrl.comfortModeBtnText);
        AddUiButton(pages[4].transform, "BtnGuide",   new Vector2(0f,  76f), new Vector2(696f, 54f), C_SurfaceControl, 19, "操作说明板", backingUdon, nameof(PersonalMenuController.OnBtnToggleGuide), out ctrl.comfortGuideBtnText);
        AddUiButton(pages[4].transform, "BtnSeats",   new Vector2(0f,   6f), new Vector2(696f, 54f), C_SurfaceControl, 19, "本地座椅互动", backingUdon, nameof(PersonalMenuController.OnBtnToggleSeats), out ctrl.comfortSeatBtnText);
        var comfCard = AddPanelImage(pages[4].transform, "ComfNote", new Vector2(0f, -106f), new Vector2(696f, 120f), C_SurfaceCard);
        ctrl.comfortNoteText = AddLabel(comfCard.transform, "ComfNoteTxt", Vector2.zero, new Vector2(656f, 100f), 17, FontStyle.Normal, TextAnchor.UpperLeft, C_TextSecondary, "");

        // Page 5: Photo
        ctrl.photoTitleText = AddPageHeader(pages[5].transform, "摄影与休闲模式");
        AddUiButton(pages[5].transform, "BtnPhotoToggle", new Vector2(-178f, 144f), new Vector2(336f, 54f), C_AccentGreen, 18, "摄影模式", backingUdon, nameof(PersonalMenuController.OnBtnTogglePhotoMode), out ctrl.photoModeBtnText);
        AddUiButton(pages[5].transform, "BtnHideMenu",    new Vector2( 178f, 144f), new Vector2(336f, 54f), C_SurfaceControl, 18, "隐藏个人菜单", backingUdon, nameof(PersonalMenuController.OnBtnHideMenuForPhoto), out ctrl.photoHideMenuBtnText);
        var spotCard = AddPanelImage(pages[5].transform, "PhotoSpotsCard", new Vector2(0f, -34f), new Vector2(696f, 250f), C_SurfaceCard);
        ctrl.photoSpotsText = AddLabel(spotCard.transform, "PhotoSpotsTxt", Vector2.zero, new Vector2(656f, 224f), 18, FontStyle.Normal, TextAnchor.UpperLeft, C_TextPrimary, "");

        // Page 6: Archive (Reserved)
        ctrl.archiveTitleText = AddPageHeader(pages[6].transform, "百年记忆与图鉴（WP-07G 未开放）");
        var arcCard = AddPanelImage(pages[6].transform, "ArcCard", new Vector2(0f, 20f), new Vector2(696f, 320f), C_SurfaceDisabled);
        ctrl.archiveReservedDescText = AddLabel(arcCard.transform, "ArcDesc", Vector2.zero, new Vector2(648f, 280f), 20, FontStyle.Normal, TextAnchor.UpperLeft, C_TextSecondary, "");

        // Page 7: Multiplayer
        ctrl.multiTitleText = AddPageHeader(pages[7].transform, "多人共享状态与公共设施");
        var multiCard = AddPanelImage(pages[7].transform, "MultiCard", new Vector2(0f, 120f), new Vector2(696f, 136f), C_SurfaceCard);
        ctrl.multiStatusText = AddLabel(multiCard.transform, "MultiStatusTxt", Vector2.zero, new Vector2(656f, 116f), 19, FontStyle.Normal, TextAnchor.UpperLeft, C_TextPrimary, "");
        AddUiButton(pages[7].transform, "BtnResetDrinks", new Vector2(0f, -4f), new Vector2(696f, 54f), C_SurfaceControl, 18, "回收 2026 饮料罐", backingUdon, nameof(PersonalMenuController.OnBtnResetVendingDrinks), out ctrl.multiResetDrinksBtnText);
        ctrl.multiNoteText = AddLabel(pages[7].transform, "MultiNote", new Vector2(0f, -84f), new Vector2(696f, 60f), 17, FontStyle.Normal, TextAnchor.UpperLeft, C_TextSecondary, "");

        // Page 8: System (Trilingual Switch + Reset Defaults + Credits)
        ctrl.systemTitleText = AddPageHeader(pages[8].transform, "系统、语言与关于");
        AddUiButton(pages[8].transform, "BtnLangZh", new Vector2(-236f, 146f), new Vector2(220f, 54f), C_AccentGreen, 20, "简体中文", backingUdon, nameof(PersonalMenuController.OnBtnLangZh), out ctrl.sysLangZhText);
        AddUiButton(pages[8].transform, "BtnLangJa", new Vector2(   0f, 146f), new Vector2(220f, 54f), C_SurfaceControl, 20, "日本語", backingUdon, nameof(PersonalMenuController.OnBtnLangJa), out ctrl.sysLangJaText);
        AddUiButton(pages[8].transform, "BtnLangEn", new Vector2( 236f, 146f), new Vector2(220f, 54f), C_SurfaceControl, 20, "English", backingUdon, nameof(PersonalMenuController.OnBtnLangEn), out ctrl.sysLangEnText);
        AddUiButton(pages[8].transform, "BtnResetDef", new Vector2(0f, 66f), new Vector2(696f, 52f), C_AccentAmber, 18, "恢复默认设置", backingUdon, nameof(PersonalMenuController.OnBtnResetDefaults), out ctrl.sysResetDefaultsText);
        var credCard = AddPanelImage(pages[8].transform, "CreditsCard", new Vector2(0f, -74f), new Vector2(696f, 180f), C_SurfaceCard);
        ctrl.sysHelpCreditsText = AddLabel(credCard.transform, "CreditsTxt", Vector2.zero, new Vector2(656f, 156f), 17, FontStyle.Normal, TextAnchor.UpperLeft, C_TextSecondary, "");

        // Page 9: Performance
        ctrl.perfTitleText = AddPageHeader(pages[9].transform, "性能监控与持久化状态");
        var perfCard = AddPanelImage(pages[9].transform, "PerfCard", new Vector2(0f, 66f), new Vector2(696f, 240f), C_SurfaceCard);
        ctrl.perfReadoutText = AddLabel(perfCard.transform, "PerfReadout", Vector2.zero, new Vector2(656f, 210f), 19, FontStyle.Normal, TextAnchor.UpperLeft, C_TextPrimary, "");
        AddUiButton(pages[9].transform, "BtnFpsToggle", new Vector2(0f, -104f), new Vector2(696f, 52f), C_SurfaceControl, 18, "顶栏显示实时 FPS", backingUdon, nameof(PersonalMenuController.OnBtnToggleFpsHud), out ctrl.perfFpsToggleText);

        // ---- 2. PCVR 左手腕轻量菜单胶囊（仅 IsUserInVR 时自动激活） ----
        var wristRoot = new GameObject("VRWristMenuPill");
        wristRoot.transform.SetParent(menuHost.transform, false);
        wristRoot.transform.localScale = new Vector3(0.00075f, 0.00075f, 0.00075f);
        var wCanvas = wristRoot.AddComponent<Canvas>();
        wCanvas.renderMode = RenderMode.WorldSpace;
        wristRoot.AddComponent<GraphicRaycaster>();
        wristRoot.AddComponent<VRCUiShape>();
        wristRoot.GetComponent<RectTransform>().sizeDelta = new Vector2(140f, 56f);
        AddUiButton(wristRoot.transform, "WristToggleBtn", Vector2.zero, new Vector2(132f, 48f), C_AccentGreen, 20, "菜单", backingUdon, nameof(PersonalMenuController.ToggleMenu), out ctrl.vrWristToggleText);
        wristRoot.SetActive(false);

        // 绑定 PersonalMenuController 全部字段
        ctrl.eraController = eraCtrl;
        ctrl.localSettings = localSettings;
        ctrl.loc = locMgr;
        ctrl.audioSettings = audioCtrl;
        ctrl.perfController = perfCtrl;
        ctrl.vending2026 = vendCtrl;
        ctrl.menuPanelRoot = panelRoot;
        ctrl.vrWristToggleRoot = wristRoot;
        ctrl.headerTitleText = headerTitle;
        ctrl.headerEraPillText = headerEraPill;
        ctrl.headerFpsText = headerFps;
        ctrl.headerCloseText = closeTxt;
        ctrl.tabButtonImages = tabImgs;
        ctrl.tabButtonLabels = tabTxts;
        ctrl.pageRoots = pages;
        ctrl.activeTab = PersonalMenuController.TAB_EXPLORE;
        ctrl.isMenuOpen = false;
        panelRoot.SetActive(false);

        UdonSharpEditorUtility.CopyProxyToUdon(ctrl);
        return ctrl;
    }

    // ==================== 静态审计与三语/多页/效果截图 ====================

    class WP06UIAuditSnapshot
    {
        public int totalGameObjects;
        public int udonBehaviourCount;
        public int vrcUiShapeCount;
        public int vrcStationCount;
        public int audioSourceCount;
        public int materialAssetCount;
        public bool vendingPoolCoLocatedWithController;
        public int vendingDrinkSyncedMatsBound;
        public string eraControllerSyncMode;
        public string localSettingsSyncMode;
        public string personalMenuSyncMode;
        public string[] unsupportedCustomMonoBehaviours;
        public string[] nullCriticalRefs;
    }

    static WP06UIAuditSnapshot CollectAuditSnapshot()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var udonBehavs = UnityEngine.Object.FindObjectsOfType<UdonBehaviour>(true);
        var uiShapes = UnityEngine.Object.FindObjectsOfType<VRCUiShape>(true);
        var stations = UnityEngine.Object.FindObjectsOfType<VRC.SDK3.Components.VRCStation>(true);
        var audioSources = UnityEngine.Object.FindObjectsOfType<AudioSource>(true);

        var eraCtrl = UnityEngine.Object.FindObjectsOfType<TokyoEraController>(true).FirstOrDefault();
        var localCtrl = UnityEngine.Object.FindObjectsOfType<LocalSettingsController>(true).FirstOrDefault();
        var menuCtrl = UnityEngine.Object.FindObjectsOfType<PersonalMenuController>(true).FirstOrDefault();
        var audioCtrl = UnityEngine.Object.FindObjectsOfType<LocalAudioSettings>(true).FirstOrDefault();
        var perfCtrl = UnityEngine.Object.FindObjectsOfType<PerformanceController>(true).FirstOrDefault();
        var vendCtrl = UnityEngine.Object.FindObjectsOfType<VendingMachineController>(true).FirstOrDefault();
        var termCtrl = UnityEngine.Object.FindObjectsOfType<StationTerminalController>(true).FirstOrDefault();

        var nullRefs = new List<string>();
        if (eraCtrl == null) nullRefs.Add("TokyoEraController");
        if (localCtrl == null) nullRefs.Add("LocalSettingsController");
        else
        {
            if (localCtrl.localization == null) nullRefs.Add("localCtrl.localization");
            if (localCtrl.audioSettings == null) nullRefs.Add("localCtrl.audioSettings");
            if (localCtrl.performanceController == null) nullRefs.Add("localCtrl.performanceController");
            if (localCtrl.personalMenuController == null) nullRefs.Add("localCtrl.personalMenuController");
        }
        if (menuCtrl == null || menuCtrl.menuPanelRoot == null || menuCtrl.pageRoots == null || menuCtrl.pageRoots.Length != 10)
            nullRefs.Add("PersonalMenuController/pages");
        if (audioCtrl == null || audioCtrl.uiClickClip == null || audioCtrl.eraChimeClip == null || audioCtrl.vendingDispenseClip == null)
            nullRefs.Add("LocalAudioSettings/clips");
        if (perfCtrl == null || perfCtrl.mainDirectionalLight == null)
            nullRefs.Add("PerformanceController/light");
        if (termCtrl == null || termCtrl.mainPlaqueMats == null || termCtrl.mainPlaqueMats.Length != 3)
            nullRefs.Add("StationTerminalController/trilingualMats");

        bool poolCoLocated = vendCtrl != null && vendCtrl.drinkPool != null && vendCtrl.drinkPool.gameObject == vendCtrl.gameObject;
        int drinkMatsBound = 0;
        if (vendCtrl != null && vendCtrl.pooledDrinks != null)
        {
            foreach (var d in vendCtrl.pooledDrinks)
                if (d != null && d.drinkTypeMaterials != null && d.drinkTypeMaterials.Length == 3)
                    drinkMatsBound++;
        }
        if (drinkMatsBound < 4) nullRefs.Add("VendingDrinkItem drinkTypeMaterials < 4");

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

        return new WP06UIAuditSnapshot
        {
            totalGameObjects = UnityEngine.Object.FindObjectsOfType<Transform>(true).Length,
            udonBehaviourCount = udonBehavs.Length,
            vrcUiShapeCount = uiShapes.Length,
            vrcStationCount = stations.Length,
            audioSourceCount = audioSources.Length,
            materialAssetCount = Directory.GetFiles(Path.GetFullPath(MatDir), "*.mat", SearchOption.AllDirectories).Length,
            vendingPoolCoLocatedWithController = poolCoLocated,
            vendingDrinkSyncedMatsBound = drinkMatsBound,
            eraControllerSyncMode = eraCtrl != null ? UdonSharpEditorUtility.GetBackingUdonBehaviour(eraCtrl)?.SyncMethod.ToString() : "null",
            localSettingsSyncMode = localCtrl != null ? UdonSharpEditorUtility.GetBackingUdonBehaviour(localCtrl)?.SyncMethod.ToString() : "null",
            personalMenuSyncMode = menuCtrl != null ? UdonSharpEditorUtility.GetBackingUdonBehaviour(menuCtrl)?.SyncMethod.ToString() : "null",
            unsupportedCustomMonoBehaviours = unsupported,
            nullCriticalRefs = nullRefs.ToArray()
        };
    }

    static void CaptureWP06UIScreenshots()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var menuCtrl = UnityEngine.Object.FindObjectsOfType<PersonalMenuController>(true).First();
        var locMgr = UnityEngine.Object.FindObjectsOfType<LocalizationManager>(true).First();
        var perfCtrl = UnityEngine.Object.FindObjectsOfType<PerformanceController>(true).First();
        var termCtrl = UnityEngine.Object.FindObjectsOfType<StationTerminalController>(true).First();
        var localCtrl = UnityEngine.Object.FindObjectsOfType<LocalSettingsController>(true).First();

        var camGo = new GameObject("__WP06UI_CaptureCam");
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.08f;
        cam.farClipPlane = 1200f;
        cam.allowHDR = true;
        cam.allowMSAA = true;

        try
        {
            // 临时展开个人便携菜单至出生点前方 1.35m 位置
            var panel = menuCtrl.menuPanelRoot;
            panel.transform.position = new Vector3(-2.36f, 1.50f, 8.92f);
            panel.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            panel.SetActive(true);
            perfCtrl.currentFps = 90f;
            perfCtrl.currentFrameTimeMs = 11.1f;

            Vector3 menuCamPos = new Vector3(-2.36f, 1.50f, 9.88f);
            Vector3 menuCamTarget = new Vector3(-2.36f, 1.50f, 8.92f);

            // 1. 简体中文 — 探索页
            locMgr.SetLanguage(0);
            menuCtrl.SelectTab(PersonalMenuController.TAB_EXPLORE);
            Canvas.ForceUpdateCanvases();
            RenderShot(cam, menuCamPos, menuCamTarget, 48f, Path.Combine(ShotDir, "menu-zh-explore.png"));

            // 2. 日本語 — 声音页（验证真实日语 + 4 滑块）
            locMgr.SetLanguage(1);
            menuCtrl.SelectTab(PersonalMenuController.TAB_AUDIO);
            Canvas.ForceUpdateCanvases();
            RenderShot(cam, menuCamPos, menuCamTarget, 48f, Path.Combine(ShotDir, "menu-ja-audio.png"));

            // 3. English — 画质页（验证真实英语 + 画质按钮）
            locMgr.SetLanguage(2);
            menuCtrl.SelectTab(PersonalMenuController.TAB_GRAPHICS);
            Canvas.ForceUpdateCanvases();
            RenderShot(cam, menuCamPos, menuCamTarget, 48f, Path.Combine(ShotDir, "menu-en-graphics.png"));

            // 4. 简体中文 — 系统页（三语切换按钮 + 恢复默认 + 制作人员）
            locMgr.SetLanguage(0);
            menuCtrl.SelectTab(PersonalMenuController.TAB_SYSTEM);
            Canvas.ForceUpdateCanvases();
            RenderShot(cam, menuCamPos, menuCamTarget, 48f, Path.Combine(ShotDir, "menu-zh-system.png"));

            // 5. 隐藏个人菜单，验证车站公共终端的真实日文切换效果
            panel.SetActive(false);
            localCtrl.languageIndex = 1;
            locMgr.SetLanguage(1);
            termCtrl.RefreshDisplay();
            Canvas.ForceUpdateCanvases();
            RenderShot(cam, new Vector3(-2.35f, 1.44f, 10.15f), new Vector3(-1.35f, 1.24f, 8.20f), 55f, Path.Combine(ShotDir, "terminal-ja-localized.png"));

            // 6. 实际设置效果验证：开启摄影模式（隐藏本地说明板与状态提示）
            localCtrl.photoModeEnabled = true;
            localCtrl.ApplyAllLocalSystems();
            Canvas.ForceUpdateCanvases();
            RenderShot(cam, new Vector3(-2.35f, 1.44f, 10.15f), new Vector3(-1.35f, 1.24f, 8.20f), 55f, Path.Combine(ShotDir, "effect-photomode-hidden-guide.png"));

            // 7. 实际设置效果验证：切换至「性能」画质档（关闭方向光阴影与雾效）对比实拍
            localCtrl.photoModeEnabled = false;
            localCtrl.languageIndex = 0;
            locMgr.SetLanguage(0);
            perfCtrl.SetPreset(PerformanceController.PRESET_PERFORMANCE);
            localCtrl.ApplyAllLocalSystems();
            Canvas.ForceUpdateCanvases();
            RenderShot(cam, new Vector3(-2.36f, 1.56f, 10.26f), new Vector3(-0.80f, 1.70f, 1.00f), 55f, Path.Combine(ShotDir, "effect-quality-performance.png"));

            // 恢复默认高画质与简体中文（不修改保存后的场景资产）
            perfCtrl.SetPreset(PerformanceController.PRESET_HIGH);
            localCtrl.ApplyAllLocalSystems();
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(camGo);
        }
    }

    // ==================== UI 工厂辅助 ====================

    static Text AddPageHeader(Transform parent, string title)
    {
        var t = AddLabel(parent, "PageTitle", new Vector2(0f, 236f), new Vector2(696f, 40f), 24, FontStyle.Bold, TextAnchor.MiddleLeft, C_TextPrimary, title);
        AddPanelImage(parent, "HeaderDivider", new Vector2(0f, 210f), new Vector2(696f, 2f), C_Border);
        return t;
    }

    static Image AddPanelImage(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        var rt = img.rectTransform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return img;
    }

    static Text AddLabel(Transform parent, string name, Vector2 pos, Vector2 size, int fontSize, FontStyle style, TextAnchor align, Color color, string text)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.font = GetUiFont();
        t.fontSize = fontSize;
        t.fontStyle = style;
        t.alignment = align;
        t.color = color;
        t.text = text;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        var rt = t.rectTransform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return t;
    }

    static Button AddUiButton(Transform parent, string name, Vector2 pos, Vector2 size, Color bgColor, int fontSize, string label, UdonBehaviour targetUdon, string eventName, out Text outText)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = bgColor;
        var rt = img.rectTransform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var btn = go.AddComponent<Button>();
        var cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
        cb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        cb.selectedColor = Color.white;
        btn.colors = cb;

        UnityEventTools.AddStringPersistentListener(btn.onClick, new UnityAction<string>(targetUdon.SendCustomEvent), eventName);

        outText = AddLabel(go.transform, "Label", Vector2.zero, new Vector2(size.x - 16f, size.y - 6f), fontSize, FontStyle.Normal, TextAnchor.MiddleCenter, C_TextPrimary, label);
        return btn;
    }

    static Slider AddSliderRow(Transform parent, string name, float y, string label, float initialValue, UdonBehaviour targetUdon, string eventName, out Text outLabel)
    {
        var row = AddPanelImage(parent, name, new Vector2(0f, y), new Vector2(696f, 56f), C_SurfaceCard);
        outLabel = AddLabel(row.transform, "Lbl", new Vector2(-170f, 0f), new Vector2(320f, 40f), 18, FontStyle.Normal, TextAnchor.MiddleLeft, C_TextPrimary, label);

        var slGo = new GameObject("Slider");
        slGo.transform.SetParent(row.transform, false);
        var slRt = slGo.AddComponent<RectTransform>();
        slRt.anchoredPosition = new Vector2(162f, 0f);
        slRt.sizeDelta = new Vector2(310f, 28f);

        var bg = AddPanelImage(slGo.transform, "Background", Vector2.zero, new Vector2(310f, 10f), C_SurfaceControl);

        var fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(slGo.transform, false);
        var faRt = fillArea.AddComponent<RectTransform>();
        faRt.anchorMin = Vector2.zero; faRt.anchorMax = Vector2.one;
        faRt.offsetMin = new Vector2(0f, 9f); faRt.offsetMax = new Vector2(0f, -9f);
        var fillImg = AddPanelImage(fillArea.transform, "Fill", Vector2.zero, Vector2.zero, C_AccentGreen);
        fillImg.rectTransform.anchorMin = Vector2.zero; fillImg.rectTransform.anchorMax = Vector2.one;

        var handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(slGo.transform, false);
        var haRt = handleArea.AddComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero; haRt.anchorMax = Vector2.one;
        haRt.offsetMin = new Vector2(10f, 0f); haRt.offsetMax = new Vector2(-10f, 0f);
        var handleImg = AddPanelImage(handleArea.transform, "Handle", Vector2.zero, new Vector2(22f, 26f), C_TextPrimary);

        var slider = slGo.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = initialValue;
        slider.fillRect = fillImg.rectTransform;
        slider.handleRect = handleImg.rectTransform;
        slider.targetGraphic = handleImg;

        UnityEventTools.AddStringPersistentListener(slider.onValueChanged, new UnityAction<string>(targetUdon.SendCustomEvent), eventName);
        return slider;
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

    static Material GetOrCreateUnlitTexMat(string name, Texture2D tex)
    {
        var p = MatDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (mat == null) { mat = new Material(Shader.Find("Unlit/Texture")); AssetDatabase.CreateAsset(mat, p); }
        mat.mainTexture = tex;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Color Hex(string hex, float alpha)
    {
        ColorUtility.TryParseHtmlString(hex, out var c);
        c.a = alpha;
        return c;
    }
}
