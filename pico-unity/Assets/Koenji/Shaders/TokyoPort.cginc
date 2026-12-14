#ifndef TOKYO_PORT
#define TOKYO_PORT
// UNITY-XR-V3.5 — 原版算法逐行移植（norio / tokyo-platform, MIT）。
// daylight.ts · illumination.ts · singularity.ts · waterline.ts · ripples.ts · chronology.ts
// 约定：所有公式在原版“车站坐标”中计算；Unity 场景整体镜像 X，故 station = (-x, y, z)。
#define TP_CAT(a,b) a##b
#ifndef TP_PREFIX
#define TP_PREFIX _TP
#endif
#define TPV(n) TP_CAT(TP_PREFIX,n)

float4 TPV(Event);    // x: 夜色, y: 日食圆面, z: 穿越秒, w: 冲击 Z
float4 TPV(Wave);     // x,z: 轴, y: 玩家 X, w: 冲击波半径
float4 TPV(Weather);  // x: 阴天, y: 雨, z: 暮夜, w: 薄雾
float4 TPV(Sun);      // xyz: 太阳方向（Unity 世界）, w: 时代
float4 TPV(SunCol);   // rgb: 太阳辐亮度（颜色 × 强度）
float4 TPV(Transit);  // x: 穿越秒 t, y: 夜色, z: 圆面尺寸, w: 冲击 Z（transit.field）
float4 TPV(Front);    // x: age 0..1, y: 溶解是否激活, z: 时间, w: 预留
float4 TPV(Train);    // x: 车头 Z, y: 车长, z: 列车是否在行驶, w: 预留
float4 TPV(Fog);      // rgb: 雾色（原版 FogExp2）, w: 预留
sampler2D _Sky2026, _Sky2126, _Waves, _Bank, _Eddies, _Erosion;
float4 _TPSteps[6];

static const float TP_PI = 3.14159265;
static const float TP_REVEAL = 2.05;    // transit.ts reveal
static const float TP_COLLAPSE = 12.25; // transit.ts collapse

inline float3 TPStation(float3 w) { return float3(-w.x, w.y, w.z); }
inline float3 TPSunDusk() { return normalize(float3(.55, .245, -.8)); }
inline float3 TPSunNoon() { return normalize(float3(.729, 1., .534)); }
inline float TPNoise(float2 p) { return frac(52.9829189 * frac(dot(p, float2(.06711056, .00583715)))); }
inline float2 TPMod(float2 a, float b) { return a - b * floor(a / b); }

// ---------------- daylight.ts skyGLSL ----------------
inline float3 TPSkyRadiance(float3 ray, bool summer)
{
    float elev = asin(clamp(ray.y, -1., 1.));
    float3 sun = summer ? TPSunNoon() : TPSunDusk();
    float azi = atan2(ray.z, ray.x) - atan2(sun.z, sun.x);
    if (summer) return tex2Dlod(_Sky2126, float4(.595 + azi * .15915494, .5 + elev * .31830989, 0, 0)).rgb;
    float sunHeight = asin(sun.y);
    float tilt = (sunHeight - .0399) * (1. - smoothstep(sunHeight, 1.55, elev));
    return tex2Dlod(_Sky2026, float4(.60034 + azi * .15915494, .5 + (elev - tilt) * .31830989, 0, 0)).rgb;
}

