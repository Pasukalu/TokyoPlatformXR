#ifndef HK_ALMANAC
#define HK_ALMANAC
#include "UnityCG.cginc"
float4 _UdonHKTime;   // performance time, night, crescendo, local clock
float4 _UdonHKKeys;   // playing instruments, conducting lamp
float4 _UdonHKView;   // calm motion, light edition, photo, restrained glints
float4 _UdonHKArc;    // skywhale direction, children, near-flight envelope
float4 _UdonHKNotes;  // score accents
float4 _UdonHKRead;   // language, stamps, mute, record
float4 _UdonHKStars;  // individual tone variations
sampler2D _Current;
#define now (_UdonHKTime.w)
#define dark saturate(_UdonHKTime.y)
#define song saturate(_UdonHKTime.z)
#define hush saturate(_UdonHKView.x)
#define simple saturate(_UdonHKView.y)
#define beat (_UdonHKTime.x)
#define goldLight float3(1,.55,.205)
#define moonLight float3(.25,.829,1)
#define sunDir float3(.530,.199,.824)
#define sunKey float3(.572,.527,.629)
#define planeY -1.22

half3 hkHaze(half y) {
    half top=saturate(y*2.6);
    return lerp(lerp(half3(1,.435,.315),half3(.365,.18,.38),top),
                lerp(half3(.072,.165,.274),half3(.018,.034,.133),top),dark);
}
half3 fadeDistant(half3 col,float3 w,float3 eye,float amount=1) {
    float dist=length(eye-w);
    half fog=1-exp2(-max(0,dist-14)*amount*.011);
    return lerp(col,hkHaze((w.y-eye.y)/max(.001,dist)),fog);
}
half3 palette(half n) {
    return n<1.5 ? half3(.092,.87,1) : (n<2.5 ? half3(1,.51,.10) : half3(1,.18,.27));
}
half playing(half n) {
    return n<1.5 ? _UdonHKKeys.x : (n<2.5 ? _UdonHKKeys.y : n<3.5 ? _UdonHKKeys.z : _UdonHKKeys.w);
}
half strum(half n) {
    return n<1.5 ? _UdonHKNotes.x : (n<2.5 ? _UdonHKNotes.y : n<3.5 ? _UdonHKNotes.z : _UdonHKNotes.w);
}
float2 windWave(float2 p,float t){
    float2 f=tex2D(_Current,p*.029+t*float2(.0052,-.0034)).rg-.5;
    if (simple<.5) {
        f+=.67*(tex2D(_Current,p.yx*.064-t*float2(.004,.009)).gr-.5);
        f+=.43*(tex2D(_Current,p*.119+t*float2(.017,-.008)).rg-.5);
    }
    return f;
}
float3 mirrorPos(float3 w){
    w.y=planeY*2-w.y;
    return w;
}
half4 mirrorTone(half3 col,float3 reflected) {
    clip(planeY-reflected.y+.01);
    float3 eye=_WorldSpaceCameraPos;
    float3 hit=lerp(eye,reflected,saturate((eye.y-planeY)/max(.001,eye.y-reflected.y)));
    half t=tex2D(_Current,hit.xz*.09+now*.005).r;
    return half4(lerp(col,half3(.014,.08,.102),.14)*(.65+.6*t),1);
}
#endif
