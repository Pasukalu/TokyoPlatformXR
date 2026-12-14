// =============================================================================
// V4_ToneMap_AgX.cginc — Tokyo Platform XR (V4 Reference Candidate)
// Status: 候选参考代码 / 尚未在目标工程编译验证
// Target: Unity Built-in Forward (Linear), PICO Unity 6 (Vulkan/GLES3) & VRChat PC/PCVR (D3D11)
//
// References & Licenses:
// - Minimal AgX Polynomial & Rec.2020 Inset/Outset: Troy Sobotka / Benjamin Wrensch (MIT)
//   & Three.js r187 tonemapping_pars_fragment.glsl.js (MIT) / Google Filament (Apache-2.0)
// - Khronos PBR Neutral: KhronosGroup/ToneMapping (Apache-2.0)
// - Soft-Shoulder Filmic Curve: norio/tokyo-platform src/optics.ts (MIT)
// =============================================================================

#ifndef V4_TONEMAP_AGX_CGINC
#define V4_TONEMAP_AGX_CGINC

// Interleaved Gradient Noise (Jimenez 2014) — removes 8-bit sRGB banding on mobile allowHDR=false
float V4_InterleavedGradientNoise(float2 pixelPos)
{
    float3 magic = float3(0.06711056, 0.00583715, 52.9829189);
    return frac(magic.z * frac(dot(pixelPos, magic.xy)));
}

// -----------------------------------------------------------------------------
// 1. Minimal Analytical AgX (LUT-free, HLSL row-major transposed & row-sum verified = 1.0)
// Input/Output: Linear Rec.709 / Linear sRGB
// -----------------------------------------------------------------------------
float3 V4_AgXContrastApprox(float3 x)
{
    float3 x2 = x * x;
    float3 x4 = x2 * x2;
    return + 15.5    * x4 * x2
           - 40.14   * x4 * x
           + 31.96   * x4
           - 6.868   * x2 * x
           + 0.4298  * x2
           + 0.1191  * x
           - 0.00232;
}

// AgX optional ASC CDL look applied in log/display-encoded AgX space before Outset
// lookMode: 0 = Default, 1 = Punchy, 2 = Tokyo Dusk (subtle cinematic contrast)
float3 V4_AgXLook(float3 val, int lookMode)
{
    if (lookMode == 0) return val;

    const float3 lw = float3(0.2126, 0.7152, 0.0722);
    float luma = dot(val, lw);

    float3 offset = float3(0.0, 0.0, 0.0);
    float3 slope  = float3(1.0, 1.0, 1.0);
    float3 power  = float3(1.0, 1.0, 1.0);
    float  sat    = 1.0;

    if (lookMode == 1)
    {
        // Standard AgX Punchy
        power = float3(1.35, 1.35, 1.35);
        sat   = 1.40;
    }
    else if (lookMode == 2)
    {
        // Tokyo Platform restrained film look (2026 dusk / 2126 clear noon friendly)
        slope = float3(1.00, 0.99, 0.97);
        power = float3(1.12, 1.12, 1.14);
        sat   = 1.06;
    }

    val = pow(max(val * slope + offset, 1e-6), power);
    return luma + sat * (val - luma);
}

float3 V4_ToneMap_AgX(float3 colorLinear, int lookMode)
{
    // Row-major HLSL matrices (transposed from GLSL column-major so mul(M, v) matches GLSL M * v)
    static const float3x3 LINEAR_SRGB_TO_REC2020 = float3x3(
        0.6274, 0.3293, 0.0433,
        0.0691, 0.9195, 0.0113,
        0.0164, 0.0880, 0.8956
    );
    static const float3x3 AGX_INSET_MAT = float3x3(
        0.8566271533, 0.0951212405, 0.0482516061,
        0.1373189729, 0.7612419906, 0.1014390365,
        0.1118982130, 0.0767994186, 0.8113023684
    );
    static const float3x3 AGX_OUTSET_MAT = float3x3(
         1.1271005818, -0.1106066431, -0.0164939387,
        -0.1413297635,  1.1578237022, -0.0164939387,
        -0.1413297635, -0.1106066431,  1.2519364066
    );
    static const float3x3 LINEAR_REC2020_TO_SRGB = float3x3(
         1.6605, -0.5876, -0.0728,
        -0.1246,  1.1329, -0.0083,
        -0.0182, -0.1006,  1.1187
    );

    const float AGX_MIN_EV = -12.47393; // log2(2^-10 * 0.18)
    const float AGX_MAX_EV =   4.026069; // log2(2^+6.5 * 0.18)

    float3 c = max(colorLinear, 0.0);
    c = mul(LINEAR_SRGB_TO_REC2020, c);
    c = mul(AGX_INSET_MAT, c);

    // Log2 encoding
    c = max(c, 1e-10);
    c = log2(c);
    c = saturate((c - AGX_MIN_EV) / (AGX_MAX_EV - AGX_MIN_EV));

    // Sigmoid contrast & optional look
    c = V4_AgXContrastApprox(c);
    c = V4_AgXLook(c, lookMode);

    c = mul(AGX_OUTSET_MAT, c);

    // Convert AgX display-encoded (~2.2) back to Linear sRGB for Unity Linear framebuffer
    c = pow(max(c, 0.0), 2.2);
    c = mul(LINEAR_REC2020_TO_SRGB, c);
    return saturate(c);
}

