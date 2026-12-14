Shader "Pasukalu/Canopy" {
 Properties {
  _MainTex("Leaf atlas",2D)="white"{}
  _Color("Leaf dye",Color)=(1,1,1,1)
  _EraGain("Era",Float)=1
 }
 SubShader {
  Tags { "Queue"="Geometry+42" "RenderType"="Opaque" }
  Pass {
   Tags{"LightMode"="ForwardBase"}
   Cull Back ZWrite On
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   #include "../Koenji/Shaders/V4Optics.cginc"
   sampler2D _MainTex; half4 _Color; half _EraGain;
   float4 _TPEvent, _TPSun;
   struct inputData {float4 vertex:POSITION; float3 normal:NORMAL;float2 uv:TEXCOORD0;half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half3 lit:TEXCOORD1;UNITY_FOG_COORDS(2) UNITY_VERTEX_OUTPUT_STEREO};
   v2f vert(inputData v) {
    v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(v2f,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv;
    half3 n=UnityObjectToWorldNormal(v.normal);
    half l=dot(n,_WorldSpaceLightPos0.xyz);
    half3 hemi=ShadeSH9(half4(n,1));
    half3 sun=(.24+.74*saturate(l)+.09*saturate(-l))*_LightColor0.rgb;
    o.lit=GammaToLinearSpace(v.color.rgb)*_Color.rgb*(hemi+sun)*(.77*_EraGain);
    UNITY_TRANSFER_FOG(o,o.pos);
    return o;
   }
   half4 frag(v2f i):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    half4 a=tex2D(_MainTex,i.uv);
    half3 base=lerp(half3(.39,.44,.23),a.rgb,saturate(a.a*1.9));
    half4 c=half4(V4Resolve(i.lit*base,_TPSun.w,_TPEvent.x),1);
    UNITY_APPLY_FOG(i.fogCoord,c);return c;
   }
   ENDCG
  }
 }
}
