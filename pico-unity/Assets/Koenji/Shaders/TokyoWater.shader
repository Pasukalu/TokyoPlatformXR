Shader "Koenji/Water"
{
 Properties {
  _StationAtlas ("Station radiance", 2D)="black"{}
  _AtlasReady ("Projection active", Float)=0
  _OpticalQuality ("Detailed shallows", Float)=1
  _Flooded ("Track", Float)=0

 }
 SubShader {
  Tags { "Queue"="Transparent-80" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Pass {
   Cull Off ZTest LEqual ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   #include "V4Optics.cginc"
   #define KOENJI_MOBILE 1
   #include "TokyoPort.cginc"
   #include "V4Water.cginc"
   ENDCG
  }
 }
 FallBack Off
}
