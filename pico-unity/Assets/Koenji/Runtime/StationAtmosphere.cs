using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;

namespace Koenji
{
    public sealed partial class StationGame
    {
        // norio / tokyo-platform (MIT), daylight.ts、transit.ts、train.ts。轨道和太阳均镜像 X。
        public const float Duration = 14.65f;
        const float Collapse = 12.25f;
        const float TrainCycle = 42f;
        const float TrainStopZ = 116f;

        float cross = -1, impact, lockedX, railClock = 4f, transitLength, doorOpenAmount;
        bool changed, paPlayed, hornPlayed, brakePlayed, stopPaPlayed, melodyPlayed, warnPaPlayed, closePlayed;
        Vector3 axis, toward;
        Vector3 dusk = new Vector3(-.55f, .245f, -.8f).normalized, noon = new Vector3(-.729f, 1, .534f).normalized;

        public Transform trainDoorsL, trainDoorsR;
        public StationParticles particles;
        public float DoorOpenRatio => doorOpenAmount;

        Light canopyNightLight;
        AudioSource trainSound, trainDoorSfx, paSpeaker, tide, wind, cityDusk, vendingHum, nature2126, rainAmb, puddleAmb;
        readonly Dictionary<string, AudioClip> library = new Dictionary<string, AudioClip>();
        readonly AudioSource[] oneShot = new AudioSource[8];
        int voice;
        GameObject puddlePlane, channelPlane;
        TokyoFilm film;
        [Tooltip("编辑器直通头显材质路径，禁用单眼摄影栈")]
        public bool previewStereoPath;
        [Tooltip("本地禁用水面，独立于镜头和真实头部姿态")]
        public bool disableWater;
        bool crossFrom, frontOpened;
        float sunPower = 2.18f;

        static float S(float t, float a, float b) { float x = Mathf.InverseLerp(a, b, t); return x * x * (3 - 2 * x); }
        AudioSource Channel(string n, float spatial)
        {
            var t = new GameObject(n); t.transform.SetParent(transform, false);
            var a = t.AddComponent<AudioSource>(); a.spatialBlend = spatial; a.dopplerLevel = 0;
            a.playOnAwake = false; a.minDistance = 1.6f; a.maxDistance = 36;
            a.rolloffMode = AudioRolloffMode.Logarithmic; return a;
        }
        float BusMaster => volMaster * .2f;
        float BusAmbient => BusMaster * (volAmbient * .2f);
        float BusSfx => BusMaster * (volSfx * .2f);
        float BusPa => BusMaster * (volPa * .2f);

        void Sound(string n, Vector3 at, float volume = 1, float pitch = 1)
        {
            if (!library.TryGetValue(n, out var clip)) return;
            float v = volume * BusSfx;
            if (v <= .001f) return;
            var a = oneShot[voice++ % oneShot.Length];
            a.transform.position = at; a.clip = clip; a.pitch = pitch; a.volume = v; a.Play();
        }
        void PlayPA(string n, float volume = 1)
        {
            if (!paSpeaker || !library.TryGetValue(n, out var clip)) return;
            float v = volume * BusPa;
            if (v <= .001f) return;
            paSpeaker.PlayOneShot(clip, v);
        }
        static AudioClip Synth(bool trainClip)
        {
            const int rate = 24000;
            int end = trainClip ? rate * 4 : (int)(rate * Duration);
            var clip = AudioClip.Create(trainClip ? "Wheel joints" : "Eclipse", end, 1, rate, false);
            var x = new float[end]; var rng = new System.Random(2026); float low = 0, hiss = 0;
            for (int i = 0; i < end; i++)
            {
                float t = i / (float)rate, tau = 2 * Mathf.PI * t;
                float noise = (float)rng.NextDouble() * 2 - 1; low += .032f * (noise - low); hiss += .37f * (noise - hiss);
                if (trainClip)
                {
                    float u = t % .5f, clack = Mathf.Exp(-58 * u) + Mathf.Exp(-64 * Mathf.Abs(u - .104f));
                    x[i] = .71f * low + hiss * (.066f + .3f * clack) + Mathf.Sin(tau * 63) * (.027f + .118f * clack) + .011f * Mathf.Sin(tau * 661);
                }
                else
                {
                    float u = t - Collapse;
                    float breath = S(t, 0, 1.1f) * (1 - S(t, 11.85f, 14.65f)), high = S(t, 2, 5);
                    float crack = Mathf.Exp(-6.5f * Mathf.Abs(u));
                    x[i] = breath * (low * .16f + .105f * Mathf.Sin(55 * tau) + .056f * Mathf.Sin(82.5f * tau) +
                         high * (.028f * Mathf.Sin(221 * tau) + .019f * Mathf.Sin(329.63f * tau))) +
                         crack * (.38f * Mathf.Sin(42 * tau) + .36f * hiss) + low * .55f * Mathf.Exp(-.83f * Mathf.Abs(u));
                }
                x[i] *= Mathf.Clamp01(Mathf.Min(i, end - 1 - i) / 220f);
            }
            clip.SetData(x, 0); return clip;
        }

