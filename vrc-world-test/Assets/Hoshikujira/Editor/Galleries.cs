using System;
using UnityEngine;
using UnityEditor;
using VRC.SDKBase;
using VRC.SDK3.Components;
using static UnityEngine.Mathf;

namespace Hoshi
{
    public partial class Studio
    {
        void Cupboard(float w,float h,float d,int lacquer)
        {
            Box(0,h*.49f,0,w-.165f,h*.98f,d-.085f,lacquer,Glaze);
            Box(0,h-.044f,0,w,.089f,d,Walnut,Wood);
            for(int k=0;k<3;k++){
                float y=k==0?.106f:k==1?h-.144f:h-.054f;
                Box(0,y,0,w+.005f,.032f,d+.008f,Gold,Metal);
            }
            foreach(int s in new[]{-1,1}){
                for(int j=0;j<2;j++){
                    float x=(w*.5f-.124f)*s,z=(d*.5f-.08f)*(j==0?-1:1);
                    Box(x,h*.48f,z,.128f,h*.96f,.133f,Walnut,Wood);
                    foreach(float y in new[]{.057f,h*.37f,h-.198f})
                        Box(x,y,z,.136f,.027f,.143f,Gold,Metal);
                }
            }
            for(int j=0;j<34;j++){
                float x=(w-.387f)*(j/33f-.5f);
                Box(x,h*.498f,-d*.5f+.026f,.014f,h*.665f,.033f,j%3==0?Gold:Sea,Metal);
            }
            Block("Cabinet",Y*h*.478f,V(w,h*.956f,d-.041f));
        }
        void Panel(int code,int line,Vector3 p,float w,float angle=0)
        {
            Push(p,Quaternion.Euler(angle,0,0));
            Plate(O,w,w*.25f,line,0,true);
            Key(code,-Z*.031f,V(w+.028f,w*.25f+.041f,.114f));
            Pop();
        }
        void RecordPlayer()
        {
            Push(V(-15.47f,EastHeight,0),-90);
            Cupboard(3.46f,.934f,1.265f,Lac);
            for(int s=-1;s<=1;s+=2){
                Push(V(s*1.226f,1.587f,.159f),s*21);
                string figure=s<0?"Mio":"Aoi";
                Recast(figure+"_lacquer",O,1.611f);
                Plate(V(0,.0596f,-.047f),.776f,.776f,s==-1?0:1,6,true,0,false);
                foreach(int j in new[]{-1,1})Rod(V(.267f*j,-.711f,.03f),V(.267f*j,.496f,.016f),.028f,Gold);
                Pop();
            }
            Box(0,1.542f,.089f,1.688f,1.025f,.198f,Walnut,Wood);
            Plate(V(0,1.636f,-.063f),1.608f,.67f,0,1,true);
            Panel(10,25,V(0,1.145f,-.472f),1.028f,22);
            Block("Display case",V(0,1.457f,.127f),V(3.265f,1.105f,.457f));
            // The horn is turned in straight sections. Its twelve seams follow
            // the flared mouth. A rotating shellac record sits below the needle.
            Curve(V(-.763f,1.004f,-.019f),V(-.891f,1.701f,.29f),V(-.46f,2.105f,.196f),V(-.14f,2.11f,.118f),.049f,Gold);
            Push(V(-.14f,2.11f,.118f),Quaternion.Euler(-54,-11,-21));
            Lathe(O,Gold,Metal,24,(0,.047f),(.206f,.071f),(.42f,.118f),(.591f,.234f),(.747f,.444f),(.748f,.428f));
            Lathe(O,0x983e2d,Metal,24,(.735f,.421f),(.562f,.187f),(.318f,.061f),(.315f,.002f));
            Hoop(Y*.747f,.437f,.021f,Gold,Metal,36);
            for(int j=0;j<12;j++){
                var v=D(j*Tau/12);
                Curve(v*.047f,Y*.31f+v*.045f,Y*.58f+v*.13f,Y*.747f+v*.432f,.009f,Pearl,Metal,9,4);
            }
            Bead(Y*.542f,.073f,Sun,Light);
            Halo(Y*.72f,.49f,Sun,.644f,.87f);
            Pop();
            var spindle=Place(artRoot,"Turntable",V(.993f,.978f,-.389f));
            Curve(V(1.234f,1.02f,-.268f),V(1.166f,1.117f,-.362f),V(1.089f,1.058f,-.39f),V(1.034f,1.009f,-.464f),.013f,Gold);
            Recast("Boat_lacquer",V(-.903f,.937f,-.371f),1.147f);
            Pop();
            Seal("Mio and Aoi",brass);
            Cylinder(O,.211f,.026f,Black,Glaze,40);
            for(int k=0;k<8;k++)Hoop(Y*.013f,.09f+k*.015f,.0014f,Slate,Metal,32);
            Cylinder(Y*.017f,.077f,.01f,Red,Glaze,26);
            Bead(X*.057f+Y*.024f,.011f,Pearl,Light);
            Bead(Y*.021f,.018f,Gold);
            room.record=Seal("Shellac side A",brass,spindle,0,false);
        }
        void Digit(Vector3 p,int value)
        {
            int flags=new[]{0,6,91,79,102,109,125,7}[value];
            Push(p,Quaternion.Euler(90,0,0));
            for(int j=0;j<7;j++){
                if((flags&(1<<j))==0)continue;
                bool horizontal=j==0||j==3||j==6;
                float y=j==0?.041f:j==3?-.041f:j==6?0:(j==1||j==5?.021f:-.021f);
                float x=horizontal?0:j<3?.023f:-.023f;
                Box(x,y,0,horizontal?.044f:.008f,horizontal?.008f:.039f,.003f,Ink);
            }
            Pop();
        }
        void PrivatePiano()
        {
            Push(V(15.57f,EastHeight,0),90);
            Cupboard(2.893f,.864f,1.217f,Ink);
            Box(0,1.117f,.121f,2.266f,.49f,.503f,Lac,Glaze);
            Box(0,1.356f,.121f,2.321f,.048f,.521f,Gold,Metal);
            Block("Piano lid",V(0,1.116f,.121f),V(2.24f,.455f,.481f));
            Panel(11,23,V(0,1.222f,-.197f),1.189f,8);
            for(int i=0;i<7;i++){
                float x=(i-3)*.311f;
                var p=V(x,.934f,-.369f);
                LampLens(p,V(.146f,.094f,.234f),i,0,i==0||i==4?0xffd288:0xfff6e5);
                // The numeral is mounted on the stationary front rail.
                Push(V(x,.875f,-.621f),Quaternion.Euler(-77,0,0));
                Box(0,-.022f,0,.212f,.029f,.125f,Pearl,Glaze);
                Digit(O,i+1);
                Pop();
                Key(12+i,p+Y*.051f,V(.297f,.246f,.497f),2.34f);
                for(int j=0;j<2;j++){
                    var a=V(x+(j-.5f)*.075f,.868f,-.237f);
                    Rod(a,a+Z*.131f,.011f,Gold);
                }
            }
            for(int j=0;j<5;j++){
                var p=V((j-2)*.082f,1.462f,-.076f);
                LampLens(p,Vector3.one*.032f,j,1,Gold);
                Rod(p,p-Y*.12f,.008f,Gold);
            }
            for(int s=-1;s<=1;s+=2){
                for(int j=0;j<8;j++){
                    float x=(.64f+j*.106f)*s;
                    float h=.32f+.076f*j;
                    Cylinder(V(x,1.37f+h*.5f,.233f-j*.04f),.041f,h,j%2==0?Gold:Sea,Metal,12);
                    Bead(V(x,1.38f+h,.233f-j*.04f),.047f,j%2==0?Glass:Sun,Light);
                }
                Lamp(V(s*1.316f,1.279f,-.314f),.76f,Sun);
            }
            Ring(V(0,1.855f,.314f),X*.643f,Y*.642f,.025f,Gold,Metal,60);
            Ring(V(0,1.855f,.315f),X*.588f,Y*.588f,.006f,Glass,Light,60);
            for(int j=0;j<27;j++){
                var p=V(.621f*Cos(j*Tau/27),1.855f+.621f*Sin(j*Tau/27),.313f);
                Bead(p,.018f,Pearl,Light,6);
            }
            var basePlate=Place(artRoot,"Secret of five notes",O);
            Pop();
            Seal("Glass celesta",brass);
            // The reward is private. Reuse a light-topology calf with its own pin.
            room.prize=Node(basePlate,"Fifth note",V(0,1.82f,.22f));
            var calf=Node(room.prize,"Passenger");
            var mesh=shoal.GetChild(0).GetComponent<MeshFilter>().sharedMesh;
            MeshObject(calf,mesh,cetacean);
            calf.localScale=Vector3.one*.032f;
            room.souvenir=room.prize.gameObject;
            room.souvenir.SetActive(false);
        }
        partial void Exhibits()
        {
            RecordPlayer();PrivatePiano();
            for(int s=-1;s<=1;s+=2){
                Seat(V(s*13.179f,EastHeight,-2.19f),0,2.108f);
                Seat(V(s*13.179f,EastHeight,2.19f),180,2.108f);
                Seat(V(s*2.149f,0,10.295f),s<0?49:-49,1.984f);
                Push(V(s*8.52f,0,-2.71f),s*36f);
                Box(0,1.002f,0,.099f,2.011f,.106f,Lac,Glaze);
                Plate(V(0,1.615f,-.108f),1.392f,.348f,s<0?27:28);
                Block("Wayfinding",Y*.81f,V(.19f,1.62f,.18f));Pop();
            }
            Seal("Velvet seats and signposts",brass);
        }
        void CabinetSettings()
        {
            Push(V(2.029f,0,-9.451f),53f);
            Box(0,1.301f,.084f,1.372f,1.898f,.175f,Lac,Glaze);
            Block("Mixer",V(0,1.123f,.106f),V(1.36f,2.25f,.161f));
            for(int k=-1;k<=1;k+=2)Post(V(k*.631f,0,.072f),2.221f,.36f,false);
            Plate(V(0,2.026f,-.044f),1.074f,.269f,26,0,true);
            for(int j=0;j<5;j++)Panel(4+j,new[]{11,12,15,17,19}[j],V(0,1.711f-j*.284f,-.075f),.938f);
            Lamp(V(0,2.542f,.053f),.756f,Sun);
            Pop();
        }
        void PortraitMirror()
        {
            Push(V(0,0,-14.84f),180);
            Box(0,1.631f,.067f,4.314f,2.832f,.239f,Lac,Glaze);
            Block("Portrait wall",V(0,1.55f,.07f),V(4.21f,3.1f,.239f));
            Plate(V(0,1.422f,-.142f),4.042f,2.021f,0,5,true);
            Plate(V(0,2.762f,-.133f),2.28f,.4987f,0,3,true);
            var prefab=Load<GameObject>("Packages/com.vrchat.worlds/Samples/UdonExampleScene/Prefabs/VRCMirror.prefab");
            var mirror=Place(artRoot,"Mirror glass",V(0,1.422f,-.162f));
            mirror.gameObject.layer=4;
            mirror.localScale=V(4.055f,2.024f,1);
            MeshObject(mirror,prefab.GetComponent<MeshFilter>().sharedMesh,prefab.GetComponent<Renderer>().sharedMaterial);
            var component=mirror.gameObject.AddComponent<VRCMirrorReflection>();
            var data=new SerializedObject(component);
            var layers=data.FindProperty("m_ReflectLayers");
            if(layers!=null)layers.intValue=(1<<0)|(1<<3)|(1<<9)|(1<<11)|(1<<13)|(1<<18);
            var pixel=data.FindProperty("m_DisablePixelLights");if(pixel!=null)pixel.boolValue=true;
            data.ApplyModifiedPropertiesWithoutUndo();
            room.mirror=mirror.gameObject;
            room.mirror.SetActive(false);
            for(int k=-1;k<=1;k+=2){
                Push(V(k*2.459f,0,-.41f),k*52f);
                Box(0,.631f,.032f,.19f,1.26f,.223f,Lac,Glaze);
                Panel(9,21,V(0,1.276f,-.106f),.761f,17);
                Block("Mirror switch stand",V(0,.617f,0),V(.224f,1.233f,.271f));
                Lamp(V(0,1.709f,.053f),.619f,Sun);Pop();
            }
            Pop();
        }
        partial void Lobby()
        {
            Push(V(-2.022f,0,-9.452f),-53f);
            Box(0,1.351f,.097f,1.491f,1.573f,.163f,Walnut,Wood);
            foreach(int k in new[]{-1,1})Post(V(k*.62f,0,.119f),2.133f,.429f,false);
            Block("Overture",V(0,1.093f,.119f),V(1.541f,2.18f,.212f));
            Plate(V(0,1.369f,-.03f),1.439f,1.439f,0,2);
            Lamp(V(0,2.403f,.024f),.693f,Sun);
            Pop();
            CabinetSettings();PortraitMirror();
            Push(V(-2.952f,0,-12.321f),-90);
            Plate(V(0,1.414f,-.082f),1.611f,1.812f,0,4,true);
            Block("Colophon",V(0,1.213f,.01f),V(1.577f,2.383f,.151f));
            Pop();
            Seat(V(2.298f,0,-11.69f),-90,1.814f);
            Plate(V(0,3.732f,-8.55f),3.03f,.664f,0,3,true);
            foreach(int s in new[]{-1,1})Rod(V(s*1.18f,4.66f,-8.55f),V(s*1.18f,4.03f,-8.55f),.021f,Gold);
            Seal("First collection",brass);
        }
        partial void Memorabilia()
        {
            for(int s=-1;s<=1;s+=2){
                Push(V(s*1.882f,0,12.628f));
                Lathe(O,Ink,Glaze,24,(0,.294f),(.079f,.316f),(.241f,.172f),(.692f,.083f),(.814f,.276f),(.871f,.326f),(.879f,0));
                Hoop(Y*.863f,.315f,.024f,Gold,Metal,26);
                Plate(V(0,.674f,-.271f),.794f,.197f,29,0,false,16);
                Block("Plinth",V(0,.436f,0),V(.465f,.872f,.472f));
                Cylinder(Y*.889f,.321f,.038f,Oak,Wood,22);
                Block("Plinth top",V(0,.873f,0),V(.601f,.07f,.601f));
                var pin=At(Y*.928f);Pop();
                Seal("Boat stand "+s,brass);
                Recast("Boat_lacquer",O,1.02f,s<0?White:Mint);
                Rod(Y*.046f,Y*.284f,.008f,Gold);
                Bead(Y*.284f,.038f,s<0?Sun:Glass,Light);
                var t=Seal("Hand boat "+s,brass,dynamicRoot,0,false);
                t.localPosition=pin;t.gameObject.layer=13;
                Collider(t,V(.416f,.174f,.141f),false,Y*.085f);
                var rb=t.gameObject.AddComponent<Rigidbody>();
                rb.mass=.19f;rb.collisionDetectionMode=CollisionDetectionMode.Continuous;
                var pickup=t.gameObject.AddComponent<VRCPickup>();
                pickup.InteractionText="纸船  /  小舟  /  Boat";
                pickup.UseText="星灯  /  星  /  Light";
                pickup.AutoHold=VRC_Pickup.AutoHoldMode.Yes;
                var sync=t.gameObject.AddComponent<VRCObjectSync>();
                sync.AllowCollisionOwnershipTransfer=false;
                var charm=Behaviour<HKCharm>(t);charm.token=pickup;
                charm.nest=pin;charm.room=room;charm.motion=sync;
                Ring(Y*.351f,X*.162f,Y*.163f,.007f,Gold,Metal,28);
                Jewel(Y*.386f,Y*.109f,X*.064f,s<0?Sun:Glass);
                var star=Seal("Pocket star "+s,brass,t,0,false);
                charm.star=star.gameObject;charm.star.SetActive(false);
            }
            Push(V(-2.814f,0,8.976f),-67);
            Box(0,.598f,0,.098f,1.189f,.152f,Ink,Glaze);
            Plate(V(0,1.106f,-.082f),1.016f,.254f,30,0,false,8);
            Block("Viewing sign",Y*.586f,V(.161f,1.171f,.149f));
            Pop();Seal("Pier plaque",brass);
        }
    }
}
