Shader "Koenji/Sky" {
 Properties {
  _V4Eddies ("Accretion turbulence", 2D) = "gray" {}
  _Sky2026 ("2026 Dusk HDR Panorama", 2D) = "black" {}
  _Sky2126 ("2126 Summer HDR Panorama", 2D) = "black" {}
  _UseHdrSky ("Use HDR Panoramas", Float) = 1.0
  _HdrExposure2026 ("2026 HDR Exposure", Float) = 0.88
  _HdrExposure2126 ("2126 HDR Exposure", Float) = 0.92
 }
 SubShader {
  Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
  Pass {
   Cull Off ZWrite Off
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #define VRC_HDR_SKY 1
   #include "UnityCG.cginc"
   #include "V4Optics.cginc"
   #include "RailSky.cginc"
   struct A { float4 vertex:POSITION;float2 uv:TEXCOORD0;float3 n:NORMAL;float4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct V { float4 clip:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float4 color:COLOR;UNITY_VERTEX_OUTPUT_STEREO };
   V vert(A v){
     V o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_OUTPUT(V,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
     o.clip=UnityObjectToClipPos(v.vertex);
     o.p=v.vertex.xyz;o.n=UnityObjectToWorldNormal(v.n);o.uv=v.uv;o.color=v.color;
     return o;
   }
   float4 frag(V i):SV_Target{
     UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
     return float4(V4Resolve(RiverSky(normalize(i.p),true),_UdonTPSun.w,_UdonTPEvent.x),1.);
   }
   ENDCG
  }
 }
}
