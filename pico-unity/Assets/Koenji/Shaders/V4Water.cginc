// V4 · station-space projected radiance. No camera colour, depth, screen UV or eye-shared ray.
// Four orthographic sheets per era, square-root HDR (peak 4), linear texture, +Z runs right
// except on the +X facing plate. Near-grazing rays leave the proxy gradually.
sampler2D _StationAtlas;
float4 _StationAtlas_TexelSize;
float _AtlasReady, _OpticalQuality, _Flooded;
float _TPFast; // V5.1 fast water: skips sky eval / caustics / floor+side plates (High keeps full)
float3 Plate(float2 uv,float layer,float era,float mip,float3 outside)
{
    float margin=(1.35*exp2(mip))*_StationAtlas_TexelSize.x;
    float2 fade=smoothstep(.0,.048, min(uv,1.-uv));
    float2 pad=float2(margin,8.*margin);
    uv=clamp(uv,pad,1.-pad);
    uv.y=(uv.y+layer+4.*era)*.125;
    float3 raw=tex2Dlod(_StationAtlas,float4(uv,0,mip)).rgb;
    return lerp(outside,raw*raw*4.,fade.x*fade.y*_AtlasReady);
}
float Minnow(float2 pt,float phase,float2 center,float size)
{
    float2 dir=float2(cos(phase),sin(phase));
    pt-=center+float2(.52*dir.y,-.59*dir.x);
    float2 d=float2(dot(dir,pt),dot(float2(-dir.y,dir.x),pt))/size;
    d.y+=sin(6.*d.x+_Time.y*7.)*.15*saturate(-d.x+.22);
    float body=dot(d*float2(1.,3.5),d*float2(1.,3.5));
    float tail=max(abs(d.x+1.02)-.28,abs(d.y)-saturate(-d.x-.67)*.55);
    return saturate(1.-smoothstep(.56,1.08,body)+.86*(1.-smoothstep(-.06,.06,tail)));
}
struct App { float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct Vary { float4 pos:SV_POSITION; float3 world:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
Vary vert(App a)
{
    Vary o; UNITY_SETUP_INSTANCE_ID(a); UNITY_INITIALIZE_OUTPUT(Vary,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(a.vertex);o.world=mul(unity_ObjectToWorld,a.vertex).xyz;
    return o;
}
float4 frag(Vary i):SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 w=i.world;
    float3 eye=_WorldSpaceCameraPos.xyz-w;
    float dist=max(length(eye),.0001);
    float3 v=eye/dist;
    float2 p=float2(-w.x,w.z), loc=abs(p);
    float era=step(.5,_TPSun.w),t=_Time.y;
    float rain=_TPWeather.y,night=saturate(_TPEvent.x);
    float cine=saturate(_UdonTPCine.x);
    bool deep=w.y<-.2 || _Flooded>.5;
    float wet=1.,margin=0.;
    float future=era;
#ifdef KOENJI_MOBILE
    if(_TPFront.y>.5)future=step(.5,TPFront(w,0.).x);
#endif
    if(deep){
        bool stair=loc.x<.96&&p.y< -12.&&p.y> -19.5;
        if(future<.5 || (loc.x<4.25&&loc.y<54.&&!stair))discard;
    }else{
        margin=TPWaterMargin(p);
        float pond=1.-smoothstep(.77,1.09,length((w.xz-float2(-1.47,12.12))*float2(.82,.63)));
        margin=max(margin+(rain*.092),pond*.21-.04);
        wet=smoothstep(-.019,.049,margin)*max(future,rain);
        if(wet<.006 || (loc.x<.96&&p.y< -12.&&p.y> -19.5))discard;
    }
    float2 slope=TPWaterSlope(p,deep,t);
    if(rain>.002){
        float2 cell=floor(p*1.9);
        float hs=TPNoise(cell+.29);
        float life=frac(t*.98+hs*13.);
        float2 hit=(cell+.24+.52*float2(hs,TPNoise(cell+7.7)))/1.9;
        slope+=.058*TPRing(p-hit,life,.29)*rain*(1.-smoothstep(.32,.82,life));
    }
    float shore=deep?0.:1.-smoothstep(.015,.175,margin);
    slope*=(1.-.83*smoothstep(6.,27.,dist))*(1.-.73*shore);
    float3 n=normalize(float3(-slope.x,1.,slope.y));
    float3 r=reflect(-v,n);
    float3 transmission=refract(-v,n,.7502);
    // Deeper toward the flooded rail bed, shallower beside the platform wall.
    float channel=smoothstep(4.19,5.82,loc.x);
    float waterZ=deep?lerp(.26,.82,channel):clamp(.011+margin*.29,.008,.108);
    float opticalPath=waterZ/max(.12,-transmission.y);
    float q=(_OpticalQuality>.5 && _TPFast<.5)?1.:0.;
    float2 hitFloor=w.xz+transmission.xz*opticalPath;
    float mip=clamp(log2(max(1.,dist*.108))+.32*rain+(1.-_OpticalQuality)*.95,0.,3.65);
    float3 floorColor=deep?float3(.029,.044,.035):float3(.122,.129,.132);
    if(q>.5 || deep)
        floorColor=Plate(.5+float2(hitFloor.y/128.,-hitFloor.x/16.),0.,future,mip,floorColor);
    float dim=(1.-.81*night)*(1.-.71*_TPWeather.z)*(1.-.39*_TPWeather.x);
    float3 extinction=exp(-float3(1.84,.77,.55)*opticalPath);
    float3 waterLight=float3(.032,.102,.088)*(1.-.58*rain);
    float3 bed=floorColor;
    if(q>.5){
        float caustic=TPCaustic(hitFloor,t);
        bed*=1.+(caustic-.74)*(deep?.23:.06)*(1.-rain)*(1.+1.85*cine);
        if(!deep && future>.5 && abs(w.z-12.)<2.){
            float fish=Minnow(hitFloor,t*.46,float2(-1.45,12.1),.145)
                    +Minnow(hitFloor,t*.33+2.7,float2(-1.85,12.55),.109);
            bed=lerp(bed,float3(.305,.127,.037),saturate(fish)*.76);
            bed*=1.-.72*Minnow(hitFloor,t*.37+4.,float2(-1.19,11.8),.116);
        }
    }
    bed=lerp(waterLight,bed,extinction)*dim*(1.-.19*shore);
    float tr=(3.52-w.y)/max(.025,r.y);
    float2 roof=w.xz+tr*r.xz;
    float coverage=(1.-smoothstep(3.23,3.6,abs(roof.x)))*(1.-smoothstep(30.3,32.1,abs(roof.y)))*smoothstep(.005,.056,r.y);
    float side=step(0.,r.x);
    float tf=abs((lerp(-8.9,8.9,side)-w.x)/max(.02,abs(r.x)));
    float2 facade=w.zy+tf*r.zy;
    float3 env=lerp(float3(.51,.598,.661),float3(.142,.313,.539),saturate(r.y*1.35));
#ifdef KOENJI_MOBILE
    if(q>.5 && dist<27.) {
        float3 ray=TPStation(r);
        env=TPWeatherSky(future>.5?TPSky2126(ray):TPSky2026(ray),ray,future);
    }
#else
    env=RiverSky(r,true);
#endif
    float3 sideLight=_TPFast>.5?env:Plate(.5+float2((1.-2.*side)*facade.x/128.,(facade.y-5.5)/16.),2.+side,future,mip+.28,env);
    float3 canopy=Plate(.5+float2(roof.y/128.,roof.x/16.),1.,future,mip,float3(.106,.118,.134));
    float tube=exp(-abs(abs(roof.x)-1.32)*14.)*(1.-smoothstep(.27,.40,abs(frac(roof.y*.25)-.5)));
    canopy+=float3(1.,.94,.79)*(tube*(1.-future))*(.58+_TPWeather.z);
    float3 reflected=lerp(lerp(env,sideLight,1.-smoothstep(6.8,11.8,facade.y)),canopy,coverage);
    float sun=saturate(dot(r,_TPSun.xyz));
    reflected+=float3(1.,.90,.752)*exp2(540.*(sun-1.))*(1.-coverage)*3.2*(1.-rain);
    reflected*=dim*(1.+.135*cine);
    float fresnel=.024+.957*pow(1.-saturate(dot(n,v)),4.7);
    fresnel*=1.-.33*shore;
    float a=deep?.965:saturate(.235+.83*fresnel+waterZ*.78);
    // Compensate transparent film so the hardware blend contributes exactly F of the reflected ray.
    float3 result=lerp(bed,reflected,saturate(fresnel/a));
    result=lerp(result,unity_FogColor.rgb,1.-exp2(-.00029*dist*dist));
    return float4(V4Resolve(result,future,night),wet*a);
}
