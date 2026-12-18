Shader "Hoshikujira / Cetacea"
{
    Properties{
        _Current("Fired glaze",2D)="gray"{}
        _Mirror("Below surface",Float)=0
    }
    SubShader{
        Tags{ "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass{
            CGPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma vertex vert
            #pragma fragment frag
            #include "Almanac.cginc"
            half _Mirror;
            struct In {
                float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;float2 meta:TEXCOORD1;
                half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Out{
                float4 p:SV_POSITION;float3 wp:TEXCOORD0;float3 n:TEXCOORD1;
                float4 uv:TEXCOORD2;half4 c:COLOR;float3 local:TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            float3 flex(float3 p, float t) {
                float x=p.x;
                float turn=t*.81-x*.218;
                float tail=smoothstep(1,14,x);
                float fin=smoothstep(3,9,abs(p.z))*(1-smoothstep(3,10,x));
                float amplitude=1-.8*hush;
                p.y+=amplitude*(sin(turn)*(.18+2.2*tail)+.26*tail+sin(t*.63+p.z*.053)*1.74*fin);
                p.z+=amplitude*(cos(turn*.672)*(.24+.92*tail)+sign(p.z)*.46*fin*cos(t*.63));
                p.x+=amplitude*(.52*fin*cos(t*.63+p.z*.09)-tail*.15*sin(turn*2));
                return p;
            }
            Out vert(In v){
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(Out,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.local=v.p.xyz;
                float t=now*(1-.54*hush);
                float3 p=flex(v.p.xyz,t);
                float3 axis=abs(v.n.y)>.91?float3(1,0,0):float3(0,1,0);
                float3 right=normalize(cross(axis,v.n));
                float3 up=cross(v.n,right);
                float3 dn=cross(flex(v.p.xyz+.023*right,t)-p,flex(v.p.xyz+.023*up,t)-p);
                float3 n=UnityObjectToWorldNormal(length(dn)<.000001?v.n:normalize(dn));
                float3 w=mul(unity_ObjectToWorld,float4(p,1)).xyz;
                if(_Mirror>.5){
                    w=mirrorPos(w);n.y*=-1;
                    w.xz+=.014*(w.y-planeY)*float2(sin(w.y*18+now*2),sin(w.x*8+now));
                }
                o.p=UnityWorldToClipPos(w);o.wp=w;o.n=n;
                o.uv=float4(v.uv,v.meta);o.c=v.color;
                return o;
            }
            half4 frag(Out i):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n=i.n*rsqrt(max(.00001,dot(i.n,i.n)));
                float3 v=normalize(_WorldSpaceCameraPos-i.wp);
                n*=dot(v,n)<0?-1:1;
                float3 p=i.local;
                float type=i.uv.z;
                half3 base=i.c.rgb*i.c.rgb;
                half3 c;
                float fleck=tex2D(_Current,p.xy*.062+p.z*.024).b;
                float hair=tex2D(_Current,p.xy*.172+p.z*.039).a;
                float rim=pow(1-saturate(dot(n,v)),2.68);
                float3 ref=reflect(-v,n);
                if (abs(type-3)<.25){
                    c=base*(1.51+.28*sin(p.x*1.2+now*1.73)+song);
                }
                else {
                    half metal=1-step(.3,abs(type-2));
                    float3 key=normalize(float3(.60,.66,-.45));
                    float day=saturate(dot(n,key));
                    float a=saturate(n.y*.5+.5);
                    float glaze=.649+fleck*.53+.185*hair;
                    half3 ambient=lerp(half3(.19,.31,.53),half3(.13,.27,.492),dark);
                    ambient+=a*lerp(half3(.064,.16,.39),half3(.024,.13,.20),dark);
                    ambient+=(1-a)*half3(.135,.247,.265);
                    half3 light=lerp(half3(1.36,.82,.41),half3(.54,.74,.86),dark);
                    float edge=saturate(dot(n,sunKey));
                    c=base*glaze*(ambient+light*day);
                    c+=light*(.35+.65*metal)*pow(saturate(dot(n,normalize(v+key))),28+hair*56);
                    c+=lerp(goldLight,moonLight,dark)*(.058+edge*edge)*rim;
                    c+=half3(.043,.29,.326)*(1-a)*rim;
                    c+=metal*base*(exp2(-abs(ref.y-.12)*9)*1.77+.19);
                    if(type<.5||abs(type-4)<.3) {
                        float scale=tex2D(_Current,float2(p.x*.021+.01*now,p.z*.061+p.y*.081)).b;
                        float stream=pow(saturate(.44+.61*cos(p.y*5+.8*p.z+scale*13+p.x*.371+now*.16)),6);
                        c+=half3(.012,.256,.332)*i.uv.w*(.025+stream*.51+.36*song)*(.26+fleck);
                        c+=half3(.022,.055,.136)*(1-ref.y*ref.y)*i.uv.w;
                        c+=goldLight*pow(saturate((.38+fleck*.87)*hair*1.12),10)*.45;
                        c+=half3(.21,.088,.025)*(1-i.uv.w)*.48;
                    }
                }
                c=fadeDistant(c,i.wp,_WorldSpaceCameraPos,.36);
                if(_Mirror>.5)return mirrorTone(c,i.wp);
                return half4(c,1);
            }
            ENDCG
        }
    }
}