        void StartAtmosphere()
        {
            foreach (var c in clips) if (c) library[c.name] = c;
            for (int i = 0; i < 8; i++) oneShot[i] = Channel("SFX " + i, .83f);

            wind = Channel("Wind", 0);
            if (library.TryGetValue("amb_station_breeze", out var breeze)) { wind.clip = breeze; wind.loop = true; wind.Play(); }

            cityDusk = Channel("CityDusk", .15f);
            cityDusk.transform.position = new Vector3(-8f, 2f, 6f);
            if (library.TryGetValue("amb_city_dusk", out var cd)) { cityDusk.clip = cd; cityDusk.loop = true; cityDusk.Play(); }

            vendingHum = Channel("VendingHum", .95f);
            vendingHum.transform.position = new Vector3(-0.25f, 1.0f, 4.55f);
            vendingHum.minDistance = 0.8f; vendingHum.maxDistance = 8.5f;
            if (library.TryGetValue("amb_vending_hum", out var vh)) { vendingHum.clip = vh; vendingHum.loop = true; vendingHum.Play(); }

            nature2126 = Channel("Nature2126", .25f);
            if (library.TryGetValue("amb_2126_nature", out var nat)) { nature2126.clip = nat; nature2126.loop = true; nature2126.Play(); }

            rainAmb = Channel("RainCanopy", .35f);
            rainAmb.transform.position = new Vector3(0, 3.4f, 10f);
            if (library.TryGetValue("amb_rain_canopy", out var rn)) { rainAmb.clip = rn; rainAmb.loop = true; rainAmb.Play(); }

            puddleAmb = Channel("StillWater", .73f);
            puddleAmb.transform.position = new Vector3(2.5f, 0, 12);
            if (library.TryGetValue("puddles", out var pd)) { puddleAmb.clip = pd; puddleAmb.loop = true; }

            tide = Channel("Eclipse", 0); tide.clip = Synth(false);
            trainSound = Channel("ChuoRapid", .91f); trainSound.clip = Synth(true); trainSound.minDistance = 4; trainSound.loop = true; trainSound.Play();
            trainDoorSfx = Channel("TrainDoors", .90f); trainDoorSfx.minDistance = 3.5f;

            paSpeaker = Channel("StationPA", .78f);
            paSpeaker.transform.position = new Vector3(0f, 3.6f, 9.5f);
            paSpeaker.minDistance = 5.5f; paSpeaker.maxDistance = 48f;

            // Cozy warm platform fill light for Twilight Night (no shadows for high mobile XR FPS)
            var nlGo = new GameObject("CanopyNightFill");
            nlGo.transform.SetParent(transform, false);
            nlGo.transform.position = new Vector3(-0.4f, 3.3f, 9.5f);
            canopyNightLight = nlGo.AddComponent<Light>();
            canopyNightLight.type = LightType.Point;
            canopyNightLight.color = new Color(1.0f, 0.89f, 0.72f);
            canopyNightLight.range = 19f;
            canopyNightLight.intensity = 0f;
            canopyNightLight.shadows = LightShadows.None;

            if (!trainDoorsL && train) trainDoorsL = train.Find("DoorsLeft");
            if (!trainDoorsR && train) trainDoorsR = train.Find("DoorsRight");

            if (!particles)
            {
                var pgo = new GameObject("StationParticles");
                pgo.transform.SetParent(transform, false);
                particles = pgo.AddComponent<StationParticles>();
                particles.Initialize();
            }

            RenderSettings.skybox = sky; RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.reflectionIntensity = .44f;

            // UNITY-XR-V3.5：原版全景天空与程序化场（ripples / waterline / singularity / patina / surface）
            Shader.SetGlobalTexture("_Sky2026", sky2026); Shader.SetGlobalTexture("_Sky2126", sky2126);
            Shader.SetGlobalTexture("_Waves", waves); Shader.SetGlobalTexture("_Bank", bank);
            Shader.SetGlobalTexture("_Eddies", eddies); Shader.SetGlobalTexture("_Erosion", erosion);
            Shader.SetGlobalTexture("_Scuffs", scuffs); Shader.SetGlobalTexture("_Aggregate", aggregate);
            Shader.SetGlobalTexture("_Oxide", oxide); Shader.SetGlobalTexture("_Moss", moss); Shader.SetGlobalTexture("_Litter", litter);
            Shader.SetGlobalVector("_TPFront", Vector4.zero);
            Shader.SetGlobalVector("_TPTransit", new Vector4(-1, 0, 0, 0));
            Shader.SetGlobalVector("_TPTrain", Vector4.zero);

            // 电影后处理栈（optics.ts）
            // XR 单通道立体下 OnRenderImage 与 GrabPass 会输出黑帧/串行伪影；
            // Android 永远走材质内部的线性合成。启动首帧 XRSettings 可能仍为 false。
            Shader.SetGlobalFloat("_TPLinearComposite",0f);
            film=null;
#if UNITY_EDITOR
            if(!UnityEngine.XR.XRSettings.isDeviceActive && !previewStereoPath && filmShader && filmShader.isSupported)
            {
                film=view.GetComponent<TokyoFilm>();
                if(!film) film=view.gameObject.AddComponent<TokyoFilm>();
                film.shader=filmShader; film.quality=high?2:1;
                film.enabled=true;
                Shader.SetGlobalFloat("_TPLinearComposite",1f);
            }
#endif
            if(!film){view.allowHDR=false;view.allowMSAA=true;}
            // 水体：站台积水（两时代）+ 2126 淹没的轨道（water.ts shallows）
            if (pool) pool.gameObject.SetActive(false);
            if (waterSurface && !disableWater)
            {
                puddlePlane = MakeWater("Water_Puddles", .008f, 8.5f, 108f, 0f);
                channelPlane = MakeWater("Water_FloodedTrack", -.5f, 16.7f, 354f, 1f);
            }
            ApplyWeatherVisuals();
        }

