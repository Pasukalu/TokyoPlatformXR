Shader "Hoshikujira / Resonators"
{
    SubShader{
        Tags { "RenderType"="Opaque" }
        Cull Off
        Pass{
            CGPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma vertex vert
            #pragma fragment frag
            #include "Almanac.cginc"
            float4 _UdonHKDesk;
            struct In{
                float4 p:POSITION;float2 uv:TEXCOORD0;float2 meta:TEXCOORD1;float3 n:NORMAL;half4 c:COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Out{float4 p:SV_POSITION;float3 c:COLOR;float3 n:TEXCOORD0;float3 wp:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
            Out vert(In v) {
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(Out,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float type=v.meta.x,idx=v.meta.y;
                float3 w=mul(unity_ObjectToWorld,v.p).xyz;
                float3 col=v.c.rgb*v.c.rgb;
                if(type<.5){
                    float press=1-step(.33,abs(idx-_UdonHKDesk.x));
                    w.y-=.029*press;
                    col=lerp(col*.72,moonLight*1.54,press);
                } else if(type<1.5){
                    float lit=step(idx+.5,_UdonHKRead.w);
                    col=lerp(half3(.041,.082,.13),goldLight*1.47,lit);
                    col=lerp(col,half3(1,.24,.11),_UdonHKDesk.w);
                } else if(type<2.5){
                    col*=lerp(.112+.07*sin(now*2),1+strum(idx)*.74,playing(idx));
                } else if(type<3.5){
                    float f=idx<1.5?_UdonHKStars.x:idx<2.5?_UdonHKStars.y:_UdonHKStars.z;
                    col*=step(v.uv.x,f)+.07;
                }
                o.p=UnityWorldToClipPos(w);o.c=col;o.n=UnityObjectToWorldNormal(v.n);o.wp=w;return o;
            }
            half4 frag(Out i):SV_Target{
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n=normalize(i.n);
                float3 v=normalize(_WorldSpaceCameraPos-i.wp);
                half rim=pow(1-saturate(abs(dot(v,n))),2);
                return half4(i.c*(.75+.24*abs(n.y))+half3(.242,.159,.074)*rim,1);
            }
            ENDCG
        }
    }
}
