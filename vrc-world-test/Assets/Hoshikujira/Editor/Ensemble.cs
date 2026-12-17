using UnityEngine;
using static UnityEngine.Mathf;

namespace Hoshi
{
    public partial class Studio
    {
        void Pediment(int id)
        {
            int ink=id<3?Lacquers[id]:Lac;
            int hue=id<3?Lights[id]:Sun;
            bool bell=id==3;
            float w=bell?.93f:1.24f;
            Lathe(O,Ink,Glaze,24,(0,.67f),(.074f,.674f),(.098f,.632f),(.16f,.619f),
                (.22f,.514f),(.43f,.448f),(.57f,.507f),(.62f,.55f),(.73f,.55f),(.76f,0));
            foreach(float h in new[]{.031f,.111f,.206f,.52f})
                Cylinder(Y*h,h<.19f?.68f:.542f,.033f,Gold,Metal,24);
            for(int j=0;j<16;j++){
                float a=j*Tau/16;
                var p=P(a,.54f,.221f);
                Curve(p,p+Y*.142f-D(a)*.141f,P(a,.5f,.397f),P(a,.548f,.608f),.021f,Gold,Metal,6,4);
                Jewel(P(a+.194f,.504f,.366f),D(a+PI*.5f+.194f)*.056f,Y*.112f,hue,Glaze);
            }
            Box(0,.76f,0,w,.435f,.973f,ink,Glaze);
            Box(0,.559f,0,w+.033f,.063f,1.01f,Walnut,Wood);
            foreach(float h in new[]{.58f,.912f,.967f}){
                Box(0,h,0,w+.071f,.026f,1.027f,Gold,Metal);
            }
            Box(0,.951f,0,w+.065f,.042f,1.015f,Oak,Wood);
            if(!bell){
                Plate(V(0,.74f,-.603f),1.068f,.267f,1+id);
                Plate(V(0,1.422f,-.284f),.91f,.2275f,40+id,0,false,9);
                Box(0,1.264f,-.18f,.862f,.398f,.17f,Ink,Glaze);
            }
            else {
                Plate(V(0,.734f,-.6f),1.14f,.285f,8);
            }
            foreach(int s in new[]{-1,1}){
                Box(s*(w/2-.043f),.761f,-.503f,.033f,.406f,.031f,Gold,Metal);
                Bead(V(s*(w/2-.052f),.891f,-.514f),.028f,Pearl,Light);
                for(int j=0;j<9;j++){
                    Box(s*(w/2+.003f),.767f,(j-4)*.083f,.017f,.258f,.021f,Gold,Metal);
                }
                Curve(V(s*.235f,1.047f,-.46f),V(s*.48f,1.256f,-.4f),V(s*.57f,.95f,-.327f),
                    V(s*.48f,.981f,-.241f),.033f,Gold);
            }
            Block("Instrument "+id,V(0,.509f,.012f),V(w+.04f,1.018f,.929f));
            Shade(O,1.351f,.79f);Pool(-Z*.68f,1.29f,.575f);
            for(int j=0;j<2;j++){
                float r=.822f+j*.058f;
                Hoop(O,r,.018f,j==0?hue:Gold,j==0?Light:Metal,60);
            }
            for(int j=0;j<24;j++){
                var p=P(j*Tau/24,.955f,.019f);
                Bead(p,j%3==0?.031f:.021f,hue,j%3==0?Light:Metal,5);
            }
            volumes.Add(Place(artRoot,"Acoustic centre "+id,V(0,1.38f,0)));
            TriggerCap(id,V(0,1.095f,-.474f),1);
            Halo(V(0,1.18f,-.68f),.476f,hue,.417f,.517f);
        }
        void Harp()
        {
            // Glazed timber with gold binding, thirteen cut-glass strings.
            var left=V(-.642f,1.12f,.184f);var top=V(-.629f,2.589f,.184f);
            var right=V(.725f,2.36f,.184f);
            for(int k=0;k<3;k++){
                var z=Z*(k==0?0:k==1?-.092f:.092f);
                int color=k==0?Lac:Gold;float w=k==0?.11f:.031f;
                Curve(left+z,left+z-X*.48f,top+z-X*.18f,top+z,w,color);
                Curve(top+z,top+z+V(.45f,-.23f,0),right+z+V(.089f,.828f,0),right+z,w,color);
                Curve(right+z,right+z-Y*.91f,left+z+X*.42f,left+z,w,color);
            }
            for(int j=0;j<13;j++){
                float t=(j+1)/14f;
                var a=Bezier(left,left+X*.42f,right-Y*.91f,right,t)-Z*.047f;
                var q=Bezier(top,top+V(.45f,-.23f,0),right+V(.089f,.828f,0),right,t)-Z*.047f;
                channel=1;
                Rod(a,q,j%3==0?.016f:.009f,Glass,Light,5);
                channel=0;
                Bead(a-Z*.058f,.033f,Gold);Bead(q-Z*.058f,.039f,Gold);
                if(j%2==0){
                    var u=Vector3.Lerp(a,q,.41f+.24f*Sin(t*PI*2));
                    Jewel(u,X*.047f,Y*.105f,Glass);
                    Halo(u,.316f,Glass,.351f,1.48f);
                }
            }
            for(int i=0;i<2;i++){
                var p=V(-.642f+i*.056f,1.032f,.211f);
                Rod(p,p+X*.018f+Y*.641f,.043f,Gold);
            }
            Ring(top,X*.176f,Y*.187f,.032f,Gold,Metal,20);
            Bead(top-Y*.039f,.14f,Mint,Glaze);
            Block("Harp case",V(0,1.784f,.177f),V(1.315f,1.61f,.28f));
        }
        void PlatformChime()
        {
            for(int s=-1;s<=1;s+=2) {
                var foot=V(s*.562f,0,.16f);
                Lathe(foot,Lac,Glaze,12,(.963f,.076f),(1.039f,.089f),(1.176f,.055f),(2.119f,.05f),(2.223f,.086f),(2.25f,.097f));
                foreach(float h in new[]{1.11f,1.25f,2.095f,2.15f,2.22f})Cylinder(foot+Y*h,.094f,.023f,Gold,Metal,12);
                Ring(foot+Y*2.25f,X*.168f,Y*.168f,.023f,Gold,Metal,16);
                Bead(foot+Y*2.25f,.07f,Sun,Light);
            }
            Box(0,2.195f,.16f,1.55f,.086f,.148f,Walnut,Wood);
            Box(0,2.25f,.16f,1.51f,.036f,.168f,Gold,Metal);
            for(int j=0;j<7;j++){
                float x=(j-3)*.138f,h=1.548f+.038f*Abs(j-3);
                var p=V(x,h,.134f);
                Rod(p,V(x,2.227f,.134f),.012f,Gold,Metal,6);
                int color=j%2==0?Sun:Pearl;
                Lathe(p,j%2==0?Gold:Copper,Metal,12,(0,.055f),(.094f,.055f),(.117f,.041f),(.481f-j*.042f,.036f));
                channel=2;
                Cylinder(p,.043f,.069f,color,Light,10);
                channel=0;
                for(int k=0;k<2;k++)Hoop(p+Y*(.08f+k*.041f),.056f,.007f,Gold,Metal,12);
            }
            Recast("Rapid_lacquer",V(0,2.292f,.16f),1.275f);
            for(int j=0;j<2;j++)Box(0,2.277f,.095f+j*.12f,1.391f,.023f,.018f,Gold,Metal);
            Block("Train box",V(0,1.734f,.164f),V(1.211f,1.481f,.261f));
        }
        void Organ()
        {
            for(int j=0;j<13;j++){
                float x=(j-6)*.111f;
                float h=2.66f-.168f*Abs(j-6)+.24f*Sin(j*1.27f);
                var p=V(x,0,.301f-.046f*Abs(j-6));
                int c=j%3==0?Gold:Rose;
                Lathe(p,c,Metal,12,(.968f,.041f),(1.842f,.044f),(h-.102f,.045f),(h,.064f),(h+.024f,.066f),(h+.024f,.045f),(h-.12f,.033f));
                foreach(float y in new[]{1.315f,h-.093f,h-.017f})Hoop(p+Y*y,.056f,.008f,Gold,Metal,12);
                channel=3;Cylinder(p+Y*(h-.128f),.046f,.058f,Rose,Light,12);channel=0;
                if(j%3==0)Halo(p+Y*(h-.082f),.411f,Rose,.36f,.82f);
            }
            for(int i=0;i<13;i++){
                var p=V((i-6)*.086f,1.037f,-.317f);
                Box(p,.08f,.056f,.227f,Pearl,Glaze);
                if(i%3!=0)Box(p+V(-.04f,.031f,.05f),.042f,.041f,.13f,Black,Glaze);
            }
            foreach(int s in new[]{-1,1})
            {
                var a=V(.682f*s,1.041f,.013f);
                Curve(a,a+X*.35f*s+Y*.782f,a-X*s*.167f+Y*.693f,a+Y*.785f,.043f,Gold);
            }
            Block("Pipe case",V(0,1.786f,.154f),V(1.386f,1.653f,.381f));
        }
        partial void Instruments()
        {
            for(int j=0;j<3;j++){
                int s=j-1;
                Push(V(s*4.974f,0,s==0?5.852f:1.292f),s*60f);
                Pediment(j);
                if(j==0)Harp();else if(j==1)PlatformChime();else Organ();
                Seal(j==0?"Aeolian harp":j==1?"Platform bells":"Reed organ",brass);
                wheels.Add(Wheel(artRoot,"Selector "+j,V(.0f,.738f,.59f),.197f,Lights[j],9));
                Pop();
            }
            Pediment(3);
            Lathe(Y*.954f,Gold,Metal,32,(0,.384f),(.06f,.351f),(.143f,.301f),
                (.386f,.236f),(.423f,.187f),(.464f,.057f),(.485f,.039f));
            Hoop(Y*1.081f,.355f,.024f,Sun,Light,34);
            for(int j=0;j<3;j++){
                float x=(j-1)*.283f;
                var p=V(x,1.357f,-.341f);
                Rod(V(x,.996f,-.264f),p,.018f,Gold);
                Ring(p,X*.091f,Y*.091f,.014f,Gold,Metal,20);
                LampLens(p,Vector3.one*.077f,j+1,2,Lights[j]);
            }
            for(int side=-1;side<=1;side+=2){
                var p=V(.393f*side,.982f,.093f);
                Curve(p,p+Y*.693f,p-X*side*.431f+Y*.23f,V(0,1.631f,.085f),.025f,Gold,Metal,22);
            }
            Block("The baton",V(0,1.209f,.031f),V(.708f,.478f,.455f));
            Seal("Brass conductor",brass);
            room.crank=Wheel(artRoot,"Key wind",V(0,.719f,.59f),.176f,Sun,10);
            room.orrery=Node(dynamicRoot,"Sky inside the bell",V(0,1.622f,.034f));
            Ring(O,X*.173f,Y*.173f,.009f,Gold,Metal,26);
            Ring(O,X*.194f,Z*.194f,.014f,Gold,Metal,26);
            Bead(O,.077f,Sun,Light,15);
            Bead(X*.193f,.031f,Glass,Light,8);
            Seal("Planetarium",brass,room.orrery,0,false);
        }
    }
}
