using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// V3 精确对齐 14.65 秒电影式时空穿越演出控制器（与 TokyoEraController 的 12.15s 场景切换及 14.65s 收尾完全一致）。
    /// 支持晚加入玩家从当前服务器时间点无缝接续演出；柔和舒适模式下在 12.15s 附近做 1.35s 轻柔淡入淡出，绝不锁头或震屏。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class CinematicTimelineStub : UdonSharpBehaviour
    {
        public const float PLANNED_CINEMATIC_DURATION = 14.65f;
        private const float COLLAPSE_TIME = 12.25f;

        public bool isCinematicImplemented = true;

        [Header("Scene Links")]
        public TokyoEraController eraController;
        public LocalSettingsController localSettings;
        public LocalAudioSettings audioSettings;
        public StationEnvironmentController envController;
        public Light mainDirectionalLight;
        public ParticleSystem eclipseSparks;
        public AudioClip eclipseScoreClip;

        [Header("Runtime State")]
        public int lastFromEra = 2026;
        public int lastToEra = 2026;
        public double lastServerStartTime = 0.0;
        public float lastDuration = PLANNED_CINEMATIC_DURATION;
        public float eclipseNight = 0.0f;
        public float eclipseDisk = 0.0f;

        private bool _playing = false;
        private bool _localGentle = false;
        private float _impactX = -2.36f;
        private float _impactZ = 10f;
        private Vector3 _axis = new Vector3(-0.878f, 0f, -0.479f);

        private int _idEvent;
        private int _idWave;

        void Start()
        {
            _idEvent = VRCShader.PropertyToID("_UdonTPEvent");
            _idWave = VRCShader.PropertyToID("_UdonTPWave");
            ClearGlobals();
        }

        void OnDisable() { ClearGlobals(); }

        private void ClearGlobals()
        {
            VRCShader.SetGlobalVector(_idEvent, Vector4.zero);
            VRCShader.SetGlobalVector(_idWave, Vector4.zero);
            eclipseNight = 0f;
            eclipseDisk = 0f;
        }

        private float Smooth(float t, float a, float b)
        {
            float x = Mathf.InverseLerp(a, b, t);
            return x * x * (3f - 2f * x);
        }

        public void OnEraTransitionStarted(int fromEra, int toEra, double serverStartTime, float duration)
        {
            lastFromEra = fromEra;
            lastToEra = toEra;
            lastServerStartTime = serverStartTime;
            lastDuration = duration > 1f ? duration : PLANNED_CINEMATIC_DURATION;
            _localGentle = (localSettings != null && localSettings.comfortPreference == 1);
            _playing = true;

            VRCPlayerApi local = Networking.LocalPlayer;
            _impactX = (local != null && local.IsValid()) ? local.GetPosition().x : -2.36f;
            _impactZ = (local != null && local.IsValid()) ? local.GetPosition().z : 10.26f;

            // 晚加入者同步到当前进度播放音频，绝不从头错位
            float startOffset = (float)(Networking.GetServerTimeInSeconds() - serverStartTime);
            if (!_localGentle && audioSettings != null && audioSettings.cinematicSource != null && eclipseScoreClip != null)
            {
                if (startOffset < eclipseScoreClip.length - 0.5f)
                {
                    audioSettings.cinematicSource.Stop();
                    audioSettings.cinematicSource.clip = eclipseScoreClip;
                    audioSettings.cinematicSource.loop = false;
                    audioSettings.cinematicSource.time = Mathf.Clamp(startOffset, 0f, eclipseScoreClip.length - 0.1f);
                    audioSettings.ApplyAllVolumes();
                    audioSettings.cinematicSource.Play();
                }
            }
        }

        public void OnEraMidpointSwapped(int activeEra)
        {
            if (eclipseSparks != null && !_localGentle)
            {
                VRCPlayerApi local = Networking.LocalPlayer;
                Vector3 center = (local != null && local.IsValid()) ? local.GetPosition() : new Vector3(-2.36f, 0f, 10.26f);
                eclipseSparks.transform.position = center + Vector3.up * 1.1f;
                eclipseSparks.Emit(46);
            }
            if (envController != null) envController.RefreshAtmosphere();
        }

        public void OnEraTransitionCompleted(int activeEra)
        {
            _playing = false;
            ClearGlobals();
            if (eclipseSparks != null && eclipseSparks.isPlaying)
                eclipseSparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (envController != null) envController.RefreshAtmosphere();
        }

        void Update()
        {
            if (!_playing) return;

            float t = (float)(Networking.GetServerTimeInSeconds() - lastServerStartTime);
            if (t < 0f) t = 0f;
            if (t >= lastDuration)
            {
                OnEraTransitionCompleted(lastToEra);
                return;
            }

            float night = 0f, disk = 0f, wave = 0f;
            if (_localGentle)
            {
                // Gentle comfort mode: brief 1.35s soft dim centered right on the 12.15s era swap
                float localU = Mathf.InverseLerp(11.48f, 12.83f, t);
                if (localU > 0f && localU < 1f) night = 0.42f * Mathf.Sin(localU * Mathf.PI);
            }
            else
            {
                night = Smooth(t, 0.47f, 1.3f) * (1f - Smooth(t, COLLAPSE_TIME - 0.08f, COLLAPSE_TIME + 0.74f));
                disk = Smooth(t, 2.05f, 2.95f) * (1f - Smooth(t, 10.94f, COLLAPSE_TIME));
                float u = Mathf.Max(0f, t - 2.94f);
                disk *= 1f + 0.12f * Mathf.Sin(u * 4.6f) * Mathf.Exp(-u * 1.57f);
                wave = Smooth(t, 11.91f, PLANNED_CINEMATIC_DURATION) * 67f;
            }

            eclipseNight = night;
            eclipseDisk = disk;

            VRCPlayerApi local = Networking.LocalPlayer;
            VRCShader.SetGlobalVector(_idEvent, new Vector4(night, disk, t, _impactZ));
            VRCShader.SetGlobalVector(_idWave, new Vector4(_axis.x, _impactX, _axis.z, wave));

            if (mainDirectionalLight != null)
            {
                float baseIntensity = envController != null ? envController.GetBaseSunIntensity() : 1.35f;
                mainDirectionalLight.intensity = baseIntensity * (1f - 0.96f * night);
            }

            if (eclipseSparks != null)
            {
                if (night > 0.15f && !_localGentle)
                {
                    if (local != null && local.IsValid())
                    {
                        Vector3 pp = local.GetPosition();
                        eclipseSparks.transform.position = new Vector3(pp.x, 0.45f, Mathf.Clamp(pp.z, -38f, 38f));
                    }
                    if (!eclipseSparks.isPlaying) eclipseSparks.Play();
                }
                else if (eclipseSparks.isPlaying)
                {
                    eclipseSparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
        }
    }
}
