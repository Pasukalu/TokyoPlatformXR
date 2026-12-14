#ifndef KOENJI_DOME
#define KOENJI_DOME
// Shared world-space sky for dome, water reflections, and train glass (VRChat PC/PCVR V3.6).
// When VRC_HDR_SKY is defined (on Koenji/Sky), samples the real Norio HDR panoramas (FAST01_sunrise / FAST01_summer)
// seamlessly blended with Rain/Mist/Twilight/Stars and the 14.65s relativistic Eclipse Singularity!
float4 _UdonTPSun;     // xyz: sun direction, w: era (0=2026, 1=2126)
float4 _UdonTPEvent;   // x: eclipse darkness, y: eclipse disk, z: transit time, w: impact Z
float4 _UdonTPWave;    // x,z: axis, y: player X, w: shockwave radius
float4 _UdonTPWeather; // x: overcast [0..1], y: rain [0..1], z: twilight/night [0..1], w: mist [0..1]

#ifdef VRC_HDR_SKY
#include "V4Singularity.cginc"
sampler2D _V4Eddies;
sampler2D _Sky2026;
sampler2D _Sky2126;
float _UseHdrSky;
float _HdrExposure2026;
float _HdrExposure2126;

float3 SampleHdrPanorama(float3 v, float era)
{
    // Mirror X back to upstream station coordinates (daylight.ts skyGLSL)
    float3 ray = normalize(float3(-v.x, v.y, v.z));
    float elev = asin(clamp(ray.y, -1.0, 1.0));
    bool summer = era > 0.5;
    float3 sun = summer ? normalize(float3(0.729, 1.0, 0.534)) : normalize(float3(0.55, 0.245, -0.8));
    float azi = atan2(ray.z, ray.x) - atan2(sun.z, sun.x);
    float3 raw;
    if (summer)
    {
        float2 uv = float2(0.595 + azi * 0.15915494, 0.5 + elev * 0.31830989);
        raw = tex2Dlod(_Sky2126, float4(uv, 0, 0)).rgb * max(_HdrExposure2126, 0.1);
    }
    else
    {
        float sunHeight = asin(sun.y);
        float tilt = (sunHeight - 0.0399) * (1.0 - smoothstep(sunHeight, 1.55, elev));
        float2 uv = float2(0.60034 + azi * 0.15915494, 0.5 + (elev - tilt) * 0.31830989);
        raw = tex2Dlod(_Sky2026, float4(uv, 0, 0)).rgb * max(_HdrExposure2026, 0.1);
    }
    // Gentle Norio soft-shoulder highlight rolloff so sun disc glows naturally without hard RGB clipping
    float y = dot(raw, float3(0.24, 0.68, 0.08));
    raw = lerp(raw, y.xxx, 0.10 * smoothstep(1.2, 5.0, y));
    return raw / (1.0 + 0.14 * raw);
}
#endif

