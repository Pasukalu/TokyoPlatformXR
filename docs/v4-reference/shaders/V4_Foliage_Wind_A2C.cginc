// =============================================================================
// V4_Foliage_Wind_A2C.cginc — Tokyo Platform XR (V4 Reference Candidate)
// Status: 候选参考代码 / 尚未在目标工程编译验证
// Target: Unity Built-in Forward (Linear), PICO Unity 6 & VRChat PC/PCVR (SPI, MSAA)
//
// References:
// - Thin-sheet Beer-Lambert SSS, Henyey-Greenstein phase (g=0.52), sunward shadow offset:
//   norio/tokyo-platform src/foliage.ts & src/patina.ts (MIT)
// - Derivative-scaled MSAA Alpha-to-Coverage: Ben Golus (bgolus) Anti-aliased Alpha Test
//
// Pass Requirements for ForwardBase Foliage Shader:
//   Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
//   Cull Off
//   AlphaToMask On
//   ZWrite On
// (In ShadowCaster pass, omit AlphaToMask and use standard clip(alpha - _Cutoff).)
// =============================================================================

#ifndef V4_FOLIAGE_WIND_A2C_CGINC
#define V4_FOLIAGE_WIND_A2C_CGINC

#ifndef V4_INV_PI
#define V4_INV_PI 0.31830988618
#endif

// -----------------------------------------------------------------------------
// 1. Two-Tier Station Gust Wind Field (Macro gust wave + leaf micro-flutter)
// stemWeight: 0 at root/branch anchor, 1 at leaf tip (typically uv.y or vertex color R)
// windStrength: 1.0 calm 2126 summer, 2.2+ stormy rain gust
// -----------------------------------------------------------------------------
float3 V4_FoliageWindOffset(float3 worldPos, float stemWeight, float timeSec, float windStrength)
{
    float s = saturate(stemWeight);
    float bend = s * s; // quadratic bending keeps stem roots rigidly anchored

    // Macro gust traveling down the 108m platform Z-axis
    float gustPhase = worldPos.z * 0.21 + worldPos.x * 0.35 - timeSec * 1.48;
    float gust = 0.65 + 0.35 * sin(gustPhase);

    // High-frequency localized leaf flutter (matches upstream patina.ts:156-163)
    float wave   = sin(worldPos.x * 2.48 + worldPos.z * 1.76 + timeSec * 2.30);
    float ripple = sin(worldPos.z * 4.61 - timeSec * 4.10);

    float3 disp;
    disp.x = bend * (wave * 0.018 + ripple * 0.009) * gust * windStrength;
    disp.y = bend * (wave * 0.006) * windStrength;
    disp.z = bend * (0.015 * cos(worldPos.x + worldPos.z + timeSec * 2.0) + 0.012 * gust) * windStrength;
    return disp;
}

// Underwater river-grass current sway (upstream rivergrass.ts:7-12)
float3 V4_RiverGrassSway(float3 worldPos, float tipWeight, float timeSec)
{
    float t = tipWeight * tipWeight;
    float phase = worldPos.z * 2.1 + timeSec * 1.66 + worldPos.x * 0.71;
    return float3(0.032 * t * sin(phase), 0.0, 0.046 * t * cos(phase * 0.75));
}

// -----------------------------------------------------------------------------
// 2. Sunward Shadow-Bias Position for Two-Sided Leaves (upstream foliage.ts:28-33)
// Normal-offset biasing pushes back-lit double-sided leaves into their own shadow.
// Call this in vertex stage before computing shadow coordinates!
// -----------------------------------------------------------------------------
float3 V4_FoliageSunwardShadowPos(float3 worldPos, float3 sunDirNormalized)
{
    return worldPos + sunDirNormalized * 0.019;
}

// -----------------------------------------------------------------------------
// 3. Ben Golus MSAA Alpha-to-Coverage with Mip Coverage Preservation
// Prevents VR shimmer & distant crown thinning under 2x/4x MSAA.
// -----------------------------------------------------------------------------
float V4_ComputeAlphaToCoverage(float rawAlpha, float cutoff, float2 uv, float4 texelSize)
{
    // Estimate mip level to gently boost distant alpha so canopies stay lush
    float2 dx = ddx(uv * texelSize.zw);
    float2 dy = ddy(uv * texelSize.zw);
    float deltaMaxSqr = max(dot(dx, dx), dot(dy, dy));
    float mipLevel = max(0.0, 0.5 * log2(max(deltaMaxSqr, 1e-6)));

    float boostedAlpha = rawAlpha * (1.0 + mipLevel * 0.22);
    float deriv = max(fwidth(boostedAlpha), 0.0001);
    return saturate((boostedAlpha - cutoff) / deriv + 0.5);
}

// -----------------------------------------------------------------------------
// 4. Thin-Sheet Dual-Lobe Subsurface Translucency (upstream foliage.ts:35-64)
// Evaluates both direct sunlight Henyey-Greenstein forward scattering (g=0.52)
// and back-hemisphere indirect bounce (so shaded vines under beams still glow softly).
// -----------------------------------------------------------------------------
float3 V4_FoliageTranslucency(
    float3 albedoLinear,
    float3 worldN,            // already flipped for backfaces (VFACE)
    float3 viewDir,           // surface -> camera (normalized)
    float3 sunDir,            // surface -> sun (normalized)
    float3 sunColorLinear,
    float  sunShadow,
    float3 backIndirectLight, // e.g., 3D light field sampled at -worldN, or ShadeSH9(-worldN)
    float  opticalThickness)  // 0.35 (thin leaf tip) .. 1.3 (thick stem/blade base)
{
    float3 pigment = saturate(albedoLinear);
    float3 scatter = lerp(pigment, sqrt(pigment), 0.54);

    // Chlorophyll optical depth: strongly absorbs blue (1.95), passes yellow-green (0.82, 0.73)
    float3 opticalDepth = float3(0.82, 0.73, 1.95) * max(opticalThickness, 0.1);
    float3 transmission = scatter * exp(-opticalDepth);

    // 1) Back-hemisphere indirect diffuse transmission (active even inside roof shadows)
    float3 indirectTrans = 0.46 * V4_INV_PI * backIndirectLight * transmission;

    // 2) Direct sunlight forward scattering via Henyey-Greenstein phase (g = 0.52)
    float back = -dot(worldN, sunDir);
    float wrap = max(0.0, (back + 0.24) / 1.24);
    float alignment = dot(-viewDir, sunDir); // +1 when looking directly toward sun through leaf

    const float g = 0.52;
    const float g2 = g * g;
    float phase = (1.0 - g2) * pow(max(0.01, 1.0 + g2 - 2.0 * g * alignment), -1.5);

    float obliquePath = 0.42 * (1.0 - abs(back));
    float3 filtered = transmission * exp(-opticalDepth * obliquePath);
    float3 directTrans = V4_INV_PI * (sunColorLinear * sunShadow) * filtered * wrap * (0.63 + 0.33 * phase);

    return indirectTrans + directTrans;
}

#endif // V4_FOLIAGE_WIND_A2C_CGINC
