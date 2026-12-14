Shader "Koenji/Car" {
 Properties { }
 SubShader {
  Tags { "Queue"="Geometry" "RenderType"="Opaque" }
  Pass {
   Cull Back ZWrite On
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   #include "V4Optics.cginc"
   #include "TokyoPort.cginc"

   // V3.6 E233-0 Chuo Rapid Shader (Brushed Stainless Anisotropy + Deep Lit Cabin + Tinted UV Glass)
   // Vertex color alpha material IDs:
   //   [0.92..1.00] Brushed stainless steel body (horizontal grain + vertical anisotropic highlight)
   //   [0.76..0.88] Painted livery / rubber / bogie / burgundy seat fabric (satin-matte)
   //   [0.58..0.72] JR UV-cut tinted double-pane glass (alpha ~0.65)
   //   [0.34..0.52] Recessed warm-lit cabin interior (walls, straps, ads, floor — NO HDR blow-out!)
   //   [0.00..0.24] True emissives (headlights, taillights, LED destination sign, ceiling tubes, LCDs)

   struct A {
     float4 vertex : POSITION;
     float2 uv     : TEXCOORD0;
     float3 n      : NORMAL;
     float4 color  : COLOR;
     UNITY_VERTEX_INPUT_INSTANCE_ID
   };

   struct V {
     float4 clip  : SV_POSITION;
     float3 p     : TEXCOORD0;
     float3 n     : TEXCOORD1;
     float3 lp    : TEXCOORD2;
     float4 color : COLOR;
     UNITY_VERTEX_OUTPUT_STEREO
   };

   V vert(A v) {
     V o;
     UNITY_SETUP_INSTANCE_ID(v);
     UNITY_INITIALIZE_OUTPUT(V, o);
     UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
     o.clip  = UnityObjectToClipPos(v.vertex);
     o.p     = mul(unity_ObjectToWorld, v.vertex).xyz;
     o.n     = UnityObjectToWorldNormal(v.n);
     o.lp    = v.vertex.xyz;
     o.color = v.color;
     return o;
   }

   float4 frag(V i) : SV_Target {
     UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
     float3 Vdir = normalize(_WorldSpaceCameraPos - i.p);
     float3 N    = normalize(i.n);
     float3 Ldir = normalize(_TPSun.xyz);
     float3 Rdir = reflect(-Vdir, N);
     float3 Hdir = normalize(Vdir + Ldir);

     float3 c = i.color.rgb;
     float  a = i.color.a;

     float ndl = saturate(dot(N, Ldir));
     float ndv = saturate(dot(N, Vdir));
     float fresnel = pow(1.0 - ndv, 4.2);

     float dim = lerp(1.0, 0.36, _TPWeather.z) * (1.0 - 0.86 * _TPEvent.x);
     float rainWet = saturate(_TPWeather.y);
     float3 amb = lerp(float3(0.11, 0.095, 0.088), float3(0.44, 0.52, 0.68), N.y * 0.5 + 0.5);
     float3 sunCol = TPV(SunCol).rgb;
     float3 reflected = TPSkyW(Rdir);

     // Material masks from vertex alpha
     float isSteel    = smoothstep(0.89, 0.94, a);
     float isGlass    = saturate(1.0 - abs(a - 0.65) * 8.0);
     float isInterior = smoothstep(0.28, 0.35, a) * (1.0 - smoothstep(0.51, 0.57, a));
     float isEmissive = 1.0 - smoothstep(0.20, 0.27, a);

     // 1) Horizontal brushed stainless steel micro-grain & vertical anisotropic highlight
     float brush = 0.965 + 0.035 * sin(i.lp.y * 290.0 + sin(i.lp.z * 9.0) * 1.4);
     float seam  = 1.0 - 0.08 * smoothstep(0.96, 1.0, abs(cos(i.lp.z * 0.6283185))); // subtle 5m car panel seam
     float3 refAxis = abs(N.z) < 0.92 ? float3(0.0, 0.0, 1.0) : float3(1.0, 0.0, 0.0);
     float3 T_car = normalize(refAxis - N * dot(N, refAxis));
     float3 B_car = cross(N, T_car);
     float ToH = dot(T_car, Hdir);
     float BoH = dot(B_car, Hdir);
     float NoH = saturate(dot(N, Hdir));
     // Stretched vertical anisotropic highlight across horizontal stainless brushing
     float anisoSpec = exp(-((ToH * ToH) * 95.0 + (BoH * BoH) * 14.0)) * ndl * (1.0 - 0.55 * _TPWeather.x);
     float isoSpec   = pow(NoH, lerp(28.0, 96.0, rainWet)) * 0.28 * ndl;

     // Subtle canopy cold-cyan overhead reflection band on upper stainless skin
     float canopyTube = exp(-pow(abs(Rdir.y - 0.34), 2.0) * 28.0) * (1.0 - 0.8 * _TPEvent.x);
     float3 steelRefl = reflected * (0.22 + 0.42 * fresnel) + float3(0.35, 0.52, 0.58) * canopyTube * 0.16;

     // Base painted / rubber / matte surface
     float3 baseLit = c * (amb * 0.52 + 0.68 * ndl * sunCol) * dim
                    + (0.04 + 0.16 * fresnel + 0.14 * rainWet * fresnel) * reflected
                    + sunCol * isoSpec * dim * (0.25 + 0.45 * rainWet);

     // Brushed stainless steel override
     float3 steelLit = (c * brush * seam) * (amb * 0.42 + 0.58 * ndl * sunCol) * dim
                     + steelRefl * (0.62 + 0.25 * rainWet)
                     + sunCol * anisoSpec * 0.62 * dim;

     float3 paint = lerp(baseLit, steelLit, isSteel);

     // 2) Tinted JR UV-cut double-pane glass (rich dark green-slate tint + subtle warm interior glow)
     float vertGrad = saturate((i.lp.y - 0.85) * 0.85);
     float3 cabinWarm = float3(0.32, 0.26, 0.18) * lerp(0.55, 1.55, _TPWeather.z) * (1.0 - 0.72 * _TPEvent.x) * (0.55 + 0.45 * vertGrad);
     float3 glassCol = c * (amb * 0.38 + 0.24 * ndl * sunCol) * dim
                     + cabinWarm
                     + reflected * (0.24 + 0.56 * fresnel) * lerp(0.85, 0.55, _TPWeather.z);
     paint = lerp(paint, glassCol, isGlass);

     // 3) Deep warm-lit cabin interior (soft vertical ceiling-light falloff + recessed depth AO!)
     // Recessed geometry sits from local x = -1.36 inward toward -0.70, giving natural depth shading.
     float depthAO   = lerp(0.86, 1.04, saturate((abs(i.lp.x) - 0.72) * 1.55));
     float ceilGrad  = lerp(0.82, 1.24, saturate((i.lp.y - 0.10) * 0.52));
     float3 cabinLight = float3(1.24, 1.12, 0.94) * lerp(0.92, 1.18, _TPWeather.z) * (1.0 - 0.65 * _TPEvent.x);
     float3 interiorCol = c * cabinLight * depthAO * ceilGrad + c * (ndl * 0.18 * sunCol * dim);
     paint = lerp(paint, interiorCol, isInterior);

     // 4) True Emissives (headlights, taillights, LED destination matrix, ceiling lamps, route LCDs)
     float3 emCol = c * lerp(1.85, 2.75, _TPWeather.z) * (1.0 - 0.78 * _TPEvent.x);
     paint = lerp(paint, emCol, isEmissive);

     // Gentle soft highlight rolloff so XR (allowHDR=false) never clips into harsh white blocks
     paint = paint / (1.0 + 0.18 * paint);
     return float4(V4Resolve(paint,_TPSun.w,_TPEvent.x),1.);
   }
   ENDCG
  }
 }
}
