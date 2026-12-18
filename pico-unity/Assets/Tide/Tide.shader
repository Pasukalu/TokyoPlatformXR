Shader "Pasukalu/TidePost" {
 Properties {
  _MainTex("Paper or atlas",2D)="white"{}
  _Mode("0 surface 1 print 2 sea 3 sky 4 post",Float)=0
  _Page("Letterpress row",Float)=0
 }
 SubShader {
  Tags{"RenderType"="Opaque" "Queue"="Geometry"}
  Pass {
   Cull Off ZWrite On
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   struct inputData { float4 vertex:POSITION; float2 uv:TEXCOORD0; float3 normal:NORMAL; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct varyingData { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 wn:TEXCOORD1; half4 color:COLOR; float3 wp:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
   sampler2D _MainTex;
   float _Mode,_Page,_TideFilmClock;
   varyingData vert(inputData v){
    varyingData o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(varyingData,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.uv=v.uv; o.color=v.color;
    if (_Mode>3.5){
      float a=v.color.r*6.283185+(_TideFilmClock>0?_TideFilmClock:_Time.y)*(.44+v.color.b*.21);
      float g=v.color.g;
      float3 dr=float3(1.09*cos(a),.3*sin(2*a)+g*.42,.29*sin(a));
      float t=a*4;float2 u=v.vertex.xy;
      v.vertex.xy=float2(u.x*cos(t)-u.y*sin(t),u.y*cos(t)+u.x*sin(t));
      v.vertex.xyz+=dr;
    }
    o.wn=UnityObjectToWorldNormal(v.normal); o.wp=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.pos=UnityObjectToClipPos(v.vertex);return o;
   }
   half4 frag(varyingData i):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float2 uv=i.uv;
    if(_Mode>3.5){
      return half4(lerp(half3(1,.72,.42),half3(1,.91,.73),i.color.b)*(.7+.3*uv.x),1);
    }
    if(_Mode>2.5)return half4(tex2D(_MainTex,uv).rgb,1);
    if(_Mode>1.5){
      float t=_TideFilmClock>0?_TideFilmClock:_Time.y;
      float2 p=uv*float2(8,21);
      float r=sin(p.y*3.6+t*1.35+sin(p.x*4+t*.72))*sin(p.x*1.44+t);
      float h=sin(p.y*8.7-t*1.86+r*3);
      float q=.015*r+.011*h;
      half3 a=tex2D(_MainTex,float2(uv.x+q*.35,.035+uv.y*.245+q)).rgb;
      half3 b=tex2D(_MainTex,float2(uv.x+q,.315+(1-uv.y)*.52+q*1.7)).rgb;
      half3 c=lerp(a,b,.27+.24*uv.y);
      float glint=smoothstep(.79,1,r*h)*(.6+uv.x);
      c+=half3(.92,.61,.29)*glint;
      return half4(c,1);
    }
    if(_Mode>.5){
      // Keep bilinear filtering on this sheet of the eleven-page letter atlas.
      if(_Page>0)uv.y=1-(_Page-clamp(uv.y,.008,.992))/11;
      return half4(tex2D(_MainTex,uv).rgb*i.color.rgb,1);
    }
    half3 n=normalize(i.wn); half3 eye=normalize(_WorldSpaceCameraPos-i.wp);
    n*=dot(eye,n)<0?-1:1;
    half3 light=normalize(half3(-.65,.8,.48));
    half f=saturate(dot(n,light));
    half rim=pow(1-saturate(dot(n,eye)),3);
    half3 H=normalize(light+eye);
    half3 tex=tex2D(_MainTex,uv).rgb;
    half metal=step(.5,uv.x)*step(.5,uv.y);
    half fibre=saturate(dot(tex,half3(.24,.68,.08)));
    half shine=pow(saturate(dot(n,H)),lerp(13.+fibre*9.,48.,metal));
    half3 c=tex*i.color.rgb*(.62+f*.71);
    c*=lerp(.955+fibre*.12,1.,metal);
    c+=half3(.93,.53,.28)*(shine*(.08+.65*metal)+rim*(.044+.28*metal));
    c+=half3(.016,.029,.048)*saturate(n.y+.33);
    if(i.color.a<.5)c=half3(1.9,1.05,.42)*i.color.rgb;
    return half4(c,1);
   }
   ENDCG
  }
 }
}
