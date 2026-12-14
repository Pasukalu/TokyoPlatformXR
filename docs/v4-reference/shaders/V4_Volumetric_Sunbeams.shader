// =============================================================================
// V4_Volumetric_Sunbeams.shader — Tokyo Platform XR (V4 Reference Candidate)
// Status: 候选参考代码 / 尚未在目标工程编译验证
// Target: Unity Built-in Forward (Linear), PICO Unity 6 & VRChat PC/PCVR (SPI Stereo-Safe)
//
// Design:
// - VR-safe, zero-raymarch analytical canopy light shaft mesh (<0.2 ms on PICO mobile GPU).
// - Zero forced _CameraDepthTexture prepass by default (optional keyword V4_SOFT_DEPTH).
// - Combines Fresnel silhouette softening, near-player fade (no VR clipping pop),
//   Henyey-Greenstein Mie forward scattering, and drifting 3D world-space dust wisps.
// - Supports both PICO (_TPSun/_TPEvent) and VRChat (_UdonTPSun/_UdonTPEvent) via VRC_UDON.
// =============================================================================

Shader "TokyoPlatformXR/V4/VolumetricSunbeams"
{
    Properties
    {
        [HDR] _BeamColor2026 ("2026 Dusk Beam Color", Color) = (1.0, 0.56, 0.20, 0.13)
        [HDR] _BeamColor2126 ("2126 Noon Beam Color", Color) = (0.94, 0.98, 0.89, 0.10)
        _EraBlend ("Era Blend (0=2026, 1=2126)", Range(0, 1)) = 0.0
        _Intensity ("Overall Intensity", Range(0, 3)) = 1.0
        _SunDirFallback ("Fallback Sun Direction", Vector) = (0.55, 0.245, -0.80, 0.0)
        _EdgePower ("Silhouette Softness (Fresnel Power)", Range(0.5, 5.0)) = 1.85
        _NearFadeStart ("Near Player Fade Start (m)", Float) = 0.75
        _NearFadeEnd ("Near Player Fade End (m)", Float) = 2.80
        _FarFadeStart ("Far Fade Start (m)", Float) = 32.0
        _FarFadeEnd ("Far Fade End (m)", Float) = 58.0
        _MieG ("Mie Forward Anisotropy (g)", Range(0.0, 0.85)) = 0.65
        _DustScale ("Drifting Dust Noise Scale", Float) = 0.42
        _DustStrength ("Drifting Dust Contrast", Range(0, 1)) = 0.35
        [Toggle(V4_SOFT_DEPTH)] _UseSoftDepth ("Soft Depth Fade (PC Only)", Float) = 0
        _DepthSoftness ("Depth Softness (m)", Range(0.1, 3.0)) = 0.85
        [Toggle(VRC_UDON)] _UseVrcUdonGlobals ("Use VRChat _Udon Globals", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent+50"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "DisableBatching" = "False"
        }

        Pass
        {
            Name "FORWARD_SUNBEAM"
            Blend SrcAlpha One // Additive atmospheric scattering (energy-conserving, no sorting halo)
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ V4_SOFT_DEPTH
            #pragma shader_feature_local _ VRC_UDON

            #include "UnityCG.cginc"

            float4 _BeamColor2026;
            float4 _BeamColor2126;
            float  _EraBlend;
            float  _Intensity;
            float4 _SunDirFallback;
            float  _EdgePower;
            float  _NearFadeStart;
            float  _NearFadeEnd;
            float  _FarFadeStart;
            float  _FarFadeEnd;
            float  _MieG;
            float  _DustScale;
            float  _DustStrength;
            float  _DepthSoftness;

            // Optional shared globals driven by station era/transit controllers
            #ifdef VRC_UDON
                float4 _UdonTPSun;   // xyz = sunDir, w = eclipseDarken (0..1)
                float4 _UdonTPEvent; // x = transitSec, y = night (0..1), z = singularitySize, w = impactZ
            #else
                float4 _TPSun;
                float4 _TPEvent;
            #endif

            #ifdef V4_SOFT_DEPTH
                UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            #endif

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv     : TEXCOORD0; // uv.y: 0 = canopy top entry, 1 = ground floor fadeout
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos      : SV_POSITION;
                float2 uv       : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float3 worldN   : TEXCOORD2;
                #ifdef V4_SOFT_DEPTH
                    float4 screenPos : TEXCOORD3;
                #endif
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Fast procedural 3D hash-value noise for slow-drifting dust wisps (zero texture cost)
            float V4_Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float V4_Noise3D(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);

                float n000 = V4_Hash31(i + float3(0,0,0));
                float n100 = V4_Hash31(i + float3(1,0,0));
                float n010 = V4_Hash31(i + float3(0,1,0));
                float n110 = V4_Hash31(i + float3(1,1,0));
                float n001 = V4_Hash31(i + float3(0,0,1));
                float n101 = V4_Hash31(i + float3(1,0,1));
                float n011 = V4_Hash31(i + float3(0,1,1));
                float n111 = V4_Hash31(i + float3(1,1,1));

                float nx00 = lerp(n000, n100, f.x);
                float nx10 = lerp(n010, n110, f.x);
                float nx01 = lerp(n001, n101, f.x);
                float nx11 = lerp(n011, n111, f.x);
                float nxy0 = lerp(nx00, nx10, f.y);
                float nxy1 = lerp(nx01, nx11, f.y);
                return lerp(nxy0, nxy1, f.z);
            }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldN = UnityObjectToWorldNormal(v.normal);
                #ifdef V4_SOFT_DEPTH
                    o.screenPos = ComputeScreenPos(o.pos);
                    COMPUTE_EYEDEPTH(o.screenPos.z);
                #endif
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float3 camVec = _WorldSpaceCameraPos - i.worldPos;
                float viewDist = length(camVec);
                float3 viewDir = camVec / max(viewDist, 1e-4);

                // Resolve global sun & eclipse dimming cleanly across PICO / VRChat
                #ifdef VRC_UDON
                    float3 gSun = _UdonTPSun.xyz;
                    float eclipseNight = saturate(_UdonTPEvent.y);
                #else
                    float3 gSun = _TPSun.xyz;
                    float eclipseNight = saturate(_TPEvent.y);
                #endif
                float3 sunDir = (dot(gSun, gSun) > 0.01) ? normalize(gSun) : normalize(_SunDirFallback.xyz);

                // 1) Silhouette & beam-axis fades (UV.y = 0 at roof slit, 1 at floor)
                float3 N = normalize(i.worldN);
                float edgeFade = pow(saturate(abs(dot(N, viewDir))), _EdgePower);
                float longitudinalFade = smoothstep(0.0, 0.14, i.uv.y) * (1.0 - smoothstep(0.55, 1.0, i.uv.y));
                float lateralFade = sin(saturate(i.uv.x) * 3.14159265);
                lateralFade = lateralFade * lateralFade;

                // 2) Distance safety fades (prevents VR face-clipping pop when walking through beams)
                float nearFade = smoothstep(_NearFadeStart, _NearFadeEnd, viewDist);
                float farFade  = 1.0 - smoothstep(_FarFadeStart, _FarFadeEnd, viewDist);

                // 3) Mie forward-scattering phase (brighter looking toward sun, gentle looking away)
                float cosTheta = dot(-viewDir, sunDir);
                float g = _MieG;
                float g2 = g * g;
                float hg = (1.0 - g2) / max(4.0 * 3.14159265 * pow(max(0.05, 1.0 + g2 - 2.0 * g * cosTheta), 1.5), 1e-3);
                float mieBoost = saturate(0.28 + hg * 0.55);

                // 4) Drifting atmospheric dust wisps (world-space 2-octave)
                float t = _Time.y * 0.12;
                float3 np = i.worldPos * _DustScale + float3(t * 0.4, -t * 0.25, t * 0.65);
                float wisp = 0.65 * V4_Noise3D(np) + 0.35 * V4_Noise3D(np * 2.13 + 7.3);
                float dustMod = lerp(1.0, 0.45 + 1.10 * wisp, _DustStrength);

                // 5) Optional PC soft depth fade against floor/pillars
                float depthFade = 1.0;
                #ifdef V4_SOFT_DEPTH
                    float sceneZ = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.screenPos)));
                    depthFade = saturate((sceneZ - i.screenPos.z) / max(_DepthSoftness, 0.05));
                #endif

                float4 beamCol = lerp(_BeamColor2026, _BeamColor2126, saturate(_EraBlend));
                float alpha = beamCol.a * _Intensity * edgeFade * longitudinalFade * lateralFade
                            * nearFade * farFade * mieBoost * dustMod * depthFade
                            * (1.0 - eclipseNight);

                return half4(beamCol.rgb, saturate(alpha));
            }
            ENDCG
        }
    }
    FallBack Off
}
