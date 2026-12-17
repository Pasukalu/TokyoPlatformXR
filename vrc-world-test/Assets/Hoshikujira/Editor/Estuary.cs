using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Hoshi
{
    public partial class Studio
    {
        Transform train;
        void Sill(float radius,int segments,int layer)
        {
            Vector3 last=O;
            for(int i=0;i<=segments;i++){
                float a=i*Tau/segments;
                float gap=Clamp01(.9f-.79f*Cos(a-.33f));
                float detail=PerlinNoise(4.63f+Sin(a)*9,3.14f+Cos(a)*9)*.56f+
                    PerlinNoise(3.63f+Sin(a)*31,8.13f+Cos(a)*31)*.363f+Rand(0,.09f);
                float h=radius*(.007f+gap*detail*(layer==0?.189f:.103f))+Rand(-1,.4f);
                float r=radius*(1+.041f*Sin(a*11+layer*51));
                Vector3 p=P(a,r,h);
                if(i!=0){
                    int col=layer==0?0x394065:0x212d4e;
                    Quad(V(last.x,-1.22f,last.z),P(a,r,-1.22f),p,last,col,Distant,.85f+detail*.24f);
                    if(layer==1 && h>1.7f && i%4==0){
                        for(int j=0;j<3;j++){
                            var spot=P(a-.009f*j,r-3,Rand(-.88f,h*.35f));
                            Face(spot,D(a+PI/2)*Rand(.13f,.62f),Y*.18f,Pick(Gold,Sun,Mint),Star);
                        }
                    }
                }
                last=p;
            }
        }
        void Rock(Vector3 p,float r,float height)
        {
            int count=17;float phase=Rand(0,3);int color=Pick(0x1a303f,0x40374a,0x33273d,0x273046);
            Vector3 old=O,top=O;
            for(int i=0;i<=count;i++){
                float a=i*Tau/count;
                float s=1+.12f*Sin(a*3+phase)+.15f*Cos(a*5+phase);
                var foot=p+P(a,r*s,-.51f);
                var cap=p+P(a,.73f*r*s,height*(.64f+.16f*Sin(a*3)+.2f*s));
                if(i>0){
                    Quad(old,foot,cap,top,color,Distant,.83f+.24f*s);
                    Tri(top,cap,p+Y*height,0x14434a,Distant);
                }
                old=foot;top=cap;
            }
        }
        void Hamlet(int id,float a,float r,float size)
        {
            Push(P(a,r,-1.22f),a*Rad2Deg);
            Rock(O,size,size*.24f);
            for(int i=0;i<13;i++){
                float x=Rand(-size,size)*.92f;
                float z=Rand(-size*.72f,size*.21f);
                float radius=Rand(1.6f,.37f*size);
                Rock(V(x,0,z),radius,Rand(.078f,.29f)*size);
            }
            for(int i=0;i<45;i++){
                float x=Rand(-size*.88f,size*.88f);
                float y=size*Rand(.088f,.22f);
                float z=Rand(-size*.51f,size*.68f);
                float h=Rand(1.82f,4.31f);
                if(i%3==0){
                    float w=Rand(1.68f,3.14f);
                    float level=y+h;
                    Box(x,y+h*.5f,z,w,h,2.7f,0x2e324c,Distant);
                    foreach(int side in new[]{-1,1}){
                        Vector3 a1=V(x+side*w*.642f,level,z),b1=V(x,level+.84f,z);
                        Quad(a1-Z*1.65f,a1+Z*1.65f,b1+Z*1.65f,b1-Z*1.65f,Ink,Distant);
                    }
                    Tri(V(x-w*.5f,level,z-1.35f),V(x+w*.5f,level,z-1.35f),V(x,level+.84f,z-1.35f),Lac,Distant);
                    for(int j=0;j<4;j++)
                        Face(V(x+(j-1.5f)*w*.19f,level-.65f,z-1.36f),X*w*.144f,Y*.65f,Pick(Sun,Gold,Pearl,OrangeLamp),Star);
                }
                else {
                    float width=h*Rand(.16f,.34f);
                    Lathe(V(x,y,z),Pick(0x143043,0x16383e,0x16344b),Distant,6,
                        (-1,width*.56f),(h*.32f,width),(h*1.64f,.01f));
                }
            }
            if(id%2==0){
                Push(V(.13f*size,size*.19f,0));
                for(int j=0;j<4;j++){
                    float w=3.24f-j*.53f,h=j*2.4f;
                    Box(0,h+1,0,w*1.05f,2.7f,w*1.05f,0x1f2334,Distant);
                    for(int k=0;k<6;k++)
                        Face(V((k-2.5f)*w*.16f,h+1.46f,-w*.53f),X*w*.13f,Y*.7f,Sun,Star);
                    Push(Y*(h+1.96f),45);
                    Lathe(O,Black,Distant,4,(0,w*1.11f),(.18f,w*1.53f),(.29f,w*1.23f),(1.34f,w*.25f));
                    Lathe(O,Gold,Star,4,(.12f,w*1.52f),(.19f,w*1.52f));
                    Pop();
                }
                Rod(Y*10,Y*14.6f,.12f,Gold,Metal,6,.26f);
                for(int j=0;j<6;j++)Hoop(Y*(10.6f+j*.49f),.58f-j*.067f,.048f,Gold,Metal,10);
                Bead(Y*14.76f,.186f,Pearl,Light);Halo(Y*14.7f,4,Sun,.68f,2);
                Pop();
            }
            else{
                Push(V(-size*.29f,size*.22f,0));
                Lathe(O,Ink,Distant,12,(0,1.68f),(7.3f,1.08f),(7.6f,1.67f),(7.8f,1.68f),(8,1.02f),(9.44f,1.17f),(9.64f,1.73f),(10.7f,.11f));
                Cylinder(Y*8.7f,1.09f,1.27f,Sun,Light,16);
                Halo(Y*8.72f-Z*1.3f,5,Sun,.79f,1.63f);
                Pop();
            }
            Pop();
        }
        const int OrangeLamp=0xff7a33;
        void Causeway()
        {
            // A working miniature railway runs east to west, high above the tide.
            Push(V(0,0,79.5f),-3);
            Box(0,1.97f,0,336,.42f,2.42f,Ink,Distant);
            Box(0,1.93f,-1.214f,335,.068f,.07f,Gold,Star);
            for(int k=-18;k<=18;k++){
                float x=k*9;
                Box(x,.26f,0,.52f,3.11f,1.71f,Ink,Distant);
                Box(x,-.91f,0,.91f,.64f,2.15f,Slate,Distant);
                for(int j=0;j<9;j++){
                    float a=PI*j/9,h=PI*(j+1)/9;
                    Vector3 u=V(x+4.5f-4.47f*Cos(a),.031f+1.56f*Sin(a),-.9f);
                    Vector3 v=V(x+4.5f-4.47f*Cos(h),.031f+1.56f*Sin(h),-.9f);
                    Quad(u,v,v+Y*.17f,u+Y*.17f,0x292644,Distant);
                    if(j>0&&j<8)Face(V(u.x,(1.69f+u.y)*.5f,-.91f),X*.072f,Y*(1.74f-u.y),Slate,Distant);
                }
                if((k&1)==0){
                    Box(x,3.96f,1.33f,.093f,3.82f,.093f,Black,Distant);
                    Box(x,5.75f,.5f,.065f,.106f,2.38f,Black,Distant);
                    for(int h=0;h<2;h++)Curve(V(x,5.71f-h*.33f,.5f),V(x+6,5.34f,.5f),V(x+12,5.34f,.5f),V(x+18,5.71f-h*.33f,.5f),.014f,Ink,Distant,8,3);
                    Bead(V(x,2.22f,-1.28f),.121f,Sun,Light,6);
                    Halo(V(x,2.2f,-1.29f),2.65f,Sun,.57f,.78f);
                }
            }
            Pop();
            var overpass=Seal("Odawara arcade",shell,world,0,false);Reflection(overpass);
            // Tide's Rapid automaton drives the railway, with lighted clerestories.
            for(int j=-1;j<=1;j++){
                Recast("Rapid_lacquer",X*(j*13.4f)+Y*.043f,15.8f);
            }
            train=Seal("Railway of hours",shell,dynamicRoot,0,false);
            Reflection(train);train.localPosition=V(-21,2.176f,78.4f);train.localRotation=Yaw(-3);
        }
        void Boats(){
            for(int i=0;i<58;i++){
                float angle=i*2.4f;float r=Rand(19,47);
                Push(P(angle,r,-1.19f),Rand(0,180));
                float sz=Rand(.94f,2.67f);
                Recast("Boat_lacquer",O,sz,i%3==0?Mint:Pearl);
                Oval(Y*(sz*.12f),V(.032f,.061f,.032f)*sz,i%3==0?Glass:Sun,Light,7,4);
                Halo(Y*(sz*.14f),sz*.74f,i%3==0?Glass:Sun,.69f,.61f);
                Pop();
            }
            Seal("Votive boats",shell,world,1,false);
        }
        partial void Landmarks()
        {
            Sill(159,690,0);Sill(121,772,1);
            var mountains=Seal("Amethyst coast",shell,world,0,false);Reflection(mountains);
            float[] angles={-54,57,94,142,188,228,277,-25,32};
            float[] radii={57,74,63,91,73,51,87,108,115};
            for(int i=0;i<angles.Length;i++){
                Hamlet(i,angles[i]*Deg2Rad,radii[i],i>=7?10:Rand(9,16));
                if(i%3==2){
                    var group=Seal("Fishing villages "+i,shell,world,0,false);Reflection(group);
                }
            }
            Causeway();Boats();
        }
    }
}
