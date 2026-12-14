Shader "Koenji/Sunbeams"
{
    Properties
    {
        [HDR] _BeamColor2026 ("2026 Dusk Beam Color", Color) = (1.0, 0.62, 0.28, 0.11)
        [HDR] _BeamColor2126 ("2126 Noon Beam Color", Color) = (0.94, 0.99, 0.88, 0.095)
        _Era ("Era (0=2026, 1=2126)", Range(0, 1)) = 0.0
        _Intensity ("Intensity", Range(0, 2.5)) = 1.0
        _EdgePower ("Silhouette Softness", Range(0.6, 4.5)) = 1.9
        _NearFade ("Near Fade Distance", Float) = 2.6
        _FarFade ("Far Fade Distance", Float) = 48.0
    }
    SubShader
    {
        Tags { "DisableBatching"="True"  "Queue"="Transparent+40" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Back
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            float4 _BeamColor2026, _BeamColor2126;
            float _Era, _Intensity, _EdgePower, _NearFade, _FarFade;
            float4 _UdonTPSun, _UdonTPEvent, _UdonTPWeather;
            float4 _UdonTPCine;

            struct A {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv     : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct V {
                float4 pos      : SV_POSITION;
                float2 uv       : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float3 worldN   : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash31(float3 p) {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }
            float Noise3D(float3 x) {
                float3 i = floor(x), f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                float n00 = lerp(Hash31(i), Hash31(i + float3(1,0,0)), f.x);
                float n10 = lerp(Hash31(i + float3(0,1,0)), Hash31(i + float3(1,1,0)), f.x);
                float n01 = lerp(Hash31(i + float3(0,0,1)), Hash31(i + float3(1,0,1)), f.x);
                float n11 = lerp(Hash31(i + float3(0,1,1)), Hash31(i + float3(1,1,1)), f.x);
                return lerp(lerp(n00, n10, f.y), lerp(n01, n11, f.y), f.z);
            }

            V vert(A v) {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(V, o);
                UNITY_TRANSFER_INSTANCE_ID(v,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldN = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            half4 frag(V i) : SV_Target {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 camVec = _WorldSpaceCameraPos - i.worldPos;
                float dist = length(camVec);
                float3 viewDir = camVec / max(dist, 1e-4);
                float3 N = normalize(i.worldN);
                float3 sunDir = dot(_UdonTPSun.xyz, _UdonTPSun.xyz) > 0.01 ? normalize(_UdonTPSun.xyz) : normalize(float3(-0.55, 0.245, -0.8));

                // Metre-parameterized ray through a closed finite shaft (local -Y, radius .85).
                // Integrate the density of the *interior*, once per ray, independent of mesh normals.
                float3 ro=mul(unity_WorldToObject,float4(_WorldSpaceCameraPos.xyz,1.)).xyz;
                float3 rd=mul((float3x3)unity_WorldToObject,-viewDir);
                float aa=max(1.e-8,dot(rd.xz,rd.xz));
                float b=dot(rd.xz,ro.xz);
                float c=dot(ro.xz,ro.xz)-.7225;
                float delta=sqrt(max(0.,b*b-aa*c));
                float dy=abs(rd.y)<.000001?.000001:rd.y;
                float2 cap=(float2(-1.,0.)-ro.y)/dy;
                float t0=max(max(0.,(-b-delta)/aa),min(cap.x,cap.y));
                float t1=min((-b+delta)/aa,max(cap.x,cap.y));
                float span=max(0.,t1-t0);
                float sum=0.;
                const int taps=8;
                [unroll] for(int j=0;j<taps;j++){
                    float3 q=ro+rd*(t0+(j+.5)*span/taps);
                    float h=saturate(-q.y);
                    float radius=lerp(.415,.828,h);
                    float radial=saturate(1.-dot(q.xz,q.xz)/(radius*radius));
                    float window=smoothstep(.0,.109,h)*(1.-smoothstep(.56,1.,h));
                    sum+=radial*radial*window;
                }
                float3 at=_WorldSpaceCameraPos.xyz-viewDir*(.5*(t0+t1));
                float dust=Noise3D(at*.81+_Time.y*float3(.017,-.035,.059));
                float extinction=1.-exp(-span*sum*(.43+.39*dust)/taps);
                float g=.54;
                float phase=(1.-g*g)*pow(max(.19,1.+g*g+2.*g*dot(viewDir,sunDir)),-1.5);
                float nearF=smoothstep(.22,_NearFade,dist);
                float farF=1.-smoothstep(.58*_FarFade,_FarFade,dist);
                float weatherVis=(1.-.92*saturate(_UdonTPWeather.x))*(1.-.94*saturate(_UdonTPWeather.z))*(1.-saturate(_UdonTPEvent.x));
                float4 col=lerp(_BeamColor2026,_BeamColor2126,saturate(_Era));
                float cine=saturate(_UdonTPCine.x);
                float alpha=col.a*_Intensity*extinction*nearF*farF*(.406+.31*phase)*weatherVis*(1.+.36*cine);
                return half4(lerp(col.rgb,float3(.91,.901,.84),.41),saturate(alpha));
            }
            ENDCG
        }
    }
    FallBack Off
}