// ---------------- singularity.ts ----------------
inline float TPCloud(float2 p)
{
    float v = 0.;
    for (int i = 0; i < 6; i++)
    {
        v += tex2D(_Eddies, p / 256.).r * exp2(-float(i) * .8);
        p = float2(1.73 * p.x - 1.27 * p.y, 1.27 * p.x + 1.73 * p.y) + float2(4.7, 3.2);
    }
    return v * .457;
}
inline float3 TPStars(float2 uv)
{
    float2 tile = floor(uv);
    float4 s = tex2Dlod(_Eddies, float4((TPMod(tile, 256.) + .5) / 256., 0, 0));
    float2 d = frac(uv) - .14 - .72 * s.xy;
    float mag = pow(s.z, 26.) * exp(-dot(d, d) * 116.);
    return lerp(float3(.33, .66, 1.), float3(1., .74, .57), s.w) * mag * 2.6;
}
inline float3 TPPlasma(float r, float phi, float t, float strength)
{
    float inner = smoothstep(1.42, 1.84, r);
    float outer = exp(-.43 * max(0., r - 2.18)) * (1. - smoothstep(7., 11., r));
    float orbit = phi - t * 3.8 * pow(max(r, 1.35), -1.29);
    float2 p = float2(cos(orbit), sin(orbit));
    float jitter = tex2D(_Eddies, (p * r * 1.42 + 9.) / 256.).r - .5;
    float band = log(max(1., r)) + .042 * jitter;
    float2 f = float2(band * 69., p.x * 4. + p.y * 3.);
    float3 a = tex2D(_Eddies, f / 256.).rgb;
    float3 b = tex2D(_Eddies, (f * 3.3 + float2(0., t * .38)) / 256.).rgb;
    float gas = .50 * a.r + .30 * b.g + .20 * tex2D(_Eddies, (f * 8.7) / 256.).b;
    float edge = .67 + 2.4 * exp(-2.6 * abs(r - 1.86));
    float e = inner * outer * edge * strength * (.27 + 3.7 * gas * gas);
    float3 heat = lerp(float3(1., .158, .024), float3(1., .74, .4), smoothstep(.25, 3.9, e));
    return heat * e;
}
inline float3 TPEclipseSky(float3 ray, float3 daylight)
{
    float4 transit = TPV(Transit);
    float night = transit.y;
    if (TPV(Front).w>.5) return daylight*(1.-.68*night); if (night <= 0.) return daylight;
    float t = transit.x, size = transit.z;
    float3 sun = TPSunDusk();
    float3 center = normalize(sun + float3(.041, .061, .03) * size);
    float3 east = normalize(cross(center, float3(0., 1., 0.)));
    float3 up = cross(east, center);
    float side = dot(ray, center);
    float2 v = float2(dot(east, ray), dot(up, ray));
    float dist = length(v);
    float radius = .136 * size;
    float bend = smoothstep(.0, .8, side) * radius * radius / max(.0001, dist * dist);
    float3 bent = normalize(ray - bend * (v.x * east + v.y * up));
    float2 sky = float2(atan2(bent.z, bent.x), asin(clamp(bent.y, -1., 1.)));
    float haze = TPCloud(sky * float2(4., 7.) + float2(.024 * t, 0.));
    float wisps = TPCloud(sky * float2(11., 24.) + haze * 2.);
    float3 cold = lerp(float3(.044, .129, .176), float3(.001, .004, .019), smoothstep(-.14, .56, ray.y));
    cold *= .62 + .92 * haze;
    cold += float3(.017, .116, .173) * smoothstep(.43, .76, haze * .56 + wisps * .44);
    cold += (TPStars(sky * 114.) + .44 * TPStars(sky * 232.)) * smoothstep(.07, .37, ray.y);
    cold *= .34 + .66 * size;
    float3 color = cold;
    if (side > 0. && size > .003)
    {
        float2 p = float2(.985 * v.x - .173 * v.y, .173 * v.x + .985 * v.y) / max(radius, .0001);
        float d = max(.001, length(p));
        float rim = abs(d - 1.);
        float eastGlow = .93 - .48 * clamp(p.x * .51, -1., 1.);
        float cloudLight = .35 + .95 * wisps + .45 * haze;
        float3 fire = float3(1., .292, .058);
        color += fire * cloudLight * (.35 * exp(-rim * 1.91) + .095 * exp(-.6 * d));
        color += float3(1., .45, .138) * .128 * exp(-4.6 * abs(p.y)) * exp(-.21 * abs(p.x));
        float2 imagePos = p * (1. - 1. / (d * d));
        imagePos.y *= p.y > 0. ? 5.3 : 13.;
        float farR = length(imagePos);
        float phi = atan2(abs(imagePos.y), imagePos.x);
        color += TPPlasma(farR, phi, t, eastGlow * (p.y > 0. ? 1.21 : .42)) * smoothstep(1., 1.04, d);
        color *= smoothstep(.986, 1.009, d);
        float flare = tex2D(_Eddies, p * .054 + float2(.024 * t, .006 * t)).r;
        color += float3(1., .56, .227) * (.52 + flare) * eastGlow * (8.4 * exp(-rim * 166.) + .87 * exp(-rim * 24.));
        float2 front = float2(p.x, (p.y + .015) * 8.7);
        float r = length(front);
        float phiNear = atan2(front.y, front.x);
        float3 dust = TPPlasma(r, phiNear, t, 1.97 * eastGlow);
        float nearness = 1. - smoothstep(-.036, .022, p.y);
        color = lerp(color, color * exp(-.82 * dust.r) + dust, nearness);
        color += fire * cloudLight * .077 * exp(-abs(p.y + .18) * 2.) * smoothstep(.8, 1.5, d);
        float pulse = t - TP_REVEAL;
        color += fire * exp(-abs(dist - pulse * .85) * 54.) * exp(-max(0., pulse) * 2.) * 2.3;
        color = lerp(cold, color, smoothstep(.0, .59, side));
    }
    return lerp(daylight, color, night);
}

