// =============================================================================
// V4_Microsurface_PBR.cginc — Tokyo Platform XR (V4 Reference Candidate)
// Status: 候选参考代码 / 尚未在目标工程编译验证
// Target: Unity Built-in Forward (Linear), PICO Unity 6 & VRChat PC/PCVR (SPI)
//
// Features:
// 1. Geometric Specular Anti-Aliasing (Filament / Kaplanyan — kills VR micro-shimmer)
// 2. Lagarde Specular Occlusion (Filament computeSpecularAO — kills crevice light leak)
// 3. Multi-Scattering GGX Energy Compensation (analytic DFG approximation)
// 4. Anisotropic GGX BRDF (brushed stainless steel for E233 train & handrails)
// 5. Lagarde Porosity Rain Wetness Darkening (concrete/ballast vs metal/paint)
// 6. Norio Procedural fwidth-AA Platform Paving & Mikkelsen Surfgrad Bump Mapping
// 7. Norio Zero-Cost Analytic Moving Train AABB Shadow Raycast
// =============================================================================

#ifndef V4_MICROSURFACE_PBR_CGINC
#define V4_MICROSURFACE_PBR_CGINC

#ifndef V4_PI
#define V4_PI 3.14159265359
#endif

// -----------------------------------------------------------------------------
// 1. Geometric Specular AA (adapted from Google Filament, Apache-2.0)
// Stabilizes high-frequency tactile studs, rail clips, drainage grates, cables in VR.
// Recommended: varianceScale = 0.25, threshold = 0.18
// -----------------------------------------------------------------------------
float V4_GeometricSpecularAA(float3 worldN, float perceptualRoughness, float varianceScale, float threshold)
{
    float3 dndu = ddx(worldN);
    float3 dndv = ddy(worldN);
    float variance = varianceScale * (dot(dndu, dndu) + dot(dndv, dndv));
    float kernelRoughness2 = min(2.0 * variance, threshold);
    float roughness = perceptualRoughness * perceptualRoughness;
    float filteredRoughness2 = saturate(roughness * roughness + kernelRoughness2);
    return sqrt(sqrt(max(filteredRoughness2, 1e-4)));
}

// -----------------------------------------------------------------------------
// 2. Lagarde Specular Ambient Occlusion (Filament / Frostbite PBR)
// Prevents baked/vertex AO dark crevices from leaking bright sky/probe specular.
// -----------------------------------------------------------------------------
float V4_LagardeSpecularAO(float NoV, float ao, float roughness)
{
    return saturate(pow(max(NoV + ao, 1e-4), exp2(-16.0 * roughness - 1.0)) - 1.0 + ao);
}

// -----------------------------------------------------------------------------
// 3. Analytic Multi-Scattering GGX Energy Compensation (LUT-free approximation)
// Restores metallic brightness on rough stainless steel & anodized canopy iron.
// -----------------------------------------------------------------------------
float3 V4_MultiScatterEnergyComp(float3 F0, float NoV, float perceptualRoughness)
{
    // Compact analytical EnvBRDF directional albedo fit (Lazarov / Karis style)
    float r = saturate(perceptualRoughness);
    float4 c0 = float4(-1.0, -0.0275, -0.572, 0.022);
    float4 c1 = float4( 1.0,  0.0425,  1.04, -0.04);
    float4 rg = r * c0 + c1;
    float a004 = min(rg.x * rg.x, exp2(-9.28 * NoV)) * rg.x + rg.y;
    float2 dfg = float2(-1.04, 1.04) * a004 + rg.zw;
    float ess = max(dfg.x + dfg.y, 0.20);
    return 1.0 + F0 * (1.0 / ess - 1.0);
}