        GameObject MakeWater(string name, float level, float sizeX, float sizeZ, float flooded)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            var col = go.GetComponent<Collider>(); if (col) Destroy(col);
            go.transform.SetParent(world, false);
            go.transform.SetPositionAndRotation(new Vector3(0, level, 0), Quaternion.Euler(90, 0, 0));
            go.transform.localScale = new Vector3(sizeX, sizeZ, 1);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = new Material(waterSurface) { name = name, hideFlags = HideFlags.DontSave };
            r.sharedMaterial.SetFloat("_Flooded", flooded);
            r.sharedMaterial.SetFloat("_OpticalQuality", high ? 1f : 0f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return go;
        }

        public void ApplyWeatherVisuals()
        {
            float overcast = weather == 1 ? 1f : (weather == 2 ? .35f : 0f);
            float rainVal = weather == 1 ? 1f : 0f;
            float twilight = weather == 3 ? 1f : 0f;
            float mist = weather == 2 ? 1f : 0f;
            Shader.SetGlobalVector("_TPWeather", new Vector4(overcast, rainVal, twilight, mist));

            toward = future ? noon : dusk;
            if (weather == 2) toward = Vector3.Slerp(toward, new Vector3(.45f, .36f, -.81f).normalized, .45f);
            sun.transform.rotation = Quaternion.LookRotation(-toward);

            // V4 neutral daylight fit for Unity Linear and the film shoulder.
            Color baseSun = future ? new Color(1f, .979f, .929f) : new Color(1f, .845f, .704f);
            sunPower = future ? 1.79f : 2.18f;
            if (weather == 1) { baseSun = Color.Lerp(baseSun, new Color(.68f, .76f, .84f), .72f); sunPower *= .58f; }
            else if (weather == 2) { baseSun = Color.Lerp(baseSun, new Color(.96f, .93f, .88f), .55f); sunPower *= .84f; }
            else if (weather == 3) { baseSun = new Color(.36f, .46f, .72f); sunPower *= .28f; }
            sun.color = baseSun;

            var atmosphere = future ? skyAfter : skyDay;
            Color ambSky = future ? new Color(.51f, .63f, .72f) : new Color(.51f, .55f, .66f);
            Color ambEq = Color.Lerp(atmosphere.GetColor("_SkyTint"), Color.gray, .46f);
            Color ambGrd = atmosphere.GetColor("_GroundColor");
            // 原版 FogExp2：2026 (0.65,0.556,0.46) 密度 0.0076；2126 (0.255,0.529,0.83) 密度 0.0079
            Color fogCol = future ? new Color(.255f, .529f, .83f) : new Color(.65f, .556f, .46f);
            float fogDens = future ? .0079f : .0076f;

            if (weather == 1)
            {
                ambSky = new Color(.36f, .42f, .48f); ambEq = new Color(.32f, .36f, .40f);
                fogCol = new Color(.33f, .38f, .43f); fogDens = .0125f;
            }
            else if (weather == 2)
            {
                ambSky = new Color(.62f, .68f, .74f); ambEq = new Color(.66f, .68f, .70f);
                fogCol = new Color(.72f, .76f, .80f); fogDens = .0140f;
            }
            else if (weather == 3)
            {
                ambSky = new Color(.13f, .18f, .30f); ambEq = new Color(.15f, .16f, .24f); ambGrd = new Color(.07f, .08f, .12f);
                fogCol = new Color(.16f, .12f, .15f); fogDens = .0090f;
            }
            RenderSettings.ambientSkyColor = ambSky;
            RenderSettings.ambientEquatorColor = ambEq;
            RenderSettings.ambientGroundColor = ambGrd;
            RenderSettings.fogColor = fogCol;
            RenderSettings.fogDensity = fogDens;
            Shader.SetGlobalVector("_TPFog", new Vector4(fogCol.r, fogCol.g, fogCol.b, fogDens));
            Shader.SetGlobalVector("_TPSun", new Vector4(toward.x, toward.y, toward.z, future ? 1 : 0));
            Shader.SetGlobalVector("_TPSunCol", new Vector4(baseSun.r * sunPower, baseSun.g * sunPower, baseSun.b * sunPower, 0));

            if (canopyNightLight) canopyNightLight.intensity = (!future && weather == 3) ? 4.6f : (future && weather == 3 ? 1.4f : 0f);
            if (channelPlane) channelPlane.SetActive(future || frontOpened);
            if (puddlePlane) puddlePlane.SetActive(future || weather==1 || frontOpened);
        }

