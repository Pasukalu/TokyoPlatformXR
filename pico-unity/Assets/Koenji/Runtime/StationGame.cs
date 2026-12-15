using UnityEngine;
using UnityEngine.XR;
using UnityEngine.SpatialTracking;
using UnityEngine.Profiling;
using Unity.Profiling;
using UnityEngine.UI;
using System;
using System.IO;
using System.Collections.Generic;
#if UNITY_ANDROID && !UNITY_EDITOR
using ByteDance.PICO.XR;
#endif

namespace Koenji
{
    public sealed partial class StationGame : MonoBehaviour
    {
        public Transform world, rig, origin, spawn;
        public Camera view;
        public GameObject day, ruins;
        public Light sun;
        public Material overlay, sky, water, trainPaint, skyDay, skyAfter, waterSurface;
        public Shader filmShader;
        public Texture2D sky2026, sky2126, waves, bank, eddies, erosion, scuffs, aggregate, oxide, moss, litter;
        public AudioClip[] clips;
        public BoxCollider floor;
        public Transform train;
        public Renderer pool;
        public Font type;

        public bool Ready => board != null;
        public bool Future => future;
        public bool Crossing => cross >= 0;
        public bool Sitting => chair;
        public bool HasItem => held;
        public int Memories => memories;
        public int MemoryCount => CountBits(memories);
        public bool MenuOpen => board != null && board.Visible;
        public int Recycled => recycled;
        public int Weather => weather;
        public int Mode => playMode;
        public int PhotosTaken => photosTaken;

        const string Pref = "Koenji.XR.3.";
        const string LegacyPref2 = "Koenji.XR.2.";
        const string LegacyPref1 = "Koenji.XR.1.";
        const int Solid = 1;
        const float Radius = .213f;
        const int AllMemoriesMask = 1023; // 10 bits (0..9)

        readonly RailInput input = new RailInput();
        readonly List<XRInputSubsystem> systems = new List<XRInputSubsystem>();
        readonly RaycastHit[] hits = new RaycastHit[24];
        Transform Head => view.transform;
        Transform chair;
        Vector3 lastFoot, seatExit;
        Vector3 EyeFloor => Vector3.ProjectOnPlane(Head.position, Vector3.up);
        RailBoard board;
        HandVisuals handVis;

        bool future, quick, photo, snap, warpArmed;
        int qualityMode = 1; // 0 Auto, 1 Comfort/流畅 (default), 2 Balanced, 3 High, 4 Custom
        bool high => qualityMode >= 3;
        int lang, memories, recycled, speed, weather, playMode, menuTab, codexPage, photosTaken;
        // V5 experience state
        int tutorialStep = -1;
        bool tutorialDone, endingActive, endingPending, endingSeen, suppressEnding;
        float tutorialStepAt, endingAt, objectiveAt, gazeMenu, gazeSkip, autoScale = .72f;
        float tutorialStartYaw;
        float menuDwell, skipDwell;
        int perfFrames, perfLogs, autoTier;
        float perfElapsed, perfMin = 999f, perfMax, perfLogAt, autoAt;
        readonly float[] perfRing = new float[1024];
        readonly float[] perfSort = new float[1024];
        int perfDrops, perfLate, perfHitches, perfSevere, perfCpuN;
        float perfRefresh = 90f, perfBudget = 11.11f, perfCpu, perfGpu, perfMain, perfRender;
        float lastFps, lastP95, lastAvg; int lastDrops, lastGc, lastMem;
        readonly FrameTiming[] frameTimings = new FrameTiming[2];
        bool frameTimingTried;
        int autoBad, autoGood, autoBeams = 4;
        float autoWater = .55f, autoRefresh = 90f, diagAt, autoHoldUntil;
        bool autoFloorLogged;
        int autoWinFrames, autoWinDrops, autoWinSevere;
        float autoWinElapsed, autoWinSum, autoWinMax;
        // True adjustable Custom quality (all persisted and applied live)
        float customScale = .74f; int customShadow = 1, customMsaa = 0, customBeams = 2, customWater = 1, customFfr = 3, customFast = 1;
        bool customEditor;
        float goalAt, lastPosAt, lastHandLostHint, lastDiagLog;
        float forceRefresh;
        Transform goalTarget;
        int goalBit = -1;
        bool goalOutEra;
        Renderer[] sunbeams;
        string objectiveCache = "";
        int trainLineKey = -1, trainLineWait = -1;
        string trainLineCache = "";
        int menuGazeArmedAt;
        float resetConfirmUntil;
        GameObject tutorialBeacon;
        int tutorialShownStep = -99;
        float tutorialShownAt;
        readonly RaycastHit[] pickHits = new RaycastHit[32];
        // V5 polish: boot/start gate, accessibility, handedness/posture, save resume, safety & guidance.
        bool started, atStartGate, startBoot = true, startSkip, startAuto;
        int startHover = -1, startChoice;
        float startDwell, startBootAt, startGateAt;
        bool leftHanded, seatedMode, subtitles = true, largeText, diagOn;
        int guidanceMode = 2; // 0 off, 1 standard, 2 strong
        float heightTrim, postureOffset;
        bool hasSave;
        int resumeEra = 2026;
        float resumeX, resumeZ, resumeYaw = 180f;
        float lastSaveX, lastSaveZ, lastSaveYaw = 180f;
        int lastSaveEra = 2026;
        float autosaveAt, goalBeaconAt, safetyAt, lastHandLostNotice, lastStuckNotice;
        Vector3 stuckPos;
        float stuckSince;
        GameObject goalBeacon;
        GameObject tutorialFocus;
        string goalHintCache = "";
        bool goalNear;
        int goalNearBit = -1;
        AudioSource voiceSrc;
        int voiceStep = -1, voiceHintStep = -1;
        string lastInputMode = "";
        AudioSource themeSrc;
        bool echoRingHeard;
        int endingVariant;
        int testWalk, testTransit, testWalkDir = 1;
        float testWalkFlipAt, testTransitAt, testTransitLogAt;
        bool testWasCrossing;
        bool fastMaterials, perfProbe;
        float cullCutoutDist = 32f;
        Renderer[] fastCutoutRenderers;
        readonly HashSet<Renderer> fastCulled = new HashSet<Renderer>();
        readonly Dictionary<Material, float> cutoutCullOrig = new Dictionary<Material, float>();
        readonly Dictionary<Material, Shader> cutoutShaderOrig = new Dictionary<Material, Shader>();
        Shader cutoutFastShader;
        float fastCullAt;
        int fastCullShown = -1;
        ProfilerRecorder recDraw, recTri, recVert;
        bool recReady;
        GameObject echoRing;
        TidePost post;
        int tideReply;
        int tideHintKey=-1;
        int tideTest, tideTestStep;
        float tideTestAt;
        bool tideTestDone;
        public TidePost PostOffice => post;
        public bool TutorialActive => tutorialStep >= 0 && !endingActive;
        public bool TutorialCompleted => tutorialDone;
        public int QualityMode => qualityMode;
        public bool EchoRingHeard => echoRingHeard;
        public bool EndingActive => endingActive;
        public int EndingVariant => endingVariant;
        public bool EchoSaved => store.GetInt(Pref + "echoRingHeard", 0) != 0;
        public void CheckEra(int era)
        {
            bool f = era == 2126;
            if (f != future) { future = f; ApplyEra(f); }
            Home();
            if (echoRing) echoRing.SetActive(true);
        }
        public void CheckProbeOn()
        {
            perfProbe = true; ApplyPerfProbe("cutout");
            Debug.Log("V5 ECHO PROBE cutout off; cull=" + fastMaterials);
        }
        public void CheckCutoutDist(float d)
        {
            perfProbe = false; cullCutoutDist = d;
            if (fastCutoutRenderers == null) TickFastCulling(true);
            fastCulled.Clear();
            foreach (var r in fastCutoutRenderers) if (r) r.enabled = true;
            TickFastCulling(true);
            Debug.Log("V5 ECHO CUTOUT dist=" + d.ToString("0") + " hidden=" + fastCullShown);
        }
        public void CheckEchoRing()
        {
            if (atStartGate) SkipStartGate();
            memories = AllMemoriesMask; endingSeen = false; endingPending = false; endingActive = false; tutorialDone = true; playMode = 0;
            if (!future) { future = true; ApplyEra(true); }
            Home();
            if (echoRing) echoRing.SetActive(true);
            if (board != null) { board.HideStart(); board.ShowMenuChip(true); }
            tutorialStep=-1;
            if(post) { post.Cancel(); post.Drive(true,true,lang,1.8f,.8f,.8f); }
            TouchEchoRing();
            Debug.Log("V5ECHO CHECK invoked ringName=" + (echoRing ? echoRing.name : "null"));
        }
        public void CloseEndingCheck()
        {
            if(post) post.Cancel();
            endingActive = false; endingVariant = 0; tutorialShownStep = -99;
            if (board != null) { board.ShowTutorial(false); board.ShowMenuChip(true); }
            PlayTheme(false, 0f); Save();
            Debug.Log("V5ECHO CHECK closed seen=" + endingSeen + " heard=" + echoRingHeard + " saved=" + EchoSaved);
        }
        int volMaster = 4, volAmbient = 4, volSfx = 4, volPa = 4;
        float dwell, originRetry, noticeUntil, strideAccum, flashAlpha, photoCountdown;
        int lastCountdownSec;
        string lastKey = "", info = "";
        bool tracking;
        float seatOffset;

        static Vector3 Flat(Vector3 d) => Vector3.ProjectOnPlane(d, Vector3.up).normalized;
        static int CountBits(int mask) { int c = 0; for (int i = 0; i < 10; i++) if ((mask & (1 << i)) != 0) c++; return c; }
        public string L(string zh, string ja, string en) => lang == 0 ? zh : lang == 1 ? ja : en;

        int Read(string key, int init = 0)
        {
            if (store.HasKey(Pref + key)) return store.GetInt(Pref + key, init);
            if (store.HasKey(LegacyPref2 + key)) return store.GetInt(LegacyPref2 + key, init);
            if (store.HasKey(LegacyPref1 + key)) return store.GetInt(LegacyPref1 + key, init);
            return init;
        }
        float ReadFloat(string key, float init = 0f)
        {
            if (store.HasKey(Pref + key)) return store.GetFloat(Pref + key, init);
            if (store.HasKey(LegacyPref2 + key)) return store.GetFloat(LegacyPref2 + key, init);
            return init;
        }
        void Save()
        {
            if (!started || atStartGate || store==null) return;
            if (!Crossing && !chair && Head && Clear(EyeFloor)) {
                lastSaveX=EyeFloor.x; lastSaveZ=EyeFloor.z; lastSaveYaw=Head.eulerAngles.y; lastSaveEra=future?2126:2026;
            }
            store.SetInt(Pref + "quick", quick ? 1 : 0); store.SetInt(Pref + "snap", snap ? 1 : 0);
            store.SetInt(Pref + "lang", lang); store.SetInt(Pref + "speed", speed);
            store.SetInt(Pref + "quality", high ? 1 : 0); store.SetInt(Pref + "weather", weather);
            store.SetInt(Pref + "qualityMode", qualityMode);
            store.SetInt(Pref + "tutorialDone", tutorialDone ? 1 : 0);
            store.SetInt(Pref + "endingSeen", endingSeen ? 1 : 0);
            store.SetInt(Pref + "mode", playMode);
            store.SetInt(Pref + "vMaster", volMaster); store.SetInt(Pref + "vAmb", volAmbient);
            store.SetInt(Pref + "vSfx", volSfx); store.SetInt(Pref + "vPa", volPa);
            store.SetInt(Pref + "memory", memories); store.SetInt(Pref + "return", recycled);
            store.SetInt(Pref + "photos", photosTaken);
            store.SetInt(Pref+"gestureWalk",gestureWalk?1:0);
            store.SetInt(Pref+"music",musicLevel);
            store.SetInt(Pref + "saveVer", 6);
            bool anySave = started || tutorialDone || memories != 0 || photosTaken != 0 || endingSeen;
            store.SetInt(Pref + "hasSave", anySave ? 1 : 0);
            store.SetInt(Pref + "leftHanded", leftHanded ? 1 : 0);
            store.SetInt(Pref + "seated", seatedMode ? 1 : 0);
            store.SetInt(Pref + "subtitles", subtitles ? 1 : 0);
            store.SetInt(Pref + "largeText", largeText ? 1 : 0);
            store.SetInt(Pref + "guidance", guidanceMode);
            store.SetInt(Pref + "diag", diagOn ? 1 : 0);
            store.SetFloat(Pref + "heightTrim", heightTrim);
            store.SetInt(Pref + "resumeEra", lastSaveEra);
            store.SetFloat(Pref + "resumeX", lastSaveX);
            store.SetFloat(Pref + "resumeZ", lastSaveZ);
            store.SetFloat(Pref + "resumeYaw", lastSaveYaw);
            store.SetFloat(Pref + "customScale", customScale);
            store.SetInt(Pref + "customShadow", customShadow);
            store.SetInt(Pref + "customMsaa", customMsaa);
            store.SetInt(Pref + "customBeams", customBeams);
            store.SetInt(Pref + "customWater", customWater);
            store.SetInt(Pref + "customFfr", customFfr);
            store.SetInt(Pref + "customFast", customFast);
            store.SetInt(Pref + "tideReply", tideReply);
            store.SetInt(Pref + "echoRingHeard", echoRingHeard ? 1 : 0);
            CommitJourney(anySave);
        }
        void LoadSettings()
        {
            quick = Read("quick") != 0; snap = Read("snap", 1) != 0; lang = Read("lang") % 3;
            speed = Read("speed", 1) % 3;
            // V5: default Comfort for everyone (including upgrades from V4.5 High); High remains selectable in Settings/terminal.
            qualityMode = Mathf.Clamp(Read("qualityMode", 1), 0, 4);
            tutorialDone = Read("tutorialDone", 0) != 0;
            endingSeen = Read("endingSeen", 0) != 0;
            weather = Mathf.Clamp(Read("weather", 0), 0, 3);
            playMode = Mathf.Clamp(Read("mode", 0), 0, 2);
            int legacyVol = Mathf.Clamp(Read("volume", 4), 0, 5);
            volMaster = Mathf.Clamp(Read("vMaster", legacyVol), 0, 5);
            volAmbient = Mathf.Clamp(Read("vAmb", 4), 0, 5);
            volSfx = Mathf.Clamp(Read("vSfx", 4), 0, 5);
            volPa = Mathf.Clamp(Read("vPa", 4), 0, 5);
            photosTaken = Read("photos", 0);
            int m = Read("memory");
            if (!store.HasKey(Pref + "memory") && !store.HasKey(LegacyPref2 + "memory") && store.HasKey(LegacyPref1 + "memory"))
            {
                int mig = 0;
                if ((m & 1) != 0) mig |= 1;
                if ((m & 2) != 0) mig |= 4;
                if ((m & 4) != 0) mig |= 16;
                m = mig;
            }
            memories = m & AllMemoriesMask;
            recycled = Read("return");
            leftHanded = Read("leftHanded", 0) != 0;
            seatedMode = Read("seated", 0) != 0;
            subtitles = Read("subtitles", 1) != 0;
            largeText = Read("largeText", 0) != 0;
            guidanceMode = Mathf.Clamp(Read("guidance", 2), 0, 2);
            gestureWalk=Read("gestureWalk",1)!=0;
            musicLevel=Mathf.Clamp(Read("music",5),0,5);
            diagOn = store.Isolated && Read("diag", 0) != 0;
            heightTrim = Mathf.Clamp(ReadFloat("heightTrim", 0f), -.25f, .35f);
            hasSave = Read("hasSave", 0) != 0 || tutorialDone || memories != 0 || photosTaken != 0 || endingSeen;
            resumeEra = Read("resumeEra", 2026) == 2126 ? 2126 : 2026;
            resumeX = ReadFloat("resumeX", -2.36f); resumeZ = ReadFloat("resumeZ", 10.26f); resumeYaw = ReadFloat("resumeYaw", 180f);
            lastSaveX = resumeX; lastSaveZ = resumeZ; lastSaveYaw = resumeYaw; lastSaveEra = resumeEra;
            customScale = Mathf.Clamp(ReadFloat("customScale", .74f), .70f, 1.0f);
            customShadow = Mathf.Clamp(Read("customShadow", 1), 0, 3);
            customMsaa = Read("customMsaa", 0) > 0 ? 2 : 0;
            customBeams = Mathf.Clamp(Read("customBeams", 2), 0, 5);
            customWater = Mathf.Clamp(Read("customWater", 1), 0, 3);
            customFfr = Mathf.Clamp(Read("customFfr", 3), 0, 4);
            customFast = Read("customFast", 1) > 0 ? 1 : 0;
            tideReply = Mathf.Clamp(Read("tideReply",0),0,2);
            echoRingHeard = Read("echoRingHeard", 0) != 0;
            LoadChapter();
            AudioListener.volume = 1f;
        }

        int LaunchInt(string key)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var u = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                var a = u.GetStatic<AndroidJavaObject>("currentActivity");
                var i = a.Call<AndroidJavaObject>("getIntent");
                return i.Call<int>("getIntExtra", key, -1);
            }
            catch (Exception) { return -1; }
#else
            return -1;
#endif
        }
        string LaunchStr(string key)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var u = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                var a = u.GetStatic<AndroidJavaObject>("currentActivity");
                var i = a.Call<AndroidJavaObject>("getIntent");
                return i.Call<string>("getStringExtra", key) ?? "";
            }
            catch (Exception) { return ""; }
#else
            return "";
