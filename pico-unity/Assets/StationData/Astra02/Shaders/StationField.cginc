#ifndef ASTRA_STATION_FIELD
#define ASTRA_STATION_FIELD
// UNITY-XR-V3.5：materials.ts 的直接/间接光照分解 + eclipseLight + passingShadow + foliage.ts leafScattering。
// 间接光 = 三维间接光场（daylight.ts bakeLight，体积 6×3×32）按法线半球采样。
#include "UnityPBSLighting.cginc"
#include "../../../Koenji/Shaders/V4Optics.cginc"
#include "V4Material.cginc"
#include "../../../Koenji/Shaders/TokyoPort.cginc"
sampler3D _StationField;
float4 _StationX, _StationY, _StationZ;
float _EraGain, _LeafTransmission, _Era, _Aged, _Patina;

inline float3 TPLobe(float3 uv,float face){ uv.x=(face+uv.x)/6.; return tex3D(_StationField,uv).rgb; }
// materials.ts lightField：环境立方体（±x/±y/±z 六瓣）按法线平方加权；外部区域回落到解析天光。
// 返回值与 Unity 的 g.indirect.diffuse 同量纲（出射辐亮度 = 反照率 × 该值），等价于原版 iblIrradiance = π × stationLight。
inline float3 TPField(float3 p,float3 n)
{
    const float3 gridMin=float3(-7.75,-.75,-55.75),gridSize=float3(32.,12.,224.);
    const float spacing=.5;
    float3 q=(p+.185*n-gridMin)/spacing;
    float3 uv=(clamp(q,0.,gridSize-1.)+.5)/gridSize;
    float3 x=TPLobe(uv,n.x>=0.?0.:1.);
    float3 y=TPLobe(uv,n.y>=0.?2.:3.);
    float3 z=TPLobe(uv,n.z>=0.?4.:5.);
    float3 lobe=x*n.x*n.x+y*n.y*n.y+z*n.z*n.z;
    float outdoors;
    float3 exterior=lerp(float3(.125,.098,.082),float3(.48,.57,.73),n.y*.5+.5);
    // Use a smooth union. Adding the three fades previously clipped at roof corners.
    float3 portal=float3(smoothstep(6.4,8.,abs(p.x)),smoothstep(51.,56.,abs(p.z)),
                          smoothstep(3.9,5.,p.y)+smoothstep(.3,1.8,-p.y));
    outdoors=1.-(1.-portal.x)*(1.-portal.y)*(1.-portal.z);
    return _EraGain*lerp(lobe,exterior,outdoors);
}

// eclipseLight（materials.ts）：夜色沿轨道传播的着色；电气照明断电与应急灯
inline void TPEclipse(float3 p,float3 n,inout UnityGI g,out float power,out float night)
{
    float4 tr=TPV(Transit);
    power=0.;night=0.;
    if(TPV(Front).w>.5){g.indirect.diffuse*=1.-.52*tr.y; return;} if(tr.x<0.)return;
    float t=tr.x;
    float delay=clamp((p.z-tr.w)*.021,-.53,.61);
    night=smoothstep(.46,1.,t-delay)*(1.-smoothstep(TP_COLLAPSE,TP_COLLAPSE+.46,t+delay*.46));
    power=smoothstep(.52,.596,t-delay)*(1.-smoothstep(TP_COLLAPSE+.28,TP_COLLAPSE+.38,t+delay*.78));
    float corona=tr.z;
    float surge=exp(-9.*abs(t-TP_REVEAL-.21-delay*.75))+.84*exp(-7.*abs(t-TP_COLLAPSE-delay*.39));
    float phase=sin(t*3.04+p.z*.23);
    float3 k1=float3(.036,.119,.211)*(.53+.62*corona);
    float3 k2=float3(.26,.088,.028)*corona*(1.+.071*phase)+float3(.012,.035,.058);
    g.indirect.diffuse=lerp(g.indirect.diffuse,g.indirect.diffuse*k1,night);
    g.indirect.specular=lerp(g.indirect.specular,g.indirect.specular*k1,night);
    g.light.color=lerp(g.light.color,g.light.color*k2,night);
    g.light.color*=1.+surge*float3(1.4,.96,.72);
    g.indirect.diffuse+=surge*float3(.63,.45,.26);
    float3 lamp=float3(sign(p.x)*2.97,3.2,12.*floor((p.z-4.)/12.)+10.);
    float3 offset=lamp-p;offset.z=sign(offset.z)*max(0.,abs(offset.z)-1.28);
    float lambert=max(0.,dot(normalize(offset+.0001),n));
    g.indirect.diffuse+=night*float3(.057,.238,.385)*lambert*corona/(1.+.15*dot(offset,offset));
}
// 应急灯管的电气调制（作用于自发光）
inline float3 TPElectrical(float3 p,float power)
{
    if(power<=0.)return float3(1.,1.,1.);
    float id=frac(floor(p.z*.25)/3.)*3.;
    float alive=step(1.5,id);
    float bulb=step(3.14,p.y)*step(p.y,3.25);
    float3 electrical=lerp(float3(1.,1.,1.),float3(.061,.118,.18),power);
    electrical*=lerp(float3(1.,1.,1.),lerp(float3(.045,.045,.045),float3(1.1,2.77,3.21),alive),power*bulb);
    return electrical;
}

