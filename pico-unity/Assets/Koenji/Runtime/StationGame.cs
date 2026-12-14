using UnityEngine;
using UnityEngine.XR;
using UnityEngine.SpatialTracking;
using System;
using System.IO;
using System.Collections.Generic;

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

        bool future, quick, photo, snap, warpArmed, high = true;
        int lang, memories, recycled, speed, weather, playMode, menuTab, codexPage, photosTaken;
        int volMaster = 4, volAmbient = 4, volSfx = 4, volPa = 4;
        float dwell, down, originRetry, noticeUntil, strideAccum, flashAlpha, photoCountdown;
        int lastCountdownSec;
        string lastKey = "", info = "";
        bool downLock, tracking;
        float seatOffset;

        static Vector3 Flat(Vector3 d) => Vector3.ProjectOnPlane(d, Vector3.up).normalized;
        static int CountBits(int mask) { int c = 0; for (int i = 0; i < 10; i++) if ((mask & (1 << i)) != 0) c++; return c; }
        public string L(string zh, string ja, string en) => lang == 0 ? zh : lang == 1 ? ja : en;

        int Read(string key, int init = 0)
        {
            if (PlayerPrefs.HasKey(Pref + key)) return PlayerPrefs.GetInt(Pref + key, init);
            if (PlayerPrefs.HasKey(LegacyPref2 + key)) return PlayerPrefs.GetInt(LegacyPref2 + key, init);
            if (PlayerPrefs.HasKey(LegacyPref1 + key)) return PlayerPrefs.GetInt(LegacyPref1 + key, init);
            return init;
        }
        void Save()
        {
#if UNITY_EDITOR
            if (Application.isBatchMode) return;
#endif
            PlayerPrefs.SetInt(Pref + "quick", quick ? 1 : 0); PlayerPrefs.SetInt(Pref + "snap", snap ? 1 : 0);
            PlayerPrefs.SetInt(Pref + "lang", lang); PlayerPrefs.SetInt(Pref + "speed", speed);
            PlayerPrefs.SetInt(Pref + "quality", high ? 1 : 0); PlayerPrefs.SetInt(Pref + "weather", weather);
            PlayerPrefs.SetInt(Pref + "mode", playMode);
            PlayerPrefs.SetInt(Pref + "vMaster", volMaster); PlayerPrefs.SetInt(Pref + "vAmb", volAmbient);
            PlayerPrefs.SetInt(Pref + "vSfx", volSfx); PlayerPrefs.SetInt(Pref + "vPa", volPa);
            PlayerPrefs.SetInt(Pref + "memory", memories); PlayerPrefs.SetInt(Pref + "return", recycled);
            PlayerPrefs.SetInt(Pref + "photos", photosTaken);
            PlayerPrefs.Save();
        }
        void LoadSettings()
        {
            quick = Read("quick") != 0; snap = Read("snap", 1) != 0; lang = Read("lang") % 3;
            speed = Read("speed", 1) % 3; high = Read("quality", 1) != 0;
            weather = Mathf.Clamp(Read("weather", 0), 0, 3);
            playMode = Mathf.Clamp(Read("mode", 0), 0, 1);
            int legacyVol = Mathf.Clamp(Read("volume", 4), 0, 5);
            volMaster = Mathf.Clamp(Read("vMaster", legacyVol), 0, 5);
            volAmbient = Mathf.Clamp(Read("vAmb", 4), 0, 5);
            volSfx = Mathf.Clamp(Read("vSfx", 4), 0, 5);
            volPa = Mathf.Clamp(Read("vPa", 4), 0, 5);
            photosTaken = Read("photos", 0);
            int m = Read("memory");
            if (!PlayerPrefs.HasKey(Pref + "memory") && !PlayerPrefs.HasKey(LegacyPref2 + "memory") && PlayerPrefs.HasKey(LegacyPref1 + "memory"))
            {
                int mig = 0;
                if ((m & 1) != 0) mig |= 1;
                if ((m & 2) != 0) mig |= 4;
                if ((m & 4) != 0) mig |= 16;
                m = mig;
            }
            memories = m & AllMemoriesMask;
            recycled = Read("return");
            AudioListener.volume = 1f;
        }

        void Start()
        {
            LoadSettings();
            ConfigureTracking(); Gather(); StartAtmosphere();
            board = new RailBoard(view, type, overlay);
            board.Install(terminal);
            if (!board.SupportsKanji) lang = 2;

            var hvGo = new GameObject("HandVisuals");
            hvGo.transform.SetParent(transform, false);
            handVis = hvGo.AddComponent<HandVisuals>();
            handVis.Initialize(view, board.ActiveFont, overlay, board.RoundedSprite);

            ApplyEra(false); Home(); Quality();
            Hint(L("高圆寺 4 号站台  /  纯手势：食指捏合交互 · 中指捏合前行/放下 · 举左掌或低头开菜单",
                   "高円寺 4番線  /  ハンド：人差し指で決定・中指で歩行/置く・左掌か下向きでメニュー",
                   "KŌENJI PLATFORM 4  /  Hands: Index pinch=Act · Middle=Walk/Drop · Left palm=Menu"), 7.5f);
            Debug.Log("KOENJI READY   XR=" + XRSettings.loadedDeviceName + " / " + SystemInfo.graphicsDeviceName + " / 3D=" + SystemInfo.supports3DTextures + " / clips=" + library.Count);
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
            if (paused) Save(); else { ConfigureTracking(); down = 0; dwell = 0; }
        }
        void OnDestroy()
        {
            Shader.SetGlobalFloat("_TPLinearComposite",0f);
            Shader.SetGlobalVector("_TPEvent", Vector4.zero);
            Shader.SetGlobalVector("_TPWave", Vector4.zero);
            Shader.SetGlobalVector("_TPWeather", Vector4.zero);
        }
        void Quality()
        {
            QualitySettings.shadows = high ? ShadowQuality.All : ShadowQuality.HardOnly;
            QualitySettings.shadowDistance = high ? 46 : 24;
            QualitySettings.shadowResolution = high ? ShadowResolution.High : ShadowResolution.Medium;
            QualitySettings.shadowCascades = high ? 2 : 0;
            QualitySettings.pixelLightCount = 3;
            QualitySettings.antiAliasing = 2;
            sun.shadowBias = .028f; sun.shadowNormalBias = .28f;
            sun.shadows = high ? LightShadows.Soft : LightShadows.Hard;
            sun.shadowStrength = .76f;
            if(film)film.quality=high?2:1;
            if(puddlePlane)puddlePlane.GetComponent<Renderer>().sharedMaterial.SetFloat("_OpticalQuality",high?1:0);
            if(channelPlane)channelPlane.GetComponent<Renderer>().sharedMaterial.SetFloat("_OpticalQuality",high?1:0);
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
                }
                else Sound("sfx_memory_unlock", Head.position, .72f);
            }
            Hint(memories == AllMemoriesMask && fresh
                ? L("★ 百年回信完成 (10/10)  /  高圆寺百年的十枚记忆已圆满！授予 JC 07 旅人金徽。", "★ 百年の手紙 達成 (10/10)  /  高円寺の十の記憶が揃った！JC 07 金章獲得。", "★ CENTURY LETTER COMPLETE (10/10)  /  All 10 Kōenji memories restored! JC 07 Gold Crest earned.")
                : msg, 5.8f);
        }
        public bool Clear(Vector3 p)
        {
            if (Mathf.Abs(p.x) > 3.18f || Mathf.Abs(p.z) > 53.05f) return false;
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
            warpArmed = photo = false; dwell = 0; lastKey = "";
            board.Open(!MenuOpen); if (MenuOpen) RefreshMenu();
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
                Hint(L("35mm 摄影模式：食指捏合/扳机/P 立即快门 · 低头或菜单键退出", "35mm 撮影モード：ピンチ/トリガーで撮影・下向きで終了", "35mm Photo Mode: Pinch/Trigger/P to Snap · Look down to exit"), 4.2f);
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
            return L("★ 十枚百年记忆已圆满 (10/10)  ·  JC 07 旅人金徽", "★ 十の記憶コンプリート (10/10)  ·  JC 07 金章", "★ All 10 Memories Complete (10/10)  ·  JC 07 Gold Crest");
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
            switch (codexPage % 4)
            {
                case 0:
                    return L(
                        "【图鉴 1/4  JR 中央线 JC 07 高圆寺站】\n\n高圆寺站位于东京都杉并区，1922年开业，以夏日阿波舞祭、古书店、复古咖啡馆与高架黄昏天际线闻名。\n\n① 4号站台开往新宿与东京方向，进站前响起四音提示与日语广播，停靠后播放发车旋律。\n② 黄色盲道、桧木纪念章台与饮料机共同构成日常东京通勤的温暖切片。",
                        "【図鑑 1/4  JR中央線 JC 07 高円寺駅】\n\n東京都杉並区に位置し1922年開業。夏の阿波おどり、古書店、喫茶店、高架ホームの夕焼けで親しまれています。\n\n- 4番線は新宿・東京方面。接近放送・発車メロディ・ドア開閉を再現。\n- 点字ブロックや檜の駅スタンプ台、自販機が日常の東京を彩ります。",
                        "[FIELD GUIDE 1/4  JR CHŪŌ LINE JC 07 KŌENJI]\n\nOpened in 1922 in Suginami, Tokyo — famed for summer Awa Odori, indie bookshops, vintage cafés, and elevated golden-hour sunsets.\n\n- Platform 4 serves Shinjuku & Tokyo with Japanese PA chimes, arrival announcements, sliding doors & departure melody.");
                case 1:
                    return L(
                        "【图鉴 2/4  中央线快速 E233 系 0 番台】\n\n标志性的朱红橙色腰带象征中央线快速。本世界还原12节拉丝不锈钢车体、单臂受电弓、站台侧双开滑门与纵深车厢内饰。\n\n- 开门后可见暖白顶灯、门上双联路线屏、中吊广告、白色吊环、手扶立柱与酒红绒面长椅。\n- 气刹泄压声、关门警示与 VVVF 变频起步声按真实进离站节奏空间化发声。",
                        "【図鑑 2/4  中央線快速 E233系0番台】\n\n象徴的なオレンジバーミリオン帯の12両編成。ヘアラインステンレス車体、パンタグラフ、深い車内造形を再現。\n\n- 開扉時はトレインチャンネル、中吊り広告、つり革、手すり、臙脂座席が覗きます。\n- エアブレーキ音・戸閉めチャイム・VVVF加速音を空間音響で再現。",
                        "[FIELD GUIDE 2/4  CHŪŌ RAPID E233-0 SERIES]\n\nIconic Vermilion Orange livery in a 12-car brushed-steel consist with pantographs and recessed vestibules.\n\n- When doors open, look inside for Train Channel LCDs, hanging ads, commuter straps, grab poles & burgundy seats.");
                case 2:
                    return L(
                        "【图鉴 3/4  2126 百年自然再野化生态】\n\n跨越14.65秒日食时空波后，百年后的高圆寺站被蕨类、构树、野草与苔藓温柔接管。浅水潭倒映残存雨棚，锦鲤在水下巡游。\n\n- 跨时代携带「应急手电筒」与「KOENJI PASS 交通卡」，可照亮2126生锈售货机并启封百年时间胶囊。\n- 轻触北侧雨棚下的江户玻璃风铃，聆听穿过百年藤蔓的夏日清音。",
                        "【図鑑 3/4  2126年 都市の再野生化】\n\n14.65秒の日食を越えた百年後、ホームはシダと木々、水たまりと鯉に包まれています。\n\n- 2026年から持ち運べる「懐中電灯」と「KOENJI PASS」が錆びた自販機とタイムカプセルの鍵になります。\n- 軒下の江戸風鈴に触れると夏の清音が響きます。",
                        "[FIELD GUIDE 3/4  2126 URBAN REWILDING]\n\nAfter the 14.65s solar eclipse wave, a century of ferns, wild trees, shallow pools, and koi reclaim the station.\n\n- Carry the Torch & KOENJI PASS from 2026 to unlock the rusted vending machine and century time capsule.");
                default:
                    return L(
                        "【图鉴 4/4  PICO 纯手势完整操作指南（无需手柄）】\n\n- 交互 / 拾取 / 使用 / 传送落点：瞄准后「食指捏合」，或伸手靠近物品 30cm 内直接捏取\n- 无手柄平滑前行：空手时按住「中指捏合」向前行走，踩盲道与水洼有差异化脚步声\n- 放下手中物品：手持道具时轻捏「中指捏合」\n- 转向与菜单：左右无名指捏合 30° 转向；左手掌心朝向眼睛或低头 1 秒开关菜单",
                        "【図鑑 4/4  PICO ハンドトラッキング完全ガイド】\n\n- 決定 / 拾う / 使う / 移動：狙って「人差し指ピンチ」、または30cm以内で直接つまむ\n- コントローラなし歩行：手ぶらで「中指ピンチ長押し」\n- アイテムを置く：所持中に「中指ピンチ」\n- 旋回・メニュー：左右薬指で30°旋回、左手のひらを自分に向けるか1秒下向き",
                        "[FIELD GUIDE 4/4  ZERO-CONTROLLER PURE HAND GUIDE]\n\n- Act / Pickup / Teleport: Aim + Index Pinch, or reach within 30cm to direct-grab\n- Smooth Walk: Hold Middle Pinch empty-handed (4-surface footsteps)\n- Drop Item: Tap Middle Pinch while holding\n- Turn & Menu: Left/Right Ring Pinch = 30° Turn; Left Palm toward eyes or Look Down 1s = Menu");
            }
        }

        string[] TabNames() => new[] { L("旅程·探索", "旅程·探索", "JOURNEY"), L("百年记忆", "百年記憶", "MEMORIES"), L("图鉴·手势", "図鑑·操作", "GUIDE"), L("声音·设置", "音声·設定", "SETTINGS") };

        string[] PageLabels()
        {
            if (menuTab == 0) return new[] {
                future ? L("穿越返回 2026", "2026年へ戻る", "Return to 2026") : L("时空穿越 2126", "2126年へ渡る", "Travel to 2126"),
                L("天气  ", "天気  ", "Weather  ") + WeatherLabel(),
                L("模式  ", "モード  ", "Mode  ") + (playMode == 0 ? L("故事", "物語", "Story") : L("自由探索", "自由探索", "Free")),
                future ? L("站台  2126 荒废", "2126 廃線ホーム", "2126 Overgrown") : L("呼叫下班中央线", "次の電車を呼ぶ", "Call Next Train"),
                chair ? L("起身", "立つ", "Stand Up") : L("传送落点", "テレポート", "Teleport"),
                held ? L("使用手中物品", "アイテムを使う", "Use Held Item") : L("物品全部归位", "アイテム初期化", "Reset Items"),
                held ? L("放下手中物品", "アイテムを置く", "Drop Held Item") : L("返回站台起点", "出発点へ戻る", "Return to Start"),
                L("35mm 摄影 / 3秒自拍 (#" + photosTaken + ")", "35mm 撮影 / タイマー (#" + photosTaken + ")", "35mm Photo / Timer (#" + photosTaken + ")"),
                L("试听高圆寺发车旋律", "発車メロディ試聴", "Play Station Melody"),
                L("继续探索", "探索に戻る", "Continue")
            };
            if (menuTab == 1) return new[] {
                "","","","","","","","",
                future ? L("返回 2026 寻访记忆", "2026年へ戻る", "Return to 2026") : L("穿越 2126 揭晓后续", "2126年へ渡る", "Travel to 2126"),
                L("继续探索", "探索に戻る", "Continue")
            };
            if (menuTab == 2) return new[] {
                "","","","","","","","",
                L("下一页图鉴 (" + ((codexPage % 4) + 1) + "/4)", "次のページ (" + ((codexPage % 4) + 1) + "/4)", "Next Guide Page (" + ((codexPage % 4) + 1) + "/4)"),
                L("继续探索", "探索に戻る", "Continue")
            };
            return new[] {
                L("主音量   ", "全体音量   ", "Master   ") + volMaster * 20 + "%",
                L("环境音   ", "環境音   ", "Ambient   ") + volAmbient * 20 + "%",
                L("交互/列车  ", "効果/列車  ", "SFX/Train  ") + volSfx * 20 + "%",
                L("日语站台广播 ", "駅放送/旋律 ", "JP PA Audio ") + volPa * 20 + "%",
                snap ? L("转向  30°分段", "旋回  30°段階", "Turn  30° Snap") : L("转向  平滑连续", "旋回  連続", "Turn  Smooth"),
                L("步速  ", "歩速  ", "Speed  ") + (.85f + .45f * speed).ToString("0.00") + " m/s",
                high ? L("阴影  精细柔影", "影  精細ソフト", "Shadows  Soft High") : L("阴影  均衡节能", "影  標準ハード", "Shadows  Hard Eco"),
                quick ? L("转场  1.35s 舒适", "演出  1.35s 短縮", "Transit  1.35s") : L("转场  14.65s 电影", "演出  14.65s 映画", "Transit  14.65s"),
                L("语言  简体中文", "言語  日本語", "Language  EN"),
                L("继续探索", "探索に戻る", "Continue")
            };
        }

        void RefreshMenu()
        {
            board.Paint(menuTab, future, MemoryCount, recycled, TabNames(), PageLabels(),
                MemoryCol(false), MemoryCol(true), CodexBody(), L("高圆寺", "高円寺", "KŌENJI"), Goals(),
                L("纯手势支持：食指捏合选择 · 中指前行/放下 · 无名指转向 · 举左掌或低头开关菜单",
                  "ハンド対応：人差し指決定・中指歩行/置く・薬指旋回・左掌か下向きで開閉",
                  "Pure Hands: Index=Select · Middle=Walk/Drop · Ring=Turn · Left Palm=Menu"));
        }

        public void Command(int i)
        {
            Sound("sfx_ui_click", Head.position, .55f);
            if (i >= 0 && i <= 3) { menuTab = i; RefreshMenu(); return; }
            int slot = i - 4;
            if (slot == 9) { board.Open(false); return; }
            if (menuTab == 0)
            {
                switch (slot)
                {
                    case 0: BeginTransit(); return;
                    case 1: SetWeather(weather + 1); RefreshMenu(); return;
                    case 2: playMode = 1 - playMode; board.Display(future, lang, Goals()); Save(); RefreshMenu(); return;
                    case 3: board.Open(false); SummonNextTrain(); return;
                    case 4: board.Open(false); if (chair) Stand(); else { warpArmed = true; Hint(L("选取地面光环传送", "床を選んで移動", "Select a clear landing spot")); } return;
                    case 5: if (held) UseItem(); else ResetItems(); board.Open(false); return;
                    case 6: if (held) Drop(); else Home(); board.Open(false); return;
                    case 7: if (photo) StartPhotoTimer(); else SetPhotoMode(true); return;
                    case 8: PlayPA("koenji_melody", 1f); Hint(L("正在播放：高圆寺 4 号站台发车旋律", "再生中：高円寺 4番線 発車メロディ", "Playing: Kōenji Platform 4 departure melody")); return;
                }
            }
            else if (menuTab == 1)
            {
                if (slot == 8) { BeginTransit(); return; }
            }
            else if (menuTab == 2)
            {
                if (slot == 8) { codexPage = (codexPage + 1) % 4; RefreshMenu(); return; }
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
                    case 6: high = !high; Quality(); break;
                    case 7: quick = !quick; break;
                    case 8: CycleLanguage(); break;
                }
                Save(); RefreshMenu();
            }
        }
