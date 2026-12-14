// norio / tokyo-platform (MIT), materials.ts stationLight. Unity Built-in Forward.
#ifndef ASTRA_STATION_FIELD
#define ASTRA_STATION_FIELD
#include "UnityPBSLighting.cginc"
#include "V4Optics.cginc"
#include "V4Material.cginc"
sampler3D _StationField;
float4 _UdonTPSun,_UdonTPEvent,_UdonTPWave,_UdonTPWeather;
float4 _StationX, _StationY, _StationZ;
float _EraGain, _LeafTransmission;
inline float3 TPRead(float3 u,float k){
    return tex3D(_StationField,float3((u.x+k)/6.0,u.yz)).rgb;
}
inline float3 TPField(float3 p,float3 n){
    float3 size=float3(32,12,224);
    float3 u=(clamp((p+.185*n-float3(-7.75,-.75,-55.75))*2,0,size-1)+.5)/size;
    float3 v=TPRead(u,n.x>=0?0:1)*n.x*n.x+
             TPRead(u,n.y>=0?2:3)*n.y*n.y+
             TPRead(u,n.z>=0?4:5)*n.z*n.z;
    float outside=saturate(smoothstep(6.4,8.,abs(p.x))+smoothstep(51.,56.,abs(p.z))+
                           smoothstep(3.9,5.,p.y)+smoothstep(.3,1.8,-p.y));
    return _EraGain*lerp(v,lerp(float3(.125,.098,.082),float3(.48,.57,.73),n.y*.5+.5),outside);
}
inline void LightingStation_GI(SurfaceOutputStandard s,UnityGIInput d,inout UnityGI g){
    LightingStandard_GI(s,d,g);
    float nv=saturate(dot(s.Normal,d.worldViewDir));
    float pr=saturate(1.-s.Smoothness);
    float3 f0=lerp(.04,s.Albedo,s.Metallic);
    float missing=(.28+.44*pr)*pr*(.5+.5*nv);
    g.indirect.specular*=V4_LagardeSpecularAO(nv,s.Occlusion,pr)*(1.+f0*missing);
    #if defined(UNITY_PASS_FORWARDBASE) && !defined(LIGHTMAP_ON) && !defined(DYNAMICLIGHTMAP_ON)
    // Unity Surface 的 GI 回调收到扰动后的世界法线。三行由 Editor 写入，已合并 glTF 镜像 X。
    float4 w=float4(d.worldPos,1);
    float3 p=float3(dot(_StationX,w),dot(_StationY,w),dot(_StationZ,w));
    float3 n=normalize(mul(float3x3(_StationX.xyz,_StationY.xyz,_StationZ.xyz),s.Normal));
    float3 indirect=TPField(p,n);
    #if defined(ASTRA_CUTOUT)
    if(_LeafTransmission>0)
        indirect+=_LeafTransmission*.46*TPField(p,-n)*exp(-float3(.82,.73,1.95));
    #endif
    // Weather & Twilight modulation (preserves cozy platform glow at night)
    half3 weatherTint=lerp(half3(1,1,1),half3(.76,.83,.92),_UdonTPWeather.x*.65);
    weatherTint=lerp(weatherTint,half3(.34,.39,.56),_UdonTPWeather.z*.78);
    g.indirect.diffuse=indirect*s.Occlusion*weatherTint*lerp(half3(1,1,1),half3(.105,.17,.265),_UdonTPEvent.x);
    g.indirect.specular*=lerp(1.,.55,_UdonTPWeather.z)*(1.-.81*_UdonTPEvent.x);
    float t=_UdonTPEvent.z;
    if(t>.001){
        float delay=clamp((p.z-_UdonTPEvent.w)*.021,-.53,.61);
        float black=smoothstep(.46,1.,t-delay)*(1.-smoothstep(12.25,12.71,t+delay*.46));
        float3 lamp=float3(sign(p.x)*2.97,3.2,12.*floor((p.z-4.)/12.)+10.);
        float3 off=lamp-p;off.z=sign(off.z)*max(0.,abs(off.z)-1.28);
        g.indirect.diffuse+=black*float3(.057,.238,.385)*saturate(dot(n,normalize(off+.0001)))*_UdonTPEvent.y/(1.+.15*dot(off,off));
    }
    #endif
}
inline half4 LightingStation(SurfaceOutputStandard s,half3 v,UnityGI g){
    half4 c=LightingStandard(s,v,g);
    #if defined(ASTRA_CUTOUT)
    half back=saturate((dot(-s.Normal,g.light.dir)+.23)/1.23);
    c.rgb+=g.light.color*back*_LeafTransmission*lerp(s.Albedo,sqrt(saturate(s.Albedo)),.54)
           *exp(-half3(.82,.73,1.95))*(.31+.34*pow(saturate(dot(-v,g.light.dir)),5.));
    #endif
    return c;
}
#endif
