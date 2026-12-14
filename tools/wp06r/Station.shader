Shader "TokyoPlatform/WP06R/Station"
{
    Properties
    {
        _StationField ("Station Field", 3D) = "" {}
        _EraGain ("Era gain", Float) = 1
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        _MetallicGlossMap ("Metallic (R) Smoothness (A)", 2D) = "white" {}
        _Metallic ("Metallic", Range(0,1)) = 0.0
        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _UseMetallicGlossMap ("Use MetallicGlossMap", Float) = 0.0
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Float) = 1.0
        _OcclusionMap ("Occlusion (G)", 2D) = "white" {}
        _OcclusionStrength ("Occlusion Strength", Range(0,1)) = 1.0
        _EmissionMap ("Emission", 2D) = "white" {}
        [HDR] _EmissionColor ("Emission Color", Color) = (0,0,0,1)
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.5
        _UseAlphaCutoff ("Use Alpha Cutoff", Float) = 0.0
        _UseVertexColor ("Use Vertex Color", Float) = 0.0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200
        Cull [_Cull]

        CGPROGRAM
        #pragma surface surf Station fullforwardshadows exclude_path:deferred
        #pragma multi_compile_instancing
        #pragma target 3.5
        #include "StationField.cginc"

        sampler2D _MainTex;
        sampler2D _MetallicGlossMap;
        sampler2D _BumpMap;
        sampler2D _OcclusionMap;
        sampler2D _EmissionMap;

        fixed4 _Color;
        half _Metallic;
        half _Glossiness;
        half _UseMetallicGlossMap;
        half _BumpScale;
        half _OcclusionStrength;
        half4 _EmissionColor;
        half _Cutoff;
        half _UseAlphaCutoff;
        half _UseVertexColor;

        struct Input
        {
            float2 uv_MainTex;
            float4 color : COLOR;
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            if (_UseVertexColor > 0.5)
            {
                // 工程处于 Linear 颜色空间，mesh.colors 存储的是 sRGB 编码值，需转换回线性空间再乘
                #ifdef UNITY_COLORSPACE_GAMMA
                c.rgb *= IN.color.rgb;
                #else
                c.rgb *= GammaToLinearSpace(IN.color.rgb);
                #endif
                c.a *= IN.color.a;
            }
            if (_UseAlphaCutoff > 0.5)
            {
                clip(c.a - _Cutoff);
            }
            o.Albedo = c.rgb;
            o.Alpha = c.a;

            if (_UseMetallicGlossMap > 0.5)
            {
                fixed4 mg = tex2D(_MetallicGlossMap, IN.uv_MainTex);
                o.Metallic = mg.r;
                o.Smoothness = mg.a;
            }
            else
            {
                o.Metallic = _Metallic;
                o.Smoothness = _Glossiness;
            }

            o.Normal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);
            half occ = tex2D(_OcclusionMap, IN.uv_MainTex).g;
            o.Occlusion = lerp(1.0, occ, _OcclusionStrength);
            o.Emission = tex2D(_EmissionMap, IN.uv_MainTex).rgb * _EmissionColor.rgb;
        }
        ENDCG
    }
    FallBack "Standard"
}
