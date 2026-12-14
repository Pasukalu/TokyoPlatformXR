Shader "Koenji/Rain" {
 Properties {  }
 SubShader {
  Tags { "Queue"="Transparent-10" "RenderType"="Transparent" }
  Pass {
   Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   #include "RailSky.cginc"
   struct A { float4 vertex:POSITION;float2 uv:TEXCOORD0;float3 n:NORMAL;half4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct V { float4 clip:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;half4 color:COLOR;UNITY_VERTEX_OUTPUT_STEREO };
   V vert(A v){
     V o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_OUTPUT(V,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
     o.clip=UnityObjectToClipPos(v.vertex);
     o.p=mul(unity_ObjectToWorld,v.vertex).xyz;o.n=UnityObjectToWorldNormal(v.n);o.uv=v.uv;o.color=v.color;
     return o;
   }
   float4 frag(V i):SV_Target{
     UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
     float2 p=i.p.xz;
     float rain=_TPWeather.y;
     float rim=1.-max(abs(i.uv.x*2.-1.),abs(i.uv.y*2.-1.));
     float mask=soft(p*.36+13.)+.29*soft(p*1.21)+.08*soft(p*6.2);
     float island=length((p-float2(-1.65,12.45))*float2(.77,.51));
     float depth=mask-.624+(1.-smoothstep(.2,1.,island))*.51+smoothstep(2.34,3.33,abs(p.x))*.087+rain*.16;
     depth-=.32*(1.-smoothstep(.13,.24,abs(abs(p.x)-2.88)));
     clip(min(depth,rim)-.002);
     float t=_Time.y;
     float2 tile=p*lerp(1.36,2.35,rain);
     float index=grain(floor(tile));
     float2 delta=frac(tile)-.5;
     float d=length(delta);
     float age=frac(t*lerp(.69,1.32,rain)+index*37.);
     float pulse=sin(117.*d-34.*age)*exp(-abs(d-age*.42)*34.)*(1.-age)*lerp(1.,1.75,rain);
     // Secondary micro-rain ring layer during active rain
     float2 tile2=p*3.1+float2(7.3,-4.1);
     float age2=frac(t*1.55+grain(floor(tile2))*19.);
     float d2=length(frac(tile2)-.5);
     float pulse2=rain*sin(96.*d2-28.*age2)*exp(-abs(d2-age2*.38)*32.)*(1.-age2);
     float2 rip=sin(float2(dot(p,float2(13.,8.)),dot(p,float2(4.,17.)))+float2(1.3,-1.8)*t);
     float3 n=normalize(float3(rip.x*.013+delta.x*(pulse+pulse2*.6)*.23,1.,rip.y*.012+delta.y*(pulse+pulse2*.6)*.23));
     float3 v=normalize(_WorldSpaceCameraPos-i.p);
     float3 r=reflect(-v,n);
     float3 sky=RiverSky(r,false);

     // Canopy roof reflection + warm glowing fluorescent tube streaks on wet water!
     float2 roof=p+r.xz*3.24/max(.04,r.y);
     float inside=(1.-smoothstep(2.72,3.33,abs(roof.x)))*(1.-smoothstep(30.,33.,abs(roof.y)));
     float joist=smoothstep(.445,.476,abs(frac(roof.y/4.)-.5));
     float dim=lerp(1.,.38,_TPWeather.z)*(1.-.81*_TPEvent.x);
     sky=lerp(sky,lerp(float3(.074,.106,.112),float3(.018,.026,.03),joist)*dim,inside*.52);

     // Station canopy fluorescent tube reflections (2026)
     if(_TPSun.w<.5)
     {
       float tubeX=exp(-pow(abs(abs(roof.x)-1.32)*7.5,2.));
       float tubeZ=smoothstep(.12,.45,abs(frac(roof.y/4.0)-.5));
       float tubeGlow=tubeX*(1.-tubeZ)*inside*lerp(.55,1.35,_TPWeather.z);
       sky+=float3(.95,.92,.82)*tubeGlow*.62*(1.-_TPEvent.x);
     }

     // 2126 shallow pool swimming koi / minnow silhouettes (3 graceful swimmers)
     float3 bed=float3(.035,.078,.066)*lerp(1.,.45,_TPWeather.z);
     if(_TPSun.w>.5)
     {
       float a1=t*.34, a2=t*.27+2.2, a3=t*.41+4.4;
       float2 f1=float2(-1.45+.75*cos(a1),12.1+.95*sin(a1*.8));
       float2 f2=float2(-1.85+.55*sin(a2),12.8+.65*cos(a2*.9));
       float2 f3=float2(-1.15+.45*cos(a3*.9),11.4+.70*sin(a3));
       float2 d1=p-f1; float2 d2=p-f2; float2 d3=p-f3;
       float koi=exp(-dot(d1,d1)*42.)+exp(-dot(d2,d2)*52.);
       float darkFish=exp(-dot(d3,d3)*64.);
       bed=lerp(bed,float3(.34,.16,.05),saturate(koi*.9)*(1.-_TPEvent.x));
       bed=lerp(bed,float3(.02,.04,.06),saturate(darkFish*.75));
     }

     float f=.075+.925*pow(1.-saturate(dot(n,v)),4.);
     float alpha=saturate(depth*10.)*smoothstep(0.,.065,rim)*(.62+.37*f);
     return float4(lerp(bed,sky,.36+.64*f),alpha);
   }
   ENDCG
  }
 }
}
