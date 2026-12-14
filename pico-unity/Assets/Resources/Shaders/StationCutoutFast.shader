// V5.1 fast foliage shader (Comfort/Auto/Balanced/Custom-fast only; High/Cinematic keeps StationCutout full).
// Vertex diffuse + leaf transmission, one alpha sample; the full High shader is unchanged.
// Probe evidence: disabling cutout on 2126 raised 44 -> 90 FPS (GPU 22 -> 10.6 ms); this path targets that cost.
Shader "TokyoPlatform/Astra02/CutoutFast"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.5
        _UseVertexColor ("Use Vertex Color", Float) = 0.0
        _EraGain ("Era gain", Float) = 1
        _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
        Cull [_Cull]
        ZWrite On
        ZTest LEqual
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "../../Koenji/Shaders/V4Optics.cginc"
            float4 _TPSun;
            float4 _TPEvent;
            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            half _Cutoff, _UseVertexColor, _EraGain, _Cull;
            struct A { float4 vertex:POSITION; float2 uv:TEXCOORD0; float3 normal:NORMAL; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V
            {
                float4 pos:SV_POSITION;
                float2 uv:TEXCOORD0;
                half3 diffuse:TEXCOORD1;
                half4 color:COLOR;
                UNITY_FOG_COORDS(2)
                UNITY_VERTEX_OUTPUT_STEREO
            };
            V vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                half3 n=UnityObjectToWorldNormal(v.normal);
                half sun=dot(n,_WorldSpaceLightPos0.xyz);
                half3 transmission=saturate(-sun)*half3(.095,.152,.044)*step(_Cull,.5);
                o.diffuse=(ShadeSH9(half4(n,1))+_LightColor0.rgb*(.22+.78*saturate(sun)+transmission))*(_EraGain*.78);
                o.color=half4(_UseVertexColor>.5?GammaToLinearSpace(v.color.rgb):half3(1,1,1),1);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag(V i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 c = tex2D(_MainTex, i.uv) * _Color;
                clip(c.a - _Cutoff);
                half3 lit=c.rgb*i.color.rgb*i.diffuse;
                lit = V4Resolve(lit, _TPSun.w, _TPEvent.x);
                fixed4 o = fixed4(lit, c.a);
                UNITY_APPLY_FOG(i.fogCoord, o);
                return o;
            }
            ENDCG
        }
    }
    FallBack Off
}