#endif
        }
        void Start()
        {
            OpenJourney();
            LoadSettings();
            bool skipStart = false, autoStart = false;
            bool startIn2126 = false;
            string probe = "";
#if UNITY_ANDROID && !UNITY_EDITOR
            if (store.Isolated) {
            int lq = LaunchInt("v5quality");
            if (lq >= 0) qualityMode = Mathf.Clamp(lq, 0, 4);
            if (LaunchInt("v5skiptutorial") == 1) tutorialDone = true;
            if (LaunchInt("v5resettutorial") == 1) { tutorialDone = false; Save(); }
            skipStart = LaunchInt("v5skipstart") == 1;
            autoStart = LaunchInt("v5autostart") == 1;
            if (LaunchInt("v5left") == 1) leftHanded = true;
            if (LaunchInt("v5seated") == 1) seatedMode = true;
            if (LaunchInt("v5diag") == 1) diagOn = true;
            if (LaunchInt("v5subtitles") == 0) subtitles = false;
            if (LaunchInt("v5large") == 1) largeText = true;
            int cs = LaunchInt("v5customscale");
            if (cs > 0) { customScale = Mathf.Clamp(cs / 100f, .70f, 1.0f); qualityMode = 4; }
            int csh = LaunchInt("v5customshadow"); if (csh >= 0) { customShadow = Mathf.Clamp(csh, 0, 3); qualityMode = 4; }
            int cms = LaunchInt("v5custommsaa"); if (cms >= 0) { customMsaa = cms > 0 ? 2 : 0; qualityMode = 4; }
            int cbm = LaunchInt("v5custombeams"); if (cbm >= 0) { customBeams = Mathf.Clamp(cbm, 0, 5); qualityMode = 4; }
            int cwt = LaunchInt("v5customwater"); if (cwt >= 0) { customWater = Mathf.Clamp(cwt, 0, 3); qualityMode = 4; }
            int cff = LaunchInt("v5customffr"); if (cff >= 0) { customFfr = Mathf.Clamp(cff, 0, 4); qualityMode = 4; }
            int cfa = LaunchInt("v5customfast"); if (cfa >= 0) { customFast = cfa > 0 ? 1 : 0; qualityMode = 4; }
            int vrefresh = LaunchInt("v5refresh"); if (vrefresh >= 60 && vrefresh <= 144) forceRefresh = vrefresh;
            startIn2126 = LaunchInt("v5era") == 2126;
            testWalk = LaunchInt("v5testwalk") == 1 ? 1 : 0;
            testTransit = LaunchInt("v5testtransit") == 1 ? 1 : 0;
            probe = LaunchStr("v5probe");
            int cutD = LaunchInt("v5cut"); if (cutD >= 0) cullCutoutDist = cutD;
            tideTest = LaunchInt("v5tide");
            }
#endif
            perfRefresh = forceRefresh > 0 ? forceRefresh : DetectRefreshRate();
            autoRefresh = perfRefresh; perfBudget = 1000f / perfRefresh;
            ConfigureTracking(); Gather(); StartAtmosphere();
            board = new RailBoard(view, type, overlay);
            board.Install(terminal);
            if (!board.SupportsKanji) lang = 2;
            board.SetAccessibility(largeText);

            var hvGo = new GameObject("HandVisuals");
            hvGo.transform.SetParent(transform, false);
            handVis = hvGo.AddComponent<HandVisuals>();
            handVis.Initialize(view, board.ActiveFont, overlay, board.RoundedSprite);
            var vo = new GameObject("TutorialVoice");
            vo.transform.SetParent(Head, false);
            voiceSrc = vo.AddComponent<AudioSource>();
            voiceSrc.playOnAwake = false; voiceSrc.spatialBlend = 0f; voiceSrc.loop = false; voiceSrc.volume = .9f;
            var tm = new GameObject("TitleTheme");
            tm.transform.SetParent(Head, false);
            themeSrc = tm.AddComponent<AudioSource>();
            themeSrc.playOnAwake = false; themeSrc.spatialBlend = 0f; themeSrc.loop = true; themeSrc.volume = .4f;
            themeSrc.clip = Resources.Load<AudioClip>("Brand/watch");

            future = startIn2126; ApplyEra(future); Home(); OptimizeShadowCasters(); ApplyQuality(); ApplyPostureTo(PostureTarget());
            if (!string.IsNullOrEmpty(probe)) ApplyPerfProbe(probe);
            perfProbe = !string.IsNullOrEmpty(probe);
            testWalkFlipAt = Time.unscaledTime + 7f; testTransitAt = Time.unscaledTime + 12f; testTransitLogAt = Time.unscaledTime + 8f;
            if (tideTest>0 && store.Isolated) { tutorialDone=true; skipStart=true; }
            if (tideTest > 0) tideTestAt = Time.unscaledTime + 8f;
            // Branded boot / continue gate. Tests and perf runs can bypass via SkipStartGate or launch extras.
            BuildEchoRing();
            started = false; atStartGate = true; startBoot = true; startBootAt = Time.unscaledTime + 2.5f; startGateAt = Time.unscaledTime;
            board.ShowMenuChip(false); board.SetObjective(""); board.ShowTutorial(false);
            board.ShowStart(true, true,
                L("百年一遇，车站拾起时间的残响。", "百年に一度、駅は時間の残響を拾う。", "Once a century, the station gathers the echoes of time."),
                L("公元 2026 年，高円寺。即将退休的站务员三日月澪留下了十枚「残响」。\n百年后，自然重新接管车站，アオイ仍在等待那些声音。\n你是「拾响者」——穿越两个时代，拾回失落的残响。",
                  "西暦2026年、高円寺。退職を前にした駅務員・三日月澪は、十の「残響」を残した。\n百年後、自然に還った駅で、アオイがその音を待っている。\nあなたは「響き守」——二つの時代を渡り、失われた残響を集める。",
                  "Kōenji, 2026. Before retiring, station attendant Mio Mikazuki left ten Echoes behind.\nA century later, in a station reclaimed by nature, Aoi is still listening for them.\nYou are an Echo Keeper — cross both eras and gather what time left behind."),
                "", "", L("A PASUKALU ORIGINAL  ·  百年の残響 — Echoes of a Century", "A PASUKALU ORIGINAL  ·  百年の残響 — Echoes of a Century", "A PASUKALU ORIGINAL  ·  百年の残響 — Echoes of a Century"));
            PlayTheme(true, .38f);
            board.PlaceStart(Head);
            Debug.Log("KOENJI READY   XR=" + XRSettings.loadedDeviceName + " / " + SystemInfo.graphicsDeviceName + " / 3D=" + SystemInfo.supports3DTextures + " / clips=" + library.Count);
            try { recDraw = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls"); recTri = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles"); recVert = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Vertices"); recReady = true; } catch (Exception e) { Debug.Log("V5REC unavailable " + e.Message); }
            Debug.Log("V5READY brand=EchoesOfACentury quality=" + QualityName() + " mode=" + qualityMode + " eye=" + XRSettings.eyeTextureWidth + "x" + XRSettings.eyeTextureHeight + " scale=" + XRSettings.eyeTextureResolutionScale.ToString("0.00") + " hand=" + (PXRHandActive() ? "on" : "off") + " tutorial=" + (tutorialDone ? "done" : "new") + " save=" + (hasSave ? "yes" : "new") + " left=" + (leftHanded ? "left" : "right") + " seated=" + (seatedMode ? "1" : "0") + " diag=" + (diagOn ? "1" : "0") + " refresh=" + perfRefresh.ToString("0"));
            if (qualityMode == 4) Debug.Log("V5CUSTOM start scale=" + customScale.ToString("0.00") + " shadow=" + customShadow + " msaa=" + customMsaa + " beams=" + customBeams * 2 + " water=" + customWater + " ffr=" + customFfr + " fast=" + customFast);
            if (skipStart) SkipStartGate();
            else if (autoStart) ChooseStart(0);
        }

        void ConfigureTracking()
        {
            SubsystemManager.GetSubsystems(systems);
            var driver = view.GetComponent<TrackedPoseDriver>();
            tracking = false;
            foreach (var s in systems) if (s.running)
            {
                tracking = true;
                if (s.GetTrackingOriginMode() != TrackingOriginModeFlags.Floor) s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
                origin.localPosition = Vector3.up * (s.GetTrackingOriginMode() == TrackingOriginModeFlags.Floor ? 0 : 1.60f);
                break;
            }
            driver.enabled = tracking;
            if (!tracking) { origin.localPosition = Vector3.up * 1.60f; Head.localPosition = Vector3.zero; }
        }
        void OnApplicationPause(bool paused)
        {
            if (board == null) return;
            appPaused=paused && !Application.isBatchMode; CancelPointer();
            if (paused) Save();
            else
            {
                ConfigureTracking(); dwell = 0; menuDwell = skipDwell = 0f; startDwell = 0f;
                originRetry = Time.time + 1f;
                if (started && !atStartGate) Hint(L("已恢复旅程  ·  手部丢失时请抬起双手，或用视线打开右上菜单", "旅を再開  ·  手が見えない時は両手を上げるか、右上メニューを視線で", "Journey resumed  ·  raise hands if tracking drops, or gaze at the top-right MENU"), 4f);
                Debug.Log("V5RESUME app pause=false era=" + (future ? 2126 : 2026));
            }
        }
        void OnApplicationFocus(bool focused)
        {
            // Unattended editor players never receive window focus.
            focusLost=!focused && !Application.isBatchMode; CancelPointer();
            if (!focused && board != null && started) Save();
        }
        void OnApplicationQuit()
        {
            if (board != null && started) Save();
        }
        void OnDestroy()
        {
            PauseWorld(false);
            try { if (recDraw.Valid) recDraw.Dispose(); if (recTri.Valid) recTri.Dispose(); if (recVert.Valid) recVert.Dispose(); } catch (Exception) { }
            Shader.SetGlobalFloat("_TPLinearComposite",0f);
            Shader.SetGlobalVector("_TPEvent", Vector4.zero);
            Shader.SetGlobalVector("_TPWave", Vector4.zero);
            Shader.SetGlobalVector("_TPWeather", Vector4.zero);
        }
        string QualityName() => qualityMode == 0 ? L("自动", "自動", "Auto") : qualityMode == 1 ? L("流畅·舒适", "快適", "Smooth Comfort") : qualityMode == 2 ? L("均衡", "バランス", "Balanced") : qualityMode == 3 ? L("高画质", "高画質", "High") : L("自定义", "カスタム", "Custom");
        float DetectRefreshRate()
        {
            try
            {
                float r = (float)Screen.currentResolution.refreshRateRatio.value;
                if (r >= 60f && r <= 144f) return r;
            }
            catch (Exception) { }
            // XR runtimes may report a nominal desktop refresh; PICO standalone targets 90 Hz here.
            return 90f;
        }
        bool PXRHandActive()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try { return XRSettings.isDeviceActive && PXR_HandTracking.GetActiveInputDevice() == ActiveInputDevice.HandTrackingActive; }
            catch { return false; }
#else
            return false;
#endif
        }
        void GatherSunbeams()
        {
            if (sunbeams != null && sunbeams.Length > 0) return;
            var list = new List<Renderer>();
            foreach (var r in world.GetComponentsInChildren<Renderer>(true))
                if (r && r.sharedMaterial && r.sharedMaterial.shader && r.sharedMaterial.shader.name == "Koenji/Sunbeams") list.Add(r);
            list.Sort((a, b) => Vector3.SqrMagnitude(a.transform.position - Head.position).CompareTo(Vector3.SqrMagnitude(b.transform.position - Head.position)));
            sunbeams = list.ToArray();
        }
        // V5 quality tiers. Comfort is the default for standalone headset play; High keeps the full V4.5 look.
        bool shadowCastOptimized;
        void OptimizeShadowCasters()
        {
            if (shadowCastOptimized || world == null) return;
            shadowCastOptimized = true;
            int on = 0, off = 0;
            foreach (var r in world.GetComponentsInChildren<Renderer>(true))
            {
                if (!r || r is ParticleSystemRenderer || r is LineRenderer) continue;
                // Static-shadow optimisation: only large structures, train and big props cast realtime shadows.
                // Small props / alpha-cutout foliage / transparent water-rain-sunbeams are removed from the shadow pass;
                // they still receive shadows and keep their contact/AO shading.
                bool small = r.bounds.size.magnitude < 1.8f;
                string sh = r.sharedMaterial && r.sharedMaterial.shader ? r.sharedMaterial.shader.name : "";
                bool softSurface = sh.Contains("Cutout") || sh.Contains("Transparent") || sh.Contains("Leaf") || sh.Contains("Foliage") || sh.Contains("Water") || sh.Contains("Sunbeam") || sh.Contains("Rain");
                if (small || softSurface)
                {
                    if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off)
                    {
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; off++;
                    }
                }
                else if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) on++;
            }
            Debug.Log("V5SHADOW static-caster optimize on=" + on + " off=" + off);
        }
        void ApplyQuality()
        {
            bool qHigh = qualityMode == 3;
            bool qComfort = qualityMode == 1 || qualityMode == 0;
            bool qBalanced = qualityMode == 2;
            bool qCustom = qualityMode == 4;
            // Shadow plan: Comfort/Auto use no realtime shadow map (AO/contact shading still anchors objects).
            // Static shadow optimization removes foliage/transparent/small props from the shadow pass; Hard 14m stays cheap.
            float shadowDist = qHigh ? 46f : qBalanced ? 10f : qCustom ? (customShadow == 0 ? 0f : customShadow == 1 ? 10f : customShadow == 2 ? 18f : 46f) : 0f;
            bool hardShadow = qBalanced || (qCustom && customShadow == 1);
            bool softShadow = qHigh || (qCustom && customShadow >= 2);
            QualitySettings.shadows = qComfort || (qCustom && customShadow == 0) ? ShadowQuality.Disable : qBalanced || hardShadow ? ShadowQuality.HardOnly : ShadowQuality.All;
            QualitySettings.shadowDistance = shadowDist;
            QualitySettings.shadowResolution = qHigh ? ShadowResolution.High : hardShadow ? ShadowResolution.Low : qBalanced ? ShadowResolution.Low : (qCustom ? ShadowResolution.Medium : ShadowResolution.Low);
            QualitySettings.shadowCascades = qHigh ? 2 : (qCustom && customShadow == 3) ? 2 : 0;
            QualitySettings.pixelLightCount = qHigh ? 3 : 2;
            QualitySettings.antiAliasing = qHigh ? 2 : (qCustom ? customMsaa : 0);
            sun.shadowBias = .028f; sun.shadowNormalBias = .28f;
            sun.shadows = softShadow ? LightShadows.Soft : hardShadow ? LightShadows.Hard : LightShadows.None;
            sun.shadowStrength = qHigh ? .76f : qCustom ? (customShadow == 0 ? 0f : customShadow == 1 ? .68f : .72f) : qBalanced ? .68f : 0f;
            if (film) film.quality = qHigh ? 2 : 1;
            float opt = qHigh ? 1f : qBalanced ? .55f : qCustom ? (customWater == 0 ? .35f : customWater == 1 ? .55f : customWater == 2 ? .75f : 1f) : (qualityMode == 0 ? autoWater : .55f);
            bool fastMat = !qHigh && (qualityMode != 4 || customFast > 0);
            Shader.SetGlobalFloat("_TPFast", fastMat ? 1f : 0f);
            fastMaterials = fastMat;
            TickFastCulling(true);
            ApplyCutoutFastState(fastMat);
            var pm = puddlePlane ? puddlePlane.GetComponent<Renderer>().sharedMaterial : null;
            var cm = channelPlane ? channelPlane.GetComponent<Renderer>().sharedMaterial : null;
            if (pm) pm.SetFloat("_OpticalQuality", opt);
            if (cm) cm.SetFloat("_OpticalQuality", opt);
            // Sample sloping surface detail more densely without supersampling the eye buffers.
            if(aggregate) aggregate.anisoLevel=qHigh?8:4;
            if(scuffs) scuffs.anisoLevel=qHigh?8:4;
            if(moss) moss.anisoLevel=qHigh?4:2;
            GatherSunbeams();
            if (sunbeams != null)
            {
                int maxBeams = qHigh ? sunbeams.Length : qCustom ? Mathf.Min(customBeams * 2, sunbeams.Length) : qBalanced ? Mathf.Min(3, sunbeams.Length) : qualityMode == 0 ? Mathf.Min(autoBeams, sunbeams.Length) : Mathf.Min(4, sunbeams.Length);
                for (int i = 0; i < sunbeams.Length; i++)
                    if (sunbeams[i] && sunbeams[i].enabled != (i < maxBeams)) sunbeams[i].enabled = i < maxBeams;
            }
            float scale = qualityMode == 0 ? autoScale : qHigh ? 1.0f : qCustom ? customScale : qBalanced ? .74f : .70f;
            XRSettings.eyeTextureResolutionScale = Mathf.Clamp(scale, .70f, 1.0f);
            view.farClipPlane = qHigh ? 380f : qBalanced || qCustom ? 300f : 240f;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                FoveationLevel fl;
                if (qComfort) fl = FoveationLevel.TopHigh;
                else if (qBalanced) fl = FoveationLevel.High;
                else if (qCustom) fl = customFfr == 0 ? FoveationLevel.None : customFfr == 1 ? FoveationLevel.Low : customFfr == 2 ? FoveationLevel.Med : customFfr == 3 ? FoveationLevel.High : FoveationLevel.TopHigh;
                else fl = FoveationLevel.Low;
                PXR_FoveationRendering.SetFoveationLevel(fl, false);
            }
            catch (Exception e) { Debug.LogWarning("V5 foveation unavailable: " + e.Message); }
