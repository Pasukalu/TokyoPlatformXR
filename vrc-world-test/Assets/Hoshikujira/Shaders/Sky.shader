Shader "Hoshikujira / Orrery"
{
    Properties {
        _Chart ("Atlas of the sky",2D)="black"{}
        _Vault ("Tide oil print",2D)="black"{}
        _Current ("Marbling",2D)="grey"{}
    }
    SubShader{
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass{
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Horizon.cginc"
            struct In {float4 p:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Out {float4 p:SV_POSITION;float3 ray:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO};
            Out vert(In v){
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(Out,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.p=UnityObjectToClipPos(v.p);o.ray=v.p.xyz;return o;
            }
            half4 frag(Out i):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return half4(skyLight(i.ray,false),1);
            }
            ENDCG
        }
    }
}
