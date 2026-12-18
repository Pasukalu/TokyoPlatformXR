Shader "Hoshikujira / Foxfire"
{
    Properties { _Flow ("Drift type",Float)=0 }
    SubShader {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+31" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend One One
        Pass{
            CGPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma vertex vert
            #pragma fragment frag
            #include "Almanac.cginc"
            float _Flow;
            struct In{
                float4 p:POSITION;float2 uv:TEXCOORD0;float2 meta:TEXCOORD1;half4 c:COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Out{
                float4 p:SV_POSITION;half3 c:COLOR;float3 uv:TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Out vert(In i) {
                Out o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_OUTPUT(Out,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 w=mul(unity_ObjectToWorld,i.p).xyz;float size=i.meta.x;
                float t=now*(1-.85*hush);
                float seed=dot(i.p.xyz,float3(71.32,4.13,3.27));
                float pulse=.61+.39*sin(t*1.54+seed);
                float bright=1;
                if(_Flow>.5){
                    if(_Flow<1.5){
                        w+=float3(.36*cos(seed+t*.36),.44*sin(seed+t*.49),.52*sin(seed-t*.40));
                        bright=pulse*pulse*(.8+dark*.52+song*.51);
                        size*=.74+pulse*.59;
                    }
                    else if(_Flow<2.5){
                        float k=frac(t*.071+seed*.029);
                        w+=float3(1.1*cos(seed+t*.18),k*15-4,sin(seed+t*.27));
                        bright=smoothstep(0,.26,k)*(1-smoothstep(.72,1,k))*(dark*.58+song)*(.54+pulse*.25);
                    } else {
                        float k=frac(t*.061+seed*.71);
                        w.x+=k*21;
                        w.y+=sin(k*6.283+seed)*2.4;
                        w.z+=k*3;
                        bright=sin(k*3.14159)*(.21+song*.8);
                    }
                }
                float d=distance(_WorldSpaceCameraPos,w);
                float3 p=mul(UNITY_MATRIX_V,float4(w,1)).xyz;
                p.z+=min(.41,size*.45);
                p.xy+=size*i.uv;
                o.p=mul(UNITY_MATRIX_P,float4(p,1));
                o.uv=float3(i.uv,i.meta.y);
                o.c=i.c.rgb*i.c.rgb*i.c.a*bright*smoothstep(.02,.79,d)*lerp(1,.52,hush);
                return o;
            }
            half4 frag(Out i):SV_Target{
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv=abs(i.uv.xy);
                float r=dot(uv,uv);
                half h=exp2(-r*7.8)*.48+exp2(-r*51)*.47+exp2(-r*448)*.81;
                float a=exp2(-min(uv.x,uv.y)*119-max(uv.x,uv.y)*5.1);
                h+=i.uv.z*a;
                return half4(i.c*h*saturate(1-r),0);
            }
            ENDCG
        }
    }
}
