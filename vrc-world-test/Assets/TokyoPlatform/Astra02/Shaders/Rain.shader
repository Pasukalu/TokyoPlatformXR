Shader "Koenji/Rain"
{
 Properties {
  _StationAtlas ("Station radiance", 2D)="black"{}
  _AtlasReady ("Projection active", Float)=0
  _OpticalQuality ("Detailed shallows", Float)=1
  _Flooded ("Track", Float)=0
  _Waves ("Wind and caustics", 2D)="gray"{}
  _Bank ("Shore signed distance", 2D)="gray"{}
 }
 SubShader {
  Tags { "Queue"="Transparent-80" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Pass {
   Cull Off ZTest LEqual ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   #include "V4Optics.cginc"
   #include "RailSky.cginc"
#define _TPSun _UdonTPSun
#define _TPEvent _UdonTPEvent
#define _TPWeather _UdonTPWeather
sampler2D _Waves,_Bank;
inline float TPNoise(float2 p) { return frac(52.9829189 * frac(dot(p, float2(.06711056, .00583715)))); }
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


   #include "V4Water.cginc"
   ENDCG
  }
 }
 FallBack Off
}