// ---------------- illumination.ts skyDome ----------------
inline float3 TPSky2026(float3 ray)
{
    float d = distance(ray, TPSunDusk());
    float3 hdr = max(TPSkyRadiance(ray, false), 0.);
    float3 high = lerp(float3(.19, .40, .78), hdr * float3(.38, .46, .65), .71);
    float3 horizon = lerp(float3(.805, .57, .393), float3(.27, .51, .85), smoothstep(.015, .52, ray.y));
    float3 sky = lerp(horizon, high, smoothstep(.23, .57, ray.y));
    sky += float3(1., .628, .31) * (.047 / (.014 + d * d) + 38. * (1. - smoothstep(.007, .009, d)));
    sky += float3(1., .68, .37) * min(float3(.53, .53, .53), hdr * .049) * exp(-2.9 * d);
    return TPEclipseSky(ray, sky);
}
inline float3 TPSky2126(float3 ray)
{
    float d = distance(ray, TPSunNoon());
    float3 hdr = max(TPSkyRadiance(ray, true), 0.);
    float clouds = smoothstep(.46, .93, hdr.r / max(.001, hdr.b));
    float3 clear = lerp(float3(.186, .425, .82), float3(.064, .175, .472), smoothstep(.02, .75, ray.y));
    float3 blue = clear * (.67 + min(2., hdr.b) * 1.34);
    float3 sky = lerp(blue, hdr * float3(1.83, 2.02, 2.26), clouds);
    sky += float3(1., .94, .82) * (.006 / (.002 + d * d) + 35. * (1. - smoothstep(.005, .008, d)));
    return TPEclipseSky(ray,min(sky, 42.));
}

inline float4 TPFront(float3 wp, float terrain);
inline float3 TPFrontGlow(float4 f);
// 项目扩展：天气（阴雨 / 薄雾 / 暮夜）在原版全景天空之上的调制
inline float3 TPWeatherSky(float3 col, float3 ray, float era)
{
    float4 w = TPV(Weather);
    float h = saturate(ray.y), k = 1. - exp(-h * 3.9);
    float3 slate = lerp(float3(.38, .43, .48), float3(.13, .17, .22), k);
    float3 pearl = lerp(float3(.85, .87, .89), float3(.26, .37, .49), k);
    float3 indigo = lerp(lerp(float3(.21, .13, .16), float3(.055, .09, .13), era), float3(.014, .028, .078), k);
    col = lerp(col, pearl, w.w * .78);
    col = lerp(col, slate, w.x * .86);
    col = lerp(col, indigo, w.z * .88);
    return col;
}
// 任意方向（Unity 世界）的天空：时代选择 + 时空溶解前沿
inline float3 TPSkyW(float3 dirW)
{
    float3 ray = TPStation(dirW);
    float4 fr = TPV(Front);
    float era = TPV(Sun).w;
    if (fr.y > .5)
    {
        float3 a = TPWeatherSky(TPSky2026(ray), ray, 0.), b = TPWeatherSky(TPSky2126(ray), ray, 1.);
        float4 f = TPFront(dirW, 1000.);
        return lerp(a, b, f.x) + TPFrontGlow(f);
    }
    return TPWeatherSky(era < .5 ? TPSky2026(ray) : TPSky2126(ray), ray, era);
}