#if UNITY_EDITOR
        public void CheckHide() { photo = true; noticeUntil = 0; board.Caption("", false); board.Cursor(false, default, false, 0); board.SetPhotoOverlay(false, "", 0); }
        public void CheckPanel(int tab = 0) { menuTab = tab; if (!MenuOpen) ToggleMenu(); else RefreshMenu(); }
        public void CheckLong() { quick = false; photo = false; }
        public void CheckTrainAt(float cycleSec) { railClock = cycleSec; ResetTrainCues(); TickAtmosphere(.05f); }
#endif
        void Update()
        {
            if (!tracking && Time.time > originRetry) { originRetry = Time.time + 2; ConfigureTracking(); }
            input.Tick(origin, Head, snap, HasItem);
            float dt = Time.deltaTime;
#if UNITY_EDITOR || UNITY_STANDALONE
            bool desktopWalk = Desktop;
            if (desktopWalk) WalkDesktop(dt);
#endif
            if (flashAlpha > 0f) flashAlpha = Mathf.Max(0f, flashAlpha - dt * 3.8f);
            TickAtmosphere(dt);
            if (Crossing)
            {
                board.Cursor(false, default, false, 0); board.Caption("", false); board.SetPhotoOverlay(false, "", 0);
                if (handVis) handVis.Render(input, true, false, false, false, default, "");
                return;
            }
            if (Head.forward.y < -.92f && !warpArmed)
            {
                down += dt;
                if (down > 1.05f && !downLock) { downLock = true; ToggleMenu(); }
            }
            else { down = 0; downLock = false; }
            if (input.menu) ToggleMenu();
            if (warpArmed && Time.unscaledTime > noticeUntil + 6) warpArmed = false;
            if (input.back) { if (MenuOpen) ToggleMenu(); else if (photo || warpArmed) photo = warpArmed = false; else if (chair) Stand(); else ToggleMenu(); }
#if UNITY_EDITOR || UNITY_STANDALONE
            if (!desktopWalk) Move();
#else
            Move();
#endif
            UpdateItems();
            var ray = input.ray;

            if (photo)
            {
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
                board.Caption(Time.unscaledTime < noticeUntil ? info : "", Time.unscaledTime < noticeUntil);
                bool showFrame = Time.unscaledTime < noticeUntil || flashAlpha > 0.01f || photoCountdown > 0f;
                string stock = future ? "PROVIA 100F  ·  f/2.8  ·  1/500s  ·  2126" : "SUPERIA 400  ·  f/2.0  ·  1/250s  ·  2026";
                board.SetPhotoOverlay(showFrame, stock + "  ·  #" + photosTaken, flashAlpha, timerTxt);
                if (handVis) handVis.Render(input, true, false, false, false, default, "");
                if (input.use) StartPhotoTimer();
                else if (input.select || input.shutter) SnapPhotograph();
                return;
            }
            board.SetPhotoOverlay(false, "", 0);
            if (input.shutter) SnapPhotograph();

            int cmd = -1; Collider target = null;
            Vector3 dot = ray.GetPoint(1.7f);
            bool landing = false;
            if (MenuOpen) cmd = board.Point(ray, out dot);
            else
            {
                if (!warpArmed) target = Pick(ray, ref dot);
                if (!target && !chair && Physics.Raycast(ray, out var h, 11, Solid, QueryTriggerInteraction.Ignore) && h.collider == floor && Clear(h.point))
                { landing = true; dot = h.point; }
            }
            string key = MenuOpen ? (cmd >= 0 ? "b" + cmd : "") : target ? target.name : landing && warpArmed ? "warp" : "";
            dwell = (key != "" && key == lastKey && input.gaze && XRSettings.isDeviceActive) ? dwell + dt : 0;
            lastKey = key;
            bool fire = input.select || dwell > 1.25f;
            if (fire) { dwell = -100; input.Click(); }

            if (handVis)
            {
                handVis.Render(input, false, MenuOpen ? cmd >= 0 : target != null, landing, warpArmed, dot, L("高円寺  菜单", "高円寺 メニュー", "KŌENJI MENU"));
            }

            board.Cursor(MenuOpen || target || (landing && (warpArmed || input.hand)) || (!input.gaze && !landing) || warpArmed || (!XRSettings.isDeviceActive && !MenuOpen), dot, landing, dwell / 1.25f);
            string tip = target ? Title(target.name) : held ? Title(held.name) : "";
            if (landing && warpArmed) tip = L("传送", "移動", "Teleport");
            if (input.holdingWalk) tip = L("手势前行中…", "ハンド歩行中…", "Hand walking…");
            if (down > .28f && !downLock) tip = L("继续低头打开菜单", "下を向いてメニュー", "Keep looking down for menu");
            board.Caption(MenuOpen ? "" : Time.unscaledTime < noticeUntil ? info : tip, Time.unscaledTime < noticeUntil);

            if (MenuOpen) { if (fire && cmd >= 0) Command(cmd); return; }
            if (input.drop && held) Drop();
            else if (input.use && held) UseItem();
            else if (landing && (input.warp || fire && (warpArmed || input.hand && !held))) { Place(dot); warpArmed = false; }
            else if (input.warp) { warpArmed = !warpArmed; }
            else if (fire && target) Touch(target);
            else if (fire && chair) Stand();
            else if (fire && held && !warpArmed) UseItem();
        }
    }
}