        void ApplyEra(bool next)
        {
            future = next;
            board.Display(future, lang, Goals());
            day.SetActive(!future); ruins.SetActive(future);
            tutorialShownStep=-99;
            train.gameObject.SetActive(!future);
            if (puddleAmb) { if (future) puddleAmb.Play(); else puddleAmb.Stop(); }
            Show(terminal, "Lamp_2026", !future); Show(terminal, "Lamp_2126", future);
            ApplyWeatherVisuals();
            SyncCapsuleVisual();
            Physics.SyncTransforms();
            if (!Clear(EyeFloor)) Home();
            Debug.Log("KOENJI ERA " + (future ? 2126 : 2026));
        }

        public void SummonNextTrain()
        {
            if (future)
            {
                Hint(L("2126 年轨道已荒废，请先返回 2026 候车", "2126年の線路は廃線です。2026年へ戻ってください", "Tracks are overgrown in 2126. Return to 2026 first."));
                return;
            }
            railClock = 0.4f;
            ResetTrainCues();
            Hint(L("4 号站台广播：まもなく4番線に快速・東京行きがまいります", "4番線放送：まもなく快速・東京行きがまいります", "Platform 4 PA: Chūō Rapid for Tokyo approaching."));
        }

        void ResetTrainCues()
        {
            paPlayed = hornPlayed = brakePlayed = stopPaPlayed = melodyPlayed = warnPaPlayed = closePlayed = false;
        }

