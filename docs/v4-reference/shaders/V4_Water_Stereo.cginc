// =============================================================================
// V4_Water_Stereo.cginc — Tokyo Platform XR (V4 Reference Candidate)
// Status: 候选参考代码 / 尚未在目标工程编译验证
// Target: Unity Built-in Forward (Linear), PICO Unity 6 (Box-Cubemap) & VRChat PC/PCVR (Planar/SPI)
//
// Features:
// 1. VR Stereo-Safe Planar Reflection via VRC_MirrorReflection (_ReflectionTex0/_ReflectionTex1)
// 2. Parallax Box-Projected Reflection Probe fallback (zero extra camera pass on PICO)
// 3. Analytic Canopy Fluorescent Tube Strip Reflection (iconic cold-cyan station gleam)
// 4. Dual-Layer Waves + Canopy Drip Rings + 6 World-Space Footstep Splash Rings
// 5. Beer-Lambert Spectral Absorption (0.66, 0.28, 0.19) + Shadow-Masked Caustics + Dual-Lobe Sun
//
// VRChat Integration Notes:
// - Attach VRC_MirrorReflection to water mesh placed on Default layer (NEVER Unity 'Water' layer).
// - Declare [HideInInspector] _ReflectionTex0 ("", 2D) and _ReflectionTex1 ("", 2D) in Properties.
// - Define V4_USE_PLANAR_MIRROR when planar reflection is enabled; omit for mobile/performance tier.
// =============================================================================

#ifndef V4_WATER_STEREO_CGINC
#define V4_WATER_STEREO_CGINC

#include "UnityCG.cginc"

// -----------------------------------------------------------------------------
// 1. Parallax Box-Projected Cubemap Direction (for PICO & VRChat Performance tier)
// Station canopy cavity approx: boxMin = (-12.5, -1.4, -56), boxMax = (12.5, 4.2, 56)
// -----------------------------------------------------------------------------
float3 V4_BoxProjectedCubemapDir(float3 worldPos, float3 reflDir, float3 probePos, float3 boxMin, float3 boxMax)
{
    float3 nrdir = normalize(reflDir);
    float3 invDir = 1.0 / (abs(nrdir) < 1e-4 ? float3(1e-4, 1e-4, 1e-4) : nrdir);
    float3 rbmax = (boxMax - worldPos) * invDir;
    float3 rbmin = (boxMin - worldPos) * invDir;
    float3 rbminmax = (nrdir > 0.0) ? rbmax : rbmin;
    float fa = min(min(rbminmax.x, rbminmax.y), rbminmax.z);
    float3 hitPos = worldPos + nrdir * fa;
    return hitPos - probePos;
}

// -----------------------------------------------------------------------------
// 2. Stereo-Safe Planar Reflection Lookup (VRC_MirrorReflection compatible)
// Uses unity_StereoEyeIndex to select left (_ReflectionTex0) vs right (_ReflectionTex1) eye.
// Distance-attenuated slope distortion prevents far-edge reflection tearing (upstream reflectionBounds.ts).
// -----------------------------------------------------------------------------
#ifdef V4_USE_PLANAR_MIRROR
sampler2D _ReflectionTex0;
sampler2D _ReflectionTex1;

float3 V4_SamplePlanarReflectionStereo(float4 screenPosNonStereo, float2 slopeXZ, float viewDist, float distortScale)
{
    float distAtten = 1.0 - 0.83 * smoothstep(6.0, 25.0, viewDist);
    float2 uv = screenPosNonStereo.xy / max(screenPosNonStereo.w, 1e-4);
    uv += slopeXZ * (distortScale * distAtten);
    uv = clamp(uv, 0.002, 0.998);

    float4 refl;
#if defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED)
    refl = (unity_StereoEyeIndex == 0) ? tex2D(_ReflectionTex0, uv) : tex2D(_ReflectionTex1, uv);
#else
    refl = tex2D(_ReflectionTex0, uv);
#endif
    return refl.rgb;
}
#endif