// -----------------------------------------------------------------------------
// 4. Anisotropic GGX Specular (adapted from Google Filament brdf.fs, Apache-2.0)
// Ideal for E233 brushed stainless steel car bodies (tangent along train Z axis).
// anisotropy in [-1, 1]: +0.65 stretches highlight vertically across horizontal brush lines.
// -----------------------------------------------------------------------------
float V4_D_GGX_Anisotropic(float NoH, float ToH, float BoH, float at, float ab)
{
    float a2 = at * ab;
    float3 v = float3(ab * ToH, at * BoH, a2 * NoH);
    float v2 = dot(v, v);
    float w2 = a2 / max(v2, 1e-6);
    return a2 * w2 * w2 * (1.0 / V4_PI);
}

float V4_V_SmithGGXCorrelated_Anisotropic(float at, float ab, float ToV, float BoV, float ToL, float BoL, float NoV, float NoL)
{
    float lambdaV = NoL * length(float3(at * ToV, ab * BoV, NoV));
    float lambdaL = NoV * length(float3(at * ToL, ab * BoL, NoL));
    return 0.5 / max(lambdaV + lambdaL, 1e-5);
}

float3 V4_EvalAnisotropicSpecular(
    float3 N, float3 T, float3 B, float3 V, float3 L,
    float3 F0, float perceptualRoughness, float anisotropy)
{
    float NoL = saturate(dot(N, L));
    float NoV = max(dot(N, V), 1e-4);
    if (NoL <= 0.0) return 0.0;

    float3 H = normalize(V + L);
    float NoH = saturate(dot(N, H));
    float VoH = saturate(dot(V, H));
    float ToH = dot(T, H);
    float BoH = dot(B, H);
    float ToV = dot(T, V);
    float BoV = dot(B, V);
    float ToL = dot(T, L);
    float BoL = dot(B, L);

    float alpha = max(perceptualRoughness * perceptualRoughness, 0.002);
    float at = max(alpha * (1.0 + anisotropy), 0.002);
    float ab = max(alpha * (1.0 - anisotropy), 0.002);

    float D = V4_D_GGX_Anisotropic(NoH, ToH, BoH, at, ab);
    float Vis = V4_V_SmithGGXCorrelated_Anisotropic(at, ab, ToV, BoV, ToL, BoL, NoV, NoL);
    float3 F = F0 + (1.0 - F0) * pow(1.0 - VoH, 5.0);
    float3 energyComp = V4_MultiScatterEnergyComp(F0, NoV, perceptualRoughness);

    return (D * Vis) * F * energyComp * NoL;
}

// -----------------------------------------------------------------------------
// 5. Lagarde Porosity Rain Wetness Darkening (Water Drop 3b)
// Porous surfaces (concrete, ballast, moss) darken & gain chroma when wet;
// non-porous surfaces (stainless steel, enamel signs) mostly get glossier.
// -----------------------------------------------------------------------------
void V4_ApplyPorosityWetness(
    inout float3 albedoLinear,
    inout float perceptualRoughness,
    float metallic,
    float wetness,
    float puddleDepthMask)
{
    float w = saturate(wetness);
    if (w <= 0.001) return;

    // Porosity correlates with base roughness on non-metals
    float porosity = saturate((perceptualRoughness - 0.20) / 0.60) * (1.0 - metallic);

    // Wet internal scattering darkens diffuse & gently deepens saturation
    float3 darkened = pow(max(albedoLinear, 1e-4), 1.32) * 0.52;
    albedoLinear = lerp(albedoLinear, darkened, w * porosity);

    // Roughness drops rapidly as water film fills micro-cavities; puddles go mirror-smooth
    float filmRoughness = lerp(perceptualRoughness, 0.14, w * (0.65 + 0.25 * porosity));
    perceptualRoughness = lerp(filmRoughness, 0.04, saturate(puddleDepthMask) * w);
}

