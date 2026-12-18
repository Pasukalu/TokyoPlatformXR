using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Hoshi
{
    public partial class Studio
    {
        readonly Batch sprays=new Batch();
        Material foliage;
        void Spray(Vector3 p,Vector3 h,Vector3 u,int slot,int tint,float wind=1,float value=1)
        {
            var q=At(p);h=baseQ*h;u=baseQ*u;
            Vector3 n=Vector3.Cross(u,h).normalized;
            var c=C(tint,value);var k=U(slot,wind);
            int i=sprays.Add(q-u*.5f,n,U(0,0),c,k);
            sprays.Add(q+u*.5f,n,U(1,0),c,k);
            sprays.Add(q+h+u*.5f,n,U(1,1),c,k);
            sprays.Add(q+h-u*.5f,n,U(0,1),c,k);
            sprays.Quad(i,i+1,i+2,i+3);
        }
        void Tub(Vector3 p,float r)
        {
            Lathe(p,Ink,Glaze,24,(0,r*.71f),(.11f*r,r*.72f),(.68f*r,.95f*r),(.75f*r,r),(.75f*r,0));
            foreach(float h in new[]{.095f,.32f,.59f,.71f})
                Hoop(p+Y*h*r,(.692f+.423f*h)*r,.019f*r,Gold,Metal,20);
            for(int i=0;i<18;i++){
                float a=i*Tau/18;
                Rod(p+P(a,.712f*r,.065f*r),p+P(a,.988f*r,.69f*r),.013f*r,Gold,Metal,4);
            }
            Cylinder(p+Y*.751f*r,.928f*r,.041f,0x271f2c,Paint,20);
            Block("Planter",p+Y*.367f*r,V(r*1.69f,.734f*r,r*1.69f));
        }
        void Fringe(Vector3 p,float r,int repetitions,int height=0)
        {
            for(int i=0;i<repetitions;i++){
                float a=Rand(0,Tau),len=Rand(.34f,.825f);
                Vector3 q=p+P(a,Rand(.02f,r));
                var dir=D(a);var side=D(a+PI/2);
                int color=Pick(0x266657,0x3a875e,0x4a9565,0x205851,0x97b057);
                Spray(q,(dir*.35f+Y)*len,side*len*.76f,4,color,.63f);
                if(i%2==0)Spray(q,(Y*.69f+dir*.95f)*len,side*len,3,color);
                if(i%3==0){
                    float y=len*.67f+height*.23f;
                    var tip=q+dir*.23f+Y*y;
                    int c=Pick(0xffdc8f,0xff7536,0xff7577,0xffc9cc,0x91e4ea);
                    Rod(q,tip,.007f,Sea,Paint,3);
                    for(int k=0;k<2;k++){
                        var right=D(a+PI/2+k*PI/2);
                        Spray(tip-Y*.104f,(Y-D(a+k*PI/2)*.48f)*.187f,right*.19f,7,c,.21f);
                    }
                    if(i%6==0)Halo(tip,.18f,c,.66f,1);
                }
            }
        }
        void Branch(Vector3 p,float angle,float span,float climb,float girth,int level,bool maple)
        {
            var dir=D(angle);var sweep=D(angle+.87f);
            Vector3 mid=p+dir*span*.514f+Y*climb*.42f;
            Vector3 end=p+D(angle+Rand(-.22f,.22f))*span+Y*climb;
            int color=Pick(0x452632,0x65302c,0x4f2c28);
            Curve(p,p+Y*climb*.14f+sweep*span*.12f,mid+Y*climb*.37f,end,girth,color,Wood,
                  level>0?6:3,level>0?8:5,.32f);
            if(level>0){
                float a=angle+Rand(-.24f,.24f);
                Branch(end,a+Rand(.39f,1.1f),span*Rand(.55f,.93f),Rand(.13f,.58f),girth*.542f,level-1,maple);
                Branch(mid,a-Rand(.41f,.97f),span*Rand(.68f,.91f),Rand(.12f,.66f),girth*.458f,level-1,maple);
                if(level==2)Branch(end,a-.24f,span*.71f,Rand(.07f,.6f),girth*.421f,level-1,maple);
            }
            if(level<2){
                for(int k=0;k<(level==0?7:3);k++){
                    float a=angle+Rand(-2.3f,2.3f);var tangent=D(a+PI/2);
                    int hue=maple?Pick(0xf04627,0xe22814,0xf38937,0xb7232b,0xcf2e2f,0xf8722f):
                        Pick(0xd85a81,0xf698a4,0xffccb8,0xff9ca2,0xffc892,0xc34e77);
                    Vector3 stem=Vector3.Lerp(mid,end,Rand(.48f,1.16f));
                    float len=Rand(.64f,1.32f);
                    if(k%4==0)Spray(stem,(D(a)*.84f+Y*Rand(-.25f,.5f))*len,(tangent+Y*.34f)*len,1,
                        maple?0x973028:0x317063,.6f);
                    Spray(stem,(D(a)*.69f+Y*Rand(-.56f,.69f))*len,(tangent+Y*Rand(-.5f,.55f))*len,
                        maple?0:2,hue,.73f,.79f+.26f*Clamp01((stem.y-3)*.48f));
                }
                if(level==1&&Rand()>.62f){
                    float h=Rand(.42f,.72f);
                    if(end.y-h>2.62f)Lamp(end-Y*h,.56f,Sun,h);
                }
            }
        }
        void Tree(Vector3 p,float yaw,bool maple)
        {
            Push(p,yaw);
            Tub(O,.725f);
            Block("Tree trunk",V(.09f,1.69f,.02f),V(.582f,2.71f,.563f));
            Fringe(Y*.55f,.39f,37);
            var fork=V(.34f,2.63f,.15f);
            Curve(Y*.33f,V(-.446f,1.4f,.083f),V(.54f,2.3f,.11f),fork,.262f,0x4e2724,Wood,16,12,.58f);
            for(int i=0;i<12;i++){
                float a=Tau*i/12;
                var start=P(a,.59f,.53f);
                Curve(start,start+Y*.33f,V(.07f*Sin(a)-.16f,.82f,.08f*Cos(a)),V(-.02f,1.38f,.08f),.084f,0x552830,Wood,8,5,.43f);
            }
            for(int i=0;i<9;i++){
                float a=i*2.4f;
                Branch(fork+Y*(.11f*i),a,Rand(.79f,1.59f),Rand(.36f,1.32f),.109f-i*.0041f,2,maple);
                if(i<8)Rod(fork+Y*(.11f*i),fork+Y*(.11f*i+.25f),.162f-.009f*i,0x592f29,Wood,9,.87f);
            }
            Hoop(V(-.109f,1.014f,.06f),.25f,.022f,Gold,Metal,14);
            Pop();
        }
        void Tangles(float z0,float z1,float y,float width,int side)
        {
            Vector3 p=V(side*width,y,z0);
            for(int j=0;j<23;j++){
                Vector3 a=p+Z*((z1-z0)*j/23f);
                float size=Rand(.42f,.81f);
                for(int k=0;k<4;k++){
                    Vector3 u=D(Rand(0,Tau));
                    Spray(a,(u*.91f+Y*Rand(-.66f,.53f))*size,Vector3.Cross(u,Y)*size,
                        k%2==0?1:3,Pick(0x148576,0x3d7765,0x1b6954,0x638b56),.66f);
                }
                if(j%3==1)continue;
                a+=V(Rand(-.17f,.17f),0,Rand(-.06f,.06f));
                float r=Rand(.51f,1.6f);
                for(int k=0;k<2;k++){
                    float angle=Rand(0,.82f)+k*1.51f;
                    Spray(a,V(Rand(-.17f,.17f),-r,Rand(-.09f,.09f)),D(angle)*r*.61f,5,
                        Pick(0xba89f1,0xb1b3ff,0xdc9bff,0xaa77dd),.66f);
                }
                if(j%4==0)Halo(a-Y*r*.67f,.36f,Lilac,.34f,.6f);
            }
        }
        void Border(Vector3 p,float z,float len)
        {
            Push(p,z);
            Box(0,.187f,0,len,.374f,.48f,Ink,Glaze);
            foreach(float h in new[]{.08f,.318f,.391f})Box(0,h,0,len+.03f,.027f,.511f,Gold,Metal);
            Block("Window box",Y*.195f,V(len,.394f,.5f));
            for(int i=0;i<len*3.7f;i++){
                Fringe(X*(i/3.7f-len*.46f)+Y*.35f,.124f,6);
            }
            Pop();
        }
        partial void Garden()
        {
            foliage=Finish("Shibori","Silk","_Leaves","Canopy");
            foreach(int s in new[]{-1,1}){
                Tree(V(s*5.49f,0,-4.86f),s*32f,s==-1);
                Seal(s<0?"Momiji":"Somei",brass);
                Seal(s<0?"Red maple":"Cherry",foliage,world,.55f,false,sprays);
                Border(V(s*5.47f,0,5.39f),s*45,3.75f);
                Border(V(s*2.774f,0,13.17f),90,1.72f);
                Border(V(s*2.71f,0,-9.63f),90,1.64f);
                Seal("Reed beds "+s,brass);
                Seal("Lilies "+s,foliage,world,.39f,false,sprays);
                Push(Y*EastHeight,s*90);
                for(int k=-1;k<=1;k+=2){
                    Tangles(11.61f,16.83f,3.21f,3.015f,k);
                    Tub(V(k*2.42f,0,16.396f),.338f);
                    Fringe(V(k*2.42f,.26f,16.396f),.28f,24,1);
                }
                Pop();
                Tangles(-15,-8.35f,3.3f,2.92f,s);
                Seal("Porcelain vessels "+s,brass);
                Seal("Wisteria "+s,foliage,world,.45f,false,sprays);
            }
            // Loose leaves settle by the planters, out of the main walking line.
            for(int i=0;i<400;i++){
                int s=i%2==0?1:-1;float r=Rand(.3f,3.84f);
                Vector3 p=V(s*5.49f,Rand(.013f,.022f),-4.86f)+D(Rand(0,Tau))*r;
                if(p.magnitude>7.89f)continue;
                float a=Rand(0,Tau),sz=Rand(.05f,.128f);
                Spray(p,D(a)*sz,D(a+PI/2)*sz,s==1?7:6,s==1?0xffadad:0xff5d22,0);
            }
            Seal("Pressed petals",foliage,world,0,false,sprays);
        }
        Transform wisps,flotilla;
        partial void Air()
        {
            for(int i=0;i<1266;i++){
                float a=i*2.399963f;
                var pos=P(a,Rand(1.7f,19.28f),Rand(.44f,7.26f));
                Halo(pos,Rand(.036f,.148f),Pick(Sun,Gold,White,Glass,Sun),Rand(.26f,.93f),.83f,dust);
            }
            var mat=Finish("Pollen","Halo");
            mat.SetFloat("_Flow",1);
            wisps=Seal("Sea fireflies",mat,dynamicRoot,4,false,dust);
            for(int i=0;i<976;i++){
                float a=Rand(0,Tau);
                Halo(P(a,Rand(9,49),Rand(.2f,13)),Rand(.18f,.616f),Pick(Mint,Glass,Sun,White),Rand(.31f,.96f),1.64f,dust);
            }
            mat=Finish("Ascent","Halo");mat.SetFloat("_Flow",2);
            flotilla=Seal("Stars lifting",mat,dynamicRoot,25,false,dust);
        }
    }
}