// -----------------------------------------------------------------------------
// 3. Analytic Canopy Fluorescent Tube Reflection (Zero-RT station atmosphere on PICO & VRC)
// Matches upstream canopy.ts twin lamp rows at x = +/-2.97m, y = 3.198m, 4m pitch (2.73m fixtures)
// -----------------------------------------------------------------------------
float3 V4_AnalyticCanopyLampReflection(float3 worldPos, float3 reflDir, float lampIntensity, float3 lampColor)
{
    if (lampIntensity <= 0.001 || reflDir.y <= 0.02) return 0.0;

    const float lampY = 3.198;
    float t = (lampY - worldPos.y) / reflDir.y;
    if (t <= 0.0 || t > 60.0) return 0.0;

    float3 hit = worldPos + reflDir * t;
    // Clamp within station canopy Z span [-50, +50]
    float inCanopy = step(abs(hit.z), 50.0);

    // Distance to nearest of the two longitudinal lamp rails at x = +/-2.97
    float dx = abs(abs(hit.x) - 2.97);
    // Repeating 4m fixtures (lit tube half-length ~1.28m)
    float localZ = abs(frac((hit.z + 2.0) * 0.25) * 4.0 - 2.0);
    float dz = max(0.0, localZ - 1.28);

    float dist2 = dx * dx + dz * dz;
    // Broad soft water-ripple bloom + tight tube core
    float core = exp(-dist2 * 38.0);
    float halo = exp(-dist2 * 4.5) * 0.18;
    float distFade = 1.0 - smoothstep(18.0, 52.0, t);

    return lampColor * (core + halo) * lampIntensity * inCanopy * distFade;
}

// -----------------------------------------------------------------------------
// 4. Ripple Slope Field + Canopy Drips + 6 World-Space Footstep Splash Rings
// Matches upstream ripples.ts:58-84. Pack wave slopes in RG, prebaked caustics in B.
// -----------------------------------------------------------------------------
float2 V4_WaveRing(float2 d, float age, float speed)
{
    float r = length(d);
    float u = r - age * speed;
    float band = exp(-abs(u) * 11.0) + 0.44 * exp(-abs(u + 0.19) * 6.0);
    float f = cos(u * 59.0) * band * smoothstep(0.0, 0.09, age) * (1.0 - smoothstep(0.17, 1.68, age));
    return f * d / max(r, 0.014);
}

float V4_Hash21(float2 p)
{
    return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453123);
}

float2 V4_WaterSlope(
    sampler2D waveTex,
    float2 worldXZ,
    float timeSec,
    bool isFloodedTrack,
    float rainStrength,
    float4 footRings[6]) // xyz = (footX, footZ, startTime), w = strength
{
    float wind = isFloodedTrack ? 1.0 : 0.33;
    float2 drift = float2(0.028, -0.052) * timeSec;

    float2 a = tex2D(waveTex, worldXZ * float2(0.33, 0.51) + drift).rg - 0.5;
    float2 b = tex2D(waveTex, worldXZ.yx * float2(0.61, 0.38) - drift * 0.77).gr - 0.5;
    float2 c = tex2D(waveTex, worldXZ * float2(1.64, 2.10) + drift * 1.62).rg - 0.5;
    float2 slope = wind * (0.047 * a + 0.031 * b + 0.015 * c);

    // Periodic canopy drips (accelerated in rain)
    float cellScale = lerp(0.48, 1.35, saturate(rainStrength));
    float period    = lerp(4.8,  1.25, saturate(rainStrength));
    float2 cell = floor(worldXZ * cellScale);
    float seed = V4_Hash21(cell);
    float age = fmod(timeSec + seed * 24.0, period);
    float2 origin = (cell + 0.3 + 0.4 * float2(seed, V4_Hash21(cell + 16.0))) / cellScale;
    slope += lerp(0.023, 0.062, saturate(rainStrength)) * V4_WaveRing(worldXZ - origin, age, 0.47);

    // Footstep ripples only disturb shallow platform puddles
    if (!isFloodedTrack)
    {
        [unroll]
        for (int i = 0; i < 6; i++)
        {
            float dt = timeSec - footRings[i].z;
            if (dt > 0.0 && dt < 1.68 && footRings[i].w > 0.001)
            {
                slope += (0.13 * footRings[i].w) * V4_WaveRing(worldXZ - footRings[i].xy, dt, 0.90);
            }
        }
    }
    return slope;
}

