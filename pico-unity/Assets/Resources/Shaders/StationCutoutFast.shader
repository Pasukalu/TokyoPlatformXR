// V5.1 fast foliage shader (Comfort/Auto/Balanced/Custom-fast only; High/Cinematic keeps StationCutout full).
// Alpha-tested, one texture sample, simple light + SH ambient + fog + V4Resolve. No AlphaToMask, no PBR maps, no wind.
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
                float3 wn:TEXCOORD1;
                half4 color:COLOR;
                UNITY_FOG_COORDS(2)
                UNITY_VERTEX_OUTPUT_STEREO
            };
            V vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.wn = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag(V i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 c = tex2D(_MainTex, i.uv) * _Color;
                if (_UseVertexColor > .5) c.rgb *= GammaToLinearSpace(i.color.rgb);
                clip(c.a - _Cutoff);
                float3 n = normalize(i.wn);
                float ndl = saturate(dot(n, _WorldSpaceLightPos0.xyz)) * .78 + .22;
                float3 lit = c.rgb * (_LightColor0.rgb * ndl + ShadeSH9(half4(n, 1))) * _EraGain * .78;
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
