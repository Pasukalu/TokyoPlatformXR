using System;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;

namespace Hoshi
{
    public partial class Studio
    {
        // The sounding body is a loft through 17 elliptical sections. Parameter
        // zero is the rostrum. The belly is fluted and the tail tapers to a keel.
        static readonly Vector3[] Sections = {
            V(.055f,.052f,.64f), V(1.63f,1.60f,.40f), V(2.32f,2.30f,.115f),
            V(2.79f,2.97f,.0f), V(3.18f,3.28f,-.02f), V(3.36f,3.52f,.02f),
            V(3.31f,3.54f,.062f),V(3.01f,3.37f,.118f),V(2.64f,3.01f,.13f),
            V(2.19f,2.54f,.19f),V(1.74f,2.02f,.26f), V(1.32f,1.51f,.36f),
            V(.913f,1.13f,.42f),V(.64f,.902f,.53f),V(.436f,.735f,.68f),
            V(.337f,.574f,.83f),V(.48f,.31f,.78f)
        };
        static Vector3 Section(float t){
            float u=Clamp01(t)*16;int i=Min(15,FloorToInt(u));u-=i;
            Vector3 a=Sections[Max(0,i-1)],q=Sections[i],c=Sections[i+1],d=Sections[Min(16,i+2)];
            return q+.5f*u*((c-a)+u*((2*a-5*q+4*c-d)+u*(3*(q-c)+d-a)));
        }
        static Vector3 Hull(float t,float a,float extra=0)
        {
            var q=Section(t);
            float s=Sin(a),c=Cos(a);
            float throat=SmoothStep(0,1,InverseLerp(.09f,.22f,t))*SmoothStep(0,1,InverseLerp(.72f,.4f,t));
            float groove=(.019f*Cos(38*a)+.012f*Cos(18*a))*throat*Clamp01((-c-.06f)*2.6f);
            return V(t*23.4f-11.7f,q.z+c*(q.y+extra+groove),-s*(q.x+extra+groove));
        }
        static Vector3 Normal(float t,float a)
        {
            var x=Hull(t+.001f,a)-Hull(t-.001f,a);
            var u=Hull(t,a+.002f)-Hull(t,a-.002f);
            return Vector3.Cross(x,u).normalized;
        }
        void EnamelBody()
        {
            const int n=112,m=112;
            for(int j=0;j<=n;j++)for(int i=0;i<=m;i++)
            {
                float t=(float)j/n,a=Tau*i/m;
                var f=Hull(t,a);
                float shell=SmoothStep(0,1,InverseLerp(-.31f,-.09f,Cos(a)));
                float spine=Clamp01(.23f+.77f*Cos(a));
                var c=Color.Lerp(C(0xffde9d),C(0xb1eeed),Clamp01(t*1.7f));
                var v=Color.Lerp(C(0x107a87),C(0x142956),spine);
                int k=b.Add(f,Normal(t,a),U(t,(float)i/m),Color.Lerp(c,v,shell),U(0,shell));
                if(i>0&&j>0)b.Quad(k-m-2,k-1,k,k-m-1);
            }
            for(int j=0;j<30;j++){
                float a=1.83f+j*(Tau-3.66f)/29;
                float u=.019f+.021f*Abs(Cos(a));
                float end=.69f-.094f*Cos(a*6);
                int color=j%3==0?Gold:0x3d9396;
                Sweep(t=>Hull(Lerp(u,end,t),a+.03f*Sin(t*PI*2),.022f),
                      38,t=>(j%3==0?.023f:.014f)*(.17f+Sin(t*PI)),color,Metal,5);
            }
            foreach(int s in new[]{1,-1}){
                // The distinctive long jawline and the gold seam below it.
                foreach(int k in new[]{0,1,2}) {
                    float lip=k==0?.083f:k==1?.034f:.023f;
                    Sweep(t=>Hull(.003f+.328f*t,s*(1.47f+.165f*Sin(PI*t)+.052f*t+.055f*(k==2?-1:k)),
                        .052f),45,t=>lip*(.4f+.6f*Sin(PI*t)),k==0?Black:Gold,k==2?Light:Metal,7);
                }
                Sweep(t=>Hull(.014f+t*.955f,s*(1.75f+.061f*Sin(t*Tau*2)),.023f),69,
                    t=>.047f*(.42f+Sin(t*PI)),Gold,Metal,7);
                // Enamel panels sewn together around the moving spine.
                for(int j=0;j<13;j++){
                    float u=.051f+.068f*j;
                    float w=j%3==0?.035f:.018f;
                    Sweep(q=>Hull(u+.052f*Sin(q*PI*.87f),s*(.026f+q*1.66f),.031f),24,
                        q=>w, j%3==0?Gold:0x338d9b,Metal,5);
                    if(j%3==0)Sweep(q=>Hull(u+.052f*Sin(q*PI*.87f)+.006f,s*(.026f+q*1.60f),.03f),
                        22,q=>.016f,Mint,Light,4);
                    float r=.1f*(1-.53f*u);
                    var pos=Hull(u+.052f,s*.868f,.061f);
                    Bead(pos,r,Gold,Metal);
                    Bead(Hull(u+.052f,s*.868f,.11f),r*.73f,Pearl,Light);
                }
                for(int j=0;j<9;j++){
                    float a=.072f+.116f*j;
                    var f=Hull(a*.33f,s*(.39f+.2f*Sin(a*13)),.048f);
                    Bead(f,.106f,0x29939a,Metal);
                    Bead(f+Y*.069f,.066f,Sun,Light);
                }
                // A map of golden stars is pinned directly to the curved skin.
                Vector3 last=O;
                for(int j=0;j<80;j++){
                    float t=Rand(.05f,.922f),a=Rand(.26f,1.47f);
                    var p=Hull(t,s*a,.048f);float r=Rand(.018f,.064f);
                    if(j<23){
                        t=.09f+j*.036f;a=.82f+.29f*Sin(j*2.1f)+.19f*Cos(j*.67f);
                        p=Hull(t,s*a,.067f);r*=1.72f;
                        if(j>0){
                            float angle=.82f+.29f*Sin((j-1)*2.1f)+.19f*Cos((j-1)*.67f);
                            Sweep(q=>Hull(t-.036f+q*.036f,s*Lerp(angle,a,q),.052f),7,q=>.015f,Sun,Light,4);
                        }
                        last=p;
                    }
                    if(j%11==0)Jewel(p,Y*r*2.8f,X*r*1.81f,Pearl);
                    else Bead(p,r,j%3==0?Mint:Pearl,Light,6);
                }
                var eye=Hull(.267f,s*1.455f,.042f);
                Push(eye, s==1?0:180);
                Oval(O,V(.57f,.415f,.19f),Black,Glaze,28,14);
                Ring(-Z*.11f,X*.539f,Y*.366f,.057f,Gold,Metal,48);
                Ring(-Z*.168f,X*.34f,Y*.31f,.028f,Mint,Light,34);
                Oval(V(-s*.06f,0,-.188f),V(.231f,.247f,.09f),Sun,Light,22,12);
                Oval(V(-s*.081f,0,-.265f),V(.148f,.141f,.05f),Ink,Glaze,16,10);
                Bead(V(-s*.122f,.078f,-.314f),.071f,White,Light);
                Curve(V(-s*.71f,.11f,.027f),V(-s*.32f,.62f,-.14f),V(s*.31f,.52f,-.16f),V(s*1.48f,.28f,.05f),.082f,Gold,Metal,18,7,.19f);
                Pop();
                // A suspended watch, eight indices and a pendulum under each flank.
                Push(Hull(.508f,s*1.22f,.12f),Quaternion.Euler(-18,s>0?0:180,0));
                Oval(O,V(1.09f,1.09f,.25f),Ink,Glaze,32,12);
                for(int j=0;j<4;j++)Ring(-Z*(.11f+j*.047f),X*(1.12f-j*.081f),Y*(1.12f-j*.081f),j==0?.077f:.029f,
                    j==1?Glass:Gold,j==1?Light:Metal,56);
                for(int j=0;j<36;j++){
                    float a=Tau*j/36;Vector3 v=X*Sin(a)+Y*Cos(a);
                    Rod(v*.85f-Z*.256f,v*(j%3==0?.645f:.765f)-Z*.257f,j%3==0?.035f:.015f,Pearl,Light,5);
                }
                for(int j=0;j<3;j++){
                    Push(-Z*(.315f+.05f*j),Quaternion.AngleAxis(-33+j*113,Z));
                    Jewel(Y*.264f,X*.092f,Y*.483f,j==0?Glass:Gold,j==0?Light:Metal);
                    Pop();
                }
                Bead(-Z*.436f,.131f,Pearl,Light);
                Pop();
            }
            for(int j=0;j<9;j++){
                float t=.44f+j*.051f;
                var p=Hull(t,0,.02f);var q=Hull(t+.05f,0);
                var h=p+Y*(.56f+.46f*Sin(j*PI/8))+X*1.39f;
                Tri(p,h,q,0x155075,Glaze);Rod(p,h,.042f,Gold);Rod(h,q,.024f,Mint,Light);
            }
        }
        static Vector3 Fin(int s,bool tail,float t,float v,float lift=0)
        {
            float side=tail?6.13f:7.07f;
            float x=tail?(10.69f+2.73f*t+1.05f*t*t):(-3.74f+3.31f*t+2.33f*t*t);
            float y=tail?(.66f+.51f*Sin(t*PI)+1.03f*t*t):(-.635f-3.65f*t+1.46f*t*t-.34f*Sin(t*PI));
            float z=(tail?0:2.69f)+t*side;
            float w=(tail?1.32f:1.0f)*(1-t)+Sin(t*PI)*(tail?1.06f:.96f)+.014f;
            float splay=tail?.74f:-.46f;
            x+=v*w;
            y+=v*splay*w+.34f*Sin(t*PI)*(1-v*v)+lift;
            z-=v*w*(tail?.28f:.457f)*Sin(PI*t);
            if(!tail && v<-.85f)z+=.081f*Cos(62*t)*Sin(t*PI);
            return V(x,y,z*s);
        }
        void Flukes()
        {
            foreach(int s in new[]{-1,1})foreach(bool tail in new[]{false,true}){
                int m=24,n=32;
                foreach(int side in new[]{1,-1}){
                    for(int j=0;j<=n;j++)for(int i=0;i<=m;i++)
                    {
                        float t=(float)j/n,v=(float)i/m*2-1;
                        var p=Fin(s,tail,t,v,side*.165f*(1-v*v)*(1-t*t));
                        var a=Fin(s,tail,t+.001f,v)-Fin(s,tail,t-.001f,v);
                        var h=Fin(s,tail,t,v+.001f)-Fin(s,tail,t,v-.001f);
                        var normal=Vector3.Cross(a,h).normalized*(side*s);
                        var c=Color.Lerp(C(side>0?0x183b62:0x1a7183),C(0x51dac4),Clamp01(t+.22f*v));
                        int k=b.Add(p,normal,U(t,v*.5f+.5f),c,U(4,1));
                        if(i>0&&j>0)b.Quad(k-m-2,k-1,k,k-m-1);
                    }
                    for(int k=0;k<7;k++){
                        float v0=k/3f-1;
                        Sweep(t=>{
                            float v=v0*(.46f+t*.54f)+.064f*Sin(PI*t);
                            return Fin(s,tail,t,v,side*(.023f+.166f*(1-v*v)*(1-t*t)));
                        },28,t=>.025f*(1.17f-t*.83f),k%2==0?Gold:Pearl,k%2==0?Metal:Light,5);
                    }
                }
                foreach(int k in new[]{-1,1}){
                    Sweep(t=>Fin(s,tail,t,k),48,t=>.069f*(1-t*.78f),Gold,Metal,6);
                    Sweep(t=>Fin(s,tail,t,k,.048f),48,t=>.028f,Mint,Light,5);
                }
                for(int j=0;j<11;j++){
                    float u=.1f+j*.08f;
                    Bead(Fin(s,tail,u,-.93f),.111f*(1-u*.66f),j%2==0?Gold:Pearl,j%2==0?Metal:Light);
                }
            }
        }
        void Saddle()
        {
            // Orrery on the saddle. All parts use the same deformation field.
            var p=V(-3.28f,3.39f,0);
            Lathe(p,Gold,Metal,32,(-.54f,1.53f),(.03f,1.12f),(.24f,.81f),(.31f,.045f));
            Hoop(p+Y*.12f,1.08f,.042f,Sun,Light,44);
            var o=p+Y*1.73f;
            for(int j=0;j<4;j++){
                Vector3 a=Quaternion.Euler(j*21,j*41,0)*X;
                Vector3 y=Quaternion.Euler(j*21,j*41,0)*Y;
                float radius=1.22f+j*.13f;
                Ring(o,a*radius,y*radius,.042f,Gold,Metal,60);
                Bead(o+a*radius,.155f,j%2==0?Sun:Mint,Light,14);
            }
            Bead(o,.469f,Sun,Light,24);
            Rod(o+Y*1.22f,o+Y*1.91f,.034f,Gold);
            Bead(o+Y*1.91f,.15f,Pearl,Light);
            for(int j=0;j<4;j++){
                float t=.17f+j*.14f;
                var a=Hull(t,PI);float extent=1.6f+Sin(j*2.4f)*.81f;
                var bell=a-Y*extent;
                Rod(a,bell,.027f,Gold);
                Oval(bell,V(.18f,.313f,.18f),j%2==1?Sun:Mint,Light);
                foreach(int k in new[]{1,-1})Hoop(bell+Y*(k*.22f),.165f,.029f);
                Rod(bell,bell-Y*.62f,.032f,Copper);
                Bead(bell-Y*.69f,.093f,Pearl,Light);
                if(j<3){
                    var c=Hull(t+.14f,PI);
                    Curve(a,a-Y*1.67f,c-Y*1.58f,c,.029f,Gold);
                }
            }
        }
        Transform whale,shoal;
        void Whale()
        {
            EnamelBody();Flukes();Saddle();
            whale=Seal("01 The navigator",cetacean,dynamicRoot,9,false);
            Reflection(whale,true);
            whale.localPosition=V(-.96f,9.4f,32);
            whale.localRotation=Quaternion.Euler(0,9,4);
            // A distant pair separate from the hero, with a much lighter topology.
            for(int j=0;j<=34;j++)for(int i=0;i<=20;i++)
            {
                float t=(float)j/34,a=i*Tau/20;
                int k=b.Add(Hull(t,a),Normal(t,a),U(t,i/20f),C(Cos(a)>-.21f?0x28537d:0x86d4d2),U(4,1));
                if(i>0&&j>0)b.Quad(k-22,k-1,k,k-21);
            }
            foreach(int s in new[]{-1,1}){
                foreach(bool tail in new[]{false,true})
                    for(int j=0;j<14;j++){
                        float a=j/14f,q=(j+1)/14f;
                        Quad(Fin(s,tail,a,-1),Fin(s,tail,a,1),Fin(s,tail,q,1),Fin(s,tail,q,-1),Teal,Glaze);
                    }
                Sweep(q=>Hull(.013f+.94f*q,s*1.75f,.05f),30,q=>.053f,Sun,Light,5);
                Bead(Hull(.24f,s*1.42f,.067f),.21f,Pearl,Light);
            }
            shoal=Node(dynamicRoot,"The children");
            var first=Seal("02 The calf",cetacean,shoal,7,false);
            first.localPosition=V(-18.8f,7.5f,41);first.localScale=Vector3.one*.39f;
            first.localRotation=Quaternion.Euler(-21,-3,-11);
            var second=UnityEngine.Object.Instantiate(first,shoal);
            second.name="03 The sibling";second.localPosition=V(-25.6f,10.9f,49);second.localScale=Vector3.one*.26f;
        }
    }
}