// -----------------------------------------------------------------------------
// 5. Dual-Sample Caustics (upstream ripples.ts:86-92)
// -----------------------------------------------------------------------------
float V4_WaterCaustic(sampler2D waveTex, float2 worldXZ, float timeSec)
{
    float2 drift = float2(0.019, -0.031) * timeSec;
    float2 uv = worldXZ * 0.446;
    float a = tex2D(waveTex, uv + drift).b;
    float b = tex2D(waveTex, uv.yx * 1.38 - drift * 0.81).b;
    return 1.8 * a * b + 0.54 * (a + b);
}

// -----------------------------------------------------------------------------
// 6. Full Physical Water Shading (Deep Flooded Track vs Shallow Platform Puddle)
// Matches upstream water.ts:149-184 Beer-Lambert, Fresnel, Dual-Lobe Specular
// -----------------------------------------------------------------------------
float3 V4_ShadeWaterSurface(
    float3 worldPos,
    float3 viewDir,         // pointing from surface to camera (normalized)
    float3 sunDir,          // pointing from surface to sun (normalized)
    float3 sunColorLinear,
    float  sunShadow,       // 0 = shadowed, 1 = sunlit
    float2 slopeXZ,
    float3 envReflection,   // from Planar Mirror (VRC) or Box-Cubemap (PICO)
    float3 bedAlbedoLit,    // underwater ballast/slab lit albedo
    float  waterDepthMeters,
    float  causticVal,
    bool   isFloodedTrack)
{
    float3 N = normalize(float3(-slopeXZ.x, 1.0, -slopeXZ.y));
    float NoV = max(dot(N, viewDir), 0.02);
    float fresnel = 0.024 + 0.957 * pow(1.0 - NoV, 4.7);

    // Dual-lobe solar sparkle (sharp glint + broad shimmer)
    float3 H = normalize(sunDir + viewDir);
    float NoH = saturate(dot(N, H));
    float specGlint = 17.0 * pow(NoH, 1860.0) + 0.67 * pow(NoH, 140.0);
    float3 sunSpec = sunColorLinear * (specGlint * sunShadow);

    if (isFloodedTrack)
    {
        // Deep flooded track bed (y = -0.50m): Beer-Lambert spectral extinction + caustics
        const float3 extinction = float3(0.66, 0.28, 0.19);
        float3 refracted = refract(-viewDir, N, 0.751);
        float opticalPath = max(waterDepthMeters, 0.05) / max(-refracted.y, 0.30);
        float3 transmittance = exp(-extinction * opticalPath);

        float shimmer = causticVal * sunShadow * 0.55;
        float3 bed = bedAlbedoLit * (0.93 + shimmer);
        float3 scatterTint = lerp(float3(0.009, 0.153, 0.205), float3(0.016, 0.470, 0.540), sunShadow);
        float3 underWater = lerp(scatterTint, bed, transmittance);

        return lerp(underWater, envReflection, saturate(fresnel)) + sunSpec;
    }
    else
    {
        // Shallow platform runoff puddle (y = +0.008m): cool darkened wet slab + crisp reflection
        float3 wetSlab = bedAlbedoLit * float3(0.53, 0.59, 0.61);
        float reflWeight = min(0.96, 0.25 + 0.95 * fresnel);
        return lerp(wetSlab, envReflection, reflWeight) + sunSpec * 0.65;
    }
}

#endif // V4_WATER_STEREO_CGINC
