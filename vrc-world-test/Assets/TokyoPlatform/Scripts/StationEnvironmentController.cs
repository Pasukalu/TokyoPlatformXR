using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// 本地环境、天气与生态动画控制器（严格本地 BehaviourSyncMode.None，不影响其他玩家）。
    /// 支持 4 种真实天气/氛围（0=晴朗黄昏、1=东京细雨、2=晨雾微光、3=暮色夜景）、积水反射、飘尘/落叶/细雨粒子与独立环境音。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class StationEnvironmentController : UdonSharpBehaviour
    {
        public const int WEATHER_CLEAR = 0;
        public const int WEATHER_RAIN = 1;
        public const int WEATHER_MIST = 2;
        public const int WEATHER_TWILIGHT = 3;

        [Header("Scene Links")]
        public TokyoEraController eraController;
        public PerformanceController perfController;
        public LocalAudioSettings audioSettings;
        public Light mainDirectionalLight;
        public Light canopyNightLight;
        public Material sharedSkyMaterial;
        public GameObject puddlePlane;

        [Header("Environmental Particle Systems")]
        public ParticleSystem dust2026Particles;
        public ParticleSystem leaves2126Particles;
        public ParticleSystem rainParticles;

        [Header("Ambient Audio Layers")]
        public AudioSource breeze2026Source;
        public AudioSource cityDuskSource;
        public AudioSource vendingHumSource;
        public AudioSource nature2126Source;
        public AudioSource rainCanopySource;

        [Header("Local Weather State")]
        public int weatherMode = WEATHER_CLEAR;

        private int _idSun;
        private int _idWeather;
        private float _baseSunIntensity = 1.43f;
        private Vector3 _duskDir = new Vector3(-0.55f, 0.245f, -0.8f).normalized;
        private Vector3 _noonDir = new Vector3(-0.729f, 1.0f, 0.534f).normalized;

        void Start()
        {
            _idSun = VRCShader.PropertyToID("_UdonTPSun");
            _idWeather = VRCShader.PropertyToID("_UdonTPWeather");
            RefreshAtmosphere();
        }

        public void SetWeatherMode(int mode)
        {
            weatherMode = ((mode % 4) + 4) % 4;
            RefreshAtmosphere();
        }

        public void CycleWeatherMode()
        {
            SetWeatherMode(weatherMode + 1);
        }

        public float GetBaseSunIntensity()
        {
            return _baseSunIntensity;
        }

        public string GetWeatherLabelLocalized(LocalizationManager loc)
        {
            if (loc == null) return "Dusk";
            if (weatherMode == WEATHER_RAIN) return loc.Tr("东京细雨（雨丝 + 积水 + 雨棚声）", "東京の雨（雨粒・水たまり・雨音）", "Tokyo Rain (Rain + Puddles + Audio)");
            if (weatherMode == WEATHER_MIST) return loc.Tr("晨雾微光（轻雾柔光）", "朝霧（やわらかな霧）", "Morning Mist (Soft Haze)");
            if (weatherMode == WEATHER_TWILIGHT) return loc.Tr("暮色夜景（深蓝星空 + 站台灯光）", "夜更け（星空とホーム灯）", "Twilight Night (Stars + Station Glow)");
            return loc.Tr("晴朗黄昏 / 晴空（原版氛围）", "夕暮れ / 晴天（オリジナル）", "Clear Dusk / Noon (Original)");
        }

        public void RefreshAtmosphere()
        {
            bool future = (eraController != null && eraController.GetDisplayedEra() == TokyoEraController.ERA_2126);

            float overcast = (weatherMode == WEATHER_RAIN) ? 1f : (weatherMode == WEATHER_MIST ? 0.35f : 0f);
            float rainVal = (weatherMode == WEATHER_RAIN) ? 1f : 0f;
            float twilight = (weatherMode == WEATHER_TWILIGHT) ? 1f : 0f;
            float mist = (weatherMode == WEATHER_MIST) ? 1f : 0f;

            VRCShader.SetGlobalVector(_idWeather, new Vector4(overcast, rainVal, twilight, mist));

            Vector3 sunDir = future ? _noonDir : _duskDir;
            if (weatherMode == WEATHER_MIST)
            {
                sunDir = Vector3.Slerp(sunDir, new Vector3(0.45f, 0.36f, -0.81f).normalized, 0.45f);
            }
            VRCShader.SetGlobalVector(_idSun, new Vector4(sunDir.x, sunDir.y, sunDir.z, future ? 1f : 0f));

            if (sharedSkyMaterial != null)
            {
                RenderSettings.skybox = sharedSkyMaterial;
            }

            float weatherScale = (weatherMode == WEATHER_RAIN) ? 0.58f : (weatherMode == WEATHER_MIST ? 0.84f : (weatherMode == WEATHER_TWILIGHT ? 0.26f : 1.0f));
            _baseSunIntensity = (future ? 1.56f : 1.76f) * weatherScale;

            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.transform.rotation = Quaternion.LookRotation(-sunDir);
                Color baseCol = future ? new Color(1.0f, 0.977f, 0.936f) : new Color(1.0f, 0.895f, 0.774f);
                if (weatherMode == WEATHER_RAIN) baseCol = Color.Lerp(baseCol, new Color(0.68f, 0.76f, 0.84f), 0.72f);
                else if (weatherMode == WEATHER_MIST) baseCol = Color.Lerp(baseCol, new Color(0.96f, 0.93f, 0.88f), 0.55f);
                else if (weatherMode == WEATHER_TWILIGHT) baseCol = new Color(0.34f, 0.44f, 0.68f);
                mainDirectionalLight.color = baseCol;
                mainDirectionalLight.shadowStrength = .76f;
                mainDirectionalLight.intensity = _baseSunIntensity;
            }

            Color ambSky = future ? new Color(0.51f, 0.63f, 0.72f) : new Color(0.51f, 0.55f, 0.66f);
            Color ambEq = future ? new Color(0.42f, 0.50f, 0.48f) : new Color(0.54f, 0.45f, 0.41f);
            Color ambGrd = future ? new Color(0.14f, 0.18f, 0.14f) : new Color(0.18f, 0.16f, 0.15f);
            Color fogCol = future ? new Color(0.735f, 0.831f, 0.857f) : new Color(0.895f, 0.762f, 0.654f);
            float fogDens = future ? 0.0085f : 0.0068f;

            if (weatherMode == WEATHER_RAIN)
            {
                ambSky = new Color(0.36f, 0.42f, 0.48f); ambEq = new Color(0.32f, 0.36f, 0.40f);
                fogCol = new Color(0.42f, 0.47f, 0.52f); fogDens = 0.0135f;
            }
            else if (weatherMode == WEATHER_MIST)
            {
                ambSky = new Color(0.62f, 0.68f, 0.74f); ambEq = new Color(0.66f, 0.68f, 0.70f);
                fogCol = new Color(0.78f, 0.82f, 0.85f); fogDens = 0.0165f;
            }
            else if (weatherMode == WEATHER_TWILIGHT)
            {
                ambSky = new Color(0.11f, 0.15f, 0.26f); ambEq = new Color(0.13f, 0.14f, 0.21f); ambGrd = new Color(0.06f, 0.07f, 0.10f);
                fogCol = new Color(0.08f, 0.10f, 0.17f); fogDens = 0.0105f;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambSky;
            RenderSettings.ambientEquatorColor = ambEq;
            RenderSettings.ambientGroundColor = ambGrd;
            RenderSettings.fogColor = fogCol;
            RenderSettings.fogDensity = fogDens;
            if (perfController != null) RenderSettings.fog = perfController.fogEnabled;

            if (canopyNightLight != null)
            {
                canopyNightLight.intensity = (!future && weatherMode == WEATHER_TWILIGHT) ? 1.45f : ((future && weatherMode == WEATHER_TWILIGHT) ? 0.45f : 0f);
            }
            if (puddlePlane != null)
            {
                puddlePlane.SetActive(future || weatherMode == WEATHER_RAIN);
            }
            UpdateParticlesAndAudio(future);
        }

        void Update()
        {
            VRCPlayerApi local = Networking.LocalPlayer;
            if (local == null || !local.IsValid()) return;
            Vector3 p = local.GetPosition();
            float z = Mathf.Clamp(p.z, -38f, 38f);
            if (dust2026Particles != null) dust2026Particles.transform.position = new Vector3(0f, 1.9f, z);
            if (leaves2126Particles != null) leaves2126Particles.transform.position = new Vector3(0f, 3.1f, z);
            if (rainParticles != null) rainParticles.transform.position = new Vector3(p.x, 5.4f, z);

            bool future = (eraController != null && eraController.GetDisplayedEra() == TokyoEraController.ERA_2126);
            UpdateAudioVolumes(future);
        }

        private void UpdateParticlesAndAudio(bool future)
        {
            TogglePS(dust2026Particles, !future && weatherMode != WEATHER_RAIN);
            TogglePS(leaves2126Particles, future);
            TogglePS(rainParticles, weatherMode == WEATHER_RAIN);
            UpdateAudioVolumes(future);
        }

        private void UpdateAudioVolumes(bool future)
        {
            float amb = (audioSettings != null) ? (Mathf.Clamp01(audioSettings.masterVolume) * Mathf.Clamp01(audioSettings.ambientVolume)) : 0.6f;
            if (breeze2026Source != null) breeze2026Source.volume = (future ? 0.16f : 0.30f) * amb;
            if (cityDuskSource != null) cityDuskSource.volume = (!future ? 0.24f : 0f) * amb;
            if (vendingHumSource != null) vendingHumSource.volume = (!future ? 0.28f : 0f) * amb;
            if (nature2126Source != null) nature2126Source.volume = (future ? 0.48f : 0f) * amb;
            if (rainCanopySource != null) rainCanopySource.volume = (weatherMode == WEATHER_RAIN ? 0.54f : 0f) * amb;
        }

        private void TogglePS(ParticleSystem ps, bool active)
        {
            if (ps == null) return;
            if (active) { if (!ps.isPlaying) ps.Play(); }
            else { if (ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting); }
        }
    }
}