// ---------------- chronology.ts timeFront（远处先侵蚀，锁定车站而非头部投影）----------------
inline float4 TPFront(float3 wp, float terrain)
{
    bool sky=terrain>900.;
    float3 delta=sky?wp:wp-float3(TPV(Wave).y,1.54,TPV(Event).w);
    float radius=max(.001,length(delta));
    float3 ray=delta/radius;
    float2 u=ray.xy*float2(.89,.5)+ray.z*float2(.38,-.36);
    float farField=sky?1.:1.-exp(-.117*radius);
    float d=min(1.,length(u));
    float time=TPV(Front).z;
    // Identical LOD for both eyes and for colour and shadow passes.
    float2 q=u+(sky?0.:float2(delta.x+.33*delta.y,delta.z)*.061);
    float local=tex2Dlod(_Erosion,float4(q*.59+float2(.04,.012)*time,0,0)).r;
    float edge=tex2Dlod(_Erosion,float4(q*2.8-float2(.02,.1)*time,0,0)).r;
    float travel = lerp(-.28, 1.31, TPV(Front).x);
    float span = .72 * (1. - farField) + .18 * d + .22 * (local - .5) + .085 * (edge - .5) + .045;
    float x = travel - span; if (TPV(Front).w>.5) return float4(step(.5,TPV(Front).x),0.,0.,0.);
    return float4(smoothstep(-.145, .145, x), exp(-abs(x) * 16.), exp(-abs(x) * 66.), edge);
}
// 推进前沿的辉光（两套场景共用）
inline float3 TPFrontGlow(float4 f)
{
    return float3(1., .68, .27) * (.41 * f.y + .51 * f.z) * (.22 + f.w * .8);
}

// ---------------- waterline.ts shoreGLSL ----------------
inline float TPWaterMargin(float2 p)
{
    if (abs(p.x) > 4.25 || abs(p.y) > 54.) return -.62;
    return (tex2D(_Bank, p / float2(8.5, 108.) + .5).r - .5) * 1.244;
}

// ---------------- ripples.ts rippleGLSL ----------------
inline float2 TPRing(float2 d, float age, float speed)
{
    float r = length(d);
    float u = r - age * speed;
    float band = exp(-abs(u) * 11.) + .44 * exp(-abs(u + .19) * 6.);
    float f = cos(u * 59.) * band * smoothstep(0., .09, age) * (1. - smoothstep(.17, 1.68, age));
    return f * d / max(r, .014);
}
inline float2 TPWaterSlope(float2 p, bool flooded, float time)
{
    float wind = flooded ? 1. : .33;
    float2 drift = float2(.028, -.052) * time;
    float2 a = tex2D(_Waves, p * float2(.33, .51) + drift).rg - .5;
    float2 b = tex2D(_Waves, p.yx * float2(.61, .38) - drift * .77).gr - .5;
    float2 c = tex2D(_Waves, p * float2(1.64, 2.1) + drift * 1.62).rg - .5;
    float2 slope = wind * (.047 * a + .031 * b + .015 * c);
    float2 cell = floor(p * .48);
    float seed = TPNoise(cell);
    float age = fmod(time + seed * 24., 4.8);
    float2 origin = (cell + .3 + .4 * float2(seed, TPNoise(cell + 16.))) / .48;
    slope += .023 * TPRing(p - origin, age, .47);
    if (!flooded)
        for (int i = 0; i < 6; i++)
        {
            float t = time - _TPSteps[i].z;
            if (_TPSteps[i].z>0. && t>0. && t < 1.68) slope += .13 * TPRing(p - _TPSteps[i].xy, t, .9);
        }
    return slope;
}
inline float TPCaustic(float2 p, float time)
{
    float2 drift = float2(.019, -.031) * time;
    float2 uv = p * .446;
    float a = tex2D(_Waves, uv + drift).b;
    float b = tex2D(_Waves, uv.yx * 1.38 - drift * .81).b;
    return 1.8 * a * b + .54 * (a + b);
}

// ---------------- 解析日照可见性（雨棚屋面 + 行驶列车盒；原版用阴影贴图）----------------
// materials.ts passingShadow：固定阴影贴图不含行驶列车，这里对占用区间做解析求交
inline float TPTrainShade(float3 p, float3 sun, float frontZ, float trainLength)
{
    float3 a = (float3(-7.42, -.37, frontZ - trainLength) - p) / sun;
    float3 b = (float3(-4.56, 2.72, frontZ) - p) / sun;
    float3 lo = min(a, b), hi = max(a, b);
    float enter = max(0., max(lo.x, max(lo.y, lo.z)));
    float leave = min(hi.x, min(hi.y, hi.z));
    return 1. - smoothstep(.0, .138, leave - enter);
}
inline float TPSunVisible(float3 p, float3 sun, float frontZ, float trainLength, bool train)
{
    float lit = 1.;
    if (sun.y > .01)
    {
        float s = (4.12 - p.y) / sun.y;
        float3 h = p + sun * s;
        lit = max(smoothstep(3.25, 3.6, abs(h.x)), smoothstep(30.5, 32., abs(h.z)));
    }
    if (train) lit *= TPTrainShade(p, sun, frontZ, trainLength);
    return lit;
}
#endif
