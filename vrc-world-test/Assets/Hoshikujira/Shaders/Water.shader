Shader "Hoshikujira / Inland sea"
{
    Properties {
        _Chart ("Atlas of the sky",2D)="black"{}
        _Vault ("Tide oil print",2D)="black"{}
        _Current ("Current",2D)="grey"{}
    }
    SubShader{
        Tags { "Queue"="Transparent-125" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite On
        Blend SrcAlpha OneMinusSrcAlpha
        Pass{
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Horizon.cginc"
            struct In {float4 p:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Out {float4 p:SV_POSITION;float3 wp:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO};
            Out vert(In v){
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(Out,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.p=UnityObjectToClipPos(v.p);o.wp=mul(unity_ObjectToWorld,v.p).xyz;return o;
            }
            half4 frag(Out i):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 v=normalize(_WorldSpaceCameraPos-i.wp);
                float2 p=i.wp.xz;
                float d=distance(i.wp,_WorldSpaceCameraPos);
                float t=now*(1-.81*hush);
                float2 ripple=windWave(p,t);
                float3 n=normalize(float3(ripple.x*.32,1,ripple.y*.29));
                float3 r=reflect(-v,n);r.y=abs(r.y);
                float facing=saturate(dot(n,v));
                float fres=pow(1-facing,4);
                half3 deep=lerp(half3(.008,.075,.105),half3(.003,.016,.055),dark);
                float stripe=tex2D(_Current,p*float2(.026,.20)+t*float2(.007,.009)).b;
                half3 c=skyLight(r,true);
                half3 glint=lerp(half3(1,.45,.115),half3(.11,.77,1),dark);
                c=lerp(deep*(.77+.39*stripe),c,.147+fres*.72);
                float light=dot(r,normalize(lerp(float3(.52,.043,.84),float3(.43,.37,1),dark)));
                float sparkle=pow(saturate(light),182)*(1.26+1.34*stripe);
                c+=glint*(sparkle+smoothstep(.79,1,stripe)*.27*(.21+fres));
                float rad=length(p);
                float band=sin(rad*3.2-t*1.6+4*ripple.x);
                float edge=1-smoothstep(8,12,rad);
                c+=half3(.015,.51,.54)*edge*max(0,.15+band*.35+ripple.y*.86);
                float ring=frac((rad-t*2.2)/21);
                c+=moonLight*song*exp2(-ring*32)*saturate(2-rad*.036)*(.28+stripe*.3);
                float alpha=saturate(.93-fres*.41+min(.15,sparkle*.37));
                return half4(c,alpha);
            }
            ENDCG
        }
    }
}
