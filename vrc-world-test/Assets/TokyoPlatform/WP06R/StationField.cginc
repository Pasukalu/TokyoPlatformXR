// 上游 materials.ts 的 stationLight，转换为 Unity Built-in 间接漫反射。
// X 镜像还原 glTF。全部坐标以米计。没有屏幕空间或单眼全局缓存。
#include "UnityPBSLighting.cginc"
sampler3D _StationField;
float _EraGain;
float3 tpLobe(float3 uv, float k) {
    uv.x = (uv.x + k) / 6.0;
    return tex3D(_StationField, uv).rgb;
}
float3 tpField(float3 p, float3 n) {
    p.x = -p.x;
    n = normalize(n * float3(-1,1,1));
    float3 cells = float3(32,12,224);
    float3 q = (p + .185*n - float3(-7.75,-.75,-55.75)) * 2.0;
    float3 uv = (clamp(q,0,cells-1)+.5)/cells;
    float3 v = tpLobe(uv,n.x>=0?0:1)*n.x*n.x
             + tpLobe(uv,n.y>=0?2:3)*n.y*n.y
             + tpLobe(uv,n.z>=0?4:5)*n.z*n.z;
    float fade = saturate(smoothstep(6.4,8,abs(p.x))+smoothstep(51,56,abs(p.z))+
                          smoothstep(3.9,5,p.y)+smoothstep(.3,1.8,-p.y));
    float3 sky = lerp(float3(.125,.098,.082),float3(.48,.57,.73),n.y*.5+.5);
    // Standard 的间接漫反射已处于辐亮度约定，上游 irradiance 的 pi 与 Lambert 的 1/pi 抵消。
    return _EraGain * lerp(v,sky,fade);
}
inline void LightingStation_GI(SurfaceOutputStandard s, UnityGIInput data, inout UnityGI gi) {
    LightingStandard_GI(s,data,gi);
    #if defined(UNITY_PASS_FORWARDBASE) && !defined(LIGHTMAP_ON)
       gi.indirect.diffuse = tpField(data.worldPos, s.Normal) * s.Occlusion;
    #endif
}
inline half4 LightingStation(SurfaceOutputStandard s,half3 viewDir,UnityGI gi) {
    return LightingStandard(s,viewDir,gi);
}