// -----------------------------------------------------------------------------
// 6. Norio Derivative-Antialiased Platform Paving Bevels (from src/materials.ts:52-80)
// Standard platform tiles: tileSize = float2(0.295, 0.59)
// Edge coping stones:      tileSize = float2(0.32,  0.45)
// -----------------------------------------------------------------------------
void V4_ProceduralPaving(
    float2 worldXZ,
    float2 tileSize,
    out float groutMask,
    out float2 bevelSlopeXZ,
    out float tileToneVar)
{
    float2 tiles = worldXZ / tileSize;
    float2 cell = floor(tiles);
    float2 local = frac(tiles);

    // Per-tile subtle tonal variation (breaks sterile CGI uniformity)
    float h = frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453);
    tileToneVar = 0.96 + 0.08 * h;

    // fwidth anti-aliasing prevents distant moire shimmering in VR headsets
    float2 fw = max(fwidth(tiles), 1e-4);
    float2 dEdge = min(local, 1.0 - local);
    float2 grout2 = 1.0 - smoothstep(float2(0.012, 0.012), float2(0.012, 0.012) + fw * 1.5, dEdge);
    groutMask = max(grout2.x, grout2.y);

    // Chamfer slope pointing toward nearest tile seam (attenuated by distance via fw)
    float2 signEdge = step(0.5, local) * 2.0 - 1.0;
    float2 bevel2 = (1.0 - smoothstep(0.012, 0.055 + fw, dEdge)) * signEdge * saturate(1.0 - fw * 3.0);
    bevelSlopeXZ = bevel2 * 0.184;
}

// -----------------------------------------------------------------------------
// 7. Screen-Space Surface Gradient Bump Mapping (Mikkelsen / Norio src/patina.ts:149-153)
// Converts procedural relief scalar (moss thickness, cracks, paint peel) into world normal
// without requiring tangent attributes or extra normal textures.
// -----------------------------------------------------------------------------
float3 V4_SurfgradPerturbNormal(float3 worldPos, float3 worldN, float reliefMeters)
{
    float3 dPosX = ddx(worldPos);
    float3 dPosY = ddy(worldPos);
    float3 r1 = cross(dPosY, worldN);
    float3 r2 = cross(worldN, dPosX);
    float det = dot(dPosX, r1);
    float dHdx = ddx(reliefMeters);
    float dHdy = ddy(reliefMeters);
    float3 surfGrad = sign(det) * (dHdx * r1 + dHdy * r2);
    return normalize(abs(det) * worldN - surfGrad);
}

// -----------------------------------------------------------------------------
// 8. Norio Zero-Cost Analytic Moving Train AABB Shadow (from src/materials.ts:97-108)
// Casts crisp, zero-shadowmap-cost shadows from the 240m 10-car E233 train onto tracks & platform.
// All math kept in full float precision for Android Vulkan/GLES3 compatibility.
// -----------------------------------------------------------------------------
float V4_AnalyticTrainShadow(
    float3 worldPos,
    float3 sunDir,
    float trainNoseZ,
    float trainLength,
    float trackCenterX)
{
    // Safe reciprocal avoiding division by zero
    float3 safeSun = float3(
        abs(sunDir.x) < 1e-4 ? (sunDir.x >= 0.0 ? 1e-4 : -1e-4) : sunDir.x,
        abs(sunDir.y) < 1e-4 ? (sunDir.y >= 0.0 ? 1e-4 : -1e-4) : sunDir.y,
        abs(sunDir.z) < 1e-4 ? (sunDir.z >= 0.0 ? 1e-4 : -1e-4) : sunDir.z
    );
    float3 invSun = 1.0 / safeSun;

    float3 boxMin = float3(trackCenterX - 1.52, -0.88, trainNoseZ - trainLength);
    float3 boxMax = float3(trackCenterX + 1.52,  3.96, trainNoseZ);

    float3 t0 = (boxMin - worldPos) * invSun;
    float3 t1 = (boxMax - worldPos) * invSun;
    float3 tMin = min(t0, t1);
    float3 tMax = max(t0, t1);

    float enter = max(max(tMin.x, tMin.y), max(tMin.z, 0.0));
    float leave = min(min(tMax.x, tMax.y), tMax.z);

    // Soft penumbra over 0.138m intersection chord (matches upstream src/materials.ts:107)
    return 1.0 - smoothstep(0.0, 0.138, leave - enter);
}

#endif // V4_MICROSURFACE_PBR_CGINC
