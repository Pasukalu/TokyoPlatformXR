// Adapted from V4_Singularity_Transit and norio/singularity.ts (MIT).
#ifndef V4_SINGULARITY_TRANSIT_CGINC
#define V4_SINGULARITY_TRANSIT_CGINC

static const float V4_TRANSIT_REVEAL   = 2.05;
static const float V4_TRANSIT_COLLAPSE = 12.25;
static const float V4_TRANSIT_DURATION = 14.65;
// _UdonTPCine is declared by V4Optics.cginc, which RailSky/Sky/Rain include before this file.

// -----------------------------------------------------------------------------
// 1. Relativistic Eclipse Singularity Sky (ported from upstream src/singularity.ts)
// eddiesTex: 256x256 seamless RGBA white-noise texture with mipmaps & repeat wrap.
// -----------------------------------------------------------------------------
float V4_EclipseCloud(sampler2D eddiesTex, float2 p)
{
    float v = 0.0;
    // Row-major spin matrix matching GLSL mat2(1.73, 1.27, -1.27, 1.73)
    const float2x2 spin = float2x2(1.73, -1.27, 1.27, 1.73);
    [unroll]
    for (int i = 0; i < 5; i++) // 5 octaves (mobile-friendly, matches 6-octave look closely)
    {
        v += tex2Dlod(eddiesTex, float4(p * (1.0 / 256.0), 0.0, 0.0)).r * exp2(-float(i) * 0.8);
        p = mul(spin, p) + float2(4.7, 3.2);
    }
    return v * 0.47;
}

float3 V4_EclipseStars(sampler2D eddiesTex, float2 uv)
{
    float2 tile = floor(uv);
    float2 sampleUV = (fmod(fmod(tile, 256.0) + 256.0, 256.0) + 0.5) * (1.0 / 256.0);
    float4 s = tex2Dlod(eddiesTex, float4(sampleUV, 0.0, 0.0));
    float2 d = frac(uv) - 0.14 - 0.72 * s.xy;
    float mag = pow(max(s.z, 1e-4), 26.0) * exp(-dot(d, d) * 116.0);
    return lerp(float3(0.33, 0.66, 1.0), float3(1.0, 0.74, 0.57), s.w) * (mag * 2.6);
}

float3 V4_AccretionPlasma(sampler2D eddiesTex, float r, float phi, float t, float strength)
{
    float inner = smoothstep(1.42, 1.84, r);
    float outer = exp(-0.43 * max(0.0, r - 2.18)) * (1.0 - smoothstep(7.0, 11.0, r));
    float orbit = phi - t * 3.8 * pow(max(r, 1.35), -1.29);
    float2 p = float2(cos(orbit), sin(orbit));

    float jitter = tex2Dlod(eddiesTex, float4((p * r * 1.42 + 9.0) * (1.0 / 256.0), 0.0, 0.0)).r - 0.5;
    float band = log(max(1.0, r)) + 0.042 * jitter;
    float2 f = float2(band * 69.0, p.x * 4.0 + p.y * 3.0);

    float3 a = tex2Dlod(eddiesTex, float4(f * (1.0 / 256.0), 0.0, 0.0)).rgb;
    float3 b = tex2Dlod(eddiesTex, float4((f * 3.3 + float2(0.0, t * 0.38)) * (1.0 / 256.0), 0.0, 0.0)).rgb;
    float  c = tex2Dlod(eddiesTex, float4((f * 8.7) * (1.0 / 256.0), 0.0, 0.0)).b;

    float gas = 0.50 * a.r + 0.30 * b.g + 0.20 * c;
    float edge = 0.67 + 2.4 * exp(-2.6 * abs(r - 1.86));
    float e = inner * outer * edge * strength * (0.27 + 3.7 * gas * gas);
    float3 heat = lerp(float3(1.0, 0.158, 0.024), float3(1.0, 0.74, 0.40), smoothstep(0.25, 3.9, e));
    return heat * e;
}

