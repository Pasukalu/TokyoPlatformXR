Shader "Koenji/Sign" {
 Properties { [PerRendererData] _MainTex ("Glyph", 2D) = "white" {} }
 SubShader {
  Tags { "Queue"="Overlay+25" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Pass {
   ZWrite Off ZTest Always Cull Off Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   sampler2D _MainTex; half4 _TextureSampleAdd;
   struct A { float4 vertex:POSITION;float2 uv:TEXCOORD0;float3 n:NORMAL;half4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct V { float4 clip:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;half4 color:COLOR;UNITY_VERTEX_OUTPUT_STEREO };
   V vert(A v){
     V o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_OUTPUT(V,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
     o.clip=UnityObjectToClipPos(v.vertex);
     o.p=mul(unity_ObjectToWorld,v.vertex).xyz;o.n=UnityObjectToWorldNormal(v.n);o.uv=v.uv;o.color=v.color;
     
     return o;
   }
   half4 frag(V i):SV_Target{
     UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
     half4 c=tex2D(_MainTex,i.uv)+_TextureSampleAdd;return i.color*c;
   }
   ENDCG
  }
 }
}
