using System;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Hoshi
{
    public partial class Studio
    {
        const float Radius=8.4f, Width=3.21454f, Shoulder=7.76059f;
        const float EastHeight=.55f;
        float EdgeRadius(float a)
        {
            return Min(Radius,Shoulder/Max(Abs(Cos(a)),Abs(Sin(a))));
        }
        void BaseFloor()
        {
            const int n=144;
            for(int j=0;j<n;j++){
                float a=Tau*j/n,h=Tau*(j+1)/n;
                var p=P(a,4.832f);var f=P(h,4.832f);
                Tri(O,p,f,0x164659,Dial);
                var g=P(a,EdgeRadius(a));var k=P(h,EdgeRadius(h));
                Quad(p,f,k,g,j%3==0?0x975847:0x9c6150,Deck);
                Quad(g,k,k-Y*.33f,g-Y*.33f,Lac,Glaze);
                Quad(g-Y*.33f,k-Y*.33f,k-Y*.79f,g-Y*.79f,Walnut,Wood);
                if(j%2==0) {
                    Jewel(P(a,5.079f,.008f),P(a,.113f),P(a+PI/2,.037f),j%6==0?Sun:Gold,j%6==0?Light:Metal);
                    Jewel(P(a,7.21f,.009f),P(a,.14f),P(a+PI/2,.051f),Gold,Metal);
                }
            }
            foreach(float r in new[]{4.78f,4.85f,4.9f,5.26f,6.84f,7.06f,7.39f})
                Hoop(O,r,r==4.85f?.033f:.017f,Gold,Metal,156);
            // Contiguous collision surface under the inlay. No overlap at transitions.
            var ground=new Mesh{name="Walkable chord"};
            var v=new Vector3[n+1];var ind=new int[n*3];
            for(int i=0;i<n;i++){
                float a=i*Tau/n;v[i+1]=P(a,EdgeRadius(a));
                ind[3*i]=0;ind[3*i+1]=i+1;ind[3*i+2]=(i+1)%n+1;
            }
            ground.vertices=v;ground.triangles=ind;ground.RecalculateBounds();
            var col=Node(physicsRoot,"Rose walk").gameObject.AddComponent<MeshCollider>();
            col.sharedMesh=Keep(ground,"Walkable chord.asset");
            Seal("Meridian floor",brass,world,0,false);
        }
        void Bridge(string name,float start,float end,float w,float low=0,float high=0)
        {
            Vector3 ux=X*(2*w);
            Vector3 axis=V(0,high-low,end-start);
            var up=Vector3.Cross(axis,X).normalized;
            var mid=V(0,(low+high)*.5f,(end+start)*.5f);
            var rot=Quaternion.LookRotation(axis,up);
            Push(mid,rot);
            Block(name,-Y*.137f,V(w*2,.274f,axis.magnitude+.004f),true);
            Pop();
            for(int i=0;i<17;i++){
                float t=i/17f;float q=(i+1)/17f;
                Vector3 l=mid+axis*(t-.5f),r=mid+axis*(q-.5f);
                Quad(l-ux*.5f,l+ux*.5f,r+ux*.5f,r-ux*.5f,i%3==0?0x98553d:0xa36446,Deck);
            }
            foreach(int s in new[]{-1,1}){
                var edge=mid+X*(w*s);
                Beam(edge-Y*.19f,X*.15f,Y*.38f,axis,Ink,Glaze);
                Beam(edge-Y*.29f,X*.22f,Y*.051f,axis,Gold,Metal);
                Beam(edge-Y*.64f,X*.36f,Y*.58f,axis,Walnut,Wood);
                foreach(float strip in new[]{.197f,.262f,.47f})
                    Beam(edge-X*s*strip,X*(strip<.2f?.057f:.021f),Y*.018f,axis,Gold,Metal);
                for(int k=0;k<(end-start)*1.12f;k++)
                    Bead(edge-X*s*.365f+axis*((k+.5f)/Ceil((end-start)*1.12f)-.5f),.027f,Sun,Light,6);
            }
        }
        void PlankBridges()
        {
            for(int j=0;j<4;j++){
                Push(O,j*90);
                bool wing=(j&1)!=0;
                if(wing){
                    Bridge("Accessible ramp",Shoulder,11.16f,Width,0,EastHeight);
                    Bridge("Private loggia",11.16f,17.14f,Width,EastHeight,EastHeight);
                }else{
                    Bridge(j==0?"Proscenium":"Lobby",Shoulder,j==0?14.6f:15.5f,Width);
                }
                float length=wing?17.14f:j==0?14.6f:15.5f;
                float y=wing?EastHeight:0;
                Box(0,y-.185f,length,Width*2,.37f,.14f,Lac,Glaze);
                Box(0,y-.32f,length,Width*2,.066f,.19f,Gold,Metal);
                for(int i=1;i<8;i++){
                    float h=wing?EastHeight:0;
                    var q=V((i-4)*.35f,h+.009f,length-1.1f);
                    Jewel(q,X*.054f,Z*.26f,i==4?Sun:Gold,i==4?Light:Metal);
                }
                Pop();
            }
            Seal("Four gangways",brass,world,0,false);
        }
        void Rail(Vector3 a,Vector3 f,int parts=1,float ht=.944f,bool ornate=true)
        {
            float yaw=Atan2(-(f.z-a.z),f.x-a.x)*Rad2Deg;
            float span=new Vector2(f.x-a.x,f.z-a.z).magnitude;
            Push((a+f)*.5f,yaw);
            Vector3 path=V(span,f.y-a.y,0);
            Block("Balustrade",Y*(ht*.56f),V(span+.04f,ht*1.12f+Abs(f.y-a.y),.135f));
            Beam(Y*(ht-.022f),path,Y*.074f,Z*.116f,Red,Wood);
            Beam(Y*(ht-.075f),path,Y*.022f,Z*.089f,Gold,Metal);
            Beam(Y*.108f,path,Y*.105f,Z*.095f,Ink,Glaze);
            Beam(Y*.18f,path,Y*.032f,Z*.065f,Gold,Metal);
            for(int j=0;j<=parts;j++){
                var p=path*((float)j/parts-.5f);
                Box(p+Y*(ht*.5f),.132f,ht,.132f,Lac,Glaze);
                foreach(float h in new[]{.199f,ht-.097f,ht+.02f})Box(p+Y*h,.16f,.045f,.16f,Gold,Metal);
                Bead(p+Y*(ht+.099f),.075f,Gold,Metal);
                if(j==0)continue;
                var centre=p-path*(.5f/parts)+Y*(ht*.528f);
                if(ornate){
                    float r=(ht-.26f)*.397f;
                    Ring(centre,X*r,Y*r,.018f,Gold,Metal,20,4);
                    Jewel(centre,X*.089f,Y*.201f,Sun,Light);
                    foreach(int s in new[]{-1,1}){
                        var off=path*(s*.45f/parts);
                        var v=centre+off;
                        Curve(v+Y*r,v+Y*.11f,centre+X*s*r+Y*.33f,centre+X*s*r,.02f,Sea,Metal,7,4);
                        Curve(v-Y*r,v-Y*.12f,centre+X*s*r-Y*.33f,centre+X*s*r,.02f,Sea,Metal,7,4);
                    }
                }
                else {
                    for(int k=0;k<2;k++)Beam(centre+Y*(.205f*k-.11f),path/parts,Y*.028f,Z*.033f,Gold,Metal);
                }
            }
            Pop();
        }
        void Railing()
        {
            for(int j=0;j<4;j++){
                Push(O,j*90);
                bool wing=j%2==1;
                float length=wing?17.14f:j==0?14.6f:15.5f;
                for(int i=0;i<4;i++){
                    Vector3 p=P(PI/8+PI*i/16,8.264f),f=P(PI/8+PI*(i+1)/16,8.264f);
                    Rail(p,f,1,.93f,i%2==0);
                }
                foreach(int s in new[]{-1,1}){
                    float x=s*(Width-.096f);
                    if(wing){
                        Rail(V(x,0,Shoulder-.09f),V(x,EastHeight,11.16f),2,.919f,false);
                        Rail(V(x,EastHeight,11.16f),V(x,EastHeight,length-.13f),4);
                    } else{
                        Rail(V(x,0,Shoulder-.09f),V(x,0,length-.13f),5,.898f);
                    }
                }
                Rail(V(-Width+.12f,wing?EastHeight:0,length-.13f),V(Width-.12f,wing?EastHeight:0,length-.13f),4,j==0?.795f:.975f,j!=2);
                Pop();
                Seal("Gallery rails "+j,brass);
            }
        }
        void Lamp(Vector3 p,float scale=1,int color=Sun,float drop=0,bool floorLight=true)
        {
            Push(p);
            float r=scale;
            if(drop>0){
                Rod(Y*(r*.329f),Y*drop,.014f,Gold,Metal,6);
                Bead(Y*(.29f*drop),.041f,Gold,Metal,7);
            }
            Oval(O,V(.177f,.274f,.177f)*r,color,Light,14,10);
            for(int j=0;j<6;j++){
                Vector3 x=D(j*PI/3);
                Curve(Y*r*.272f+x*(.092f*r),Y*r*.11f+x*.224f*r,-Y*r*.11f+x*.224f*r,-Y*r*.272f+x*.092f*r,.009f*r,Walnut,Metal,7,4);
            }
            for(int i=0;i<5;i++)Hoop(Y*r*(i-2)*.080f,r*(.18f-.0071f*(i-2)*(i-2)),.0047f*r,Copper,Metal,12);
            foreach(int k in new[]{1,-1}){
                Cylinder(Y*(.256f*r*k),.125f*r,.062f*r,Ink,Glaze,12);
                Cylinder(Y*(.285f*r*k),.142f*r,.019f*r,Gold,Metal,12);
                Bead(Y*(.334f*r*k),.052f*r,Gold,Metal);
            }
            if(drop>0){
                Rod(-Y*.35f*r,-Y*.535f*r,.018f*r,Red,Silk,6,1.7f);
                Bead(-Y*.403f*r,.036f*r,Gold,Metal,7);
            }
            Halo(O,r*1.35f,color,.49f,.27f);
            if(floorLight)Pool(O,1.68f*r,.71f);
            Pop();
        }
        void Post(Vector3 p,float height,float width=1,bool collision=true)
        {
            Push(p);
            var w=width;
            Lathe(O,Ink,Glaze,12,(-2.07f,.234f*w),(.062f,.284f*w),(.19f,.278f*w),
              (.27f,.224f*w),(.631f,.202f*w),(.74f,.156f*w),(height-.58f,.139f*w),
              (height-.451f,.184f*w),(height-.22f,.21f*w),(height-.14f,.32f*w),(height,.32f*w),(height,0));
            for(int i=0;i<8;i++){
                Vector3 q=D(i*Tau/8)*w;
                Rod(Y*.728f+q*.154f,Y*(height-.44f)+q*.138f,.021f*w,i%2==0?Gold:Sea,Metal,5);
            }
            foreach(float h in new[]{.096f,.241f,.594f,.728f,1.05f,height-.625f,height-.427f,height-.15f,height}){
                float r=h<.2f||h>height-.21f?.305f:h<.70f||h>height-.5f?.226f:.170f;
                Cylinder(Y*h,r*w,.051f,Gold,Metal,12);
            }
            if(collision)Block("Enamel pier",Y*(height*.5f),V(.412f*w,height,.412f*w));
            Pop();
        }
        void Rib(float w,float low,float rise,float z,bool inlay=true)
        {
            Func<float,Vector3> arc=t=>V(-w*Cos(t*PI),low+rise*Sin(t*PI),z);
            for(int i=0;i<30;i++) {
                Vector3 p=arc(i/30f),q=arc((i+1)/30f);
                Beam((p+q)*.5f,q-p,Vector3.Cross(Z,q-p).normalized*.216f,Z*.25f,Lac,Glaze);
            }
            foreach(int k in new[]{-1,1}){
                Sweep(t=>arc(t)+Z*(k*.134f),42,t=>.034f,Gold,Metal,6);
                if(inlay){
                    Sweep(t=>arc(t)+Z*k*.130f-Y*.128f,38,t=>.012f,Sun,Light,5);
                    for(int i=1;i<22;i++){
                        var p=arc(i/22f)+Z*k*.133f;
                        Bead(p,.046f,i%2==0?Sun:Gold,i%2==0?Light:Metal,7);
                    }
                }
            }
            if(!inlay)return;
            foreach(int s in new[]{1,-1}){
                var a=V(s*w,low-1.16f,z);
                Curve(a,a+Y*1.3f-X*s*.21f,V(s*w*.77f,low+rise*.662f,z),V(s*w*.43f,low+rise*.86f,z),.057f,Gold);
                Curve(a+Y*.18f,a-X*s*.71f+Y*1.29f,V(s*w*.65f,low+rise*.683f,z),V(s*w*.926f,low+rise*.305f,z),.047f,Sea);
                Ring(V(s*(w-.401f),low+.23f,z),X*.235f,Y*.236f,.026f,Gold,Metal,20);
                Jewel(V(s*(w-.401f),low+.23f,z),X*.071f,Y*.165f,Sun);
            }
        }
        // Fan-shaped copper roof between the railway arches. Lamps and vine racks
        // remain separate from the overhead eaves, leaving a clear height of 2.6 m.
        void Canopy(float start,float stop,int count,float low,float rise,bool full)
        {
            float w=Width-.184f;
            for(int j=0;j<=count;j++){
                float z=Lerp(start,stop,(float)j/count);bool end=j==0||j==count;
                foreach(int s in new[]{-1,1}){
                    Post(V(s*w,0,z),low+.22f,end?1:.86f);
                    if(end)Lamp(V(s*(w-.619f),low+.235f,z),1.07f,Sun,rise*.54f);
                    else Lamp(V(s*(w-.275f),low-.083f,z),.88f,Sun,rise*.39f);
                }
                Rib(w,low,rise,z,end);
            }
            for(int k=0;k<24;k++){
                float a=k*PI/24,f=(k+1)*PI/24;
                Vector3 p=V(-w*Cos(a),low+rise*Sin(a),start);
                Vector3 q=V(-w*Cos(f),low+rise*Sin(f),start);
                Vector3 v=Z*(stop-start);
                if(full||k<5||k>=19||k==11||k==12)
                    Quad(p+Y*.15f,q+Y*.15f,q+Y*.15f+v,p+Y*.15f+v,k%2==0?Walnut:Oak,Wood);
                if(full||k%2==0||k<5||k>=19){
                    Box(p+v*.5f+.067f*Y,.08f,.14f,v.z+.28f,Lac,Glaze);
                    Rod(p,p+v,.019f,Gold);
                }
            }
            for(int s=-1;s<=1;s+=2){
                Box(s*w,low-.041f,(start+stop)*.5f,.24f,.22f,stop-start+.45f,Lac,Glaze);
                Box(s*w,low-.136f,(start+stop)*.5f,.263f,.034f,stop-start+.52f,Gold,Metal);
            }
        }
        void LanternWalk()
        {
            Push(O,180);
            Canopy(8.35f,15.11f,3,3.12f,1.742f,true);
            Pop();
            Seal("House of departures",brass);
            foreach(int s in new[]{-1,1}){
                Push(Y*EastHeight,s*90f);
                Canopy(11.586f,16.84f,2,3.02f,1.53f,false);
                Pop();
                Seal(s<0?"Mios gallery":"Aois gallery",brass);
            }
            // Eight stanchions surround the rose. The north pair is short so that
            // even seated players can see the passing whale and the entire moon.
            for(int j=0;j<4;j++){
                Push(O,90*j);
                foreach(int s in new[]{-1,1}){
                    Vector3 p=V(s*3.076f,0,7.562f);
                    float ht=j==0?1.32f:j==2?3.78f:4.65f;
                    Post(p,ht,1.1f);
                    var tip=p+Y*ht;
                    Lamp(tip+Y*.446f,1.235f,Sun);
                    Ring(tip+Y*.452f,X*.358f,Y*.474f,.024f,Gold,Metal,26);
                    Bead(tip+Y*1.037f,.065f,Mint,Light);
                }
                if((j&1)==1)Rib(3.077f,4.26f,1.59f,7.56f);
                Pop();
                Seal("Cardinal portal "+j,brass);
            }
        }
        void Crown()
        {
            // Brass meridians follow the original radius of the platform turntable.
            for(int side=-1;side<=1;side+=2){
                Func<float,Vector3> bow=t=>P(side*(PI*.125f+PI*.75f*t),8.16f,
                    Lerp(1.21f,3.78f,t)+2.98f*Sin(PI*t));
                for(int j=0;j<3;j++){
                    int k=j;
                    Sweep(t=>bow(t)+Y*k*.117f,64,t=>k==1?.051f:.023f,k==1?Sea:Gold,Metal,6);
                }
                for(int j=1;j<38;j++){
                    var p=bow(j/38f);
                    Rod(p,p+Y*.249f,.016f,Gold);
                    if(j%7==0)Lamp(p-Y*.62f,.885f,Sun,.62f);
                    else Bead(p-Y*.041f,.053f,j%3==0?Glass:Sun,Light,6);
                }
            }
            for(int j=0;j<3;j++){
                float z=-5.8f+j*2.525f;float w=Sqrt(8.16f*8.16f-z*z);
                Func<float,Vector3> cable=t=>V(w*(t*2-1),Lerp(5.96f,7.132f,j*.5f)-.92f*Sin(t*PI),z);
                float u=(Atan2(w,z)-PI*.125f)/(PI*.75f);
                float tie=Lerp(1.21f,3.78f,u)+2.98f*Sin(u*PI);
                foreach(int side in new[]{-1,1}){
                    Vector3 a=cable(side==-1?0:1);
                    var lower=V(side*w,tie,z);
                    Rod(a,lower,.045f,Gold);
                    Bead(a,.085f,Pearl,Light);
                    Cylinder(lower+Y*.124f,.086f,.29f,Copper);
                    foreach(float h in new[]{.01f,.23f})
                        Hoop(lower+Y*h,.095f,.022f,Gold,Metal,12);
                }
                Sweep(cable,32,t=>.016f,Ink,Metal,5);
                for(int k=1;k<25;k++){
                    float t=k/25f;
                    var p=cable(t);
                    if((k+j*2)%6==0)Lamp(p-Y*.52f,.722f,Sun,.52f);
                    else{
                        Bead(p-Y*.061f,.049f,Sun,Light,8);
                        Halo(p-Y*.061f,.468f,Sun,.619f,.78f);
                    }
                }
            }
            Seal("Catenary and crown",brass);
            for(int s=-1;s<=1;s+=2){
                for(int k=0;k<2;k++){
                    var p=V(s*3.071f,0,10.19f+k*4.07f);
                    Post(p,1.176f,.792f);
                    Lamp(p+Y*1.536f,1,Sun);
                }
            }
            Seal("Observation deck lamps",brass);
        }
        partial void Interior()
        {
            BaseFloor();PlankBridges();Railing();LanternWalk();Crown();
        }
    }
}