float grain(float2 uv)
{
    float3 p=frac(uv.xyx*.1031);
    p+=dot(p,p.yzx+33.33);
    return frac((p.x+p.y)*p.z);
}
float soft(float2 p)
{
    float2 a=floor(p),b=frac(p);b=b*b*(3.-2.*b);
    return lerp(lerp(grain(a),grain(a+float2(1,0)),b.x),lerp(grain(a+float2(0,1)),grain(a+1),b.x),b.y);
}
float3 RiverSky(float3 v,bool detail)
{
    float h=saturate(v.y),era=_UdonTPSun.w;
    float overcast=_UdonTPWeather.x, rain=_UdonTPWeather.y, twilight=_UdonTPWeather.z, mist=_UdonTPWeather.w;
    float3 sunDir=length(_UdonTPSun.xyz)>.01?normalize(_UdonTPSun.xyz):normalize(float3(-.55,.245,-.8));
    float sun=saturate(dot(v,sunDir));

    float3 top=lerp(float3(.09,.225,.465),float3(.047,.234,.49),era);
    float3 haze=lerp(float3(1.04,.64,.38),float3(.61,.798,.852),era);

    top=lerp(top,float3(.26,.37,.49),mist*.72);
    haze=lerp(haze,float3(.85,.87,.89),mist*.78);

    top=lerp(top,float3(.13,.17,.22),overcast*.82);
    haze=lerp(haze,float3(.38,.43,.48),overcast*.86);

    top=lerp(top,float3(.014,.028,.078),twilight*.92);
    haze=lerp(haze,lerp(float3(.21,.13,.16),float3(.055,.09,.13),era),twilight*.88);

    float3 col=lerp(haze,top,1.-exp(-h*3.9));
    float sunVis=(1.-overcast*.86)*(1.-twilight*.90);
    float3 hot=lerp(float3(1,.59,.245),float3(.98,.95,.83),era);
    hot=lerp(hot,float3(.95,.92,.85),mist*.55);
    col+=hot*sunVis*(.31*pow(sun,7.)+.68*pow(sun,153.)+4.2*smoothstep(.99991,.999955,sun));
    col+=_UdonTPCine.x*hot*sunVis*(.10*pow(sun,29.)+.045*pow(sun,72.));

    if(detail && h>.01)
    {
        float speed=lerp(.007,.024,rain);
        float2 p=v.xz/(h+.115)*float2(1.62,3.1)+float2(_Time.y*speed,25.1);
        float c=.58*soft(p)+.28*soft(2.08*p+21.3)+.14*soft(4.67*p);
        float cloudLo=lerp(.50,.22,overcast);
        float cloudHi=lerp(.79,.62,overcast);
        float wisps=smoothstep(cloudLo,cloudHi,c)*smoothstep(.01,.14,h);
        float3 cDark=lerp(float3(.5,.455,.44),float3(.16,.19,.24),overcast);
        float3 cLit=lerp(float3(1.30,1.18,1.02),float3(.48,.53,.59),overcast);
        cDark=lerp(cDark,float3(.035,.045,.09),twilight*.88);
        cLit=lerp(cLit,float3(.19,.20,.29),twilight*.85);
        col=lerp(col,lerp(cDark,cLit,saturate(c+sun*.15*sunVis)),wisps*lerp(.81,.92,overcast));
    }

#ifdef VRC_HDR_SKY
    if (_UseHdrSky > 0.5)
    {
        float3 hdrCol = SampleHdrPanorama(v, era);
        // Preserve authentic HDR panorama on clear dusk/summer; gracefully tint & blend for rain/mist/twilight
        float clearWeight = (1.0 - overcast * 0.78) * (1.0 - twilight * 0.88) * (1.0 - mist * 0.42);
        col = lerp(col, hdrCol, saturate(clearWeight));
    }
#endif

    if(detail && twilight>.15 && overcast<.55)
    {
        float sl=grain(floor(v.xz/(abs(v.y)+.25)*460.));
        float3 nStar=step(.9980,sl)*smoothstep(.10,.65,h)*float3(.72,.84,1.0);
        col+=nStar*twilight*(1.-overcast)*(.72+.28*sin(_Time.y*2.4+sl*90.));
    }

    float3 groundBase=lerp(float3(.09,.08,.07),float3(.07,.144,.124),era);
    groundBase*=lerp(1.,.36,twilight);
    col=lerp(groundBase,col,smoothstep(-.18,.008,v.y));

    float night=_UdonTPEvent.x;
    #ifdef VRC_HDR_SKY
    if(night>.0001) {
        float4 t=float4(_UdonTPEvent.z,night,_UdonTPEvent.y,_UdonTPEvent.w);
        // Match the real sun in the HDR, including the reflected station X axis.
        col=V4_EvalEclipseSky(v,col,sunDir,t,_V4Eddies);
    col+=_UdonTPCine.x*saturate(_UdonTPEvent.y)*float3(.020,.011,.004)*pow(saturate(dot(-v,sunDir)),64.);
    }
    #else
    if(night>.0001)
    {
        float3 axis=normalize(float3(_UdonTPWave.x,.31,_UdonTPWave.z));
        float d=length(v-axis);
        float radius=.124*_UdonTPEvent.y;
        float edge=abs(d-radius);
        float ring=exp(-edge*34.)*.52+2.8*exp(-edge*310.);
        float corona=exp(-max(0.,d-radius)*7.5)*.38*_UdonTPEvent.y;
        float l=grain(floor(v.xz/(abs(v.y)+.25)*470.));
        float3 star=step(.9978,l)*smoothstep(.08,.68,h)*float3(.48,.70,.95);
        float horizonGlow=exp(-abs(v.y)*9.5)*_UdonTPEvent.y*.22;
        col=lerp(col,float3(.004,.012,.038)+col*float3(.034,.071,.142)+star+horizonGlow*float3(.14,.34,.52),night);
        col=lerp(col,float3(.001,.003,.009),1.-smoothstep(radius-.003,radius+.001,d));
        col+=_UdonTPEvent.y*(ring*float3(.72,.91,1.12)+corona*float3(.42,.66,.95));
    }
    #endif
    return col;
}
#endif
