// ASTRA-V4. Scene-linear in, display-linear out. The target performs the only sRGB encode.
// The shoulder and exposure follow norio/optics.ts (MIT). Neutral-axis AgX spline
// adapted from V4_ToneMap_AgX. Avoid a second display transform on stacked passes.
#ifndef KOENJI_V4_OPTICS
#define KOENJI_V4_OPTICS
float _UdonTPLinearComposite;
float4 _UdonTPCine; // x = VRC cinematic quality (0 standard, 1 cinematic)
#define _TPLinearComposite _UdonTPLinearComposite
inline float V4Y(float3 c){return dot(c,float3(.23,.69,.08));}
inline float3 V4Shoulder(float3 x)
{
    x=max(x-.004,0.);
    float y=dot(x,float3(.24,.68,.08));
    x=lerp(x,y.xxx,.09*smoothstep(1.,4.,y));
    return saturate((x*(2.46*x+.04))/(x*(2.43*x+.76)+.147));
}
inline float3 V4Print(float3 scene,float era,float night,float exposure)
{
    // Neutral paper under the canopy, warm specular sunlight, cool toe in the flooded station.
    float3 c=min(96.,max(0.,scene))*exposure;
    float y=V4Y(c);
    float shade=1.-smoothstep(.035,.62,y);
    c*=lerp(float3(.954,1.006,1.054),float3(1.018,1.0,.983),era);
    c*=lerp(float3(1.,1.,1.),float3(.885,.996,1.085),shade*(1.-night));
    float3 plate=V4Shoulder(c);
    // AgX: fit the log luminance on the neutral axis, compensate density with a
    // hue-preserving ratio instead of three independent, mobile-expensive logs.
    float l=V4Y(c);
    float x=saturate((log2(max(l,.00018))+12.47393)/16.5);
    float f=saturate((((((15.5*x-40.14)*x+31.96)*x-6.868)*x+.4298)*x+.1191)*x-.00232);
    float density=pow(f,2.2);
    float3 agx=density*lerp(c/max(.00018,l),1.,smoothstep(.28,1.,density)*.88);
    plate=lerp(plate,agx,.42+.17*smoothstep(.44,1.8,l));
    float gray=V4Y(plate);
    float green=smoothstep(.012,.24,plate.g-max(plate.r,plate.b));
    float sat=lerp(.878,.912,era)-.22*green*era;
    plate=lerp(gray.xxx,plate,lerp(sat,.985,night));
    plate+=(float3(.0013,.0034,.0061)+era*float3(.0019,.0039,.0046))*
           (1.-smoothstep(0.,.26,gray))*(1.-night);
    // Cinematic: restrained film halation on real highlights only. No saturation/bloom/sharpening boost.
    float cine=saturate(_UdonTPCine.x);
    float high=smoothstep(.52,1.0,gray);
    // Filmic halation (real highlight overflow) + gentle contrast/split-tone; no exposure/saturation boost.
    plate+=cine*float3(.060,.032,.012)*high*(1.-.45*night);
    float3 film=plate*plate*(3.0-2.0*plate);
    plate=lerp(plate,film,.32*cine);
    float tone=smoothstep(.10,.72,V4Y(plate));
    plate*=lerp(float3(.972,.988,1.028),float3(1.042,1.016,.968),tone*cine);
    return saturate(plate);
}
inline float3 V4Resolve(float3 hdr,float era,float night)
{
#if defined(UNITY_PASS_FORWARDADD)
    return hdr;
#else
    if(_TPLinearComposite>.5)return hdr; // single-eye editor composite or probe capture
    return V4Print(hdr,era,night,lerp(1.08,1.15,era));
#endif
}
#endif