inline void LightingStation_GI(SurfaceOutputStandard s,UnityGIInput d,inout UnityGI g)
{
    LightingStandard_GI(s,d,g);
    float nv=saturate(dot(s.Normal,d.worldViewDir));
    float pr=saturate(1.-s.Smoothness);
    float3 f0=lerp(.04,s.Albedo,s.Metallic);
    float missing=(.28+.44*pr)*pr*(.5+.5*nv);
    g.indirect.specular*=V4_LagardeSpecularAO(nv,s.Occlusion,pr)*(1.+f0*missing);
#if defined(UNITY_PASS_FORWARDBASE) && !defined(LIGHTMAP_ON) && !defined(DYNAMICLIGHTMAP_ON)
    float4 w=float4(d.worldPos,1);
    float3 p=float3(dot(_StationX,w),dot(_StationY,w),dot(_StationZ,w));
    float3 n=normalize(mul(float3x3(_StationX.xyz,_StationY.xyz,_StationZ.xyz),s.Normal));
    float3 indirect=TPField(p,n);
#if defined(ASTRA_CUTOUT)
    // foliage.ts：叶片背面透过的环境光（s.Alpha 在剪影着色器中承载组织厚度）
    if(_LeafTransmission>0){
        half3 pigment=clamp(s.Albedo,0.,1.);
        half3 scatter=lerp(pigment,sqrt(pigment),.54);
        indirect+=_LeafTransmission*.46*TPField(p,-n)*scatter*exp(-float3(.82,.73,1.95)*clamp(1.24-1.25*s.Albedo.g,.48,1.26));
    }
#endif
    half3 weatherTint=lerp(half3(1.,1.,1.),half3(.8,.9,1.02),TPV(Weather).x);
    weatherTint=lerp(weatherTint,half3(.66,.82,1.06),TPV(Weather).y);
    weatherTint=lerp(weatherTint,half3(.6,.7,1.2),TPV(Weather).z);
    weatherTint=lerp(weatherTint,half3(1.04,1.05,1.06),TPV(Weather).w);
    g.indirect.diffuse=indirect*s.Occlusion*weatherTint;
    g.indirect.specular*=lerp(half3(.5,.5,.5),half3(.3,.3,.3),TPV(Weather).x);
    // 行驶列车的解析阴影（仅 2026 站台）
    if(_TPTrain.z>.5&&_Era<.5){
        float3 sun=TPSunDusk();
        g.light.color*=TPTrainShade(p,sun,_TPTrain.x,_TPTrain.y);
    }
    float power,night;
    TPEclipse(p,n,g,power,night);
#endif
}
inline half4 LightingStation(SurfaceOutputStandard s,half3 v,UnityGI g)
{
    half4 c=LightingStandard(s,v,g);
#if defined(ASTRA_CUTOUT)
    if(_LeafTransmission>0){
        // foliage.ts leafScattering：薄片次表面散射 + Henyey-Greenstein 前向散射
        half3 pigment=clamp(s.Albedo,0.,1.);
        half3 scatter=lerp(pigment,sqrt(pigment),.54);
        half3 opticalDepth=half3(.82,.73,1.95)*clamp(1.24-1.25*s.Albedo.g,.48,1.26);
        half3 transmission=scatter*exp(-opticalDepth);
        float back=-dot(s.Normal,g.light.dir);
        float wrap=max(0.,(back+.24)/1.24);
        float alignment=-dot(v,g.light.dir);
        const float hg=.52;
        float phase=(1.-hg*hg)*pow(max(.01,1.+hg*hg-2.*hg*alignment),-1.5);
        float path=.42*(1.-abs(back));
        half3 filtered=transmission*exp(-opticalDepth*path);
        c.rgb+=g.light.color*filtered*wrap*(.36+.16*phase)*_LeafTransmission;
    }
#endif
    return c;
}
#endif
