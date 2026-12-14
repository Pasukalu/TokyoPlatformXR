// V4-REFERENCE / Microsurface, Foliage Wind. Gradients in metres, colors linear.
#ifndef KJ_MATERIAL
#define KJ_MATERIAL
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





float V4_LagardeSpecularAO(float NoV, float ao, float roughness)
{
    return saturate(pow(max(NoV + ao, 1e-4), exp2(-16.0 * roughness - 1.0)) - 1.0 + ao);
}
float3 V4_FoliageWindOffset(float3 worldPos, float stemWeight, float timeSec, float windStrength)
{
    float s = saturate(stemWeight);
    float bend = s * s; 

    
    float gustPhase = worldPos.z * 0.21 + worldPos.x * 0.35 - timeSec * 1.48;
    float gust = 0.65 + 0.35 * sin(gustPhase);

    
    float wave   = sin(worldPos.x * 2.48 + worldPos.z * 1.76 + timeSec * 2.30);
    float ripple = sin(worldPos.z * 4.61 - timeSec * 4.10);

    float3 disp;
    disp.x = bend * (wave * 0.018 + ripple * 0.009) * gust * windStrength;
    disp.y = bend * (wave * 0.006) * windStrength;
    disp.z = bend * (0.015 * cos(worldPos.x + worldPos.z + timeSec * 2.0) + 0.012 * gust) * windStrength;
    return disp;
}
float4 _MainTex_TexelSize;
float KJCoverage(float a,float cutoff,float2 uv){
    float2 footprint=uv*_MainTex_TexelSize.zw;
    float2 dx=ddx(footprint),dy=ddy(footprint);
    float mip=max(0.,.5*log2(max(1.e-6,max(dot(dx,dx),dot(dy,dy)))));
    // Derivative of the original alpha, not a second derivative of mip.
    return saturate(.5+(a*(1.+min(.35,mip*.105))-cutoff)/max(.052,fwidth(a)));
}
void KJWeather(inout float3 a,inout float rough,float metal,float3 p,float3 ng,float rain,float future)
{
    float up=saturate(ng.y);
    float canopy=(1.-smoothstep(2.85,3.65,abs(p.x)))*(1.-smoothstep(30.,34.,abs(p.z)))*(1.-smoothstep(2.98,4.2,p.y));
    float porous=saturate((rough-.21)*1.68)*(1.-metal);
    float wet=rain*(.21+.79*up)*(1.-canopy*lerp(.9,.54,future));
    float cine=saturate(_UdonTPCine.x);
    wet=saturate(wet*(1.+.32*cine));
    a*=lerp(1.,.64+.15*saturate(a),wet*porous);
    rough=lerp(rough,.136,wet*(.51+.26*porous));
    rough=lerp(rough,.098,cine*rain*porous*.38);
    // Linear-space foliage grading also catches opaque leaf clusters, not station signs.
    float veg=smoothstep(.006,.123,a.g-max(a.r,a.b))*future*step(.22,rough)*(1.-metal);
    float lum=V4Y(a);
    a=lerp(a,lerp(lum.xxx,a*float3(.97,.85,.94),.74),veg);
}
#endif
