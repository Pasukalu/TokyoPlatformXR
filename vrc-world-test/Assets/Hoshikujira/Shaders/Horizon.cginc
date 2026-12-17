#ifndef HK_HORIZON
#define HK_HORIZON
#include "Almanac.cginc"
sampler2D _Chart, _Vault;
float swirl(float2 p,float t) {
    return tex2D(_Current,p*float2(.013,.06)+float2(t,0)).b;
}
half3 zodiac(float3 d,half3 sky,float2 az,half stars,float cloud){
    float3 moon=normalize(float3(.43,.37,1));
    float3 right=normalize(cross(float3(0,1,0),moon));
    float3 up=cross(moon,right);
    float2 m=float2(dot(d,right),dot(d,up));
    float face=dot(d,moon);
    float q=length(m)+step(face,0)*3;
    const float radius=.181;
    float edge=q-radius;
    float aa=clamp(fwidth(q),.0003,.005);
    half3 tint=lerp(half3(1,.663,.318),half3(.12,.82,1),dark);
    float detail=tex2D(_Current,m*1.12+.49).b;
    float detail2=tex2D(_Current,m*3.5+.49).a;
    float ocean=tex2D(_Current,m*.935+.1).a-.5;
    half disk=1-smoothstep(-aa,aa,edge);
    half lim=sqrt(saturate(1-(q*q)/(radius*radius)));
    half crater=saturate(.55+.44*detail+.42*ocean+.26*detail2);
    half3 pearl=lerp(half3(1.23,.79,.365),half3(.44,.915,1.1),dark);
    half shade=saturate(1.05-.68*lim-.28*m.y/radius+.22*m.x/radius);
    half3 body=lerp(pearl*crater,lerp(half3(.745,.256,.143),half3(.045,.128,.27),dark),
                    smoothstep(-.07,.08,-m.x*.78+m.y*.42+.095*lim+dark*.03)*.87);
    body+=tint*(shade*shade*.4+.85*exp2(-abs(edge)*480));
    sky=lerp(sky,body,disk);
    sky+=tint*(.082*exp2(-abs(edge)*13)+.17*exp2(-abs(edge)*78));
    // Orbital scale engraved on the glass, with a second inclined ellipse.
    float2 ab=float2(dot(m,float2(.905,.425)),dot(m,float2(-.425,.905)));
    float ell=length(ab*float2(.76,3.22))+step(face,0)*3;
    float aw=clamp(fwidth(ell),.0005,.006);
    half orbit=1-smoothstep(0,aw*1.25,abs(ell-.236));
    orbit+=.37*(1-smoothstep(0,aw*1.6,abs(ell-.258)));
    float scale=atan2(m.y,m.x)*60;
    float fine=min(abs(q-.202),abs(q-.217));
    float ring=(1-smoothstep(0,aa*1.3,fine))*.53;
    ring+=(1-smoothstep(0,aa*1.4,abs(q-.213)))*step(.7,cos(scale*2));
    sky+=tint*(orbit*(1-disk*step(0,ab.y))*.55+ring*.77);
    half sparkle=stars*stars;
    sky+=lerp(half3(.961,.796,.56),half3(.60,.90,1.2),dark)*
         sparkle*(.49+.28*cos(az.x*452+az.y*780+now*1.8))*(.65+dark*3)*saturate(d.y*5)*(1-cloud*.67)*(1-disk);
    return sky;
}
half3 skyLight(float3 dir,bool water){
    float3 d=normalize(dir);
    float az=atan2(d.x,d.z)*.159154943+.5;
    float elev=asin(clamp(d.y,-.999999,.999999))*.63661977;
    float2 uv=float2(az,saturate(elev*1.15));
    float h=saturate(d.y);
    half4 chart=tex2D(_Chart,uv);
    half front=saturate(dot(d,sunDir));
    float separation=length(d-normalize(float3(.52,.043,.84)));
    half3 saffron=half3(1,.512,.236);
    half3 hot=lerp(half3(.88,.282,.127),half3(.094,.143,.255),dark);
    half3 high=lerp(half3(.036,.066,.223),half3(.006,.014,.074),dark);
    half3 zenith=lerp(half3(.014,.019,.086),half3(.0025,.004,.025),dark);
    half3 bg=lerp(lerp(half3(.74,.336,.356),half3(.033,.145,.203),dark),hot,front*front);
    half3 c=lerp(bg,lerp(half3(.244,.119,.349),half3(.017,.066,.172),dark),smoothstep(-.05,.27,h));
    c=lerp(c,high,smoothstep(.105,.5,h));
    c=lerp(c,zenith,smoothstep(.37,.95,h));
    // Broken banks, with painterly highlights sampled from the project's Tide print.
    float u=abs(frac(az*2.0+.211)*2-1);
    float y=saturate(h*1.82);
    half3 tide=tex2D(_Vault,float2(.004+.99*u,.331+.656*y)).rgb;
    half filament=saturate(2.0*(tide.r-.28*tide.b));
    float clouds=saturate(.849*chart.r+.52*filament)*(1-smoothstep(.29,.61,h));
    float mount=chart.g;
    half3 purple=lerp(half3(.152,.093,.245),half3(.043,.105,.219),saturate(.45-h+front*.2));
    half3 bank=lerp(purple,half3(1.08,.42,.219),mount*mount);
    bank+=tide*half3(.37,.22,.24);
    bank=lerp(bank,lerp(half3(.012,.024,.081),half3(.066,.217,.304),mount*mount)+tide*.047,dark);
    c+=half3(.195,.139,.35)*chart.b*(.45+dark*.88);
    if(!water)c=zodiac(d,c,uv,chart.a,clouds);
    else{
        float e=length(normalize(float3(.43,.37,1))-d);
        c+=lerp(saffron,moonLight,dark)*(.53-.44*smoothstep(.158,.213,e))*(1-smoothstep(.20,.36,e));
    }
    c=lerp(c,bank,clouds*(.41+.59*(1-smoothstep(.04,.37,h))));
    c+=lerp(half3(1,.465,.073),half3(.025,.177,.25),dark)*(.74*exp2(-separation*6)+1.6*exp2(-separation*36));
    c+=half3(1,.77,.39)*(1-smoothstep(.026,.028,separation))*(1-dark);
    // Long auroral curtains quietly unfold while the orchestra is playing.
    if(!water && simple<.5) {
        float z=az*6.283185;
        float height=.44+.062*sin(z*4+now*.058)+.063*cos(z*7-now*.082)+.025*sin(z*13+now*.099);
        float y1=h-height;
        float creases=tex2D(_Current,float2(az*4+now*.002,h*.19)).b;
        float field=exp2(-abs(y1)*lerp(36,12,step(0,y1)));
        float2 wide=float2(az*2.0,h*.27);
        float t=tex2D(_Current,wide+float2(-.01*now,0)).a;
        c+=lerp(half3(.021,.68,.49),half3(.33,.09,.58),smoothstep(0,.18,y1))*
            field*(.17+creases*.81+t*.42)*(.062+dark*.34+song*.25)*saturate((1-d.z)*2.1+.08);
    }
    return lerp(c,hkHaze(0),(.82-.5*front)*(1-smoothstep(-.05,.06,d.y)));
}
#endif
