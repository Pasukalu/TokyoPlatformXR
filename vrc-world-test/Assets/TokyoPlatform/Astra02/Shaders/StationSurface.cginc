#include "StationField.cginc"
sampler2D _MainTex,_MetallicGlossMap,_BumpMap,_OcclusionMap,_EmissionMap;
half4 _Color,_EmissionColor;
half _Metallic,_Glossiness,_UseMetallicGlossMap,_BumpScale,_OcclusionStrength;
half _UseVertexColor,_UseAlphaCutoff,_Cutoff,_Cull;
void Leaves(inout appdata_full v){
    if(_LeafTransmission>.001){
        float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;
        float wind=(1.+.62*_UdonTPWeather.y)*(1.-.84*_UdonTPEvent.x);
        float3 drift=V4_FoliageWindOffset(w,saturate(w.y*1.43+.035),_Time.y,wind);
        v.vertex.xyz+=mul((float3x3)unity_WorldToObject,drift);
    }
}
struct Input {
    float3 worldPos;
    float3 worldNormal;
    INTERNAL_DATA
    float2 uv_MainTex;
    float4 color:COLOR;
    float facing:VFACE;
};
void surf(Input i,inout SurfaceOutputStandard o){
    half4 c=tex2D(_MainTex,i.uv_MainTex)*_Color;
    if(_UseVertexColor>.5){
        c.rgb*=GammaToLinearSpace(i.color.rgb);
        c.a*=i.color.a;
    }
    #if defined(ASTRA_CUTOUT)
        #if defined(UNITY_PASS_SHADOWCASTER)
           clip(c.a-_Cutoff);
        #else
           c.a=KJCoverage(c.a,_Cutoff,i.uv_MainTex);
           clip(c.a-.28);
        #endif
    #else
        if(_UseAlphaCutoff>.5)clip(c.a-_Cutoff);
    #endif
    o.Albedo=c.rgb; o.Alpha=c.a;
    half4 mr=tex2D(_MetallicGlossMap,i.uv_MainTex);
    o.Metallic=_UseMetallicGlossMap>.5?mr.r:_Metallic;
    o.Smoothness=_UseMetallicGlossMap>.5?mr.a:_Glossiness;
    // Wet surface specular sheen during Tokyo Rain

    half3 n=UnpackScaleNormal(tex2D(_BumpMap,i.uv_MainTex),_BumpScale);
    if(_Cull<.5 && i.facing<0)n.z=-n.z;
    o.Normal=normalize(n);
    o.Occlusion=lerp(1,tex2D(_OcclusionMap,i.uv_MainTex).g,_OcclusionStrength);
    half nightGlow=lerp(1.0,1.65,_UdonTPWeather.z);
    o.Emission=tex2D(_EmissionMap,i.uv_MainTex).rgb*_EmissionColor.rgb*nightGlow;
    // Dual-crest temporal shockwave during 14.65s crossing (bright white-gold spark + deep cyan trail)
    float3 geoN=normalize(WorldNormalVector(i,float3(0,0,1)));
    float rough=1.-o.Smoothness;
    float3 baseColor=o.Albedo;
    KJWeather(baseColor,rough,o.Metallic,i.worldPos,geoN,_UdonTPWeather.y,_UdonTPSun.w);
    o.Albedo=baseColor;
    o.Smoothness=1.-V4_GeometricSpecularAA(normalize(WorldNormalVector(i,o.Normal)),rough,.127,.094);
    if(_UdonTPEvent.z>0. && _UdonTPWave.w>0.0001){
        // Both eras use the existing network clock. Never duplicate colliders or change the player rig.
        float3 wp=i.worldPos;
        float t=_UdonTPEvent.z;
        float3 dp=wp-float3(0.,1.54,8.);
        float radius=length(dp);
        float drift=sin(dot(dp,float3(1.63,4.12,2.09))-.74*t);
        float flakes=sin(wp.z*24.+drift*5.)*sin(wp.x*33.+wp.y*22.-t);
        float span=.72*exp(-.117*radius)+.057*drift+.029*flakes+.102;
        // Just before collapse the distant architecture burns away first.
        // After the Udon swap it condenses from infinity back towards the platform.
        float side=t<12.15?span-saturate((t-11.91)/.24):saturate((t-12.15)/2.5)-span;
        float safe=1.-smoothstep(.5,2.3,abs(wp.y)) ;
        safe*=1.-smoothstep(2.2,4.25,abs(wp.x));
        float keep=max(side,safe-.02);
        clip(keep);
        float edge=exp(-abs(side)*24.)+.74*exp(-abs(side)*99.);
        float wake=length(wp-float3(_UdonTPWave.y,1.2,_UdonTPEvent.w))-_UdonTPWave.w+drift*.33;
        o.Emission+=float3(1.,.66,.28)*edge*(.45+.28*flakes)*(1.-safe)
                   +float3(.32,.62,.77)*exp(-abs(wake)*3.6);
    }
}

void KJFinal(Input i,SurfaceOutputStandard s,inout fixed4 color)
{
#if defined(UNITY_PASS_FORWARDBASE)
    color.rgb=V4Resolve(color.rgb,_UdonTPSun.w,_UdonTPEvent.x);
#endif
#ifdef ASTRA_CUTOUT
    color.a=s.Alpha;
#endif
}
