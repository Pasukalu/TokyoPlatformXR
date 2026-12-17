Shader "Hoshikujira / Letterpress"
{
    Properties{
        _Table("Station captions",2D)="white"{}
        _Book("Original short story",2D)="white"{}
        _Intro("Conductor's directions",2D)="white"{}
        _Crest("Title",2D)="white"{}
        _License("Credits",2D)="white"{}
        _Photo("Portrait",2D)="white"{}
        _Faces("Singers",2D)="white"{}
    }
    SubShader{
        Tags{"RenderType"="Opaque"}
        Cull Off
        Pass{
            CGPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma vertex vert
            #pragma fragment frag
            #include "Almanac.cginc"
            sampler2D _Table,_Book,_Intro,_Crest,_License,_Photo,_Faces;
            float4 _UdonHKDesk;
        float4 _UdonHKGuide;  // first-visit step of the directions plate, -1 when finished
        float4 _UdonHKAuto;   // automatic detail is armed
            struct In{
                float4 p:POSITION;float2 uv:TEXCOORD0;float2 meta:TEXCOORD1;half4 color:COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Out{
                float4 p:SV_POSITION;float4 uv:TEXCOORD0;half3 c:COLOR; UNITY_VERTEX_OUTPUT_STEREO
            };
            Out vert(In v) {
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(Out,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float2 uv=v.uv;float k=v.meta.x;float mode=v.meta.y;
                float lang=_UdonHKRead.x;
                float pulsing=0;
                if(mode<.5){
                    if(k>39.5&&k<42.5) {
                        k+=-40;
                        k=4+(k<.5?_UdonHKStars.x:k<1.5?_UdonHKStars.y:_UdonHKStars.z);
                    }
                    if(k==8){
                        k+=_UdonHKStars.w>.5?2:_UdonHKKeys.w;
                        pulsing=_UdonHKArc.x;
                    }
                    if(k==12)k+=_UdonHKRead.z;
                    if(k==15){k+=_UdonHKView.y;pulsing=max(pulsing,_UdonHKAuto.x);}
                    if(k==17)k+=_UdonHKView.x;
                    if(k==19)k+=_UdonHKView.z;
                    if(k==21)k+=_UdonHKView.w;
                    if(k==23)k+=_UdonHKDesk.y;
                    if(k==30)k+=step(.5,dark);
                    k+=lang*32;
                    uv=(float2(fmod(k,5),19-floor(k/5))+.006+.988*uv)/float2(5,20);
                }
                else if(mode<1.5)uv=(float2(lang,5-_UdonHKRead.y)+.004+.992*uv)/float2(3,6);
                else if(mode<2.5)uv.x=(uv.x+lang)/3;
                else if(mode>5.5&&mode<6.5)uv.x=(k+.003+.994*uv.x)/2;
                o.p=UnityObjectToClipPos(v.p);
                o.uv=float4(uv,k,mode);
                o.c=v.color.rgb+goldLight*(.46+.42*sin(now*9))*pulsing;
                return o;
            }
            half4 frag(Out i):SV_Target{
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv=i.uv.xy;
                half k=i.uv.w;
                half3 c;
                if(k<.5)c=tex2D(_Table,uv).rgb;
                else if(k<1.5)c=tex2D(_Book,uv).rgb;
                else if(k<2.5){
                c=tex2D(_Intro,uv).rgb;
                float s=_UdonHKGuide.x;
                if(s>-.5){
                    // Rows of the three steps, measured on the 1152 px column.
                    float lo=s<.5?.5625:s<1.5?.402:.245;
                    float hi=s<.5?.72:s<1.5?.5625:.402;
                    float row=step(lo,uv.y)*step(uv.y,hi);
                    float keep=max(row,max(step(.73,uv.y),step(uv.y,.24)));
                    c*=.58+.42*keep;
                    c+=goldLight*row*(.10+.08*sin(now*2.6));
                }
            }
                else if(k<3.5)c=tex2D(_Crest,uv).rgb;
                else if(k<4.5)c=tex2D(_License,uv).rgb;
                else if(k<5.5)c=tex2D(_Photo,uv).rgb;
                else c=tex2D(_Faces,uv).rgb;
                return half4(c*(.992-dark*.14)*i.c,1);
            }
            ENDCG
        }
    }
}
