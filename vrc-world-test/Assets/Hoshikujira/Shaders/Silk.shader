Shader "Hoshikujira / Herbarium"
{
    Properties { _Leaves("Botanical plate",2D)="white"{} }
    SubShader {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off ZWrite On AlphaToMask On
        Pass{
            CGPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma vertex vert
            #pragma fragment frag
            #include "Almanac.cginc"
            sampler2D _Leaves;
            struct In {float4 p:POSITION;float2 uv:TEXCOORD0;float2 meta:TEXCOORD1;half4 c:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Out{float4 p:SV_POSITION;half3 c:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
            Out vert(In v){
                Out o;UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(Out,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 w=mul(unity_ObjectToWorld,v.p).xyz;
                float t=now*(1-.75*hush);
                float breeze=sin(dot(w.xz,float2(1.46,.80))+t*1.42)+.36*cos(w.z*2.06+t*3.23);
                float a=v.uv.y*v.meta.y*(1-.71*hush);
                w+=float3(.073,.017,.037)*breeze*a;
                float index=v.meta.x;
                o.uv=(float2(fmod(index,4),1-floor(index/4))+.003+.994*v.uv)*float2(.25,.5);
                float bright=.72+v.uv.y*.71+.21*cos(w.y*3.87+2.8*w.z)+.11*breeze;
                float3 front=normalize(_WorldSpaceCameraPos-w);
                float back=pow(saturate(dot(front,-sunKey)),3);
                float3 color=v.c.rgb*v.c.rgb;
                color*=lerp(float3(.88,.69,.63),float3(.347,.481,.73),dark);
                color*=bright+back*(1-dark)*.54;
                color+=float3(.006,.006,.014);
                o.c=color;
                o.p=UnityWorldToClipPos(w);return o;
            }
            half4 frag(Out i):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 p=tex2D(_Leaves,i.uv);
                half cut=saturate((p.a-.31)/max(fwidth(p.a),.13)+.51);
                clip(cut-.12);
                return half4(p.rgb*i.c,cut);
            }
            ENDCG
        }
    }
}