// -----------------------------------------------------------------------------
// 2. Khronos PBR Neutral (Apache-2.0) — ultra-fast color-faithful tone mapper
// -----------------------------------------------------------------------------
float3 V4_ToneMap_PBRNeutral(float3 colorLinear)
{
    const float startCompression = 0.8 - 0.04;
    const float desaturation = 0.15;

    float3 c = max(colorLinear, 0.0);
    float x = min(c.r, min(c.g, c.b));
    float offset = (x < 0.08) ? (x - 6.25 * x * x) : 0.04;
    c -= offset;

    float peak = max(c.r, max(c.g, c.b));
    if (peak < startCompression) return c;

    const float d = 1.0 - startCompression;
    float newPeak = 1.0 - (d * d) / (peak + d - startCompression);
    c *= newPeak / peak;

    float g = 1.0 - 1.0 / (desaturation * (peak - newPeak) + 1.0);
    return lerp(c, newPeak.xxx, g);
}

// -----------------------------------------------------------------------------
// 3. Norio Soft-Shoulder Filmic Curve (from upstream tokyo-platform src/optics.ts)
// Input/Output: Linear sRGB (converted to linear so Unity sRGB hardware write matches WebGL)
// -----------------------------------------------------------------------------
float3 V4_ToneMap_NorioShoulder(float3 colorLinear)
{
    float3 x = max(colorLinear - 0.004, 0.0);
    float y = dot(x, float3(0.24, 0.68, 0.08));
    // Gentle highlight desaturation prior to shoulder compression
    x = lerp(x, y.xxx, 0.09 * smoothstep(1.0, 4.0, y));
    float3 srgbApprox = (x * (2.46 * x + 0.04)) / (x * (2.43 * x + 0.76) + 0.147);
    // Norio's curve outputs display-like gamma; convert back to Linear for Unity Linear RT
    return pow(saturate(srgbApprox), 2.2);
}

// -----------------------------------------------------------------------------
// 4. Unified Film Output Wrapper (Shader-Side for PICO allowHDR=false; pass-through for VRChat HDR)
// Define V4_SHADER_TONEMAP on PICO / non-HDR passes; omit when Camera HDR + PPv2 handles grading.
// toneMode: 0 = AgX Default, 1 = AgX TokyoDusk, 2 = PBR Neutral, 3 = Norio Soft-Shoulder
// -----------------------------------------------------------------------------
float3 V4_ApplyFilmOutput(
    float3 linearHDR,
    float exposure,
    float saturation,
    float3 shadowLiftLinear,
    float2 screenPixelPos,
    int toneMode)
{
#ifdef V4_SHADER_TONEMAP
    float3 c = max(linearHDR, 0.0) * exposure;

    if (toneMode == 0)      c = V4_ToneMap_AgX(c, 0);
    else if (toneMode == 1) c = V4_ToneMap_AgX(c, 2);
    else if (toneMode == 2) c = V4_ToneMap_PBRNeutral(c);
    else                    c = V4_ToneMap_NorioShoulder(c);

    // Subtle filmic saturation restraint & lifted cool shadow floor
    float luma = dot(c, float3(0.2126, 0.7152, 0.0722));
    c = lerp(luma.xxx, c, saturation);
    c = max(c, 0.0) + shadowLiftLinear * (1.0 - saturate(luma * 2.5));

    // Sub-LSB triangular dithering to eliminate dark sky / ceiling banding in 8-bit sRGB RT
    float dither = (V4_InterleavedGradientNoise(screenPixelPos) - 0.5) * (1.0 / 255.0);
    return saturate(c + dither);
#else
    // Pass true linear HDR radiance to Unity Camera HDR + Post-Processing Stack v2
    return max(linearHDR, 0.0);
#endif
}

#endif // V4_TONEMAP_AGX_CGINC