#endif
        }
        void SetQualityMode(int mode)
        {
            qualityMode = Mathf.Clamp(mode, 0, 4);
            autoScale = .72f; autoBeams = 4; autoWater = .55f; autoGood = autoBad = 0;
            autoHoldUntil = Time.unscaledTime + 4f; autoFloorLogged = false;
            ApplyQuality(); Save();
            Debug.Log("V5QUALITY mode=" + qualityMode + " (" + QualityName() + ") scale=" + XRSettings.eyeTextureResolutionScale.ToString("0.00"));
        }
        void CycleQuality()
        {
            SetQualityMode((qualityMode + 1) % 5);
            Hint(L("画质：", "画質：", "Graphics: ") + QualityName() + L("  （舒适为独立头显默认，高画质保留 V4.5 全特效）", "（快適は既定、高画質はV4.5全効果）", "  (Comfort is the headset default; High keeps full V4.5 effects)"), 4.5f);
        }
        void ApplyWeatherVisualsQuality() { ApplyQuality(); }
        void TickPerformance(float dt)
        {
            if (!Ready || Time.unscaledTime < 4f) return;
            float ms = dt * 1000f;
            // Full-frame recording: long frames (>=500 ms) are counted, not discarded.
            perfRing[perfFrames % perfRing.Length] = ms;
            perfFrames++; perfElapsed += dt;
            if (perfFrames == 1 || ms < perfMin) perfMin = ms;
            if (ms > perfMax) perfMax = ms;
            if (ms > perfBudget * 1.5f) { perfLate++; perfDrops += Mathf.Max(1, Mathf.RoundToInt(ms / perfBudget) - 1); }
            if (ms > perfBudget * 2f) perfHitches++;
            if (ms >= 500f) perfSevere++;
            autoWinFrames++; autoWinElapsed += dt; autoWinSum += ms;
            if (ms > autoWinMax) autoWinMax = ms;
            if (ms > perfBudget * 1.5f) autoWinDrops += Mathf.Max(1, Mathf.RoundToInt(ms / perfBudget) - 1);
            if (ms >= 500f) autoWinSevere++;
            // Unity FrameTiming: CPU main/render thread + GPU frame time on supported XR runtimes.
            try
            {
                FrameTimingManager.CaptureFrameTimings();
                uint tn = FrameTimingManager.GetLatestTimings(2, frameTimings);
                frameTimingTried = true;
                for (int i = 0; i < tn && i < frameTimings.Length; i++)
                {
                    var ft = frameTimings[i];
                    if (ft.cpuFrameTime > 0.01)
                    {
                        perfCpu += (float)ft.cpuFrameTime; perfGpu += (float)ft.gpuFrameTime;
                        perfMain += (float)ft.cpuMainThreadFrameTime; perfRender += (float)ft.cpuRenderThreadFrameTime;
                        perfCpuN++;
                    }
                }
            }
            catch (Exception) { }
            if (qualityMode == 0 && autoWinElapsed >= 1.6f) EvaluateAutoQuality();
            if (Time.unscaledTime >= perfLogAt && perfElapsed >= 4.0f) LogPerfWindow();
        }
        void EvaluateAutoQuality()
        {
            float elapsed = Mathf.Max(.001f, autoWinElapsed);
            float fps = autoWinFrames / elapsed;
            float avg = autoWinSum / Mathf.Max(1, autoWinFrames);
            float winMax = autoWinMax;
            int winDrops = autoWinDrops;
            float dropPct = autoWinDrops / Mathf.Max(1f, autoWinFrames);
            float target = perfRefresh;
            bool good = fps >= target * .97f && avg <= perfBudget * 1.03f && autoWinSevere == 0 && dropPct < .02f;
            bool bad = !good;
            autoWinFrames = 0; autoWinElapsed = 0f; autoWinSum = 0f; autoWinMax = 0f; autoWinDrops = 0; autoWinSevere = 0;
            if (bad) { autoBad++; autoGood = 0; }
            else if (good) { autoGood++; autoBad = 0; }
            else { autoBad = 0; autoGood = 0; }
            bool changed = false;
            string why = "";
            if (autoBad >= 2)
            {
                autoBad = 0; autoGood = 0;
                if (autoScale > .7001f) { autoScale = Mathf.Max(.70f, autoScale - .02f); why = "scale-down"; changed = true; autoHoldUntil = Time.unscaledTime + 12f; autoFloorLogged = false; }
                else if (autoBeams > 2) { autoBeams = 2; autoWater = .35f; why = "beams->2"; changed = true; autoHoldUntil = Time.unscaledTime + 12f; autoFloorLogged = false; }
                else if (!autoFloorLogged)
                {
                    autoFloorLogged = true; changed = true; why = "floor";
                }
            }
            else if (autoGood >= 3 && Time.unscaledTime >= autoHoldUntil)
            {
                autoGood = 0; autoFloorLogged = false;
                if (autoBeams < 4) { autoBeams = 4; autoWater = .55f; why = "recover-beams"; changed = true; autoHoldUntil = Time.unscaledTime + 8f; }
                else if (autoScale < .7201f) { autoScale = Mathf.Min(.72f, autoScale + .02f); why = "recover-scale"; changed = true; autoHoldUntil = Time.unscaledTime + 8f; }
                else why = "hold";
            }
            else if (autoGood >= 2) why = "hold";
            else if (bad || good) why = "observe";
            if (changed) { ApplyQuality(); Debug.Log("V5AUTO " + why + " refresh=" + perfRefresh.ToString("0") + " fps=" + fps.ToString("0.0") + " avg=" + avg.ToString("0.00") + " max=" + winMax.ToString("0.0") + " drops=" + winDrops + " scale=" + autoScale.ToString("0.00") + " beams=" + autoBeams); }
        }
        void LogPerfWindow()
        {
            perfLogAt = Time.unscaledTime + 5f;
            int n = Mathf.Min(perfFrames, perfRing.Length);
            if (n <= 0) return;
            float sum = 0f;
            for (int i = 0; i < n; i++)
            {
                int idx = (perfFrames - n + i) % perfRing.Length;
                perfSort[i] = perfRing[idx]; sum += perfSort[i];
            }
            Array.Sort(perfSort, 0, n);
            float avg = sum / n;
            float p50 = perfSort[Mathf.Clamp(Mathf.CeilToInt(n * .50f) - 1, 0, n - 1)];
            float p95 = perfSort[Mathf.Clamp(Mathf.CeilToInt(n * .95f) - 1, 0, n - 1)];
            float p99 = perfSort[Mathf.Clamp(Mathf.CeilToInt(n * .99f) - 1, 0, n - 1)];
            float fps = perfFrames / Mathf.Max(.001f, perfElapsed);
            float dropPct = 100f * perfDrops / Mathf.Max(1f, perfFrames);
            float cpu = perfCpuN > 0 ? perfCpu / perfCpuN : 0f;
            float gpu = perfCpuN > 0 ? perfGpu / perfCpuN : 0f;
            float main = perfCpuN > 0 ? perfMain / perfCpuN : 0f;
            float render = perfCpuN > 0 ? perfRender / perfCpuN : 0f;
            lastFps = fps; lastP95 = p95; lastAvg = avg; lastDrops = perfDrops; lastGc = GC.CollectionCount(0); lastMem = (int)(Profiler.GetTotalAllocatedMemoryLong() / 1048576);
            perfLogs++;
            int draws = 0, tris = 0, verts = 0;
            try { if (recDraw.Valid) draws = (int)recDraw.LastValue; if (recTri.Valid) tris = (int)recTri.LastValue; if (recVert.Valid) verts = (int)recVert.LastValue; } catch (Exception) { }
            Debug.Log("V55METRIC texturesMB="+(Texture.currentTextureMemory/1048576UL)+" mips="+QualitySettings.globalTextureMipmapLimit+" dynamic="+view.allowDynamicResolution+" viewport="+XRSettings.renderViewportScale+" anisotropy="+QualitySettings.anisotropicFiltering+" focus="+Application.isFocused+" stage="+(post?post.page:0));
            Debug.Log("V5PERF n=" + perfLogs + " mode=" + qualityMode + "(" + QualityName() + ") fps=" + fps.ToString("0.0") + " refresh=" + perfRefresh.ToString("0") + " budgetMs=" + perfBudget.ToString("0.00") + " avgMs=" + avg.ToString("0.00") + " p50Ms=" + p50.ToString("0.00") + " p95Ms=" + p95.ToString("0.00") + " p99Ms=" + p99.ToString("0.00") + " maxMs=" + perfMax.ToString("0.0") + " frames=" + perfFrames + " drops=" + perfDrops + " late=" + perfLate + " hitch=" + perfHitches + " severe=" + perfSevere + " dropPct=" + dropPct.ToString("0.0") + " cpuMs=" + cpu.ToString("0.00") + " gpuMs=" + gpu.ToString("0.00") + " mainMs=" + main.ToString("0.00") + " renderMs=" + render.ToString("0.00") + " scale=" + XRSettings.eyeTextureResolutionScale.ToString("0.00") + " eye=" + XRSettings.eyeTextureWidth + "x" + XRSettings.eyeTextureHeight + " ffr=" + FoveationName() + " shadowM=" + QualitySettings.shadowDistance.ToString("0") + " aa=" + QualitySettings.antiAliasing + " hand=" + ((input.hand || input.handTrackingActive) ? "on" : "off") + " handLost=" + (input.handLost ? "1" : "0") + " gc=" + GC.CollectionCount(0) + " memMB=" + lastMem + " draw=" + draws + " tris=" + tris + " verts=" + verts + " grove=" + GroveShown + " beams=" + EnabledBeams() + "/" + (sunbeams != null ? sunbeams.Length : 0) + " tutorial=" + tutorialStep + " future=" + (future ? 2126 : 2026) + " gate=" + (atStartGate ? 1 : 0));
            perfFrames = 0; perfElapsed = 0f; perfMin = 999f; perfMax = 0f; perfDrops = perfLate = perfHitches = perfSevere = 0; perfCpu = perfGpu = perfMain = perfRender = 0f; perfCpuN = 0;
        }
        int EnabledBeams()
        {
            int n = 0;
            if (sunbeams != null) foreach (var r in sunbeams) if (r && r.enabled) n++;
            return n;
        }
        string FoveationName()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try { return PXR_FoveationRendering.GetFoveationLevel().ToString(); } catch (Exception) { return "?"; }
#else
            return "-";
