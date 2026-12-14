Shader "TokyoPlatform/Astra02/Cutout"
{
    Properties
    {
        [HideInInspector] _StationX ("X", Vector) = (-1,0,0,0)
        [HideInInspector] _StationY ("Y", Vector) = (0,1,0,0)
        [HideInInspector] _StationZ ("Z", Vector) = (0,0,1,0)
        _LeafTransmission ("Leaf transmission", Range(0,1)) = 0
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
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull [_Cull]
        ZWrite On
        AlphaToMask On
        CGPROGRAM
        #pragma target 3.5
        #pragma surface surf Station fullforwardshadows exclude_path:deferred novertexlights nolightmap nodynlightmap addshadow vertex:Leaves finalcolor:KJFinal keepalpha
        #pragma multi_compile_instancing
        #define ASTRA_CUTOUT 1
        #include "StationSurface.cginc"
        ENDCG
    }
    FallBack "Standard"
}