        public void BeginTransit()
        {
            if (Crossing) return;
            CancelPointer();
            if(!future && PostFootprint(EyeFloor)) {
                if(MenuOpen)ToggleMenu();
                Hint(L("前方是未来邮局，请先移到旁边空地。","未来の郵便局と重なります。通路に移動してください。","The future post office occupies this spot. Move to clear floor first."),5f);
                return;
            }
            board.ShowTutorial(false);
            if(tutorialBeacon)tutorialBeacon.SetActive(false);
            if(tutorialFocus)tutorialFocus.SetActive(false);
            board.Open(false); photo = warpArmed = false;
            if (chair) Stand();
            if (held && held.name != "Item_Flashlight" && held.name != "Item_ICCard")
            {
                Restore(item); held = null; item = null;
            }
            impact = Head.position.z; lockedX = Head.position.x; axis = new Vector3(-.88f, 0, -.48f).normalized;
            cross = 0; changed = false; transitLength = quick ? 1.35f : Duration;
            crossFrom = future; frontOpened = false;
            if (!quick) { tide.volume = .85f * BusSfx; tide.Play(); }
            Sound("sfx_era_chime", Head.position, .75f);
        }

        public void TickAtmosphere(float dt)
        {
            float night = 0, disk = 0, rate = 1, wave = 0, t = -1, age = 0, front = 0;
            if (Crossing)
            {
                cross += dt; t = cross;
                if (!quick)
                {
                    rate = 1 - S(t, .05f, 1.12f) + S(t, Collapse, Collapse + .66f);
                    night = S(t, .47f, 1.3f) * (1 - S(t, Collapse - .08f, Collapse + .74f));
                    disk = S(t, 2.05f, 2.95f) * (1 - S(t, 10.94f, Collapse));
                    float u = Mathf.Max(0, t - 2.94f);
                    disk *= 1 + .12f * Mathf.Sin(u * 4.6f) * Mathf.Exp(-u * 1.57f);
                    wave = S(t, 11.91f, Duration) * 67;
                }
                else night = .42f * Mathf.Sin(Mathf.Clamp01(t / transitLength) * Mathf.PI);
                // chronology.ts timeFront：两套时代几何沿推进前沿互溶（原版 3.35 s；舒适模式压缩到 1.05 s）
                float start = quick ? .3f : 12.15f, span = transitLength - start;
                float fu = Mathf.Clamp01((t - start) / span);
                if (t >= start && !frontOpened)
                {
                    frontOpened = true;
                    day.SetActive(true); ruins.SetActive(true); train.gameObject.SetActive(false);
                    if (channelPlane) channelPlane.SetActive(true);
                    if(puddlePlane)puddlePlane.SetActive(true);
                }
                if (frontOpened)
                {
                    age = crossFrom ? 1 - fu : fu;
                    front = 1f;
                }
                if (!changed && fu >= .5f)
                {
                    changed = true; future = !crossFrom; ApplyWeatherVisuals(); SyncCapsuleVisual(); Physics.SyncTransforms();
                    Sound("sfx_era_chime", Head.position, .55f);
                    if (particles) particles.TriggerTransitBurst(Head.position);
                    Debug.Log("KOENJI ERA " + (future ? 2126 : 2026));
                }
                if (t >= transitLength)
                {
                    cross = -1; wave = night = disk = 0; t = -1; rate = 1; age = 0; front = 0; frontOpened = false;
                    ApplyEra(!crossFrom); Save();
                    Hint((future ? "2126" : "2026") + "    /    " + Goals(), 4.5f);
                }
            }
            Shader.SetGlobalVector("_TPEvent", new Vector4(night, disk, t, impact));
            Shader.SetGlobalVector("_TPWave", new Vector4(axis.x, lockedX, axis.z, wave));
            Shader.SetGlobalVector("_TPTransit", new Vector4(t, night, disk, impact));
            Shader.SetGlobalVector("_TPFront", new Vector4(age, front, t, quick ? 1f : 0f));
            Shader.SetGlobalVector("_TPSunCol", new Vector4(sun.color.r * sunPower, sun.color.g * sunPower, sun.color.b * sunPower, 0));

            sun.intensity = sunPower * (1 - .98f * night);

            // Rich layered spatial ambience
            float ambScale = BusAmbient * (1 - .76f * night);
            if (wind) wind.volume = (future ? .16f : .30f) * ambScale;
            if (cityDusk) cityDusk.volume = (!future ? .24f : 0f) * ambScale;
            if (vendingHum) vendingHum.volume = (!future ? .28f : 0f) * ambScale;
            if (nature2126) nature2126.volume = (future ? .48f : 0f) * ambScale;
            if (rainAmb) rainAmb.volume = (weather == 1 ? .52f : 0f) * ambScale;
            if (puddleAmb) puddleAmb.volume = (future || weather == 1 ? .22f : 0f) * ambScale;
            if (tide && tide.isPlaying) tide.volume = .85f * BusSfx;

            // 中央线快速列车完整进站/广播/停靠/开关门/发车旋律/离站周期
            float prevCycle = railClock % TrainCycle;
            railClock += dt * rate;
            float cyc = railClock % TrainCycle;
            if (cyc < prevCycle) ResetTrainCues();

            float nose = -190f, speedNorm = 0f;
            doorOpenAmount = 0f;
            if (cyc < 10.5f)
            {
                float u = cyc / 10.5f;
                float ease = 1f - (1f - u) * (1f - u);
                nose = Mathf.Lerp(-190f, TrainStopZ, ease);
                speedNorm = (1f - u) * 1.1f;
                if (!future && !paPlayed && cyc >= 0.6f) { paPlayed = true; PlayPA("pa_arrival_chime", .96f); }
                if (!future && !hornPlayed && cyc >= 2.8f) { hornPlayed = true; Sound("train_horn", new Vector3(5.99f, 2f, nose), .36f); }
                if (!future && !brakePlayed && cyc >= 8.4f)
                {
                    brakePlayed = true;
                    if (trainDoorSfx && library.TryGetValue("train_brake_doors", out var bk))
                        trainDoorSfx.PlayOneShot(bk, .85f * BusSfx);
                }
            }
            else if (cyc < 22.8f)
            {
                nose = TrainStopZ; speedNorm = 0f;
                if (cyc < 12.0f) doorOpenAmount = S(cyc, 10.6f, 11.9f);
                else if (cyc < 21.1f) doorOpenAmount = 1f;
                else doorOpenAmount = 1f - S(cyc, 21.2f, 22.6f);

                if (!future && !stopPaPlayed && cyc >= 11.4f) { stopPaPlayed = true; PlayPA("pa_koenji_stop", .88f); }
                if (!future && !melodyPlayed && cyc >= 14.6f) { melodyPlayed = true; PlayPA("koenji_melody", 1.0f); }
                if (!future && !warnPaPlayed && cyc >= 19.2f) { warnPaPlayed = true; PlayPA("pa_departure_warn", .92f); }
                if (!future && !closePlayed && cyc >= 20.8f)
                {
                    closePlayed = true;
                    if (trainDoorSfx && library.TryGetValue("train_door_close", out var dc))
                        trainDoorSfx.PlayOneShot(dc, .88f * BusSfx);
                }

                // Organic Memory #08: Sitting on a 2026 platform bench while the Chuo Rapid stops with open doors!
                if (!future && chair && doorOpenAmount > 0.75f && (memories & 128) == 0)
                {
                    Remember(128, L("08  夕阳里中央线停稳开门，微暖的橘色灯光洒在站台上。", "08  夕暮れの中央線が止まり、暖かい灯りがホームにこぼれる。", "08  The Chūō Rapid pauses at dusk, spilling warm cabin light across the platform."));
                }
            }
            else if (cyc < 36.8f)
            {
                float u = (cyc - 22.8f) / 14.0f;
                nose = Mathf.Lerp(TrainStopZ, 445f, u * u);
                speedNorm = Mathf.Clamp01(u * 1.35f);
            }
            else
            {
                nose = 460f; speedNorm = 0f;
            }

            var pos = new Vector3(5.99f, 0, nose);
            train.position = pos;
            if (trainDoorsL) trainDoorsL.localPosition = new Vector3(0, 0, -0.62f * doorOpenAmount);
            if (trainDoorsR) trainDoorsR.localPosition = new Vector3(0, 0, 0.62f * doorOpenAmount);

            bool passing = !future && !frontOpened && nose < 430f && nose > -200f;
            if (train.gameObject.activeSelf != passing) train.gameObject.SetActive(passing);
            float noseSpeed = cyc < 10.5f ? 2f * (1f - cyc / 10.5f) * 306f / 10.5f : (cyc >= 22.8f && cyc < 36.8f ? 2f * (cyc - 22.8f) / 14f * 329f / 14f : 0f);
            Shader.SetGlobalVector("_TPTrain", new Vector4(nose, 240f, passing ? 1f : 0f, noseSpeed * rate));

            float nearZ = Mathf.Clamp(Head.position.z, nose - 240, nose);
            trainSound.transform.position = new Vector3(pos.x, 1, nearZ);
            if (trainDoorSfx) trainDoorSfx.transform.position = new Vector3(pos.x - 1.4f, 1.2f, Mathf.Clamp(Head.position.z, -30, 30));
            trainSound.volume = passing ? (.62f * Mathf.Clamp01(speedNorm) * rate * BusSfx) : 0f;
            trainSound.pitch = .44f + .62f * Mathf.Clamp01(speedNorm) * rate;

            // Animate 2126 Wind-Chime sway, 2026 Eki-Stamp spring, and 2126 Time Capsule lid
            TickStoryPropAnimations(dt);

            // Live JR East Platform 4 Next-Train LED status on station kiosk
            if (board != null)
            {
                int key = future ? 0 : (cyc < 10.5f ? 1 : cyc < 22.8f ? 2 : 3);
                int waitSec = key == 3 ? Mathf.Max(1, Mathf.CeilToInt(TrainCycle - cyc)) : 0;
                if (key != trainLineKey || waitSec != trainLineWait)
                {
                    trainLineKey = key; trainLineWait = waitSec;
                    if (key == 0) trainLineCache = L("4番線  2126 廃線   自然再野化生态站台", "4番線  2126 廃線   緑に包まれた高円寺", "PLAT 4  2126 OVERGROWN   Reclaimed by Nature");
                    else if (key == 1) trainLineCache = L("4番線  快速 東京行   まもなく到着 / 列车进站中", "4番線  快速 東京行   まもなく到着します", "PLAT 4  RAPID TOKYO   Approaching Platform");
                    else if (key == 2) trainLineCache = L("4番線  快速 東京行   停車中 / 车门已开启", "4番線  快速 東京行   ただいま停車中", "PLAT 4  RAPID TOKYO   Boarding (Doors Open)");
                    else trainLineCache = L("4番線  快速 東京行   下班车约 " + waitSec + " 秒后进站", "4番線  快速 東京行   次の電車 あと " + waitSec + " 秒", "PLAT 4  RAPID TOKYO   Next Train in " + waitSec + "s");
                }
                board.UpdateTrainStatus(trainLineCache);
            }

            if (particles) particles.Tick(Head.position, future, weather, night, disk);
        }
    }
}
