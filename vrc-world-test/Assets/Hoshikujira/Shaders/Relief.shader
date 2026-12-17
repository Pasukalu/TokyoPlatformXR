Shader "Hoshikujira / Champleve"
{
    Properties{
        _Grain("Cypress",2D)="white"{}
        _Lacquer("Lacquer and foil",2D)="white"{}
        _Current("Currents",2D)="gray"{}
        _Rose("Inlaid meridian",2D)="black"{}
        _Baked("Sky masks",2D)="white"{}
        _Mirror("Below surface",Float)=0
        _Imprint("Station prints",2D)="white"{}
        _Facet("Moving props",Float)=0
    }
    SubShader{
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off
        Pass{
            CGPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma vertex vert
            #pragma fragment frag
            #include "Almanac.cginc"
            sampler2D _Grain,_Lacquer,_Rose,_Baked,_Imprint;
            half _Mirror,_Facet;
            struct In{
                float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;float2 meta:TEXCOORD1;
                half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Out{
                float4 p:SV_POSITION;float3 wp:TEXCOORD0;half3 n:TEXCOORD1;float4 uv:TEXCOORD2;
                half4 color:COLOR; UNITY_VERTEX_OUTPUT_STEREO
            };
            Out vert(In v){
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(Out,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 world=mul(unity_ObjectToWorld,v.p).xyz;
                float time=now*(1-.82*hush);
                if (abs(v.meta.x-5)<.1||abs(v.meta.x-11)<.1||abs(v.meta.x-13)<.1) {
                    float amt=v.uv.y*v.uv.y;
                    float wave=cos(world.x*2+world.z*.95+time*1.44)+.39*sin(world.y*4.7+time*2.57);
                    world.xz+=float2(.046,.018)*wave*amt*(1-.77*hush);
                    world.y+=.011*amt*cos(wave+time);
                }
                o.n=UnityObjectToWorldNormal(v.n);
                o.uv=float4(v.uv,v.meta);
                o.color=v.color;
                if (_Mirror>.5){
                    world=mirrorPos(world);
                    float k=world.y-planeY;
                    world.xz+=.015*k*float2(sin(world.y*26+now*2),sin(world.x*13+now));
                    o.n.y=-o.n.y;
                }
                o.wp=world;o.p=UnityWorldToClipPos(world);
                return o;
            }
            half4 frag(Out i):SV_Target{
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 w=i.wp;
                float3 eye=_WorldSpaceCameraPos;
                float3 v=normalize(eye-w);
                float3 n=normalize(i.n);
                if(dot(v,n)<0)n=-n;
                half type=i.uv.z;
                float2 uv=i.uv.xy;
                half id=i.uv.w;
                half3 base=i.color.rgb;
                base=base*base;
                half3 c;
                if(abs(type-3)<.4 || abs(type-10)<.4 || abs(type-14)<.4) {
                    float freq=.96+.04*sin(now*1.83+w.y+w.z*.56);
                    if (abs(type-10)<.4) freq=.48+.2*sin(dot(w,float3(1.42,.36,.037))+now*.54)+.45*dark;
                    if(type>13.5) freq=.46+.43*dark;
                    if(id>.5){
                        half active=playing(id);
                        float pulse=1.34+.59*strum(id)+.33*sin(now*2.61+w.y*3);
                        freq*=lerp(.26+.09*sin(now*2.34),pulse,active);
                    }
                    c=base*freq*1.6;
                    if(type<3.5)c+=.075*base*pow(saturate(1-abs(dot(n,v))),2);
                }
                else if(abs(type-9)<.4){
                    float haze=saturate(.3+.036*w.y);
                    c=base*lerp(half3(1.3,1,1.2),half3(.33,.53,.98),dark);
                    c+=half3(.18,.089,.147)*(1-haze)*(.68-.54*dark);
                }
                else if(type>14.5){
                    c=tex2D(_Imprint,uv).rgb*base*(.969-.13*dark);
                }
                else {
                    half wood=1-step(.25,abs(type-1));
                    half metal=1-step(.25,abs(type-2));
                    half enamel=1-step(.25,abs(type-4));
                    half leaves=1-step(.25,abs(type-5));
                    half isFloor=1-step(.25,abs(type-7));
                    half dial=1-step(.25,abs(type-6));
                    half foliage=leaves+(1-step(.25,abs(type-13)));
                    float2 ground=w.xz/40+.5;
                    half inside=step(max(abs(w.x),abs(w.z)),19.9);
                    half4 baked=tex2D(_Baked,ground);
                    float2 suv=(w.xz-w.y*sunKey.xz/sunKey.y)/40+.5;
                    float mask=tex2D(_Baked,suv).b;
                    half ao=lerp(1,max(.22,baked.r),inside*saturate(1.2-w.y));
                    half lamp=inside*baked.g;
                    half sunOcclusion=lerp(1,.20+.8*mask,inside*(1-smoothstep(.1,2.1,w.y)));
                    float2 weave=uv;
                    if(isFloor>.5||dial>.5){
                        float board=floor(w.z*4.5);
                        float shift=frac(sin(board*289.307)*1254.9);
                        weave=w.xz*float2(.286,.669)+float2(shift,shift*.725);
                        base*=.79+.31*shift;
                        wood=1;
                    }
                    half3 metalLight=goldLight;
                    half emit=0;
                    if (wood>.5){
                        half3 hinoki=tex2D(_Grain,weave).rgb;
                        float2 grainuv=frac(weave*.68)*.454+.017;
                        half3 lacquer=tex2D(_Lacquer,grainuv).rgb;
                        base*=half3(.34,.36,.40)+hinoki*half3(1.53,1.87,2.11)+lacquer*.25;
                        if(isFloor>.5){
                            float2 seam=abs(frac(float2(w.x*.312+floor(w.z*4.5)*.299,w.z*4.5))-.5);
                            float2 aa=fwidth(seam);
                            float2 gap=smoothstep(.5-float2(.002,.012)-aa*.6,.5+aa*.6,seam);
                            base*=1-.63*max(gap.x,gap.y);
                        }
                    }
                    if(dial>.5){
                        float2 rose=w.xz/9.66+.5;
                        half3 gold=tex2D(_Rose,rose).rgb;
                        metal=saturate(gold.r*1.21+gold.g*.9);
                        base=lerp(base,half3(.786,.441,.138),gold.r);
                        base=lerp(base,half3(.437,.75,.75),gold.g);
                        emit=gold.b;
                        float a=atan2(w.x,w.z);
                        emit+=gold.r*song*pow(saturate(cos(a-now*.5)),8)*.8;
                    }
                    if(abs(type-12)<.3) {
                        base*=tex2D(_Lacquer,uv).rgb;
                        metal=step(.5,uv.x)*step(.5,uv.y);
                        enamel=1-metal;
                    } else if(metal>.5||enamel>.5){
                        float2 pattern=frac(float2(w.x+w.y*.25,w.y+w.z)*.47);
                        half3 l=tex2D(_Lacquer,float2(.025+.5*metal,.528)+pattern*.44).rgb;
                        base*=.72+.61*l;
                    }
                    if(foliage>.5)base*=.56+.45*uv.y;
                    half3 ref=reflect(-v,n);
                    half up=saturate(n.y*.5+.5);
                    half diff=saturate(dot(n,sunKey));
                    half edge=pow(1-saturate(dot(n,v)),3);
                    half3 ambient=lerp(half3(.14,.093,.16),half3(.036,.045,.105),dark);
                    ambient+=lerp(half3(.125,.245,.404),half3(.071,.142,.254),dark)*up;
                    half3 main=lerp(half3(1.26,.84,.475),half3(.218,.407,.68),dark);
                    half3 pool=lamp*half3(1.15,.517,.164)*(.84+.47*dark);
                    half under=saturate(1.16-w.y*.29);
                    half3 irradiance=ambient+diff*sunOcclusion*main;
                    irradiance+=pool*(.31+under*.86);
                    irradiance+=half3(.208,.091,.064)*saturate(-n.y)*(.59+.47*lamp);
                    half3 halfV=normalize(sunKey+v);
                    half spec=saturate(dot(halfV,n));
                    half gloss=metal*.87+enamel*.44+.027+.061*wood;
                    float rough=tex2D(_Current,(w.xz+w.y*.53)*.32).b;
                    c=base*irradiance*ao;
                    half3 sun=lerp(goldLight,moonLight,dark);
                    c+=sun*gloss*pow(spec,lerp(15,76,rough))*sunOcclusion*(1.3+metal);
                    half stripe=exp2(-abs(ref.y-.039)*11);
                    c+=metal*base*(.018+.53*stripe+.29*edge)*(.63+rough);
                    c+=edge*(metal+enamel*.63)*lerp(half3(.82,.366,.099),half3(.093,.48,.52),dark)*.73;
                    c+=pow(saturate(dot(v,-sunKey)),4)*foliage*base*.87;
                    c+=foliage*base*(.34+.27*lamp);
                    c+=half3(.028,.029,.037)*edge*.31;
                    c+=pool*pow(1-saturate(n.y)*v.y,4)*(.025+.17*wood)*(.38+rough)*ao;
                    c+=emit*lerp(half3(.74,.309,.062),moonLight,dark);
                    if(id>.5)c+=palette(id)*playing(id)*(.09+.21*edge)*(.6+.55*strum(id));
                    if(abs(type-11)<.3)c+=base*.3;
                }
                float amount=type>8.5&&type<10.5?.64:.86;
                if(_Mirror>.5)return mirrorTone(fadeDistant(c,w,eye,amount),w);
                return half4(fadeDistant(c,w,eye,amount),1);
            }
            ENDCG
        }
    }
}
