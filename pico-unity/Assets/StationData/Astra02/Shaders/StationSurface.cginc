#include "StationField.cginc"
// UNITY-XR-V3.5：materials.ts pavingDetail / agedMetal、patina.ts agedSurface、chronology.ts timeFront、
// transit.ts 电气调制。纹理均为全局（Koenji 运行时 SetGlobalTexture）。
sampler2D _MainTex,_MetallicGlossMap,_BumpMap,_OcclusionMap,_EmissionMap,_Scuffs,_Aggregate,_Oxide,_Moss,_Litter;
half4 _Color,_EmissionColor;
half _Metallic,_Glossiness,_UseMetallicGlossMap,_BumpScale,_OcclusionStrength;
half _UseVertexColor,_UseAlphaCutoff,_Cutoff,_Cull,_Finish,_LeafKind;
float _TPFast; // V5: 0 = full cinematic surface, 1 = fast material path (Comfort/Auto/Balanced/Custom-fast)
#if defined(ASTRA_CUTOUT)
#define TP_LEAF_FAST (_TPFast)
#else
#define TP_LEAF_FAST (0.)
#endif
void Leaves(inout appdata_full v){
    if(_LeafTransmission>.001 && _TPFast<.5){
        float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;
        float wind=(1.+.62*_TPWeather.y)*(1.-.84*_TPEvent.x);
        float3 drift=V4_FoliageWindOffset(w,saturate(w.y*1.43+.035),_Time.y,wind);
        v.vertex.xyz+=mul((float3x3)unity_WorldToObject,drift);
    }
}
struct Input {
    float3 worldPos;
    float3 worldNormal;
    float2 uv_MainTex;
    float4 color:COLOR;
    float facing:VFACE;
    INTERNAL_DATA
};
void surf(Input i,inout SurfaceOutputStandard o){
    half4 raw=tex2D(_MainTex,i.uv_MainTex);
    half4 c=raw*_Color;
    if(_UseVertexColor>.5){
        c.rgb*=GammaToLinearSpace(i.color.rgb);
        c.a*=i.color.a;
    }
    #if defined(ASTRA_CUTOUT)
        #if defined(UNITY_PASS_SHADOWCASTER)
           clip(c.a-_Cutoff);
        #else
           c.a=_TPFast>.5?c.a:KJCoverage(c.a,_Cutoff,i.uv_MainTex);
           clip(c.a-.28);
        #endif
    #else
        if(_UseAlphaCutoff>.5)clip(c.a-_Cutoff);
    #endif
    o.Albedo=c.rgb; o.Alpha=c.a;
#if defined(ASTRA_CUTOUT)
    // V5.1 fast foliage: one albedo sample + lambert/specular only; skips PBR maps, field, patina, atmosphere/relief math.
    // High/cinematic keeps the full path below. This is the main 2126 GPU bottleneck (probe: cutout off = 90 FPS).
    if(_TPFast>.5){
        o.Metallic=0; o.Smoothness=.18; o.Normal=half3(0,0,1); o.Occlusion=1; o.Emission=half3(0,0,0);
        return;
    }
#endif
    half4 mr=TP_LEAF_FAST>.5?half4(0,0,0,.2):tex2D(_MetallicGlossMap,i.uv_MainTex);
    o.Metallic=TP_LEAF_FAST>.5?0:(_UseMetallicGlossMap>.5?mr.r:_Metallic);
    o.Smoothness=TP_LEAF_FAST>.5?.2:(_UseMetallicGlossMap>.5?mr.a:_Glossiness);

    half3 n=TP_LEAF_FAST>.5?half3(0,0,1):UnpackScaleNormal(tex2D(_BumpMap,i.uv_MainTex),_BumpScale);
    if(_Cull<.5 && i.facing<0)n.z=-n.z;
    o.Normal=normalize(n);
    o.Occlusion=TP_LEAF_FAST>.5?1:lerp(1,tex2D(_OcclusionMap,i.uv_MainTex).g,_OcclusionStrength);
    half nightGlow=lerp(1.0,1.65,TPV(Weather).z);
    o.Emission=TP_LEAF_FAST>.5?half3(0,0,0):tex2D(_EmissionMap,i.uv_MainTex).rgb*_EmissionColor.rgb*nightGlow;

    float3 wp=i.worldPos;
    float3 at=TPStation(wp);
    float3 worldN=normalize(WorldNormalVector(i,float3(0,0,1)));
    float3 vdx=ddx(wp),vdy=ddy(wp);

    // ---- chronology.ts timeFront：两套时代几何沿同一推进前沿互溶（先远后近 + 侵蚀噪声）
    float4 fr=TPV(Front);
    if(fr.y>.5){
        float4 f=TPFront(wp,0.);
        clip(_Era<.5?(.499999-f.x):(f.x-.5));
        o.Emission+=TPFrontGlow(f);
    }

    float3 albedo=o.Albedo; float rough=1.-o.Smoothness; float metal=o.Metallic;
    float3 slope=float3(0.,0.,0.);
    float relief=0.; float useRelief=0.;
    float2 tiles=at.xz/float2(.295,.59);
    float2 tilesW=(abs(ddx(tiles))+abs(ddy(tiles)));
    float2 tilesN=at.xz/float2(.32,.45);
    float2 tilesNW=(abs(ddx(tilesN))+abs(ddy(tilesN)));

    // ---- materials.ts pavingDetail（站台铺装：砖缝、倒角、磨损、积垢）
    if(_Finish>.5 && _Finish<1.5){
        bool nosing=abs(at.x)>3.2;
        float2 tl=nosing?tilesN:tiles;
        float2 width=min(nosing?tilesNW:tilesW,float2(.28,.28));
        float2 square=floor(tl);
        float2 g=frac(tl)-.5;
        float2 dist=.5-abs(g);
        float t=frac(52.982*frac(dot(square,float2(.06711,.5306))));
        float2 grout=1.-smoothstep(float2(.003,.001)-width*.5,float2(.009,.005)+width*.5,dist);
        float2 bevel=(1.-smoothstep(float2(.002,.002),float2(.019,.012)+width*.45,dist))*(1.-smoothstep(float2(.024,.024),float2(.097,.097),width));
        float groove=max(grout.x,grout.y);
        float scuffs=tex2D(_Scuffs,at.xz*.126).r;
        float pits=tex2D(_Aggregate,at.xz*.525).g;
        float dirt=tex2D(_Aggregate,at.xz*.089).g;
        float edgeDirt=1.-smoothstep(.0,.43,abs(abs(at.x)-3.));
        float grain=.97+clamp((pits-.108)*1.12,-.13,.21);
        float abrasion=clamp(scuffs*1.05-.05,.28,1.);
        albedo*=float3(.96,.99,1.)*(.875+.2*t)*grain*abrasion;
        albedo*=lerp(.965,1.125,smoothstep(.06,.29,dirt));
        albedo*=1.-.22*edgeDirt;
        // Attenuate sub-pixel grout as the footprint spans a whole tile.
        float resolved=1.-smoothstep(.055,.28,max(width.x,width.y));
        groove*=resolved;
        o.Occlusion*=1.-.28*groove;
        albedo*=1.-.54*groove;
        relief+=.0014*(pits-.1)*resolved;
        useRelief=1.;
        rough=clamp(rough-.105+.072*t+.35*groove+.34*abs(pits-.09)+.36*(1.-scuffs),.32,.94);
        slope=float3(sign(g.x)*bevel.x,0.,sign(g.y)*bevel.y)*.184;
    }
    // ---- materials.ts agedMetal（2026 无贴图的涂装金属：污渍、麻点、划痕）
    if(_Aged>.5){
        float3 absN=abs(worldN);
        float2 uvPaint=absN.y>.62?at.xz:float2(absN.x>.7?at.z:at.x,at.y);
        float fine=tex2D(_Aggregate,uvPaint*.78).g;
        float stains=tex2D(_Aggregate,uvPaint*float2(.21,.094)).g;
        float cracks=tex2D(_Scuffs,uvPaint*.4).r;
        float baseGrime=1.-smoothstep(.018,.51,abs(at.y));
        float patina=clamp(.86+min(.31,fine)*.84+(stains-.11)*.66,.54,1.23);
        float pitting=smoothstep(.21,.52,fine*1.2+stains*.3);
        albedo*=patina*(.74+.26*cracks);
        albedo*=1.-baseGrime*(.14+.46*stains);
        albedo=lerp(albedo,float3(.106,.056,.027),.40*pitting*(1.-metal*.6));
        o.Occlusion*=1.-.20*baseGrime*saturate(stains*2.);
        metal*=1.-.55*pitting;
        rough=clamp(rough+.25*pitting+.22*(1.-cracks),.16,.98);
    }
    // ---- patina.ts agedSurface（2126 百年侵蚀：褪色、锈蚀、苔藓、轨道与步道）
    if(_Patina>.5 && _TPFast<.5){
        float3 direction=abs(worldN);
        float2 q=direction.y>.68?at.xz:float2(direction.x>.7?at.z:at.x,-at.y);
        float elevation=abs(at.y);
        float horizontal=step(.68,direction.y);
        float atGround=1.-smoothstep(.05,.89,elevation);
        float stain=tex2D(_Erosion,q*.143).r;
        float2 skew=float2(q.x*.8-q.y*.6,q.x*.6+q.y*.8);
        float3 detail=tex2D(_Erosion,skew*.851).rgb;
        float runs=tex2D(_Erosion,q*float2(2.64,.149)).r;
        float grainWear=tex2D(_Aggregate,q*.7).r;
        float3 mossColor=tex2D(_Moss,q*.39).rgb*float3(1.08,1.77,.94);
        float3 velvet=float3(.098,.233,.019)*(.26+detail.r*.85+grainWear*2.24);
        mossColor=lerp(mossColor,velvet,.43);
        float shadeMap=stain*.58+detail.r*.35+runs*.26+.076*detail.b+.052+grainWear*.63;
        float seam=tex2D(_Erosion,q*.151).g;
        float3 rust=tex2D(_Oxide,q*float2(.445,.42)).rgb;
        float worn=smoothstep(.47,.99,shadeMap);
        float3 original=albedo;
        float solid=smoothstep(.08,.52,metal);
        float fadedL=dot(original,float3(.26,.6,.14));
        float3 faded=lerp(original,float3(fadedL,fadedL,fadedL),.43);
        faded=pow(max(faded,float3(.001,.001,.001)),float3(.84,.84,.84))*float3(.89,.93,.887);
        float corrosion=clamp(.07+.84*solid+.26*step(2.8,at.y),0.,.89);
        float paintLoss=smoothstep(.77,1.08,shadeMap+.078*solid);
        float3 scaleColor=lerp(float3(.115,.124,.103)*(grainWear*4.+.5),rust,corrosion);
        albedo=lerp(faded,scaleColor,paintLoss*.94);
        albedo*=clamp(.89+.22*grainWear+.26*detail.r-.35*worn-.25*seam,.14,1.05);
        float matGrowth=smoothstep(.92,1.21,shadeMap+atGround*.348+horizontal*.141);
        float3 pat=lerp(albedo,mossColor,matGrowth*.94);
        float xTrack=abs(at.x);
        float bankDistance=min(xTrack-4.25,8.35-xTrack);
        float trackWeight=smoothstep(.002,.03,bankDistance);
        if(trackWeight>0. && at.y< -1.07){
            float gauge=abs(xTrack-5.99);
            float3 track;
            float algae=smoothstep(.54,.87,.66*detail.r+.41*stain+.22*grainWear);
            if(abs(gauge-.5675)<.083 && at.y> -1.27){
                float3 steel=lerp(float3(.17,.062,.019),float3(.51,.24,.078),.66*detail.r+.24*detail.b);
                track=lerp(steel,rust,.48)*(.74+grainWear+.24*stain);
            }else{
                float tie=step(abs(frac(at.z/.625)-.5),.199)*step(gauge,1.045);
                float3 stone=original*float3(1.47,1.34,1.14);
                float3 timber=lerp(original*float3(1.37,1.01,.76),rust,.18)*(.58+.66*runs+.16*detail.b);
                track=lerp(stone,timber,tie);
                track=lerp(track,mossColor*float3(.94,.94,.86),algae*.72);
            }
            pat=lerp(pat,track,trackWeight);
        }
        relief=grainWear*.002+.0014*detail.r+.00085*paintLoss-seam*.002;
        metal*=.24*(1.-paintLoss);
        rough=clamp(.66+detail.r*.27-.14*solid,.47,1.);
        if(_Finish>.5 && _Finish<1.5){
            // WALKWAY：步道被落叶、苔藓与积水重新占据
            float edge=abs(at.x);
            float banks=1.-smoothstep(.21,1.23,min(edge,abs(edge-3.86)));
            float margin=TPWaterMargin(q);
            float rim=1.-smoothstep(.015,.35,abs(margin));
            float soil=stain*.57+detail.r*.46+grainWear*.69+.29*banks+.31*rim;
            float growth=smoothstep(.623,.851,soil);
            float3 duff=tex2D(_Litter,q*.364).rgb;
            float3 ground=lerp(mossColor,duff,smoothstep(.7,.95,stain)*.47);
            float pool=smoothstep(-.022,.091,margin);
            pat=lerp(original*1.27*(.57+detail.r),ground,growth*(1.-.81*pool));
            pat*=1.-.81*seam;
            rough=.9;
            relief+=.006*growth+.006*dot(pat,float3(.3,.62,.08))-.009*seam;
            relief*=1.-.7*pool;
        }
        albedo=pat; useRelief=1.;
    }
    else if(_Patina>.5)
    {
        // V5 fast patina: keeps rust/moss/faded palette with ~6 samples instead of the full 13+ and skips track micro-detail.
        float3 ad=abs(worldN);
        float2 q=ad.y>.68?at.xz:float2(ad.x>.7?at.z:at.x,-at.y);
        float stain=tex2D(_Erosion,q*.143).r;
        float3 detail=tex2D(_Erosion,q*.851).rgb;
        float grainWear=tex2D(_Aggregate,q*.7).r;
        float3 mossColor=tex2D(_Moss,q*.39).rgb*float3(1.08,1.77,.94);
        float3 rust=tex2D(_Oxide,q*float2(.445,.42)).rgb;
        float solid=smoothstep(.08,.52,metal);
        float fadedL=dot(albedo,float3(.26,.6,.14));
        float3 faded=lerp(albedo,float3(fadedL,fadedL,fadedL),.43);
        faded=pow(max(faded,float3(.001,.001,.001)),float3(.84,.84,.84))*float3(.89,.93,.887);
        float corrosion=clamp(.07+.84*solid+.26*step(2.8,at.y),0.,.89);
        float shade=stain*.58+detail.r*.35+grainWear*.63;
        float paintLoss=smoothstep(.77,1.08,shade+.078*solid);
        float3 scaleColor=lerp(float3(.115,.124,.103)*(grainWear*4.+.5),rust,corrosion);
        albedo=lerp(faded,scaleColor,paintLoss*.94);
        albedo*=clamp(.89+.22*grainWear+.26*detail.r,.14,1.05);
        float atGround=1.-smoothstep(.05,.89,abs(at.y));
        float matGrowth=smoothstep(.92,1.21,shade+atGround*.348+step(.68,ad.y)*.141);
        albedo=lerp(albedo,mossColor,matGrowth*.94);
        metal*=.24*(1.-paintLoss);
        rough=clamp(.66+detail.r*.27-.14*solid,.47,1.);
        relief=.0022*(grainWear+.55*detail.r)*matGrowth;
        useRelief=1.;
        o.Occlusion*=1.-.18*matGrowth*atGround;
        if(_Finish>.5 && _Finish<1.5)
        {
            float growth=smoothstep(.60,.86,shade+atGround*.25);
            float3 ground=lerp(mossColor,tex2D(_Litter,q*.364).rgb,.35);
            albedo=lerp(albedo,ground,growth*.82);
            rough=.9;
        }
    }
    // Derive height gradient in world space before projecting into the existing TBN.
    float3 rx=cross(vdy,worldN),ry=cross(worldN,vdx);
    float det=dot(vdx,rx);
    float3 grad=sign(det)*(ddx(relief)*rx+ddy(relief)*ry)/max(abs(det),.0000001);
    float3 delta=float3(-slope.x,slope.y,slope.z)-grad*useRelief;
    delta*=rsqrt(1.+dot(delta,delta)*4.);
    float3 tangent=WorldNormalVector(i,float3(1,0,0));
    float3 bitangent=WorldNormalVector(i,float3(0,1,0));
    o.Normal=normalize(o.Normal+float3(dot(delta,tangent),dot(delta,bitangent),0));
    KJWeather(albedo,rough,metal,wp,worldN,_TPWeather.y,_Era);
    float3 bumped=normalize(WorldNormalVector(i,o.Normal));
    o.Smoothness=1.-V4_GeometricSpecularAA(bumped,saturate(rough),.102,.083);
#if defined(ASTRA_TRANSPARENT)
    // Grazing-angle glass, using each eye's world-space view.
    float facing=saturate(abs(dot(bumped,normalize(_WorldSpaceCameraPos.xyz-wp))));
    float rim=1.-facing;
    o.Alpha=lerp(o.Alpha,1.,.34*rim*rim*rim*rim);
#endif
    o.Albedo=albedo;o.Metallic=metal;
    // ---- transit.ts：穿越期间电气照明的断电与应急灯调制
    float4 tr=TPV(Transit);
    if(tr.x>=0. && TPV(Front).w<.5){
        float delay=clamp((at.z-tr.w)*.021,-.53,.61);
        float power=smoothstep(.52,.596,tr.x-delay)*(1.-smoothstep(TP_COLLAPSE+.28,TP_COLLAPSE+.38,tr.x+delay*.78));
        o.Emission*=TPElectrical(at,power);
    }
    // 双峰时间冲击波（项目扩展；原版为屏幕空间折射脉冲）
    if(TPV(Wave).w>0.0001){
        float d=length(wp-float3(TPV(Wave).y,1.2,TPV(Event).w));
        d+=.38*sin(dot(wp,float3(1.6,4.2,2.1)))+.085*sin(wp.z*23.);
        float delta=d-TPV(Wave).w;
        float lead=exp(-delta*delta*2.4);
        float trail=saturate(1.-abs(delta+.85)*.58);
        o.Emission+=half3(.88,.96,1.0)*lead*1.45+half3(.18,.68,.95)*trail*trail*1.15;
    }
}

void KJFinal(Input i,SurfaceOutputStandard s,inout fixed4 color)
{
#if defined(UNITY_PASS_FORWARDBASE)
    color.rgb=V4Resolve(color.rgb,_TPSun.w,_TPEvent.x);
#endif
#ifdef ASTRA_CUTOUT
    color.a=s.Alpha;
#endif
}