#endif
        }
        public void Hint(string text, float seconds = 3.8f) { info = text; noticeUntil = Time.unscaledTime + seconds; }
        void Remember(int bit, string msg)
        {
            bool fresh = (memories & bit) == 0;
            memories |= bit; board.Display(future, lang, Goals());
            if (fresh)
            {
                Save();
                if (memories == AllMemoriesMask)
                {
                    Sound("sfx_century_finale", Head.position, .88f);
                    if (particles) particles.TriggerFinaleBurst(Head.position + Flat(Head.forward) * 1.2f);
                    // The tenth echo invites a reply. Only the delivered paper boat sets endingSeen.
                    endingPending = false;
                }
                else Sound("sfx_memory_unlock", Head.position, .72f);
            }
            Hint(memories == AllMemoriesMask && fresh
                ? L("★ 十枚残响已集齐。到 2126 北端的潮汐邮局回信。", "★ 十の残響が揃った (10/10)  /  2126 北端の「残響の輪・潮汐郵便局」で、百年越しの手紙を聴こう。", "★ TEN ECHOES GATHERED (10/10)  /  Hear the century-old letter at 2126's Tide Post.")
                : msg, 5.8f);
        }
        public bool Clear(Vector3 p)
        {
            if (Mathf.Abs(p.x) > 3.18f || Mathf.Abs(p.z) > 53.05f) return false;
            if (future && post && Mathf.Abs(p.x+1.9f)<1.26f && p.z>3.56f && p.z<5.22f) return false;
            p.y = 0;
            return !Physics.CheckCapsule(p + Vector3.up * .25f, p + Vector3.up * 1.57f, Radius, Solid, QueryTriggerInteraction.Ignore);
        }
        public bool Place(Vector3 p)
        {
            if (!Clear(p)) return false;
            p.y = 0; rig.position += p - EyeFloor;
            lastFoot = p;
            return true;
        }
        public void Home()
        {
            if (chair) Stand();
            warpArmed = false; photo = false;
            if (!Place(spawn.position))
                foreach (var p in world.Find("SpawnAndRecovery/LocalSafePoints").GetComponentsInChildren<Transform>())
                    if (p.name.StartsWith("SafePoint") && Place(p.position)) break;
        }
        void Move()
        {
            if (chair || Crossing || MenuOpen) return;
            if (input.turn != 0) rig.RotateAround(Head.position, Vector3.up, input.turn);
            var p = EyeFloor;
            var startP = p;
            var forward = Flat(Head.forward);
            var d = (forward * input.move.y + Vector3.Cross(Vector3.up, forward) * input.move.x) * ((.85f + .45f * speed) * Mathf.Min(.05f, Time.deltaTime));
            for (int i = 0; i < 2 && d.sqrMagnitude > .00000005f; i++)
            {
                var len = d.magnitude;
                if (Physics.CapsuleCast(p + Vector3.up * .25f, p + Vector3.up * 1.57f, Radius, d / len, out var hit, len + .008f, Solid, QueryTriggerInteraction.Ignore))
                {
                    Vector3 part = d.normalized * Mathf.Clamp(hit.distance - .008f, 0, len);
                    p += part; d = Vector3.ProjectOnPlane(d - part, Flat(hit.normal));
                }
                else { p += d; break; }
            }
            if (Clear(p))
            {
                rig.position += p - EyeFloor; lastFoot = p;
                WalkStride(Vector3.Distance(startP, p), startP, p);
            }
            else if (Mathf.Abs(p.x) > 3.39f || Mathf.Abs(p.z) > 53.32f) Place(lastFoot);
        }
        void Sit(Transform t)
        {
            if (chair) { Stand(); return; }
            seatExit = EyeFloor; chair = t;
            rig.position += Vector3.ProjectOnPlane(t.position - Head.position, Vector3.up);
            seatOffset = -Mathf.Clamp(Head.position.y - 1.22f, 0, .48f);
            rig.position += Vector3.up * seatOffset;
            Hint(L("已入座候车  ·  点击空处或菜单起身", "着席中  ·  空間を選択して立つ", "SEATED  /  Select empty space to stand"));
        }
        public void Stand()
        {
            if (!chair) return;
            var e = chair.Find("SeatExitPoint"); chair = null; rig.position -= Vector3.up * seatOffset; seatOffset = 0;
            if (!(e && Place(e.position)) && !Place(seatExit)) Home();
        }
        void ToggleMenu()
        {
            CancelPointer(); objectiveCache="";
            warpArmed = photo = false; dwell = 0; lastKey = "";
            menuDwell = skipDwell = 0f;
            board.Open(!MenuOpen);
            if(!MenuOpen) PauseWorld(false);
            else { menuCount++; lastMenu=menuTab; Debug.Log("V55MENU open="+menuTab+" count="+menuCount); }
            if (MenuOpen) { tutorialShownStep=-99; RefreshMenu(); board.ShowMenuChip(false); board.SetGaze(0, 0); }
            else if (!endingActive) board.ShowMenuChip(true);
        }
        public void StartPhotoTimer()
        {
            photo = true;
            board.Open(false);
            photoCountdown = 3.05f;
            lastCountdownSec = 4;
            Hint(L("35mm 自拍倒计时已启动：3 秒后按下快门", "35mm セルフタイマー：3秒後に撮影します", "35mm Self-Timer: Shutter in 3 seconds"), 3.2f);
        }
        public void SetPhotoMode(bool on)
        {
            photo = on;
            if (!on) photoCountdown = 0f;
            if (on)
            {
                board.Open(false);
                Hint(L("35mm 摄影模式：食指捏合/扳机/P 立即快门 · 右上菜单退出", "35mm 撮影モード：ピンチ/トリガーで撮影・右上のメニューで終了", "35mm Photo Mode: Pinch/Trigger/P to Snap · Top-right MENU to exit"), 4.2f);
            }
        }
        public void SnapPhotograph()
        {
            Sound("sfx_camera_shutter", Head.position, .9f);
            flashAlpha = 0.72f;
            photosTaken++;
            Save();
            try
            {
#if UNITY_EDITOR
                if (!Application.isBatchMode)
#endif
                {
                    string dir = Path.Combine(Application.persistentDataPath, "Photos");
                    Directory.CreateDirectory(dir);
                    string file = Path.Combine(dir, "Koenji_" + (future ? "2126_" : "2026_") + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
                    ScreenCapture.CaptureScreenshot(file);
                }
            }
            catch (Exception) { }
            Hint(L("咔嚓！已保存高圆寺胶片照片 #", "パシャ！高円寺スナップ保存 #", "Snap! Saved Kōenji Photo #") + photosTaken, 3.2f);
        }
        public void CycleLanguage() { lang = board.SupportsKanji ? (lang + 1) % 3 : 2; board.Display(future, lang, Goals()); Save(); }
        public void SetWeather(int w) { weather = ((w % 4) + 4) % 4; ApplyWeatherVisuals(); Save(); }

        string WeatherLabel() => weather == 0 ? L("晴朗黄昏", "夕暮れ", "Dusk / Clear") :
            weather == 1 ? L("东京细雨", "雨模様", "Tokyo Rain") :
            weather == 2 ? L("晨雾微光", "朝霧", "Morning Mist") :
            L("暮色夜景", "夜更け", "Twilight Night");

        string Goals()
        {
            if (playMode == 2) return L("观景模式  ·  自由欣赏高円寺的黄昏与百年", "観賞モード  ·  高円寺の夕暮れと百年を眺める", "Viewing Mode  ·  Take in Kōenji's dusk and a century");
            if (playMode == 1) return L("自由探索模式  ·  ", "自由探索モード  ·  ", "Free Explore  ·  ") + WeatherLabel();
            if ((memories & 1) == 0) return L("01  取车票/IC卡，在立柱读卡器验票", "01  切符/ICを取り柱の読取機へ", "01  Scan Ticket/IC Pass at pillar reader");
            if ((memories & 2) == 0) return L("02  展开 2026 站台夕刊阅读日食报道", "02  2026 ホームの夕刊を広げて読む", "02  Unfold 2026 Evening Paper");
            if ((memories & 4) == 0) return L("03  在 2026 售货机买饮料喝完后回收", "03  2026 自販機で買い飲んで回収", "03  Buy, finish & recycle a 2026 drink");
            if ((memories & 32) == 0) return L("06  寻找 2026 北侧长椅上的折纸鹤", "06  2026 北側ベンチの折り鶴を探す", "06  Find the Origami Crane on 2026 bench");
            if ((memories & 64) == 0) return L("07  前往北侧木制印章台盖高圆寺站章", "07  北側スタンプ台で高円寺駅章を押す", "07  Stamp at Kōenji Eki-Stamp Desk");
            if ((memories & 128) == 0) return L("08  在 2026 长椅入座静候中央线进站开门", "08  2026 ベンチで中央線の停車を待つ", "08  Sit on a 2026 bench as Rapid opens doors");
            if ((memories & 8) == 0) return L("04  点亮手电携至 2126 照亮生锈售货机", "04  懐中電灯で2126錆びた自販機を照らす", "04  Shine Torch into 2126 rusted vending");
            if ((memories & 16) == 0) return L("05  翻看 2126 终端上的褪色老照片背面", "05  2126 端末の古写真の裏を見る", "05  Flip the faded photo in 2126");
            if ((memories & 256) == 0) return L("09  轻触 2126 雨棚下摇曳的玻璃风铃", "09  2126 軒下のガラス風鈴を鳴らす", "09  Ring the 2126 glass wind-chime");
            if ((memories & 512) == 0) return L("10  在 2126 启封苔藓覆盖的百年时间胶囊", "10  2126 苔むしたタイムカプセルを開封", "10  Unseal the 2126 Century Time Capsule");
            if (!echoRingHeard) return L("★ 十枚残响已集齐 · 到 2126 北端「残响之环·潮汐邮局」聆听百年残响", "★ 十の残響が揃った · 2126 北端の「残響の輪・潮汐郵便局」で百年の残響を聴く", "★ Ten Echoes gathered · hear the century at 2126's Tide Post");
            return L("★ 百年残响已回响 · 自由探索 / 摄影 / 重听残响", "★ 百年の残響 回帰 · 自由探索 / 写真 / 残響を聴く", "★ Echoes of a Century returned · explore / photograph / listen again");
        }

        string MemoryCol(bool rightHalf)
        {
            string R(int bit, string zh, string ja, string en) => ((memories & bit) != 0 ? "● " : "○ ") + L(zh, ja, en);
            if (!rightHalf) return
                R(1, "01 改札刻印 (2026 验票)", "01 改札の刻印 (2026 改札)", "01 Gate Stamp (2026)") + "\n\n" +
                R(2, "02 日食夕刊 (2026 晚报)", "02 日食の夕刊 (2026 夕刊)", "02 Eclipse Paper (2026)") + "\n\n" +
                R(4, "03 百年反响 (2026 回收)", "03 百年の反響 (2026 回収)", "03 Century Echo (2026)") + "\n\n" +
                R(32, "06 遗落纸鹤 (2026 长椅)", "06 忘れ物の折り鶴 (2026)", "06 Origami Crane (2026)") + "\n\n" +
                R(64, "07 车站纪念章 (2026 印章台)", "07 駅スタンプ (2026)", "07 Eki Stamp (2026)");
            return
                R(128, "08 黄昏候车 (2026 列车开门)", "08 夕暮れの中央線 (2026)", "08 Dusk Rapid (2026)") + "\n\n" +
                R(8, "04 锈光谜题 (2126 手电+锈机)", "04 錆びた光 (2126 懐中電灯)", "04 Light in Rust (2126)") + "\n\n" +
                R(16, "05 百年回信 (2126 旧照背面)", "05 百年の手紙 (2126 古写真)", "05 By That Pillar (2126)") + "\n\n" +
                R(256, "09 雨后风铃 (2126 玻璃风铃)", "09 廃墟の風鈴 (2126)", "09 Glass Fūrin (2126)") + "\n\n" +
                R(512, "10 百年胶囊 (2126 时间胶囊)", "10 タイムカプセル (2126)", "10 Time Capsule (2126)");
        }

        string CodexBody()
        {
            if (codexPage==4 && tideReply>0) return tideReply==1
                ? L("05    已投递  /  潮声\n\n“我回来了。鞋里还进了点沙子。”\n\n——三日月澪，2026 年 8 月 31 日","05    配達済  /  波音\n\n「ただいま。靴にね、砂が入っちゃった。」\n\n三日月 澪    2026.08.31","05    DELIVERED  /  TIDE\n\n“I’m home. I’ve got a little sand in my shoes.”\n\nMio Mikazuki    31 AUG 2026")
                : L("05    已投递  /  末班车\n\n“我回来了。这次，我也坐到了靠窗那一侧。”\n\n——三日月澪，2026 年 8 月 31 日","05    配達済  /  終電\n\n「ただいま。今度は私も窓側に座れたよ。」\n\n三日月 澪    2026.08.31","05    DELIVERED  /  TRAIN\n\n“I’m home. I finally got the window seat.”\n\nMio Mikazuki    31 AUG 2026");
            switch (codexPage % 5)
            {
                case 0:
                    return L(
                        "【残响 1/5  百年残响 — Echoes of a Century】\n\n高円寺站，百年一遇，拾起时间的残响。\n2026 年，迎来最后一个夏天的站务员三日月澪，在车站留下十枚「残响」。\n2126 年，在重归自然的车站里，アオイ仍在等待那些声音。\n你是「拾响者」——穿越两个时代，拾回失落的残响。\n\nPasukalu 原创企划。高円寺，是这个百年故事的起点。",
                        "【残響 1/5  百年の残響 — Echoes of a Century】\n\n高円寺駅は、百年に一度、時間の残響を拾う。\n2026年、最後の夏を迎えた駅務員・三日月澪は、十の「残響」を駅に残した。\n2126年、自然に還った駅で、アオイがその音を待っている。\nあなたは「響き守」——二つの時代を渡り、失われた残響を集める。\n\nPasukalu オリジナル企画。高円寺は、この百年叙事の始まりの駅。",
                        "[ECHO 1/5  百年の残響 — Echoes of a Century]\n\nOnce a century, Kōenji Station gathers the echoes of time.\nIn 2026, station attendant Mio Mikazuki leaves ten Echoes behind before her last summer ends.\nIn 2126, in a station reclaimed by nature, Aoi is still listening for them.\nYou are an Echo Keeper — cross both eras and gather what time left behind.\n\nA Pasukalu original. Kōenji is the starting station of a larger century-spanning story.");
                case 1:
                    return L(
                        "【残响 2/5  17:18 快速・开往东京】\n\n系着朱橙腰带的 E233 系 0 番台。12 节不锈钢车体、受电弓、开合的车门、纵深车厢。\n\n- 14.65 秒的日食，将两个时代重叠。\n- 停靠时车门打开，可见暖灯、吊挂广告、拉环与酒红座椅。\n- 2026 年的黄昏，在长椅等待快速列车，会听见第八枚残响。",
                        "【残響 2/5  17:18 快速・東京行き】\n\n朱橙の帯を巻いたE233系0番台。12両のステンレス車体、パンタグラフ、開閉するドア、奥行きのある車内。\n\n- 14.65秒の日食が、二つの時代を重ねる。\n- 停車中にドアが開き、車内の灯り・吊り広告・吊り革・臙脂の座席が見える。\n- 2026年の黄昏、ベンチに座って快速を待つと、八番目の残響が返る。",
                        "[ECHO 2/5  17:18 RAPID FOR TOKYO]\n\nE233-0 in vermilion orange: twelve brushed-steel cars, pantographs, sliding doors and deep interiors.\n\n- A 14.65s eclipse overlaps the two eras.\n- When the doors open, the warm lights, ads, straps, poles and burgundy seats appear.\n- Sit on a 2026 bench at dusk to receive the eighth echo.");
                case 2:
                    return L(
                        "【残响 3/5  2126 重归野性的车站】\n\n越过 14.65 秒日食的百年后，高円寺站被蕨类、树木、苔藓与水温柔接管。\n浅水映着雨棚，锦鲤缓缓巡游。\n\n- 从 2026 带来的「手电筒」与「KOENJI PASS」，是生锈售货机与百年时间胶囊的钥匙。\n- 北侧雨棚下的江户风铃、覆苔的时间胶囊，以及北端的「残响之环·潮汐邮局」。",
                        "【残響 3/5  2126 再野生化した駅】\n\n14.65秒の日食を越えた百年後、高円寺駅はシダと木々、苔と水に包まれている。\n浅い水たまりに雨棚が映り、鯉がゆっくり巡る。\n\n- 2026年から持ち運べる「懐中電灯」と「KOENJI PASS」が、錆びた自販機と百年タイムカプセルの鍵になる。\n- 北側の軒下の江戸風鈴、苔むしたタイムカプセル、そして北端の「残響の輪・潮汐郵便局」へ。",
                        "[ECHO 3/5  2126 — THE REWILDED STATION]\n\nA century after the 14.65s eclipse, Kōenji is held by ferns, trees, moss and shallow water.\nThe canopy reflects in pools; koi drift beneath.\n\n- Carry the Torch and KOENJI PASS from 2026 to wake the rusted vending machine and the century capsule.\n- Visit the north wind-chime, the mossy capsule and the Tide Post.");
                case 3:
                    return L(
                        "【残响 4/5  单手指南】\n\n指向按钮，光点变青时捏合，松开确认。移开取消。\n右上「菜单」可轻捏，也可让头朝向它停留。\n捏合地面传送。快捷菜单可转向、放下物品和手动保存。\n集齐十枚后，从「潮汐邮局」查看进度、重听或改选。",
                        "【残響 4/5  片手ガイド】\n\n青い印でピンチ、離して決定。外すと取消。\n右上のメニューは顔を向けて待っても開きます。\n床で移動。メニューで旋回、置く、保存。\n十個集めたら潮汐郵便局で再生・再選択。",
                        "[4/5  ONE HAND]\n\nAim for teal. Pinch and release. Move off to cancel.\nPinch MENU at top right or turn your head towards it and wait.\nPinch floor to travel. Turn, drop or save from Quick Menu.\nGather ten Echoes to replay either reply at the Tide Post.");
                default:
                    return L(
                        "05     三日月澪  /  アオイ\n\n澪在最后一班车开走后，把站门的钥匙和一张单程票留给百年后的旅人。\n\nアオイ录下潮声，也录下列车。你想让澪听见哪一种？\n\n2126 年 · 潮汐邮局",
                        "05     三日月 澪  /  アオイ\n\n最後の電車を見送った澪は、百年後の旅人に駅の鍵と片道切符を残した。\n\nアオイが録った波と電車。澪にどちらを届けよう。\n\n2126年・潮汐郵便局",
                        "05     MIO  /  AOI\n\nAfter the last departure, Mio left her keys and a one-way ticket for a traveller a century away.\n\nAoi recorded the tide and a train. Which sound will you send home?\n\n2126    /    TIDE POST");
            }
        }

        string[] TabNames() => new[] { L("旅程·探索", "旅程·探索", "JOURNEY"), L("百年残响", "百年の残響", "ECHOES"), L("图鉴·世界", "図鑑·世界", "GUIDE"), L("声音·画质", "音声·画質", "AUDIO·FX"), L("舒适·无障碍", "快適·支援", "COMFORT") };

        string[] PageLabels()
        {
            if (customEditor) return new[] {
                L("渲染比例  ", "描画スケール  ", "Render Scale  ") + Mathf.RoundToInt(customScale * 100f) + "%",
                L("阴影  ", "影  ", "Shadows  ") + (customShadow == 0 ? L("关", "オフ", "Off") : customShadow == 1 ? L("硬影 10m", "ハード 10m", "Hard 10m") : customShadow == 2 ? L("柔影 18m", "ソフト 18m", "Soft 18m") : L("柔影 46m", "ソフト 46m", "Soft 46m")),
                L("抗锯齿  ", "アンチエイリアス  ", "Anti-Aliasing  ") + (customMsaa > 0 ? "MSAA 2x" : L("关", "オフ", "Off")),
                L("体积光束  ", "ボリュームライト  ", "Sunbeams  ") + (customBeams * 2) + " / 10",
                L("水体光学  ", "水面光学  ", "Water Optics  ") + (customWater == 0 ? L("低", "低", "Low") : customWater == 1 ? L("中", "中", "Mid") : customWater == 2 ? L("高", "高", "High") : L("电影级", "シネマ", "Cinematic")),
                L("固定注视点渲染  ", "固定フォビエーション  ", "Fixed Foveation  ") + (customFfr == 0 ? L("关", "オフ", "Off") : customFfr == 1 ? L("低", "低", "Low") : customFfr == 2 ? L("中", "中", "Med") : customFfr == 3 ? L("高", "高", "High") : L("最高", "最高", "TopHigh")),
                L("材质细节  ", "マテリアル詳細  ", "Material Detail  ") + (customFast > 0 ? L("性能（快速着色）", "性能（高速）", "Fast") : L("电影（全程序化细节）", "シネマ（フル）", "Cinematic (full)")),
                L("恢复默认设置（保留存档）", "設定を初期化（保持）", "Reset All Settings"),
                L("完成并返回", "完了して戻る", "Done · Back"),
                L("继续探索", "探索に戻る", "Continue")
            };
            if (menuTab == 0) return new[] {
                future ? L("穿越返回 2026", "2026年へ戻る", "Return to 2026") : L("时空穿越 2126", "2126年へ渡る", "Travel to 2126"),
                L("天气  ", "天気  ", "Weather  ") + WeatherLabel(),
                L("模式  ", "モード  ", "Mode  ") + (playMode == 0 ? L("故事", "物語", "Story") : playMode == 1 ? L("自由探索", "自由探索", "Free Explore") : L("观景", "観賞", "Viewing")),
                future ? L("站台  2126 荒废", "2126 廃線ホーム", "2126 Overgrown") : L("呼叫下班中央线", "次の電車を呼ぶ", "Call Next Train"),
                chair ? L("起身", "立つ", "Stand Up") : L("传送落点", "テレポート", "Teleport"),
                held ? L("使用手中物品", "アイテムを使う", "Use Held Item") : L("物品全部归位", "アイテム初期化", "Reset Items"),
                held ? L("放下手中物品", "アイテムを置く", "Drop Held Item") : L("返回站台起点", "出発点へ戻る", "Return to Start"),
                L("35mm 摄影 / 3秒自拍 (#" + photosTaken + ")", "35mm 撮影 / タイマー (#" + photosTaken + ")", "35mm Photo / Timer (#" + photosTaken + ")"),
                L("重玩新手教程", "チュートリアルを再体験", "Replay Tutorial"),
                L("继续探索", "探索に戻る", "Continue")
            };
            if (menuTab == 1) return new[] {
                "","","","","","","","",
                future ? L("返回 2026 寻访残响", "2026年へ戻る", "Return to 2026") : L("穿越 2126 揭晓后续", "2126年へ渡る", "Travel to 2126"),
                L("继续探索", "探索に戻る", "Continue")
            };
            if (menuTab == 2) return new[] {
                "","","","","","","","",
                L("下一页 (" + ((codexPage % 5) + 1) + "/5)", "次のページ (" + ((codexPage % 5) + 1) + "/5)", "Next Page (" + ((codexPage % 5) + 1) + "/5)"),
                L("继续探索", "探索に戻る", "Continue")
            };
            if (menuTab == 3) return new[] {
                L("主音量   ", "全体音量   ", "Master   ") + volMaster * 20 + "%",
                L("环境音   ", "環境音   ", "Ambient   ") + volAmbient * 20 + "%",
                L("交互/列车  ", "効果/列車  ", "SFX/Train  ") + volSfx * 20 + "%",
                L("日语站台广播 ", "駅放送/旋律 ", "JP PA Audio ") + volPa * 20 + "%",
                snap ? L("转向  30°分段", "旋回  30°段階", "Turn  30° Snap") : L("转向  平滑连续", "旋回  連続", "Turn  Smooth"),
                L("步速  ", "歩速  ", "Speed  ") + (.85f + .45f * speed).ToString("0.00") + " m/s",
                L("画质  ", "画質  ", "Graphics  ") + QualityName(),
                quick ? L("转场  1.35s 舒适", "演出  1.35s 短縮", "Transit  1.35s") : L("转场  14.65s 电影", "演出  14.65s 映画", "Transit  14.65s"),
                L("自定义画质设置…", "カスタム画質設定…", "Custom Graphics…"),
                L("继续探索", "探索に戻る", "Continue")
            };
            return new[] {
                L("惯用手  ", "利き手  ", "Dominant Hand  ") + (leftHanded ? L("左手", "左", "Left") : L("右手", "右", "Right")),
                L("姿态  ", "姿勢  ", "Posture  ") + (seatedMode ? L("坐姿（+0.35m）", "着席（+0.35m）", "Seated (+0.35m)") : L("站姿", "立位", "Standing")),
                L("身高校准（站立）", "身長キャリブレーション（立位）", "Calibrate Height (Standing)"),
                L("字幕与操作反馈  ", "字幕・フィードバック  ", "Subtitles & Feedback  ") + (subtitles ? L("开", "表示", "ON") : L("关", "非表示", "OFF")),
                L("引导/字幕字号  ", "ガイド・字幕サイズ  ", "Guide/Subtitle Size  ") + (largeText ? L("大", "大", "Large") : L("标准", "標準", "Standard")),
                L("任务引导  ", "タスクガイド  ", "Guidance  ") + (guidanceMode == 2 ? L("强", "強", "Strong") : guidanceMode == 1 ? L("标准", "標準", "Standard") : L("关", "オフ", "Off")),
                L("语言  简体中文", "言語  日本語", "Language  EN"),
                L("手势练习 · 十步","手の練習 · 10 歩","Hand practice · 10 steps"),
                L("重玩新手教程", "チュートリアルを再体験", "Replay Tutorial"),
                L("继续探索", "探索に戻る", "Continue")
            };
        }

        void RefreshMenu()
        {
            string goalText = customEditor ? L("自定义画质  ·  逐项调整并实时生效", "カスタム画質  ·  項目ごとに即時反映", "Custom Graphics  ·  adjust each item, applied live") : Goals();
            string helpText = customEditor
                ? L("选择任意项循环调整；阴影/分辨率/AA/光束/水体/FFR 均实时生效；「完成并返回」保留设置", "項目を選択して循環調整。影・解像度・AA・光束・水面・FFRは即時反映。「完了して戻る」で保存", "Select an item to cycle it; shadows, scale, AA, beams, water and FFR apply live. Done keeps your settings.")
                : L("食指捏合：选择/抓取/使用 · 腕边菜单：转向/放下 · 看右上「菜单」或腕边「菜单」打开 · 地面捏合传送", "人差し指ピンチ：決定/つかむ/使う · 手首メニュー：旋回/置く · 右上か手首の「メニュー」 · 床ピンチで移動", "Index pinch: Select/Grab/Use · Wrist strip: Turn/Drop · Top-right or wrist MENU · Pinch floor to teleport");
            if(menuTab>=5) {
                goalText=menuTab==6?TideGoal():Goals();
                helpText=menuTab==6?L("已归档","保存済み","Archived")+"   "+((archivedRoutes&1)!=0?"● ":"○ ")+L("潮声","波音","Tide")+"     "+((archivedRoutes&2)!=0?"● ":"○ ")+L("列车","電車","Train")
                    :L("指向后捏合，松开确认。移开取消。上方标签可直接进入设置。","狙ってピンチ、離して決定。外すと取消。設定は上のタブへ。","Aim, pinch and release. Move off to cancel. Use the tabs above for settings.");
            }
            if(menuTab==7) helpText=L("右手掌朝自己，拇指轻触小指。松开放置，再做一次关闭。","右の手のひらを向け小指と親指を合わせる。離すと配置、繰り返すと閉じます。","Face your right palm. Touch thumb to pinky and release to place. Repeat to close.");
            if(pausedByPlayer) goalText=L("已暂停 · 继续探索即可恢复","一時停止 · 探索に戻ると再開","Paused · Continue to resume");
            board.SetArchive(archivedRoutes!=0);
            board.Paint(menuTab, future, MemoryCount, recycled, TabNames(), menuTab==7?ActionLabels():menuTab>=5?Shortcuts():PageLabels(),
                MemoryCol(false), MemoryCol(true), CodexBody(), menuTab==7?L("掌心速览","手のひら","PALM MENU"):menuTab==6?L("潮汐邮局","潮汐郵便局","TIDE POST"):menuTab==5?L("快捷菜单","クイックメニュー","QUICK MENU"):L("百年残响", "百年の残響", "ECHOES OF A CENTURY"), goalText, helpText, codexPage);
            board.SetUtilityText(menuTab==5?L("掌心","手のひら","PALM"):L("快捷", "クイック", "QUICK"), menuTab>=5?(pausedByPlayer?L("恢复","再開","RESUME"):L("暂停","停止","PAUSE")):L("重置", "リセット", "RESET"));
        }

        public void Command(int i)
        {
            Sound("sfx_ui_click", Head.position, .55f);
            if (i == 14) { if(menuTab==5) ShowPanel(7); else OpenQuick(); return; }
            if (i == 15)
            {
                if(menuTab>=5){PauseWorld(!pausedByPlayer); RefreshMenu(); return;}
                customEditor = false;
                if (Time.unscaledTime < resetConfirmUntil)
                {
                    resetConfirmUntil = 0f; ResetProgress(); return;
                }
                resetConfirmUntil = Time.unscaledTime + 4.5f;
                Hint(L("再次选择「重置」确认：清空 10 枚残響并重新开始教程（照片保留）", "もう一度「リセット」で確認：残響を消してチュートリアルへ（写真は保持）", "Select RESET again to confirm: clears the ten Echoes and restarts the tutorial (photos kept)"), 4.5f);
                return;
            }
            if (i >= 0 && i <= 4) { customEditor = false; menuTab = i; RefreshMenu(); return; }
            if(menuTab==7) { ActionCommand(i==16?0:i-4); return; }
            if(menuTab>=5) { QuickCommand(i==16?0:i-4); return; }
            int slot = i==16 ? 0 : i-4; // 4 is the fifth navigation tab.
            if (customEditor)
            {
                if (slot == 9) { customEditor = false; board.Open(false); return; }
                HandleCustomEditor(slot);
                return;
            }
            if (slot == 9) { board.Open(false); return; }
            if (menuTab == 0)
            {
                switch (slot)
                {
                    case 0: BeginTransit(); return;
                    case 1: SetWeather(weather + 1); RefreshMenu(); return;
                    case 2: playMode = (playMode + 1) % 3; board.Display(future, lang, Goals()); Save(); RefreshMenu(); return;
                    case 3: board.Open(false); SummonNextTrain(); return;
                    case 4: board.Open(false); if (chair) Stand(); else { warpArmed = true; Hint(L("选取地面光环传送", "床を選んで移動", "Select a clear landing spot")); } return;
                    case 5: if (held) UseItem(); else ResetItems(); board.Open(false); return;
                    case 6: if (held) Drop(); else Home(); board.Open(false); return;
                    case 7: if (photo) StartPhotoTimer(); else SetPhotoMode(true); return;
                    case 8: board.Open(false); StartTutorial(true); return;
                }
            }
            else if (menuTab == 1)
            {
                if (slot == 8) { BeginTransit(); return; }
            }
            else if (menuTab == 2)
            {
                if (slot == 8) { codexPage = (codexPage + 1) % 5; RefreshMenu(); return; }
            }
            else if (menuTab == 3)
            {
                switch (slot)
                {
                    case 0: volMaster = (volMaster + 1) % 6; break;
                    case 1: volAmbient = (volAmbient + 1) % 6; break;
                    case 2: volSfx = (volSfx + 1) % 6; break;
                    case 3: volPa = (volPa + 1) % 6; PlayPA("pa_arrival_chime", .85f); break;
                    case 4: snap = !snap; break;
                    case 5: speed = (speed + 1) % 3; break;
                    case 6: CycleQuality(); break;
                    case 7: quick = !quick; break;
                    case 8: customEditor = true; RefreshMenu(); return;
                }
                Save(); RefreshMenu();
            }
            else if (menuTab == 4)
            {
                switch (slot)
                {
                    case 0: ToggleHandedness(); break;
                    case 1: ToggleSeated(); break;
                    case 2: CalibrateHeight(); break;
                    case 3: ToggleSubtitles(); break;
                    case 4: ToggleLargeText(); break;
                    case 5: CycleGuidance(); break;
                    case 6: CycleLanguage(); break;
                    case 7: BeginPractice(); return;
                    case 8: board.Open(false); StartTutorial(true); return;
                }
                Save(); RefreshMenu();
            }
        }
        void HandleCustomEditor(int slot)
        {
            switch (slot)
            {
                case 0:
                    customScale = Mathf.Round((customScale + .05f) * 100f) / 100f;
                    if (customScale > 1.001f) customScale = .70f;
                    break;
                case 1: customShadow = (customShadow + 1) % 4; break;
                case 2: customMsaa = customMsaa > 0 ? 0 : 2; break;
                case 3: customBeams = (customBeams + 1) % 6; break;
                case 4: customWater = (customWater + 1) % 4; break;
                case 5: customFfr = (customFfr + 1) % 5; break;
                case 6:
                    customFast = customFast > 0 ? 0 : 1;
                    break;
                case 7:
                    ResetAllSettings();
                    customEditor = true; RefreshMenu(); return;
                case 8:
                    customEditor = false; RefreshMenu(); return;
            }
            qualityMode = 4;
            ApplyQuality(); Save(); RefreshMenu();
            Debug.Log("V5CUSTOM scale=" + customScale.ToString("0.00") + " shadow=" + customShadow + " msaa=" + customMsaa + " beams=" + customBeams * 2 + " water=" + customWater + " ffr=" + customFfr + " fast=" + customFast);
        }
        void ResetAllSettings()
        {
            volMaster = volAmbient = volSfx = volPa = 4; snap = true; speed = 1; quick = false;
            gestureWalk=true;musicLevel=5;
            qualityMode = 1; subtitles = true; largeText = false; guidanceMode = 2; diagOn = false;
            customScale = .74f; customShadow = 1; customMsaa = 0; customBeams = 2; customWater = 1; customFfr = 3; customFast = 1;
            ApplyQuality(); board.SetAccessibility(false); board.SetDiagnostic(false, "");
            Save();
            Hint(L("已恢复默认设置（残響与照片保留）", "設定を初期化しました（残響・写真は保持）", "Settings reset to defaults (echoes and photos kept)"), 4f);
        }
#if UNITY_EDITOR
        public void CheckHide() { photo = true; noticeUntil = 0; board.Caption("", false); board.Cursor(false, default, false, 0); board.SetPhotoOverlay(false, "", 0); }
        public void CheckPanel(int tab = 0) => ShowPanel(tab);
        public void CheckLong() { quick = false; photo = false; }
        public void CheckTrainAt(float cycleSec) { railClock = cycleSec; ResetTrainCues(); TickAtmosphere(.05f); }
        public void CheckTutorialSet(int s) { tutorialStep = s; tutorialShownStep = -99; tutorialStepAt = Time.unscaledTime; tutorialShownAt = Time.unscaledTime; if (s == 3) tutorialStartYaw = Head.eulerAngles.y; }
        public void CheckPlaceGazeChips() { if (board != null) board.PlaceGazeChips(Head, TutorialActive, true); }
        public void CheckStartChoose() { atStartGate = true; startBoot = false; if (board != null) { board.HideStart(); ShowStartChoose(); } }
        public void CheckPlaceStart() { if (board != null) board.PlaceStart(Head); }
#endif

        // ---------------- V5 polish: boot/continue gate, posture/height, accessibility, resumable save ----------------
        float PostureTarget() => (seatedMode ? 0.35f : 0f) + heightTrim;
        void ApplyPostureTo(float target)
        {
            float d = target - postureOffset;
            if (Mathf.Abs(d) > 0.00001f) rig.position += Vector3.up * d;
            postureOffset = target;
        }
        void ToggleSeated()
        {
            seatedMode = !seatedMode;
            ApplyPostureTo(PostureTarget());
            Save();
            Hint(seatedMode
                ? L("已切换坐姿模式：虚拟视点抬高 0.35 m；可在「舒适·无障碍」重新校准身高", "着席モード：視点を0.35m上げました。「快適・アクセシビリティ」で再調整可能", "Seated mode: virtual viewpoint raised 0.35 m; recalibrate height in Comfort & Access.")
                : L("已切换站姿模式：视点回到自然站立高度", "立ちモード：自然な立位視点に戻りました", "Standing mode: natural eye height restored."), 4.5f);
            Debug.Log("V5POSTURE seated=" + (seatedMode ? "1" : "0") + " trim=" + heightTrim.ToString("0.00") + " eyeH=" + (Head.position.y - rig.position.y).ToString("0.00"));
        }
        void CalibrateHeight()
        {
            if (seatedMode)
            {
                Hint(L("请先切回站姿并自然站直，再进行身高校准", "まず立ちモードに戻り、まっすぐ立ってからキャリブレーション", "Switch back to Standing and stand upright before calibrating height."), 4.5f);
                return;
            }
            float physicalEye = Head.position.y - rig.position.y;
            heightTrim = Mathf.Clamp(1.60f - physicalEye, -.25f, .35f);
            ApplyPostureTo(PostureTarget());
            Save();
            Hint(L("身高已校准：以当前站姿眼高对齐虚拟 1.60 m（微调 ", "身長を較正：現在の立位眼高を仮想1.60mに合わせました（微調整 ", "Height calibrated: current standing eye height aligned to virtual 1.60 m (trim ") + heightTrim.ToString("+0.00;-0.00") + " m）", 5f);
            Debug.Log("V5HEIGHT physicalEye=" + physicalEye.ToString("0.00") + " trim=" + heightTrim.ToString("0.00") + " virtualEye=" + (Head.position.y - rig.position.y).ToString("0.00"));
        }
        void ResetHeightTrim()
        {
            heightTrim = 0f;
            ApplyPostureTo(PostureTarget());
            Save();
            Hint(L("身高微调已归零", "身長補正をリセット", "Height trim reset to zero."), 3.5f);
        }
        void ApplyResume()
        {
            bool era2126 = resumeEra == 2126;
            if (future != era2126) { future = era2126; ApplyEra(future); }
            Vector3 p = new Vector3(resumeX, 0f, resumeZ);
            if (Clear(p) && Place(p))
            {
                float dy = Mathf.DeltaAngle(Head.eulerAngles.y, resumeYaw);
                if(!tracking) rig.RotateAround(Head.position, Vector3.up, dy);
                lastFoot = EyeFloor;
            }
            else Home();
            ApplyPostureTo(PostureTarget());
            lastSaveX = EyeFloor.x; lastSaveZ = EyeFloor.z; lastSaveYaw = Head.eulerAngles.y; lastSaveEra = future ? 2126 : 2026;
            Debug.Log("V5RESUME era=" + (future ? 2126 : 2026) + " pos=" + lastSaveX.ToString("0.00") + "," + lastSaveZ.ToString("0.00") + " yaw=" + lastSaveYaw.ToString("0.0"));
        }
        bool HasJourneyProgress => hasSave || tutorialDone || MemoryCount > 0 || photosTaken > 0 || endingSeen;
        void ShowStartChoose()
        {
            bool firstRun = !HasJourneyProgress;
            string state = firstRun
                ? L("欢迎，拾响者  ·  百年残响", "ようこそ、響き守  ·  百年の残響へ", "WELCOME, ECHO KEEPER  ·  ECHOES OF A CENTURY")
                : L("欢迎回来，拾响者  ·  残响 ", "おかえりなさい、響き守  ·  残響 ", "WELCOME BACK, ECHO KEEPER  ·  ECHOES ") + MemoryCount + "/10  ·  " + L("照片 ", "写真 ", "PHOTOS ") + photosTaken + (echoRingHeard ? L("  ·  百年残响已回响", "  ·  百年の残響 回帰", "  ·  ECHO RING HEARD") : endingSeen ? L("  ·  结局已达成", "  ·  エンディング達成", "  ·  ENDING SEEN") : "");
            string body = firstRun
                ? L("《百年残响 — Echoes of a Century》\n2026 与 2126，被同一座车站的十枚残响连接。\n收集残响，去站台尽头的「残响之环·潮汐邮局」聆听那封跨越百年的回信。",
                    "《百年の残響 — Echoes of a Century》\n2026と2126、同じ駅の十の残響が二つの時代を結ぶ。\n残響を集め、ホームの果ての「残響の輪・潮汐郵便局」で百年越しの手紙を聴こう。",
                    "《百年の残響 — Echoes of a Century》\n2026 and 2126 are joined by ten Echoes left in one station.\nGather them, then listen at the Tide Post for a letter sent across a century.")
                : L("继续上次的旅程。残響、照片、画质、位置与设置会自动保存。\n也可重玩引导，或进入后从菜单「重置」重新开始。",
                    "前回の続きから。残響・写真・画質・位置・設定は自動保存されます。\nチュートリアル再体験、または入場後にメニューからリセット可能。",
                    "Continue where you left off — echoes, photos, quality, position and settings are auto-saved.\nReplay the guide, or reset the journey from the in-game Menu.");
            string primary = firstRun ? L("开始旅程  ·  新手引导", "旅をはじめる  ·  チュートリアル", "Begin Journey  ·  Tutorial") : L("继续旅程", "旅を続ける", "Continue Journey");
            string secondary = firstRun ? L("跳过引导  ·  直接探索", "ガイドを省略  ·  探索へ", "Skip Guide  ·  Explore") : L("重玩新手引导", "チュートリアルを再体験", "Replay Tutorial");
            string footer = L("PASUKALU ORIGINAL  ·  百年の残響 — Echoes of a Century  ·  捏合 / 扳机选择  ·  视线约 1 秒确认", "PASUKALU ORIGINAL  ·  百年の残響 — Echoes of a Century  ·  ピンチ / トリガー  ·  視線約1秒", "PASUKALU ORIGINAL  ·  百年の残響 — Echoes of a Century  ·  Pinch / Trigger  ·  or gaze ~1s");
            board.ShowStart(true, false, state, body, primary, secondary, footer);
            board.PlaceStart(Head);
            startHover = -1; startDwell = 0f; board.SetStartHover(-1, 0f);
        }
        void ChooseStart(int choice)
        {
            if (!atStartGate) return;
            bool firstRun = !HasJourneyProgress;
            atStartGate = false; startBoot = false; started = true;
            PlayTheme(false, 0f);
            if (echoRing) echoRing.SetActive(true);
            if (board != null) { board.HideStart(); board.ShowMenuChip(true); board.SetObjective(""); }
            Sound("sfx_ui_click", Head.position, .6f); input.Click();
            if (choice == 0)
            {
                if (firstRun) { playMode = 0; StartTutorial(false); }
                else { ApplyResume(); ResumeGuide(); Hint(L("欢迎回来，拾响者  ·  继续百年残响的旅程", "おかえりなさい、響き守  ·  百年の残響の続きへ", "Welcome back, Echo Keeper  ·  continue the century of echoes"), 5f); }
            }
            else
            {
                playMode = 0;
                if (firstRun) { SkipTutorial(false); Hint(L("已跳过新手引导  ·  目标在左上角；随时可从菜单「教学」重玩", "ガイドを省略しました  ·  目標は左上。メニュー「チュートリアル」で再体験可能", "Guide skipped  ·  goal top-left; replay anytime from Tutorial in the menu"), 6f); }
                else StartTutorial(true);
            }
            if(store.Recovered) Hint(L("已加载可用记录，请核对进度","利用可能な記録を復元しました","Check progress after recovery"),6);
            Save();
            Debug.Log("V5START choice=" + choice + " firstRun=" + (firstRun ? "1" : "0") + " era=" + (future ? 2126 : 2026) + " memories=" + MemoryCount);
        }
        void TickStartGate(float dt)
        {
            if (board == null) return;
            board.ShowMenuChip(false); board.SetObjective(""); board.ShowTutorial(false); board.Caption("", false);
            board.Cursor(false, default, false, 0); board.SetPhotoOverlay(false, "", 0);
            if (echoRing && echoRing.activeSelf) echoRing.SetActive(false);
            if (handVis) handVis.Render(input, true, false, false, false, default, "");
            if (startBoot)
            {
                float p = Mathf.Clamp01(1f - (startBootAt - Time.unscaledTime) / 2.5f);
                board.SetStartProgress(p, L("正在拾起时间的残响… ", "時間の残響を拾っています… ", "Gathering the echoes of time… ") + Mathf.RoundToInt(p * 100f) + "%");
                if (Time.unscaledTime >= startBootAt) { startBoot = false; ShowStartChoose(); }
                return;
            }
            int choice = board.StartPoint(input.ray);
            if (choice != startHover) { startHover = choice; startDwell = 0f; board.SetStartHover(choice, 0f); }
            bool confirm=ReleasedOn(choice<0?"":choice==0?"begin":"alternate");
            board.Cursor(true,input.ray.GetPoint(Mathf.Max(.2f,Vector3.Distance(Head.position,board.StartWorld))),choice>=0,startDwell/.95f,click.Pressed);
            if(handVis) handVis.Render(input,false,choice>=0,false,false,input.ray.GetPoint(1.5f),"");
            if (choice >= 0 && input.gaze && !input.handLost) startDwell += dt;
            else if (!input.gaze) startDwell = 0f;
            if (choice >= 0 && (confirm || (input.gaze && startDwell > .95f))) { ChooseStart(choice); return; }
            board.SetStartHover(startHover, startDwell / .95f);
        }
        void TickFastCulling(bool force)
        {
            if (perfProbe) return;
            if (!force && Time.unscaledTime < fastCullAt) return;
            fastCullAt = Time.unscaledTime + .75f;
            if (fastCutoutRenderers == null)
            {
                var list = new List<Renderer>();
                foreach (var r in world.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    foreach (var m in r.sharedMaterials) { if (m && m.shader && m.shader.name.Contains("Cutout")) { list.Add(r); break; } }
                }
                fastCutoutRenderers = list.ToArray();
                PrepareGrove();
            }
            int hidden = 0;
            Vector3 eye = EyeFloor;
            foreach (var r in fastCutoutRenderers)
            {
                if (r == null) continue;
                bool on = true;
                if (fastMaterials)
                {
                    Vector3 b = r.bounds.center;
                    float dx = b.x - eye.x, dz = b.z - eye.z;
                    on = !groveParents.Contains(r) && cullCutoutDist > 0f && (dx * dx + dz * dz) < cullCutoutDist * cullCutoutDist;
                }
                if (on) { if (fastCulled.Remove(r)) r.enabled = true; }
                else
                {
                    if (r.enabled) { r.enabled = false; fastCulled.Add(r); }
                    hidden++;
                }
            }
            TickGrove(eye);
            if (hidden != fastCullShown)
            {
                fastCullShown = hidden;
                Debug.Log("V5CULL cutoutFar hidden=" + hidden + " total=" + fastCutoutRenderers.Length + " fast=" + (fastMaterials ? "1" : "0") + " dist=" + cullCutoutDist.ToString("0"));
            }
        }
        void ApplyCutoutFastState(bool fast)
        {
            if (fastCutoutRenderers == null) return;
            if (cutoutFastShader == null) cutoutFastShader = Resources.Load<Shader>("Shaders/StationCutoutFast");
            foreach (var r in fastCutoutRenderers)
            {
                if (!r) continue;
                foreach (var m in r.sharedMaterials)
                {
                    if (!m || !m.shader || !m.shader.name.Contains("Cutout")) continue;
                    if (!cutoutShaderOrig.ContainsKey(m)) cutoutShaderOrig[m] = m.shader;
                    if (!cutoutCullOrig.ContainsKey(m)) cutoutCullOrig[m] = m.GetFloat("_Cull");
                    float orig = cutoutCullOrig[m];
                    if (fast && cutoutFastShader != null && cutoutFastShader.name != "Hidden/InternalErrorShader")
                    {
                        if (m.shader != cutoutFastShader) m.shader = cutoutFastShader;
                    }
                    else if (m.shader != cutoutShaderOrig[m]) m.shader = cutoutShaderOrig[m];
                    float want = fast ? 2f : orig; // backface cull foliage in fast mode; High keeps original double-sided cards
                    if (Mathf.Abs(m.GetFloat("_Cull") - want) > .01f) m.SetFloat("_Cull", want);
                }
            }
        }
        void ApplyPerfProbe(string probe)
        {
            var parts = probe.Split('+');
            int cut = 0, water = 0, transp = 0, beams = 0, rain = 0, opaque = 0, sky = 0;
            foreach (var r in world.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled) continue;
                string sn = "";
                foreach (var m in r.sharedMaterials) { if (m && m.shader) { sn = m.shader.name; break; } }
                if (sn.Length == 0) continue;
                bool off = false;
                foreach (var p in parts)
                {
                    if (p == "cutout" && (sn.Contains("Cutout") || sn=="Pasukalu/Canopy")) { cut++; off = true; }
                    else if (p == "water" && sn.Contains("Water")) { water++; off = true; }
                    else if (p == "transp" && sn.Contains("Transparent")) { transp++; off = true; }
                    else if (p == "beams" && sn.Contains("Sunbeams")) { beams++; off = true; }
                    else if (p == "rain" && sn.Contains("Rain")) { rain++; off = true; }
                    else if (p == "opaque" && sn.Contains("Opaque")) { opaque++; off = true; }
                    else if (p == "sky" && sn.Contains("Sky")) { sky++; off = true; }
                }
                if (off) r.enabled = false;
            }
            Debug.Log("V5PROBE " + probe + " cutout=" + cut + " water=" + water + " transp=" + transp + " beams=" + beams + " rain=" + rain + " opaque=" + opaque + " sky=" + sky);
        }
        void PlayTheme(bool on, float volume)
        {
            if (themeSrc == null || themeSrc.clip == null) return;
            if (!on) { if (themeSrc.isPlaying) themeSrc.Stop(); return; }
            themeSrc.loop = true;
            themeSrc.volume = Mathf.Clamp01(volume) * Mathf.Clamp01(volMaster * musicLevel / 25f);
            if (!themeSrc.isPlaying) themeSrc.Play();
        }
        void BuildEchoRing()
        {
            var prefab=Resources.Load<GameObject>("TidePost");
            if (!prefab) { Debug.LogError("TIDE missing baked prefab. Run TideAtelier.Bind."); return; }
            echoRing=Instantiate(prefab,new Vector3(-1.90f,.04f,4.6f),Quaternion.Euler(0,180,0),world);
            echoRing.name="EchoRing";
            post=echoRing.GetComponent<TidePost>();
            if(savedPage>=2) post.Restore(savedPage,savedRail,savedBeat);
            interactive["EchoRing"]=post.center;
            interactive["TideSea"]=post.waves;
            interactive["TideRail"]=post.wheels;
            echoRing.SetActive(false);
        }
        bool PostPlaying => future && post && post.page>=6 && post.page<10 && Vector3.Distance(EyeFloor,post.transform.position)<=6f;
        void TickEchoRing(float dt)
        {
            if (!post) return;
            bool available=future && !Crossing;
            float distance=Vector3.Distance(EyeFloor,post.transform.position);
            board.UsePostLayout(available && distance<=4.5f && post.page>=2);
            int before=post.page;
            post.Drive(available, memories==AllMemoriesMask,lang,distance,volMaster*musicLevel/25f,volMaster*volSfx/25f, MenuOpen || appPaused || focusLost || photo);
            if(before!=post.page && post.page>=6 && !post.delivered) Save();
            if (available && distance<=4.5f && !MenuOpen && tutorialStep<0 && !photo && guidanceMode>0) {
                int key=post.page+lang*11;
                if(tideHintKey!=key) { tideHintKey=key; Hint(TideGoal(),3.2f); }
            }
            else tideHintKey=-1;
            if(post.delivered)
            {
                post.delivered=false; echoRingHeard=true; endingSeen=true; tideReply=post.rail?2:1;
                objectiveCache=""; Save();
                Debug.Log("TIDE reply delivered "+tideReply);
            }
        }
        void TickTideTest()
        {
            if (!post || !started || atStartGate || Crossing) return;
            if(!store.Isolated || tideTest<1 || tideTest>2) return;
            if (tideTestStep == 0)
            {
                if (Time.unscaledTime < tideTestAt) return;
                // QA slot only. Simulate nine earlier discoveries, collect the actual last echo.
                if(!future) ApplyEra(true);
                if(memories!=AllMemoriesMask) { memories=511; Touch(FindSite("Prop_TimeCapsule_2126")); }
                if(!Place(post.transform.TransformPoint(new Vector3(0f, 0f, -2.06f))) || memories!=AllMemoriesMask) {
                    Debug.LogError("V55TEST unlock or approach failed"); tideTestDone=true; return;
                }
                post.Drive(true,true,lang,2.06f,.8f,.8f);
                Touch(post.center);
                tideTestStep = 1; tideTestAt = Time.unscaledTime + 2.2f;
                Debug.Log("V5TIDETEST start route=" + tideTest + " page=" + post.page);
                return;
            }
            if (Time.unscaledTime < tideTestAt) return;
            switch (tideTestStep)
            {
                case 1:
                    if (post.page < 2) { tideTestAt = Time.unscaledTime + .5f; break; }
                    Touch(post.center); tideTestStep = 2; tideTestAt = Time.unscaledTime + 2.0f; break;
                case 2:
                    if (post.page != 3) { tideTestAt = Time.unscaledTime + .5f; break; }
                    Touch(tideTest == 2 ? post.wheels : post.waves); tideTestStep = 3; tideTestAt = Time.unscaledTime + 2.0f; break;
                case 3:
                    if (post.page < 4) { tideTestAt = Time.unscaledTime + .5f; break; }
                    Touch(post.center); tideTestStep = 4; tideTestAt = Time.unscaledTime + 2.2f; break;
                case 4:
                    if (post.page < 6) { tideTestAt = Time.unscaledTime + .5f; break; }
                    Touch(post.center); tideTestStep = 5; tideTestAt = Time.unscaledTime + 23.0f; break;
                case 5:
                    if (post.page < 10) { tideTestAt = Time.unscaledTime + .5f; break; }
                    Debug.Log("V5TIDETEST delivered page=" + post.page + " rail=" + post.rail + " reply=" + tideReply + " heard=" + echoRingHeard);
                    Touch(post.center); tideTestStep = 6; tideTestAt = Time.unscaledTime + 1.5f; break;
                case 6:
                    var disk=new JourneyStore(Path.Combine(Application.persistentDataPath,"Journeys","qa-"+testSlot),false);
                    bool ok=!saveFailed && post.page==1 && disk.GetInt(Pref+"tideReply")==tideTest &&
                        disk.GetInt(Pref+"endingSeen")==1 && disk.GetInt(Pref+"echoRingHeard")==1 &&
                        disk.GetInt(Pref+"memory")==1023 && (disk.GetInt(Pref+"archived")&tideTest)!=0;
                    Debug.Log("V55TEST "+(ok?"PASS":"FAIL")+" stage="+post.page+" route="+tideTest+" archived="+archivedRoutes);
                    tideTestDone = true; break;
            }
        }
        void TouchEchoRing()
        {
            if (!post || !future || Crossing) return;
            if (memories!=AllMemoriesMask) {
                Hint(L("集齐十枚残响，再来潮汐邮局。","十の残響を集めて、潮汐郵便局へ。","Bring ten echoes to the Tide Post Office."));return;
            }
            endingActive=endingPending=false;
            board.ShowTutorial(false); board.SetObjective(""); board.ShowMenuChip(true);
            noticeUntil=0; objectiveCache=""; PlayTheme(false,0);
            PressPost(0);
        }
        public void SkipStartGate()
        {
            if (!atStartGate && board != null) return;
            atStartGate = false; startBoot = false; started = true;
            PlayTheme(false, 0f);
            if (echoRing) echoRing.SetActive(true);
            if (board != null) { board.HideStart(); board.ShowMenuChip(true); }
            if (!tutorialDone) StartTutorial(false);
            else
            {
                board.SetObjective(Goals() + "   " + MemoryCount + "/10");
                Hint(L("旅程继续  ·  目标：" + Goals(), "旅の続き  ·  目標：" + Goals(), "Journey continues  ·  Goal: " + Goals()), 5.5f);
            }
            Debug.Log("V5START skipped");
        }
        void ToggleHandedness()
        {
            leftHanded = !leftHanded;
            Save();
            Hint(leftHanded
                ? L("已设为左手惯用：射线优先左手，腕部菜单条位于右手腕，请用左手食指捏合", "左手利き：左手優先のレイ、メニューは右手首に表示。左手人差し指でピンチ", "Left-handed: left hand aims; wrist strip is on the right wrist — pinch it with your left index.")
                : L("已设为右手惯用：射线优先右手，腕部菜单条位于左手腕，请用右手食指捏合", "右手利き：右手優先のレイ、メニューは左手首に表示。右手人差し指でピンチ", "Right-handed: right hand aims; wrist strip is on the left wrist — pinch it with your right index."), 5f);
            Debug.Log("V5HAND left=" + (leftHanded ? "1" : "0"));
        }
        void ToggleSubtitles()
        {
            subtitles = !subtitles; Save();
            Hint(subtitles ? L("字幕与操作反馈已开启", "字幕とフィードバックを表示", "Subtitles & feedback ON") : L("字幕与操作反馈已关闭（目标/菜单/引导卡仍显示）", "字幕とフィードバックを非表示（目標・メニュー・ガイドは表示）", "Subtitles & feedback OFF (goals, menus and guide cards remain)"), 3.5f);
        }
        void ToggleLargeText()
        {
            largeText = !largeText; board.SetAccessibility(largeText); Save();
            Hint(largeText ? L("引导与字幕字号已放大", "ガイドと字幕を大きく表示", "Guide & subtitle text enlarged") : L("引导与字幕字号已恢复标准", "ガイドと字幕を標準サイズに戻す", "Guide & subtitle text reset to standard"), 3.5f);
        }
        void CycleGuidance()
        {
            guidanceMode = (guidanceMode + 1) % 3; Save();
            Hint(guidanceMode == 2 ? L("任务引导：强（目标条 + 场景目标标记 + 近距离提示）", "ガイド：強（目標バー＋目標マーカー＋近接ヒント）", "Guidance: Strong (goal HUD + world marker + proximity hint)")
                : guidanceMode == 1 ? L("任务引导：标准（仅目标条与菜单）", "ガイド：標準（目標バーとメニューのみ）", "Guidance: Standard (goal HUD and menu only)")
                : L("任务引导：关（仅菜单内目标，适合自由探索/观景）", "ガイド：オフ（メニュー内のみ。探索・観賞向け）", "Guidance: Off (goals only inside menu; for free explore / viewing)"), 4.5f);
        }
        void ToggleDiagnostics()
        {
            diagOn = !diagOn; Save();
            if (!diagOn && board != null) board.SetDiagnostic(false, "");
            Hint(diagOn ? L("内置诊断已开启（FPS/帧时间/分辨率/FFR/手部/GC/位置；默认隐藏）", "診断を表示（FPS/フレーム/解像度/FFR/手/GC/位置）", "Diagnostics ON (FPS/frame/res/FFR/hands/GC/pose)")
                : L("内置诊断已隐藏", "診断を非表示", "Diagnostics hidden"), 3.5f);
            Debug.Log("V5DIAG toggled=" + (diagOn ? "1" : "0"));
        }
        public void SkipTutorial(bool forTest = false)
        {
            started = true;
            StopTutorialVoice();
            tutorialStep = -1; tutorialDone = true; tutorialShownStep = -99;
            endingPending = endingActive = false; suppressEnding = forTest;
            if (tutorialBeacon) tutorialBeacon.SetActive(false);
            if (board != null)
            {
                board.ShowTutorial(false); board.ShowMenuChip(true);
                board.SetObjective(Goals() + "   " + MemoryCount + "/10");
            }
            hasSave = true;
            Save();
            Debug.Log("V5TUTORIAL skipped");
        }
        public void StartTutorial(bool replay)
        {
            started = true; atStartGate = false; startBoot = false;
            StopTutorialVoice(); voiceStep = -1;
            playMode = 0;
            if (board != null) board.HideStart();
            EnsureTutorialBeacon();
            if (board != null) board.Open(false);
            if (replay)
            {
                if (future) { future = false; ApplyEra(false); }
                weather = 0; ApplyWeatherVisuals(); Home();
            }
            tutorialStep = 0; tutorialShownStep = -99; tutorialStepAt = Time.unscaledTime; tutorialShownAt = Time.unscaledTime;
            tutorialDone = false; endingPending = endingActive = false; suppressEnding = false;
            menuDwell = skipDwell = 0; endingAt = 0;
            if (tutorialBeacon) tutorialBeacon.SetActive(false);
            if (board != null) { board.Display(false, lang, Goals()); board.SetObjective(""); board.ShowMenuChip(true); board.ShowTutorial(false); }
            Save();
            Debug.Log("V5TUTORIAL start replay=" + replay);
        }
        public void ResetProgress()
        {
            StopTutorialVoice();
            memories = 0; recycled = 0; endingSeen = false; tutorialDone = false;
            if(post) post.Cancel(); archivedRoutes=0; tideReply=0; echoRingHeard = false; endingVariant = 0;
            endingPending = endingActive = false; tutorialStep = -1; tutorialShownStep = -99;
            playMode = 0; started = true; atStartGate = false; startBoot = false;
            future = false; ApplyEra(false);
            weather = 0; ApplyWeatherVisuals(); ResetItems(); Home(); ApplyPostureTo(PostureTarget());
            lastSaveX = spawn.position.x; lastSaveZ = spawn.position.z; lastSaveYaw = 180f; lastSaveEra = 2026;
            board.Display(false, lang, Goals());
            Save();
            Debug.Log("V5RESET progress memories=0 tutorial=new");
            StartTutorial(false);
        }
        void EnsureTutorialBeacon()
        {
            if (tutorialBeacon) return;
            var go = new GameObject("V5_TutorialBeacon");
            var lr = go.AddComponent<LineRenderer>();
            lr.loop = true; lr.useWorldSpace = false; lr.positionCount = 40;
            lr.startWidth = .048f; lr.endWidth = .048f;
            lr.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = new Color(.95f, .42f, .10f, .92f); lr.endColor = new Color(1f, .86f, .48f, .92f);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.receiveShadows = false;
            for (int i = 0; i < 40; i++)
            {
                float a = i * Mathf.PI * 2f / 39f;
                lr.SetPosition(i, new Vector3(Mathf.Cos(a) * .48f, .012f, Mathf.Sin(a) * .48f));
            }
            go.transform.position = new Vector3(-2.36f, .02f, 7.15f);
            tutorialBeacon = go; go.SetActive(false);
        }
        void ShowTutorialStep()
        {
            if (tutorialStep == tutorialShownStep || board == null) return;
            tutorialShownStep = tutorialStep; tutorialShownAt = Time.unscaledTime;
            string title, body, prog;
            switch (tutorialStep)
            {
                case 0:
                    title = L("欢迎，拾响者", "ようこそ、響き守", "Welcome, Echo Keeper");
                    body = L("伸出一只手。拇指和食指轻轻合拢，再松开。\n光环亮起，就听见了第一声回响。",
                             "片手を上げ、親指と人差し指を合わせて離そう。\n光の輪が最初の響きです。",
                             "Raise one hand. Touch thumb to index and release.\nWatch for the ring of light.");
                    prog = "01 / 07  ·  " + L("开始", "はじめる", "Begin"); break;
                case 1:
                    title = L("菜单就在手边", "メニューは手元に", "Your Menu Is Always At Hand");
                    body = L("抬起非惯用手，用惯用手食指轻捏腕边「菜单」。\n单手/手柄：看右上「菜单」、站台终端或按菜单键。\n「旅程」标签写着下一步目标。",
                             "利き手でない手を上げ、利き手の人差し指で手首の「メニュー」をピンチ。\n片手/コントローラ：右上「メニュー」、端末、メニューボタンでも可。\n「旅程」タブに次の目標があります。",
                             "Raise your non-dominant hand and pinch its wrist MENU with your dominant index.\nOne-hand / controller: gaze top-right MENU, use the terminal, or press Menu.\nThe Journey tab shows your next goal.");
                    prog = "02 / 07  ·  " + L("打开菜单", "メニューを開く", "Open Menu"); break;
                case 2:
                    title = L("走到站台中央", "ホーム中央へ", "Step Onto the Platform");
                    body = L("看向地面橙色光环，捏合一次传送。\n手柄左摇杆 / WASD 也可移动。",
                             "床のオレンジの輪を見てピンチで移動。\n左スティック / WASD でも歩けます。",
                             "Look at the orange floor ring and pinch once to teleport.\nLeft stick / WASD also walks.");
                    prog = "03 / 07  ·  " + L("传送 / 步行", "移動", "Teleport / Walk"); break;
                case 3:
                    title = L("环顾百年站台", "百年のホームを見渡す", "Look Around");
                    body = L("自然转头看看四周；或捏合腕边「← / →」。\n单手时直接转头即可；追踪丢失可用视线菜单。",
                             "自然に首を向けて見渡す。手首の「← / →」でも旋回可。\n片手なら首を向けるだけ。追跡が切れても視線メニューは使えます。",
                             "Look around naturally, or pinch the wrist ← / →.\nOne-hand: just turn your head. Gaze menu works if tracking drops.");
                    prog = "04 / 07  ·  " + L("转向", "旋回", "Turn"); break;
                case 4:
                    title = L("从售货机取一罐咖啡", "自販機でコーヒーを買う", "Grab a Coffee");
                    body = L("看向售货机「咖啡」按钮并捏合；\n走近伸手（34cm）或手柄扳机/左键也可。",
                             "自販機の「コーヒー」ボタンを見てピンチ。\n近づいて手を伸ばす（34cm）か、トリガー/左クリックでも可。",
                             "Look at the vending machine's COFFEE button and pinch.\nOr reach in within 34 cm; trigger / left-click also works.");
                    prog = "05 / 07  ·  " + L("拾取", "つかむ", "Grab"); break;
                case 5:
                    title = L("把咖啡罐放下", "コーヒーを置く", "Put It Down");
                    body = L("用惯用手食指捏合腕边「放下」；\n也可轻捏中指、张开手放低，或菜单「旅程」放下。",
                             "利き手の人差し指で手首の「置く」をピンチ。\n中指ピンチ、手を開いて下ろす、メニュー「旅程」でも可。",
                             "Pinch the wrist DROP with your dominant index.\nAlso: middle pinch, open/lower your hand, or Menu → Journey → Drop.");
                    prog = "06 / 07  ·  " + L("放下", "置く", "Drop"); break;
                case 6:
                    title = L("穿越到 2126", "2126年へ渡る", "Travel to 2126");
                    body = L("打开菜单（腕边/右上/终端/手柄菜单键），\n选择「时空穿越 2126」。",
                             "メニュー（手首/右上/端末/メニューボタン）を開き、\n「2126年へ渡る」を選択。",
                             "Open the menu (wrist / top-right / terminal / controller Menu)\nand choose 'Travel to 2126'.");
                    prog = "07 / 07  ·  " + L("时空穿越", "時代移動", "Era Transit"); break;
                case 8:
                    title = L("拾起十枚残响", "十の残響を集めよう", "Gather the Ten Echoes");
                    body=L("先返回 2026，取车票验票。集齐十枚残响，再到 2126 年的潮汐邮局。","2026年へ戻り、切符を改札に。十個集めて2126年の潮汐郵便局へ。","Return to 2026 and scan a ticket. Gather ten Echoes, then visit the Tide Post in 2126.");
                    prog = L("旅程  ·  10 枚残響", "旅程  ·  10の残響", "Journey  ·  10 Echoes"); break;
                default:
                    title = L("百年の残響 回帰", "百年の残響 回帰", "Echoes of a Century — Return");
                    body = L("十枚の残響が還り、百年の時差が閉じる。\n高円寺の黄昏と夏が、同じ中央線で出会う。\n\n北端の「残響の輪・潮汐郵便局」で、最後の手紙を聴こう。",
                             "十の残響が還り、百年の時差が閉じる。\n高円寺の黄昏と夏が、同じ中央線で出会う。\n\n北端の「残響の輪・潮汐郵便局」で、最後の手紙を聴こう。",
                             "Ten echoes return; a century's gap closes.\nKōenji's dusk and summer meet on the same Chūō Line.\n\nHear the last letter at the Tide Post.");
                    prog = L("残響  ·  A PASUKALU ORIGINAL", "残響  ·  A PASUKALU ORIGINAL", "Echoes  ·  A PASUKALU ORIGINAL"); break;
            }
            if(tutorialStep==1) body=L("一只手指向右上「菜单」，捏合再松开。\n也可让头朝向按钮，停留到按钮变橙。","片手で右上を狙いピンチして離す。\n顔を向けて待っても開きます。","Pinch and release MENU at top right.\nOr face the button until it turns orange.");
            if(tutorialStep==2) body=L("指向前方地面。出现青色落点后捏合、松开。\n移动一米以上，跟随橙色光环。","前方の床の青い印でピンチして離す。\nオレンジの輪まで1m以上移動。","Aim at clear floor. Pinch and release on teal.\nMove over one metre towards the orange ring.");
            if(tutorialStep==4) body=L("靠近售货机，指向咖啡键。\n光点变青后，捏合再松开取饮料。","自販機のコーヒーを狙う。\n青い印でピンチして離す。","Point at Coffee on the vending machine.\nWhen the dot turns teal, pinch and release.");
            if(tutorialStep==5) body=L("轻捏右上菜单，选择「放下手中物品」。","右上のメニューで「手から離す」を選ぶ。","Open MENU and choose Put down.");
            if(tutorialStep==8 && memories!=0) body=Goals();
            if(tutorialStep==8) body+="\n"+L("捏合并松开结束教学","ピンチして離すと終了","Pinch and release to finish");
            board.ShowTutorial(true, title, body, prog, true);
            voiceHintStep = -1;
            PlayTutorialVoice(tutorialStep);
        }
        void PlayTutorialVoice(int step, bool force = false)
        {
            if (voiceSrc == null || lang==1 || step==1 || step==2 || step==4 || step==5 || step==8) return;
            if (!force && voiceStep == step && voiceSrc.isPlaying) return;
            // Offline recordings: zh + en. Japanese currently falls back to the English guide voice (on-screen JA text remains).
            string code = lang == 0 ? "zh" : "en";
            var clip = Resources.Load<AudioClip>("Tutorial/voice_" + code + "_" + step);
            if (clip == null) return;
            voiceStep = step;
            voiceSrc.Stop(); voiceSrc.clip = clip;
            voiceSrc.volume = .92f * Mathf.Clamp01(volPa / 5f);
            voiceSrc.Play();
            Debug.Log("V5VOICE step=" + step + " lang=" + lang + " clip=" + code + "_" + step);
        }
        void StopTutorialVoice()
        {
            if (voiceSrc != null && voiceSrc.isPlaying) voiceSrc.Stop();
            voiceStep = -1;
        }
        void TutorialFailureHint()
        {
            string msg;
            switch (tutorialStep)
            {
                case 0: msg = L("轻捏拇指与食指即可开始；手部未追踪时可注视「跳过引导」或重新抬手", "親指と人差し指を合わせて開始。追跡できない時は「ガイドをスキップ」を注視", "Pinch thumb + index to begin; if tracking is unavailable, gaze at Skip Guide or raise one open hand"); break;
                case 1: msg = L("备用方式：看右上「菜单」、站台终端，或按手柄菜单键", "代替：右上「メニュー」、端末、またはコントローラのメニューボタン", "Fallback: gaze at top-right MENU, use the terminal, or press the controller menu button"); break;
                case 2: msg = L("备用方式：手柄左摇杆 / WASD 移动；或看向地面光环再捏合", "代替：左スティック / WASD で移動、または床の輪を見てピンチ", "Fallback: left stick / WASD, or look at the floor ring and pinch"); break;
                case 4: msg = L("备用方式：走近售货机再瞄准咖啡按钮；手柄扳机/鼠标左键亦可；或注视右下跳过", "代替：自販機に近づきコーヒーボタンを狙う。トリガー/左クリックも可。右下でスキップ", "Fallback: step closer to the vending machine and aim at Coffee; trigger/left-click also works; or gaze Skip Guide"); break;
                case 5: msg = L("轻捏右上「菜单」，再选「放下手中物品」。","右上メニュー → 手から離す。","Pinch MENU, then choose Put down."); break;
                case 6: msg = L("备用方式：站台终端「2126」按钮、手柄菜单键，或右上「菜单」", "代替：端末の「2126」ボタン、コントローラのメニューボタン、右上「メニュー」", "Fallback: terminal 2126 button, controller menu button, or top-right MENU"); break;
                default: msg = ""; break;
            }
            if (msg.Length > 0) { Hint(msg, 6f); PlayTutorialVoice(tutorialStep, true); Debug.Log("V5TUTORIAL assist step=" + tutorialStep); }
        }
        void TickTutorial(float dt)
        {
            if (endingActive)
            {
                int vs = 10 + endingVariant;
                if (tutorialShownStep != vs)
                {
                    tutorialShownStep = vs;
                    string title, body, prog;
                    if (endingVariant == 1)
                    {
                        title = L("百年残响 — 重逢", "百年の残響 — 再会", "ECHOES OF A CENTURY — REUNION");
                        body = L("残响之环，开启了百年的夜。\n「时间流逝，记忆留存。残响，仍记得你。」\n——三日月澪的十枚残响，回到了アオイ的夏天。\n两个时代的高円寺，在此静静重叠。",
                                 "残響の輪が、百年の夜をひらく。\n「時は流れ、記憶は残る。残響は、あなたを覚えている。」\n——三日月澪の十の残響が、アオイの夏に還った。\n二つの時代の高円寺が、いま静かに重なる。",
                                 "The Ring opens a hundred years of night.\n'Time passes, memory remains. The echoes remember you.'\n— Mio Mikazuki's ten echoes return to Aoi's summer.\nTwo Kōenjis quietly overlap.");
                        prog = "百年の残響 — Echoes of a Century  ·  Pasukalu";
                        echoRingHeard = true; endingSeen = true; Save();
                    }
                    else if (endingVariant == 2)
                    {
                        title = L("残响之环 — Tide Post", "残響の輪 — Tide Post", "RING OF ECHOES");
                        body = future
                            ? L("环仍在静静呼吸。\n十枚残响齐聚时，那封跨越百年的信便会回响。\n（尚余 " + (10 - MemoryCount) + " 枚）",
                                "環は、まだ静かに呼吸している。\n十の残響が揃うとき、百年越しの手紙が返る。\n（残り " + (10 - MemoryCount) + " 枚）",
                                "The ring still breathes quietly.\nWhen ten echoes are gathered, a century-old letter answers.\n(" + (10 - MemoryCount) + " remaining)")
                            : L("百年一遇，这座车站拾起时间的残响。\n十枚残响齐聚时，2126 北端的环将开启。\n——它在等待三日月澪留下的最后一封信。",
                                "百年に一度、この駅は時間の残響を拾う。\n十の残響が揃うとき、2126年の北端で環がひらく。\n——三日月澪が残した、最後の手紙を待っている。",
                                "Once a century, this station gathers echoes.\nWhen ten are found, the ring opens at 2126's north end.\n— Waiting for Mio Mikazuki's last letter.");
                        prog = "Echoes of a Century  ·  Pasukalu";
                    }
                    else
                    {
                        title = L("百年残响 — 回响", "百年の残響 — 回帰", "ECHOES OF A CENTURY — RETURN");
                        body = L("十枚残响跨越百年时差，回到此处。\n高円寺的黄昏与夏天，在同一条中央线上重逢。\n\n到 2126 北端的「残响之环·潮汐邮局」，聆听最后那封信。",
                                 "十の残響が、百年の時差を越えて還る。\n高円寺の夕暮れと夏が、同じ中央線で出会った。\n\n2126 北端の「残響の輪・潮汐郵便局」で、最後の手紙を聴こう。",
                                 "Ten echoes return across a century.\nKōenji's dusk and summer meet on the same Chūō Line.\n\nListen for the last letter at the Tide Post, north end of 2126.");
                        prog = L("结局  ·  摄影 ", "エンディング  ·  写真 ", "Ending  ·  Photos ") + photosTaken + L(" 张  ·  A PASUKALU ORIGINAL", " 枚  ·  A PASUKALU ORIGINAL", "  ·  A PASUKALU ORIGINAL");
                    }
                    board.ShowTutorial(true, title, body, prog, false);
                    board.ShowMenuChip(false); board.SetObjective(""); endingAt = Time.unscaledTime;
                    StopTutorialVoice();
                    if (endingVariant != 2) PlayTheme(true, .55f);
                    Debug.Log("V5ENDING shown variant=" + endingVariant);
                }
                if (Time.unscaledTime - endingAt > .9f && (input.select || (input.gaze && Time.unscaledTime - endingAt > 2.0f)))
                {
                    if (endingVariant == 0 || endingVariant == 1) endingSeen = true;
                    endingActive = false; endingVariant = 0; tutorialShownStep = -99;
                    board.ShowTutorial(false); board.ShowMenuChip(true); PlayTheme(false, 0f); Save();
                    Debug.Log("V5ENDING closed");
                }
                return;
            }
            if (tutorialStep < 0) return;
            if (MenuOpen)
            {
                tutorialShownStep=-99;
                if (tutorialStep == 1) { tutorialStep = 2; tutorialStepAt = Time.unscaledTime; tutorialShownStep = -99; }
                board.ShowTutorial(false); board.ShowMenuChip(false); board.SetObjective("");
                return;
            }
            if (Crossing)
            {
                board.ShowTutorial(false); board.ShowMenuChip(false); board.SetObjective("");
                if (tutorialStep >= 6 && tutorialStep < 7) { tutorialStep = 7; tutorialShownStep = -99; PlayTutorialVoice(7); }
                return;
            }
            if(tutorialStep == 7)
            {
                if (Future) { tutorialStep = 8; tutorialStepAt = Time.unscaledTime; tutorialShownStep = -99; }
                else { tutorialStep = 6; tutorialShownStep = -99; }
                return;
            }
            ShowTutorialStep();
            float since = Time.unscaledTime - tutorialStepAt;
            float failAt = tutorialStep == 0 ? 8f : tutorialStep == 1 ? 9f : tutorialStep == 2 ? 6f : tutorialStep == 4 ? 10f : tutorialStep == 5 ? 9f : tutorialStep == 6 ? 10f : 999f;
            if (since > failAt && voiceHintStep != tutorialStep) { voiceHintStep = tutorialStep; TutorialFailureHint(); }
            switch (tutorialStep)
            {
                case 0:
                    if (input.select && board.ChipPoint(input.ray,out _) < 0) { tutorialStep = 1; tutorialStepAt = Time.unscaledTime; tutorialShownStep = -99; }
                    break;
                case 2:
                    if (tutorialBeacon)
                    {
                        tutorialBeacon.SetActive(true);
                        float pulse = 1f + .08f * Mathf.Sin(Time.unscaledTime * 4.2f);
                        tutorialBeacon.transform.localScale = new Vector3(pulse, 1f, pulse);
                    }
                    if (Vector3.Distance(EyeFloor, spawn.position) > 1.15f)
                    {
                        if (tutorialBeacon) tutorialBeacon.SetActive(false);
                        tutorialStep = 3; tutorialStepAt = Time.unscaledTime; tutorialStartYaw = Head.eulerAngles.y; tutorialShownStep = -99;
                    }
                    break;
                case 3:
                    if (Mathf.Abs(Mathf.DeltaAngle(tutorialStartYaw, Head.eulerAngles.y)) > 18f)
                    { tutorialStep = 4; tutorialStepAt = Time.unscaledTime; tutorialShownStep = -99; }
                    break;
                case 4:
                    if (HasItem && item!=null && item.can) { tutorialStep = 5; tutorialStepAt = Time.unscaledTime; tutorialShownStep = -99; }
                    break;
                case 5:
                    if (!HasItem) { tutorialStep = 6; tutorialStepAt = Time.unscaledTime; tutorialShownStep = -99; }
                    break;
                case 6:
                    if (Future) { tutorialStep = 7; tutorialStepAt = Time.unscaledTime; tutorialShownStep = -99; }
                    break;
                case 8:
                    if (input.select && board.ChipPoint(input.ray,out _) < 0)
                    {
                        tutorialStep = -1; tutorialDone = true; tutorialShownStep = -99;
                        StopTutorialVoice();
                        board.ShowTutorial(false); board.ShowMenuChip(true); board.SetObjective(Goals() + "   " + MemoryCount + "/10");
                        Save();
                        Hint(L("残響を集めよう  ·  目标：" + Goals(), "残響を集めよう  ·  目標：" + Goals(), "Gather the Echoes  ·  Goal: " + Goals()), 6f);
                        Debug.Log("V5TUTORIAL completed");
                    }
                    break;
            }
        }
        void TickChips(float dt)
        {
            if (MenuOpen || Crossing || endingActive) { board.SetGaze(0, 0); return; }
            if (Time.unscaledTime<chipCooldown) { board.SetGaze(0,0); return; }
            board.PlaceGazeChips(Head, TutorialActive);
            board.ShowMenuChip(true);
            var mp = board.MenuChipWorld;
            float md = Vector3.Dot(Head.forward, (mp - Head.position).normalized);
            if (md > .996f && !input.pressed) menuDwell += dt; else menuDwell = 0f;
            if (menuDwell > .8f) { menuDwell=0; OpenQuick(); return; }
            float sd = 0f;
            if (TutorialActive)
            {
                var sp = board.SkipChipWorld;
                sd = Vector3.Dot(Head.forward, (sp - Head.position).normalized);
                if (sd > .997f && !input.pressed && !input.handLost) skipDwell += dt; else skipDwell = 0f;
                if (skipDwell > 1.35f) { skipDwell = 0f; SkipTutorial(); return; }
            }
            else skipDwell = 0f;
            board.SetGaze(menuDwell / .8f, skipDwell / 1.35f);
        }
        void TickExperience(float dt)
        {
            TickChips(Time.unscaledDeltaTime);
            TickTutorial(dt);
            if(savedTutorial!=tutorialStep && tutorialStep>=0) Save();
            if(input.handLost && started && !atStartGate && Time.unscaledTime > lastHandLostHint + 6f)
            {
                lastHandLostHint = Time.unscaledTime;
                Hint(L("手势追踪短暂丢失  ·  张开一只手，缓慢抬起。头朝右上菜单停留也能打开", "手の追跡が一瞬切れました  ·  片手を開いて上げるか、右上のメニューに顔を向けてください", "Hand tracking briefly lost  ·  raise one open hand or face the top-right menu"), 4.5f);
                Debug.Log("V5HANDLOST hint");
            }
            if (endingPending && !endingActive && tutorialStep < 0 && !suppressEnding && Time.unscaledTime >= endingAt)
            {
                endingPending = false; endingActive = true; tutorialShownStep = -99;
                board.Open(false); board.ShowTutorial(false); board.ShowMenuChip(false); board.SetObjective("");
                endingAt = Time.unscaledTime;
            }
            if (Time.unscaledTime >= objectiveAt)
            {
                objectiveAt = Time.unscaledTime + .45f;
                bool showObj = !PostPlaying && tutorialStep < 0 && !endingActive && !endingPending && !MenuOpen && !Crossing && !photo && playMode != 2 && guidanceMode > 0;
                if (showObj)
                {
                    UpdateGoalTarget();
                    string g = memories==AllMemoriesMask?TideGoal():Goals(); string t = L("目标  ", "目標  ", "GOAL  ") + g + "   " + MemoryCount + "/10";
                    string sub = memories==AllMemoriesMask?L("快捷菜单 · 潮汐邮局","クイック · 潮汐郵便局","Quick menu · Tide Post"):GoalSubtitle();
                    if (objectiveCache != t || goalHintCache != sub) { objectiveCache = t; goalHintCache = sub; board.SetObjective(t, sub); }
                    board.ShowMenuChip(true);
                }
                else
                {
                    board.SetObjective(""); objectiveCache="";
                    if (goalBeacon && goalBeacon.activeSelf) goalBeacon.SetActive(false);
                    goalNear = false;
                }
                TickGoalBeacon(showObj && guidanceMode >= 2);
            }
        }
        Transform Site(string key)
        {
            if (interactive.TryGetValue(key, out var c) && c) return c.transform;
            return null;
        }
        void UpdateGoalTarget()
        {
            goalTarget = null; goalOutEra = false; goalBit = -1;
            if (playMode != 0) return;
            int bit = 0;
            if ((memories & 1) == 0) bit = 1;
            else if ((memories & 2) == 0) bit = 2;
            else if ((memories & 4) == 0) bit = 4;
            else if ((memories & 32) == 0) bit = 32;
            else if ((memories & 64) == 0) bit = 64;
            else if ((memories & 128) == 0) bit = 128;
            else if ((memories & 8) == 0) bit = 8;
            else if ((memories & 16) == 0) bit = 16;
            else if ((memories & 256) == 0) bit = 256;
            else if ((memories & 512) == 0) bit = 512;
            else if (!echoRingHeard) bit = 0;
            else bit = -1;
            if (bit == 0)
            {
                goalBit = 0;
                goalTarget = future ? Site("EchoRing") : Site("Btn_Era2126");
                goalOutEra = false;
                return;
            }
            goalBit = bit;
            switch (bit)
            {
                case 1:
                    if (held && (held.name == "Item_Ticket_2026" || held.name == "Item_ICCard")) goalTarget = Site("CardReaderFacility_2026");
                    else goalTarget = Site("Item_Ticket_2026") ?? Site("Item_ICCard") ?? Site("CardReaderFacility_2026");
                    break;
                case 2: goalTarget = Site("Item_Newspaper_2026"); break;
                case 4: goalTarget = (held && item != null && item.can) ? Site("RecycleBinInteractive_2026") : Site("Btn_Drink_Coffee"); break;
                case 32: goalTarget = Site("Prop_OrigamiCrane_2026"); break;
                case 64: goalTarget = Site("StationStampDesk_2026"); break;
                case 128: goalTarget = Site("Seat_2026_North_West") ?? Site("Seat_2026_North_East"); break;
                case 8:
                    if (!future) goalTarget = TorchLit ? Site("Btn_Era2126") : Site("Item_Flashlight");
                    else goalTarget = TorchLit ? Site("DamagedVendingTrigger") : Site("Btn_Era2026");
                    goalOutEra = false;
                    break;
                case 16:
                    if (!future) { goalTarget = Site("Btn_Era2126"); goalOutEra = false; }
                    else goalTarget = Site("Item_OldPhoto_2126");
                    break;
                case 256:
                    if (!future) { goalTarget = Site("Btn_Era2126"); goalOutEra = false; }
                    else goalTarget = Site("Prop_WindChime_2126");
                    break;
                case 512:
                    if (!future) { goalTarget = Site("Btn_Era2126"); goalOutEra = false; }
                    else goalTarget = Site("Prop_TimeCapsule_2126");
                    break;
            }
        }
        string GoalSubtitle()
        {
            if (playMode != 0) return "";
            if (goalBit < 0) return GuidanceLine("十枚残响已回响 · 继续自由探索、摄影、观景或重听残响", "十の残響が還りました · 探索・撮影・観賞・残響を聴く", "All ten echoes returned · explore, photograph, view or listen again");
            string action;
            switch (goalBit)
            {
                case 0: action = future ? L("到北端「残响之环·潮汐邮局」捏合或伸手，聆听百年残响", "北端の「残響の輪・潮汐郵便局」をピンチして百年の残響を聴く", "Pinch or reach to the Tide Post at the north end") : L("先穿越到 2126，再去北端「残响之环·潮汐邮局」", "まず2126年へ渡り、北端の「残響の輪・潮汐郵便局」へ", "Travel to 2126, then go to the Tide Post"); break;
                case 1: action = held && (held.name == "Item_Ticket_2026" || held.name == "Item_ICCard") ? L("把车票/交通卡靠近立柱读卡器并捏合验票", "切符/ICを柱の読取機にかざしてピンチ", "Hold the ticket/pass to the pillar reader and pinch") : L("在售票机/IC 卡处取车票或 KOENJI PASS，再去立柱读卡器", "切符/ICを取って、柱の読取機へ", "Take a ticket or IC pass, then scan at the pillar reader"); break;
                case 2: action = L("在站台取夕刊，捏合展开阅读日食报道", "夕刊を取って広げ、日食の記事を読む", "Pick up the evening paper and unfold it to read"); break;
                case 4: action = (held && item != null && item.can) ? L("喝完后把空罐投进售货机旁的回收口", "飲み終えたら自販機横の回収口へ", "Finish the drink, then drop the empty can in the recycle bin") : L("在售货机按钮处捏合一罐饮料", "自販機のボタンをピンチして飲み物を買う", "Pinch a drink button on the vending machine"); break;
                case 32: action = L("看向北侧长椅上的折纸鹤并捏合", "北側ベンチの折り鶴を見てピンチ", "Look at the origami crane on the north bench and pinch"); break;
                case 64: action = L("到北侧木制印章台，看向印章并捏合", "北側の木製スタンプ台でピンチ", "Go to the wooden stamp desk on the north side and pinch"); break;
                case 128: action = L("靠近长椅捏合坐下，等列车开门（约 10–25 秒）", "ベンチに座り、ドアが開くのを待つ（約10〜25秒）", "Sit on a bench and wait for the train doors (about 10–25 s)"); break;
                case 8:
                    if (!future) action = TorchLit ? L("带着点亮的手电，从菜单/终端穿越到 2126", "点けた懐中電灯を持って2126年へ", "Carry the lit torch and travel to 2126") : L("先找到并点亮跨时代手电筒（捏合拾取，再捏合使用）", "懐中電灯を拾って点ける（ピンチで使用）", "Find and light the torch (pinch to pick up, pinch to use)");
                    else action = TorchLit ? L("用点亮的电筒照向生锈售货机并捏合", "点けた光を錆びた自販機へ当ててピンチ", "Shine the lit torch at the rusted vending machine and pinch") : L("手电还在 2026：先穿越回 2026 取手电", "懐中電灯は2026年に：いったん戻って取る", "The torch is still in 2026 — travel back to fetch it");
                    break;
                case 16: action = future ? L("在 2126 找到褪色老照片，捏合翻看背面", "2126年で古写真を探し、裏返して読む", "Find the faded photo in 2126 and flip it to read") : L("先穿越到 2126，再寻找褪色老照片", "まず2126年へ渡り、古写真を探す", "Travel to 2126 first, then find the faded photo"); break;
                case 256: action = future ? L("轻触北侧雨棚下摇曳的玻璃风铃", "北側軒下のガラス風鈴に触れる", "Touch the glass wind-chime under the north canopy") : L("先穿越到 2126，再寻找玻璃风铃", "まず2126年へ渡り、風鈴を探す", "Travel to 2126 first, then find the wind-chime"); break;
                case 512: action = future ? L("启封苔藓覆盖的百年时间胶囊（捏合；3 枚记忆或交通卡可开）", "苔むしたタイムカプセルを開封（記憶3つ or IC）", "Unseal the mossy time capsule (pinch; 3 memories or IC pass)") : L("先穿越到 2126，再启封时间胶囊", "まず2126年へ渡り、タイムカプセルへ", "Travel to 2126 first, then unseal the time capsule"); break;
                default: action = ""; break;
            }
            if (goalTarget != null && !goalOutEra)
            {
                float d = Vector3.Distance(new Vector3(EyeFloor.x, 0f, EyeFloor.z), new Vector3(goalTarget.position.x, 0f, goalTarget.position.z));
                goalNear = d < 2.4f;
                if (goalNear) return L("就在附近  ·  ", "すぐ近く  ·  ", "Right nearby  ·  ") + action;
                return L("场景橙色光环为当前目标 · 距离约 ", "オレンジの輪が目標 · 約 ", "Orange marker = goal · about ") + Mathf.RoundToInt(d) + " m  ·  " + action;
            }
            goalNear = false;
            return action;
        }
        string GuidanceLine(string zh, string ja, string en) => L(zh, ja, en);
        void TickGoalBeacon(bool show)
        {
            if (!show || goalTarget == null || goalOutEra)
            {
                if (goalBeacon && goalBeacon.activeSelf) goalBeacon.SetActive(false);
                return;
            }
            EnsureGoalBeacon();
            Vector3 p = goalTarget.position;
            goalBeacon.transform.position = new Vector3(p.x, Mathf.Max(.02f, p.y + .03f), p.z);
            if (!goalBeacon.activeSelf) goalBeacon.SetActive(true);
            float pulse = 1f + .08f * Mathf.Sin(Time.unscaledTime * 3.2f);
            goalBeacon.transform.localScale = new Vector3(pulse, 1f, pulse);
        }
        void EnsureGoalBeacon()
        {
            if (goalBeacon) return;
            var go = new GameObject("V5_GoalBeacon");
            var ring = go.AddComponent<LineRenderer>();
            ring.loop = true; ring.useWorldSpace = false; ring.positionCount = 36; ring.startWidth = .035f; ring.endWidth = .035f;
            ring.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            ring.startColor = new Color(.20f, .92f, .80f, .92f); ring.endColor = new Color(1f, .78f, .36f, .92f);
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; ring.receiveShadows = false;
            for (int i = 0; i < 36; i++) { float a = i * Mathf.PI * 2f / 35f; ring.SetPosition(i, new Vector3(Mathf.Cos(a) * .32f, .02f, Mathf.Sin(a) * .32f)); }
            var beamGo = new GameObject("Beam"); beamGo.transform.SetParent(go.transform, false);
            var beam = beamGo.AddComponent<LineRenderer>(); beam.useWorldSpace = false; beam.positionCount = 2; beam.startWidth = .028f; beam.endWidth = .012f;
            beam.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            beam.startColor = new Color(1f, .76f, .32f, .72f); beam.endColor = new Color(1f, .76f, .32f, 0f);
            beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; beam.receiveShadows = false;
            beam.SetPosition(0, Vector3.zero); beam.SetPosition(1, Vector3.up * 1.9f);
            goalBeacon = go; go.SetActive(false);
        }
        void TickDiagnostics(float dt)
        {
            if(!diagOn || !store.Isolated || Time.unscaledTime < diagAt) return;
            diagAt = Time.unscaledTime + .5f;
            float eyeH = Head.position.y - rig.position.y;
            string txt =
                "V5 DIAG  ·  " + (input.InputMode) + "  ·  refresh " + perfRefresh.ToString("0") + "Hz\n" +
                "FPS " + lastFps.ToString("0.0") + "  frame " + lastAvg.ToString("0.00") + "ms  P95 " + lastP95.ToString("0.00") + "ms  drops " + lastDrops + "\n" +
                "CPU/GPU " + (perfCpuN > 0 ? (perfCpu / Mathf.Max(1, perfCpuN)).ToString("0.00") + "/" + (perfGpu / Mathf.Max(1, perfCpuN)).ToString("0.00") + "ms" : "n/a (PICO PxrMetric via logcat)") + "\n" +
                "Eye " + XRSettings.eyeTextureWidth + "x" + XRSettings.eyeTextureHeight + "  scale " + XRSettings.eyeTextureResolutionScale.ToString("0.00") + "  FFR " + FoveationName() + "\n" +
                "Mode " + qualityMode + " " + QualityName() + "  shadow " + QualitySettings.shadowDistance.ToString("0") + "m  beams " + EnabledBeams() + "/" + (sunbeams != null ? sunbeams.Length : 0) + "\n" +
                "Hand " + ((input.hand || input.handTrackingActive) ? "on" : "off") + "  lost " + (input.handLost ? "1" : "0") + "  ctrl " + (input.InputMode == "controller" ? "on" : "off") + "  L/R " + (input.leftTracked ? "1" : "0") + "/" + (input.rightTracked ? "1" : "0") + "\n" +
                "Posture " + (seatedMode ? "seated" : "stand") + "  eye " + eyeH.ToString("0.00") + "m  trim " + heightTrim.ToString("+0.00;-0.00") + "  " + (leftHanded ? "left" : "right") + "-hand\n" +
                "GC +" + (GC.CollectionCount(0) - lastGc) + "  mem " + lastMem + "MB  tutorial " + tutorialStep + "  era " + (future ? 2126 : 2026) + "\n" +
                "Pos " + EyeFloor.x.ToString("0.0") + ", " + EyeFloor.z.ToString("0.0") + "  yaw " + Head.eulerAngles.y.ToString("0") + "  guide " + guidanceMode + "\n" +
                "Near " + (goalTarget ? (goalNear ? "yes:" : "no:") + goalBit : "none") + "  shadowOpt " + (shadowCastOptimized ? "on" : "off");
            if (diagOn && store.Isolated && board != null)
            {
                txt=txt.Substring(0,txt.IndexOf("Mode ",StringComparison.Ordinal))+GestureStats();
                board.SetDiagnostic(true,txt);
            }
            if (Time.unscaledTime >= lastDiagLog + 5f)
            {
                lastDiagLog = Time.unscaledTime;
                Debug.Log("V5DIAG refresh=" + perfRefresh.ToString("0") + " fps=" + lastFps.ToString("0.0") + " p95=" + lastP95.ToString("0.00") + " drops=" + lastDrops + " input=" + input.InputMode + " hand=" + ((input.hand || input.handTrackingActive) ? "1" : "0") + " lost=" + (input.handLost ? "1" : "0") + " eyeH=" + eyeH.ToString("0.00") + " posture=" + (seatedMode ? "seated" : "stand") + " trim=" + heightTrim.ToString("0.00") + " left=" + (leftHanded ? "1" : "0") + " diag=" + (diagOn ? "1" : "0") + " guide=" + guidanceMode + " tutorial=" + tutorialStep + " gate=" + (atStartGate ? 1 : 0) + " era=" + (future ? 2126 : 2026) + " pos=" + EyeFloor.x.ToString("0.00") + "," + EyeFloor.z.ToString("0.00") + " yaw=" + Head.eulerAngles.y.ToString("0") + " shadowOpt=" + (shadowCastOptimized ? "1" : "0"));
            }
        }
        void TickSafety(float dt)
        {
            if (started && !atStartGate && Time.unscaledTime >= safetyAt)
            {
                safetyAt = Time.unscaledTime + .25f;
                Vector3 hp = Head.position;
                bool bad = float.IsNaN(hp.x) || float.IsNaN(hp.y) || float.IsNaN(hp.z) || hp.y < -.7f || hp.y > 3.6f || Mathf.Abs(hp.x) > 3.8f || hp.z < -1.2f || hp.z > 54.2f;
                if (bad)
                {
                    Home(); ApplyPostureTo(PostureTarget());
                    Hint(L("检测到异常位置，已安全送回站台起点", "異常な位置を検出。ホーム起点へ安全に戻りました", "Unexpected position detected — safely returned to the platform start"), 5f);
                    Debug.Log("V5SAFETY head=" + hp.x.ToString("0.00") + "," + hp.y.ToString("0.00") + "," + hp.z.ToString("0.00"));
                    stuckSince = Time.unscaledTime; stuckPos = EyeFloor;
                }
                else if (Time.unscaledTime >= autosaveAt)
                {
                    autosaveAt = Time.unscaledTime + 20f;
                    Save();
                    Debug.Log("V5AUTOSAVE");
                }
                if (!Crossing && !chair && !photo && !MenuOpen && Time.unscaledTime - lastPosAt > .5f)
                {
                    lastPosAt = Time.unscaledTime;
                    if (Clear(EyeFloor)) { lastSaveX = EyeFloor.x; lastSaveZ = EyeFloor.z; lastSaveYaw = Head.eulerAngles.y; lastSaveEra = future ? 2126 : 2026; }
                }
                bool moving = !MenuOpen && !Crossing && !chair && input.move.sqrMagnitude > .25f;
                if (moving)
                {
                    if ((EyeFloor - stuckPos).sqrMagnitude > .0009f) { stuckPos = EyeFloor; stuckSince = Time.unscaledTime; }
                    else if (Time.unscaledTime - stuckSince > 2.6f && Time.unscaledTime > lastStuckNotice + 8f)
                    {
                        lastStuckNotice = Time.unscaledTime;
                        Hint(L("似乎被挡住了  ·  看向地面捏合传送，或打开菜单 →「返回站台起点」", "進めないようです  ·  床をピンチして移動、またはメニュー →「出発点へ戻る」", "Looks blocked  ·  pinch the floor to teleport, or open Menu → Return to Start"), 5f);
                        Debug.Log("V5STUCK pos=" + EyeFloor.x.ToString("0.0") + "," + EyeFloor.z.ToString("0.0"));
                    }
                }
                else { stuckPos = EyeFloor; stuckSince = Time.unscaledTime; }
            }
        }
        void TickTutorialFocus()
        {
            if (!TutorialActive || MenuOpen || endingActive || photo || atStartGate)
            {
                if (tutorialFocus && tutorialFocus.activeSelf) tutorialFocus.SetActive(false);
                return;
            }
            Vector3 p = default; float r = .14f; bool show = false;
            switch (tutorialStep)
            {
                case 1: p = board.MenuChipWorld; r = .17f; show = true; break;
                case 4:
                    var vc = Site("Btn_Drink_Coffee");
                    if (vc) { var c4 = vc.GetComponent<Collider>(); p = c4 ? c4.bounds.center : vc.position; r = .105f; show = true; }
                    break;
                case 5:
                    if (input.wristDropVisible) { p = input.dropPos; r = .085f; show = true; }
                    break;
                case 6:
                    if (!future) { var tc = Site("Btn_Era2126"); if (tc) { var c6 = tc.GetComponent<Collider>(); p = c6 ? c6.bounds.center : tc.position; r = .105f; show = true; } }
                    else { p = board.MenuChipWorld; r = .17f; show = true; }
                    break;
            }
            if (!show) { if (tutorialFocus && tutorialFocus.activeSelf) tutorialFocus.SetActive(false); return; }
            EnsureTutorialFocus();
            tutorialFocus.transform.position = p;
            tutorialFocus.transform.localScale = Vector3.one * (r / .12f) * (1f + .07f * Mathf.Sin(Time.unscaledTime * 4f));
            if (!tutorialFocus.activeSelf) tutorialFocus.SetActive(true);
        }
        void EnsureTutorialFocus()
        {
            if (tutorialFocus) return;
            var go = new GameObject("V5_TutorialFocus");
            var lr = go.AddComponent<LineRenderer>();
            lr.loop = true; lr.useWorldSpace = false; lr.positionCount = 32; lr.startWidth = .022f; lr.endWidth = .022f;
            lr.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = new Color(.32f, 1f, .84f, .95f); lr.endColor = new Color(1f, .82f, .42f, .95f);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.receiveShadows = false;
            for (int i = 0; i < 32; i++) { float a = i * Mathf.PI * 2f / 31f; lr.SetPosition(i, new Vector3(Mathf.Cos(a) * .12f, 0f, Mathf.Sin(a) * .12f)); }
            tutorialFocus = go; go.SetActive(false);
        }
        void Update()
        {
            if (!tracking && Time.time > originRetry)  { originRetry = Time.time + 2; ConfigureTracking(); }
            if(appPaused || focusLost) return;
            input.leftHanded = leftHanded;
            sampleBegan=Time.realtimeSinceStartupAsDouble;
            input.Configure(gestureSettings); click.grace=gestureSettings.clickGrace;
            input.allowWristShortcuts=!MenuOpen && !atStartGate && trainingStep<0 && !Crossing &&
                !photo && intent.action==HandAction55.None && !click.Pressed;
            input.Tick(origin, Head, snap, HasItem);
            if (input.InputMode != lastInputMode) { lastInputMode = input.InputMode; Debug.Log("V5INPUT mode=" + lastInputMode + " hand=" + ((input.hand || input.handTrackingActive) ? "1" : "0") + " lost=" + (input.handLost ? "1" : "0") + " ctrlTracked=" + (input.InputMode == "controller" ? "1" : "0")); }
            float dt = Time.deltaTime;
#if UNITY_EDITOR || UNITY_STANDALONE
            bool desktopWalk = Desktop;
            if (desktopWalk) WalkDesktop(dt);
#endif
            if (flashAlpha > 0f) flashAlpha = Mathf.Max(0f, flashAlpha - dt * 3.8f);
            if(pausedByPlayer && !MenuOpen) PauseWorld(false);
            if(!pausedByPlayer && trainingStep<0) TickAtmosphere(dt);
            TickPerformance(dt);
            if (atStartGate) { TickStartGate(dt); return; }
            bool reserved=ResolveHands();
            TickDiagnostics(dt);
            if(trainingStep>=0) { TickPractice(); return; }
            if(reserved) {
                if(!MenuOpen && !Crossing) {
                    if(intent.action==HandAction55.Move || intent.action==HandAction55.Turn) Move();
                    UpdateItems();
                    TickSafety(dt);
                    TickEchoRing(dt);
                }
                return;
            }
            int guideBefore = tutorialStep;
            TickExperience(dt);
            if(guideBefore!=tutorialStep && guideBefore>=0 && tutorialStep>=0) {
                Sound("sfx_ui_click",Head.position,.42f);
                Debug.Log("V55GUIDE "+guideBefore+" -> "+tutorialStep);
            }
            if(guideBefore!=tutorialStep && input.select) { click.Cancel(); return; }
            TickTutorialFocus();
            TickEchoRing(dt);
            if (tideTest > 0 && !tideTestDone) TickTideTest();
            TickFastCulling(false);
            if (testWalk == 1 && started && !Crossing && !endingActive)
            {
                if (Time.unscaledTime > testWalkFlipAt) { testWalkDir = -testWalkDir; testWalkFlipAt = Time.unscaledTime + 7f; Debug.Log("V5TESTWALK flip dir=" + testWalkDir + " pos=" + EyeFloor.x.ToString("0.0") + "," + EyeFloor.z.ToString("0.0") + " future=" + (future ? "2126" : "2026")); }
                input.move = new Vector2(0f, testWalkDir);
            }
            if (testTransit == 1 && started)
            {
                if (testWasCrossing && !Crossing) { Debug.Log("V5TESTTRANSIT end future=" + (future ? "2126" : "2026") + " t=" + Time.unscaledTime.ToString("0.0")); testTransitAt = Time.unscaledTime + 8f; }
                testWasCrossing = Crossing;
                if (!Crossing && !testWasCrossing && Time.unscaledTime >= testTransitAt) { Debug.Log("V5TESTTRANSIT begin future=" + (future ? "2126" : "2026") + " t=" + Time.unscaledTime.ToString("0.0")); testTransitAt = Time.unscaledTime + 900f; BeginTransit(); }
            }
            if (Crossing)
            {
                board.Cursor(false, default, false, 0); board.Caption("", false); board.SetPhotoOverlay(false, "", 0);
                if (handVis) handVis.Render(input, true, false, false, false, default, "");
                return;
            }
            if(input.menu) { if(MenuOpen) ToggleMenu(); else OpenQuick(); return; }
            if (warpArmed && Time.unscaledTime > noticeUntil + 6) warpArmed = false;
            if (input.back) { if (MenuOpen) ToggleMenu(); else if (photo || warpArmed) photo = warpArmed = false; else if (chair) Stand(); else ToggleMenu(); }
#if UNITY_EDITOR || UNITY_STANDALONE
            if (!desktopWalk) Move();
#else
            Move();
#endif
            UpdateItems();
            TickSafety(dt);
            var ray = input.ray;

            if (photo)
            {
                if(board.ChipPoint(ray,out var exitPoint)==0) {
                    board.Cursor(true,exitPoint,true,0,click.Pressed);
                    if(ReleasedOn("exit-photo")) OpenQuick();
                    return;
                }
                bool shutter=ReleasedOn("shutter");
                board.Cursor(false, default, false, 0);
                string timerTxt = "";
                if (photoCountdown > 0f)
                {
                    photoCountdown -= dt;
                    int sec = Mathf.CeilToInt(photoCountdown);
                    if (sec > 0 && sec < lastCountdownSec) { lastCountdownSec = sec; Sound("sfx_photo_tick", Head.position, .75f); }
                    if (photoCountdown <= 0f) { photoCountdown = 0f; SnapPhotograph(); }
                    else timerTxt = sec.ToString();
                }
                board.Caption((subtitles && Time.unscaledTime < noticeUntil) ? info : "", subtitles && Time.unscaledTime < noticeUntil);
                bool showFrame = Time.unscaledTime < noticeUntil || flashAlpha > 0.01f || photoCountdown > 0f;
                string stock = future ? "PROVIA 100F  ·  f/2.8  ·  1/500s  ·  2126" : "SUPERIA 400  ·  f/2.0  ·  1/250s  ·  2026";
                board.SetPhotoOverlay(showFrame, stock + "  ·  #" + photosTaken, flashAlpha, timerTxt);
                if (handVis) handVis.Render(input, true, false, false, false, default, "");
                if (input.use) StartPhotoTimer();
                else if (shutter || input.shutter) SnapPhotograph();
                return;
            }
            board.SetPhotoOverlay(false, "", 0);
            if (input.shutter) SnapPhotograph();
            bool viewClean = playMode == 2 && !MenuOpen && tutorialStep < 0 && !endingActive;
            if (viewClean && !input.hand)
            {
                board.Cursor(false, default, false, 0); board.Caption("", false);
                if (handVis) handVis.Render(input, true, false, false, false, default, "");
                return;
            }

            int cmd = -1; Collider target = null;
            Vector3 dot = ray.GetPoint(1.7f);
            bool landing = false;
            int chip=-1;
            if (MenuOpen) cmd = board.Point(ray, out dot);
            else if ((chip=board.ChipPoint(ray,out var chipPoint))>=0) {
                dot=chipPoint;
                board.SetGaze(chip==0?.72f:0,chip==1?.72f:0);
            }
            else
            {
                if (!warpArmed) target = Pick(ray, ref dot);
                if (!target && !chair && Physics.Raycast(ray, out var h, 11, Solid, QueryTriggerInteraction.Ignore) && h.collider == floor && Clear(h.point))
                { landing = true; dot = h.point; }
            }
            bool teleport=landing && (warpArmed || input.hand && !held);
            lastHit=MenuOpen?(cmd<0?"menu":("key "+cmd)):chip>=0?"quick":target?target.name:teleport?"floor":"-";
            string key=MenuOpen?(cmd>=0?"button"+cmd:""):chip>=0?(chip==0?"menu":"skip"):
                target?target.name:teleport?"warp":chair?"stand":held?"use":"";
            if(input.began) pressPoint=dot;
            if(key=="warp" && click.Pressed && (dot-pressPoint).sqrMagnitude>1.44f) key="";
            if(key!=lastKey || !input.gaze || input.handLost) dwell=0;
            else if(MenuOpen && cmd>=0 && cmd!=15 && XRSettings.isDeviceActive) dwell+=Time.unscaledDeltaTime;
            lastKey=key;
            bool fire=ReleasedOn(key) || dwell>1.25f;
            if(fire) dwell=-100;

            if (handVis)
            {
                bool showGhost = TutorialActive && !MenuOpen && !endingActive && (tutorialStep == 0 || tutorialStep == 1 || tutorialStep == 4 || tutorialStep == 5 || tutorialStep == 6) && (!input.hand || Time.unscaledTime - tutorialShownAt < 3.2f);
                handVis.Render(input, false, MenuOpen ? cmd >= 0 : target != null || chip>=0, landing, warpArmed, dot, L("高円寺  菜单", "高円寺 メニュー", "KŌENJI MENU"), showGhost, Head);
            }

            board.Cursor(MenuOpen || chip>=0 || target || teleport || !input.gaze || warpArmed || !XRSettings.isDeviceActive, dot, key!="", click.Pressed?1:dwell/1.25f,click.Pressed,Time.unscaledTime-clickedAt<.22f);
            string tip=target?Title(target.name):held?Title(held.name):"";
            if(post && target==post.center) tip=TideGoal();
            if(teleport) tip=L("传送","移動","Teleport");
            if(click.Pressed) tip=L("松开确认 · 移开取消","離して決定 · 外すと取消","Release to confirm · move away to cancel");
            bool quiet=PostPlaying && !MenuOpen && chip<0 && !input.handLost && !saveFailed && !click.Pressed;
            if(quiet && !target && !teleport) board.Cursor(false,default,false,0);
            bool showInfo=subtitles && Time.unscaledTime<noticeUntil && !click.Pressed;
            board.Caption(quiet?"":saveFailed?L("未保存 · 请检查存储空间","未保存 · 空き容量を確認","Unsaved · check storage"):MenuOpen?(resetConfirmUntil>Time.unscaledTime || click.Cancelled?info:""):showInfo?info:tip,showInfo);
            if(chip>=0) {
                if(fire) { if(chip==0) OpenQuick(); else SkipTutorial(); }
                return;
            }
            if (MenuOpen) { if (fire && cmd >= 0) Command(cmd); return; }
            if (input.drop && held) Drop();
            else if (input.use && held) UseItem();
            else if (landing && (input.warp || fire && (warpArmed || input.hand && !held))) { Place(fire?pressPoint:dot); warpArmed = false; Save(); }
            else if (input.warp) { warpArmed = !warpArmed; }
            else if (fire && target) Touch(target);
            else if (fire && chair) Stand();
            else if (fire && held && !warpArmed) UseItem();
        }
    }
}
