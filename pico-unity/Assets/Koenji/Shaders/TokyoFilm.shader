Shader "Koenji/Film" {
 Properties {
  _MainTex ("", 2D) = "" {}
  _Beams ("", 2D) = "" {}
  _AOTex ("", 2D) = "" {}
  _Blur0 ("", 2D) = "" {}
  _Blur1 ("", 2D) = "" {}
  _Blur2 ("", 2D) = "" {}
  _Blur3 ("", 2D) = "" {}
  _Blur4 ("", 2D) = "" {}
 }
 SubShader {
  Cull Off ZWrite Off ZTest Always
  CGINCLUDE
  #pragma target 3.5
  #include "UnityCG.cginc"
  #include "TokyoPort.cginc"
  #include "V4Optics.cginc"
  sampler2D _CameraDepthTexture;
  float2 _Texel, _Px;
  float _First, _Exposure, _Abandoned, _Motion, _Delta, _AO, _LensWarp, _CA, _MB, _Shafts;
  float _FrontZ, _TrainLength, _TrainSpeed;
  float4x4 _PrevVP;
  float3 _SunDirW;
  struct A { float4 vertex:POSITION;float2 uv:TEXCOORD0; };
  struct V { float4 clip:SV_POSITION;float2 uv:TEXCOORD0;float4 pos:TEXCOORD1; };
  V vert(A v){ V o; o.clip=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.pos=o.clip; return o; }
  // optics.ts reconstruct.point：深度缓冲 → 视空间位置
  float3 Point(float2 uv){
    float z=LinearEyeDepth(tex2D(_CameraDepthTexture,uv).r);
    return float3((uv*2.-1.)*z/float2(unity_CameraProjection[0][0],unity_CameraProjection[1][1]),-z);
  }
  ENDCG

  // ---------- optics.ts downsample（13 抽头；首级阈值）----------
  Pass {
   Name "Down"
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   sampler2D _MainTex;
   float3 Tap(V i,float2 offset){
     float3 c=tex2D(_MainTex,i.uv+offset*_Texel).rgb;
     if(_First>0.)c=max(min(c,float3(9.,9.,9.))-float3(.69,.69,.69),0.);
     return c;
   }
   float4 frag(V i):SV_Target{
     float3 total=4.*Tap(i,float2(0.,0.));
     for(int k=0;k<4;k++){
       float2 d=float2(k>=2?-1.:1.,k%2==0?-1.:1.);
       total+=2.*Tap(i,d*.95)+Tap(i,d*2.16);
     }
     return float4(total/16.,1.);
   }
   ENDCG
  }

  // ---------- optics.ts shafts（体积光；可见性改用解析雨棚/列车遮挡）----------
  Pass {
   Name "Shafts"
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #ifndef SHAFT_STEPS
   #define SHAFT_STEPS 24
   #endif
   float4 frag(V i):SV_Target{
     float3 p=Point(i.uv);
     float3 rayW=mul((float3x3)unity_CameraToWorld,p);
     float d=min(39.,length(rayW));
     float3 view=normalize(rayW);
     float3 viewS=TPStation(view);
     float3 startS=TPStation(_WorldSpaceCameraPos);
     float3 sunS=TPStation(_TPSun.xyz);
     float3 stepS=viewS*d/float(SHAFT_STEPS);
     float3 at=startS+stepS*TPNoise(i.pos.xy);
     float lit=0.;
     for(int k=0;k<SHAFT_STEPS;k++){
       lit+=TPSunVisible(at,sunS,_TPTrain.x,_TPTrain.y,_TPTrain.z>.5);
       at+=stepS;
     }
     float phase=1./(.056+max(0.,1.-dot(viewS,sunS)));
     float fog=(lit/float(SHAFT_STEPS))*d*(.00052+.00040*phase);
     return float4(fog*lerp(float3(1.,.557,.187),float3(.94,.98,.89),_Abandoned),1.);
   }
   ENDCG
  }

  // ---------- optics.ts ambientOcclusion（接触阴影；可半分辨率）----------
  Pass {
   Name "AO"
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #ifndef AO_TAPS
   #define AO_TAPS 18
   #endif
   float4 frag(V i):SV_Target{
     float3 p=Point(i.uv);
     if(-p.z>40.)return float4(1.,1.,1.,1.);
     float3 a=Point(i.uv+float2(_Px.x,0.))-p;
     float3 b=p-Point(i.uv-float2(_Px.x,0.));
     float3 c=Point(i.uv+float2(0.,_Px.y))-p;
     float3 d=p-Point(i.uv-float2(0.,_Px.y));
     float3 normal=normalize(cross(abs(a.z)<abs(b.z)?a:b,abs(c.z)<abs(d.z)?c:d));
     float angle=6.283*TPNoise(i.pos.xy);
     float2 dir=float2(cos(angle),sin(angle));
     float occ=0.;
     float r=min(128.,.38/(-p.z*_Px.y));
     for(int j=0;j<AO_TAPS;j++){
       float t=(float(j)+.5)/float(AO_TAPS);
       float2 tap=i.uv+floor(dir*(1.5+r*t*t)+.5)*_Px;
       float3 v=Point(tap)-p;
       float dist=length(v);
       float horizon=max(0.,dot(normal,v)/max(dist,.0001)-.075);
       occ+=horizon*max(0.,1.-dist*dist*3.);
       dir=float2(-.73737*dir.x-.67549*dir.y,.67549*dir.x-.73737*dir.y);
     }
     return float4(clamp(1.-occ*(2.304/float(AO_TAPS)),.34,1.),0.,0.,1.);
   }
   ENDCG
  }

  // ---------- optics.ts cameraFilm（镜头畸变/色差/穿越脉冲/运动模糊/泛光/体积光/日晕/暗角/肩部色调映射/分级/颗粒）----------
  Pass {
   Name "Film"
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   sampler2D _MainTex,_Beams,_AOTex,_Blur0,_Blur1,_Blur2,_Blur3,_Blur4;
   // 快门区间重投影；行驶列车按物体速度单独补偿
   float3 Expose(float2 uv,float3 position,float3 center){
     float3 world=mul(unity_CameraToWorld,float4(position,1.)).xyz;
     bool onCar=_Abandoned<.5&&abs(world.x+5.99)<1.55&&world.z<_FrontZ&&world.z>_FrontZ-_TrainLength&&world.y>-.9&&world.y<3.99;
     if(onCar)world.z-=_TrainSpeed*_Delta;
     float4 before=mul(_PrevVP,float4(world,1.));
     float2 velocity=uv-(before.xy/before.w*.5+.5);
     float2 smear=velocity*min(.72,.006/max(.001,_Delta))*_MB;
     float extent=length(smear/_Px);
     if(extent<1.||before.w<.01)return center;
     smear*=min(1.,11./extent);
     float3 sum=float3(0.,0.,0.);float n=0.;
     for(int k=-3;k<=3;k++){
       float2 q=uv+smear*(float(k)*.16667);
       float w=1.-smoothstep(.01,.15,abs(Point(q).z/position.z-1.));
       sum+=tex2Dlod(_MainTex,float4(q,0,0)).rgb*w;n+=w;
     }
     return lerp(center,sum/max(n,1.),.76*smoothstep(1.,3.5,extent));
   }
   float3 Sunlight(float2 uv,float3 sunUV){
     if(sunUV.z<.01||max(abs(sunUV.x-.5),abs(sunUV.y-.5))>.49)return float3(0.,0.,0.);
     float amount=0.;
     for(int k=0;k<5;k++){
       float2 tap=float2(cos(float(k)*1.257),sin(float(k)*1.257));
       amount+=.2*step(.999992,tex2Dlod(_CameraDepthTexture,float4(sunUV.xy+tap*.004,0,0)).r);
     }
     float2 r=(uv-sunUV.xy)*float2(_Px.y/_Px.x,1.);
     float l=length(r);
     float a=atan2(r.y,r.x);
     float star=pow(abs(cos(a*5.+.325)),68.)*exp(-47.*l);
     float2 ghost=uv-.5+(sunUV.xy-.5)*.64;
     float ring=smoothstep(.048,.072,length(ghost))*(1.-smoothstep(.072,.085,length(ghost)));
     float3 halo=float3(1.,.462,.104)*(.128*exp(-4.9*l)+.52*exp(-24.*l))+float3(1.,.77,.47)*star*3.4;
     return (halo+float3(.002,.003,.001)*ring)*amount;
   }
   float3 Shoulder(float3 x){
     x=max(x-float3(.004,.004,.004),0.);
     float y=dot(x,float3(.24,.68,.08));
     x=lerp(x,float3(y,y,y),.09*smoothstep(1.,4.,y));
     float3 f=(x*(2.46*x+.04))/(x*(2.43*x+.76)+.147);
     return clamp(f,0.,1.);
   }
   float4 frag(V i):SV_Target{
     float2 lens=i.uv*2.-1.;
     float r2=dot(lens,lens);
     float2 warped=lens*lerp(1.,.935+.032*r2,_LensWarp);
     float2 uv=.5+.5*warped;
     float2 ca=warped*r2*(.00037+.00014*_Motion)*_CA;
     float4 transit=_TPTransit;
     float night=transit.y;
     float pulse=0.;
     float3 sv=mul((float3x3)unity_WorldToCamera,_SunDirW);
     float sw=-sv.z;
     float3 sunUV=float3(.5+.5*sv.xy*float2(unity_CameraProjection[0][0],unity_CameraProjection[1][1])/max(sw,.0001),sw>.01?1.:0.);
     if(transit.x>0.){
       float beat=transit.x-TP_REVEAL;
       float snap=transit.x-TP_COLLAPSE;
       float age=beat>6.?snap:beat;
       float2 source=sunUV.z>.04?clamp(sunUV.xy,float2(-.3,-.3),float2(1.3,1.3)):float2(.5,.5);
       float2 radial=uv-source;
       float r=length(radial*float2(_Px.y/_Px.x,1.));
       float wave=(r-age*2.76)*11.;
       pulse=smoothstep(-.16,.012,age)*exp(-max(0.,age)*6.8);
       float shell=exp(-abs(wave))*smoothstep(-.04,.06,age)*(1.-smoothstep(.27,.82,age));
       uv+=.024*radial*shell*_LensWarp+.011*pulse*lens*_LensWarp-.008*transit.z*lens*_LensWarp;
       ca+=(.008*radial*shell+.003*pulse*lens)*_CA;
     }
     float3 pixel=float3(tex2D(_MainTex,uv+ca).r,tex2D(_MainTex,uv).g,tex2D(_MainTex,uv-ca).b);
     float3 p=Point(uv);
     if(_MB>0.)pixel=Expose(uv,p,pixel);
     if(_AO>.5&&_Abandoned<.5){
       float ao=tex2D(_AOTex,uv).r;
       pixel*=lerp(ao,1.,smoothstep(.35,1.,dot(pixel,float3(.33,.33,.33))));
     }
     float3 flare=.25*tex2D(_Blur0,uv).rgb+.23*tex2D(_Blur1,uv).rgb+.22*tex2D(_Blur2,uv).rgb+.3*tex2D(_Blur3,uv).rgb+.35*tex2D(_Blur4,uv).rgb;
     float3 beams=tex2D(_Beams,uv).rgb*_Shafts;
     float voidMask=0.;
     if(night>.0){
       float3 view=normalize(mul((float3x3)unity_CameraToWorld,p));
       float3 center=normalize(TPSunDusk()+float3(.041,.061,.03)*transit.z);
       voidMask=night*(1.-smoothstep(.099,.143,length(TPStation(view)-center)/max(.001,transit.z)));
     }
     pixel+=(1.-.94*voidMask)*((.105+.046*night-.042*_Abandoned)*flare+beams*lerp(float3(1.-.18*_Abandoned,1.-.18*_Abandoned,1.-.18*_Abandoned),float3(.42,.17,.074)*transit.z,night));
     pixel+=(1.-night)*Sunlight(uv,sunUV)*lerp(float3(1.,1.,1.),float3(.71,1.26,2.1),_Abandoned)+pulse*float3(.19,.154,.102);
     pixel*=1.-(.204-.095*_Abandoned)*r2*_LensWarp;
     float3 film=V4Print(pixel,_Abandoned,night,_Exposure);
     float grain=TPNoise(i.pos.xy+frac(_Time.y*13.)*243.)-.5;
     film+=grain*.006*(1.-V4Y(film));
     return float4(saturate(film),1.);
   }
   ENDCG
  }
 }
}