float3 V4_EvalEclipseSky(
    float3 rayDirNormalized,
    float3 daylightSkyLinear,
    float3 sunDirNormalized,
    float4 transitVec, // x = seconds, y = night(0..1), z = size(0..1), w = impactZ
    sampler2D eddiesTex)
{
    float night = saturate(transitVec.y);
    float cine = saturate(_UdonTPCine.x);
    if (night <= 0.0001) return daylightSkyLinear;

    float t = transitVec.x;
    float size = max(transitVec.z, 0.0);

    float3 center = normalize(sunDirNormalized + float3(0.041, 0.061, 0.03) * size);
    float3 east   = normalize(cross(center, float3(0.0, 1.0, 0.0)));
    float3 up     = cross(east, center);

    float side = dot(rayDirNormalized, center);
    float2 v   = float2(dot(east, rayDirNormalized), dot(up, rayDirNormalized));
    float dist = length(v);
    float radius = 0.136 * size;

    // Gravitational light bending around Einstein ring
    float bend = smoothstep(0.0, 0.8, side) * (radius * radius) / max(0.0001, dist * dist) * (1.0 + 0.42 * cine);
    float3 bent = normalize(rayDirNormalized - bend * (v.x * east + v.y * up));
    float2 skyUV = float2(atan2(bent.z, bent.x), asin(clamp(bent.y, -1.0, 1.0)));

    float haze  = V4_EclipseCloud(eddiesTex, skyUV * float2(4.0, 7.0) + float2(0.024 * t, 0.0));
    float wisps = V4_EclipseCloud(eddiesTex, skyUV * float2(11.0, 24.0) + haze * 2.0);

    float3 cold = lerp(float3(0.044, 0.129, 0.176), float3(0.001, 0.004, 0.019), smoothstep(-0.14, 0.56, rayDirNormalized.y));
    cold *= (0.62 + 0.92 * haze);
    cold += float3(0.017, 0.116, 0.173) * smoothstep(0.43, 0.76, haze * 0.56 + wisps * 0.44);
    cold += (V4_EclipseStars(eddiesTex, skyUV * 114.0) + 0.44 * V4_EclipseStars(eddiesTex, skyUV * 232.0)) * (1.0 + 0.52 * cine)
          * smoothstep(0.07, 0.37, rayDirNormalized.y);
    cold *= (0.34 + 0.66 * size);

    float3 color = cold;
    if (side > 0.0 && size > 0.003)
    {
        // Tilted equatorial plane projection (row-major transposed from GLSL mat2(.985,.173,-.173,.985))
        const float2x2 tiltMat = float2x2(0.985, -0.173, 0.173, 0.985);
        float2 p = mul(tiltMat, v) / max(radius, 0.0001);
        float d = max(0.001, length(p));
        float rim = abs(d - 1.0);

        // Relativistic Doppler beaming (approaching side brighter)
        float eastGlow = 0.93 - 0.48 * clamp(p.x * 0.51, -1.0, 1.0);
        float cloudLight = 0.35 + 0.95 * wisps + 0.45 * haze;
        float3 fire = float3(1.0, 0.292, 0.058);

        color += fire * cloudLight * (0.35 * exp(-rim * 1.91) + 0.095 * exp(-0.6 * d)) * (1.0 + 0.26 * cine);
        color += float3(1.0, 0.45, 0.138) * 0.128 * exp(-4.6 * abs(p.y)) * exp(-0.21 * abs(p.x));

        // Far-side gravitationally lensed upper & compressed lower disk images
        float2 imagePos = p * (1.0 - 1.0 / (d * d));
        imagePos.y *= (p.y > 0.0) ? 5.3 : 13.0;
        float farR = length(imagePos);
        float phiFar = atan2(abs(imagePos.y), imagePos.x);
        color += V4_AccretionPlasma(eddiesTex, farR, phiFar, t, eastGlow * (p.y > 0.0 ? 1.21 : 0.42) * (1.0 + 0.28 * cine))
               * smoothstep(1.0, 1.04, d);

        // Event horizon shadow silhouette
        color *= smoothstep(0.986, 1.009, d);

        // Razor-sharp photon ring
        float flare = tex2Dlod(eddiesTex, float4((p * 0.054 + float2(0.024 * t, 0.006 * t)), 0.0, 0.0)).r;
        color += float3(1.0, 0.56, 0.227) * (0.52 + flare) * eastGlow * (8.4 * exp(-rim * 166.0) + 0.87 * exp(-rim * 24.0)) * (1.0 + 0.38 * cine);

        // Near-side accretion disk crossing in front of the black hole shadow
        float2 front = float2(p.x, (p.y + 0.015) * 8.7);
        float nearR = length(front);
        float phiNear = atan2(front.y, front.x);
        float3 dust = V4_AccretionPlasma(eddiesTex, nearR, phiNear, t, 1.97 * eastGlow * (1.0 + 0.28 * cine));
        float nearness = 1.0 - smoothstep(-0.036, 0.022, p.y);
        color = lerp(color, color * exp(-0.82 * dust.r) + dust, nearness);

        color += fire * cloudLight * 0.077 * exp(-abs(p.y + 0.18) * 2.0) * smoothstep(0.8, 1.5, d);

        // Expanding shockwave ring triggered at t = reveal (2.04s)
        float pulse = t - V4_TRANSIT_REVEAL;
        if (pulse > 0.0)
        {
            color += fire * exp(-abs(dist - pulse * 0.85) * 54.0) * exp(-pulse * 2.0) * 2.3 * (1.0 + 0.35 * cine);
        }
        color = lerp(cold, color, smoothstep(0.0, 0.59, side));
    }

    return lerp(daylightSkyLinear, color, night);
}

// -----------------------------------------------------------------------------
#endif
