using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// WP-06UI 本地画质管理与 FPS/帧时间监控控制器（严格本地，绝不修改 VRChat 全局设置，绝不同步给他人）。
    /// 现阶段仅接入真实生效的场景级控制（主方向光软/硬/关阴影、本地大气雾效），
    /// 未来 WP-06O / WP-08 接入实例化、LOD、反射、水体与高级特效，不编造无效假档位。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class PerformanceController : UdonSharpBehaviour
    {
        public const int PRESET_CINEMATIC = 0;
        public const int PRESET_HIGH = 1;
        public const int PRESET_BALANCED = 2;
        public const int PRESET_PERFORMANCE = 3;
        public const int PRESET_CUSTOM = 4;

        [Header("Controlled Local Scene Targets")]
        public Light mainDirectionalLight;
        public PersonalMenuController personalMenu;

        [Header("Local Quality State")]
        public int qualityPresetIndex = PRESET_CINEMATIC;
        public bool shadowsEnabled = true;
        public bool fogEnabled = true;
        public bool showFpsHud = true;

        [Header("Smoothed Runtime Metrics (0.5s sample interval)")]
        public float currentFps = 0f;
        public float currentFrameTimeMs = 0f;

        private int _sampleFrames = 0;
        private float _sampleElapsed = 0f;
        private const float SAMPLE_INTERVAL = 0.5f;

        void Start()
        {
            ApplyQualitySettings();
        }

        void Update()
        {
            _sampleFrames++;
            _sampleElapsed += Time.unscaledDeltaTime;
            if (_sampleElapsed >= SAMPLE_INTERVAL)
            {
                float instantFps = _sampleFrames / Mathf.Max(0.0001f, _sampleElapsed);
                currentFps = currentFps <= 0.1f ? instantFps : Mathf.Lerp(currentFps, instantFps, 0.35f);
                currentFrameTimeMs = currentFps > 0.1f ? (1000f / currentFps) : 0f;
                _sampleFrames = 0;
                _sampleElapsed = 0f;

                if (personalMenu != null)
                {
                    personalMenu.RefreshFpsTelemetry();
                }
            }
        }

        public void SetPreset(int preset)
        {
            if (preset == PRESET_HIGH) preset = PRESET_CINEMATIC;
            if (preset < PRESET_CINEMATIC || preset > PRESET_CUSTOM) preset = PRESET_CINEMATIC;
            qualityPresetIndex = preset;

            if (preset == PRESET_CINEMATIC)
            {
                shadowsEnabled = true;
                fogEnabled = true;
            }
            else if (preset == PRESET_HIGH)
            {
                shadowsEnabled = true;
                fogEnabled = true;
            }
            else if (preset == PRESET_BALANCED)
            {
                shadowsEnabled = true;
                fogEnabled = true;
            }
            else if (preset == PRESET_PERFORMANCE)
            {
                shadowsEnabled = false;
                fogEnabled = false;
            }
            ApplyQualitySettings();
        }

        public void SetCustomShadows(bool enabled)
        {
            shadowsEnabled = enabled;
            qualityPresetIndex = PRESET_CUSTOM;
            ApplyQualitySettings();
        }

        public void SetCustomFog(bool enabled)
        {
            fogEnabled = enabled;
            qualityPresetIndex = PRESET_CUSTOM;
            ApplyQualitySettings();
        }

        public void ApplyQualitySettings()
        {
            if (mainDirectionalLight != null)
            {
                if (!shadowsEnabled)
                {
                    mainDirectionalLight.shadows = LightShadows.None;
                }
                else if (qualityPresetIndex == PRESET_BALANCED)
                {
                    mainDirectionalLight.shadows = LightShadows.Hard;
                    mainDirectionalLight.shadowStrength = 0.65f;
                }
                else if (qualityPresetIndex == PRESET_CINEMATIC)
                {
                    mainDirectionalLight.shadows = LightShadows.Soft;
                    mainDirectionalLight.shadowStrength = 0.84f;
                }
                else
                {
                    mainDirectionalLight.shadows = LightShadows.Soft;
                    mainDirectionalLight.shadowStrength = 0.72f;
                }
            }

            RenderSettings.fog = fogEnabled;

            // V4.5 cinematic tier: shader-side water/caustic detail, sky lensing, sunbeam density and
            // restrained filmic halation. Only affects this local client; never synced to other players.
            float cine = (qualityPresetIndex == PRESET_CINEMATIC || qualityPresetIndex == PRESET_HIGH) ? 1f : 0f;
            VRCShader.SetGlobalVector(VRCShader.PropertyToID("_UdonTPCine"), new Vector4(cine, 0f, 0f, 0f));
        }

        /// <summary>
        /// 时代切换完成后由 TokyoEraController 回调，确保个人阴影/雾效设置持续生效。
        /// </summary>
        public void ReapplyLocalQualityAfterEraSwitch()
        {
            ApplyQualitySettings();
        }

        public string GetPresetNameLocalized(LocalizationManager loc)
        {
            if (loc == null) return "High";
            if (qualityPresetIndex == PRESET_CINEMATIC || qualityPresetIndex == PRESET_HIGH) return loc.Tr("电影级（全特效）", "シネマティック（全効果）", "Cinematic (Full Effects)");
            if (qualityPresetIndex == PRESET_BALANCED) return loc.Tr("均衡 (硬阴影)", "バランス (ハード影)", "Balanced (Hard Shadow)");
            if (qualityPresetIndex == PRESET_PERFORMANCE) return loc.Tr("性能 (无阴影/无雾)", "パフォーマンス (軽量)", "Performance (No Shadow/Fog)");
            return loc.Tr("自定义", "カスタム", "Custom");
        }
    }
}
