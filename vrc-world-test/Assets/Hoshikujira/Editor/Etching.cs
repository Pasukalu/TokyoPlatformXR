using UnityEngine;
using System;
using static UnityEngine.Mathf;

namespace Hoshi
{
    public partial class Studio
    {
        // Projection from the key light onto the deck. Baked once in the editor,
        // never renders a shadow map or an extra camera on the headset.
        const int MapSize=1536;
        const float Pixels=MapSize/40f;
        static Vector2 CastToFloor(Vector3 v)
        {
            return U((v.x+.5f*40-v.y*(.572f/.527f))*Pixels,(v.z+20-v.y*(.629f/.527f))*Pixels);
        }
        static float Wedge(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        static void Deposit(float[] depth,Vector2 p,Vector2 q,Vector2 r)
        {
            int x0=Max(0,FloorToInt(Min(p.x,Min(q.x,r.x))));
            int x1=Min(MapSize-1,CeilToInt(Max(p.x,Max(q.x,r.x))));
            int y0=Max(0,FloorToInt(Min(p.y,Min(q.y,r.y))));
            int y1=Min(MapSize-1,CeilToInt(Max(p.y,Max(q.y,r.y))));
            var a=q-p;var b=r-p;float area=Wedge(a,b);
            if(Abs(area)<.02f)return;
            for(int y=y0;y<=y1;y++){
                float s=Wedge(U(x0+.5f,y+.5f)-p,b)/area;
                float t=Wedge(a,U(x0+.5f,y+.5f)-p)/area;
                for(int x=x0;x<=x1;x++){
                    if(s>=0 && t>=0 && s+t<=1)depth[y*MapSize+x]=1;
                    s+=b.y/area;t-=a.y/area;
                }
            }
        }
        static void Stamp(float[] field,Vector4 light)
        {
            int r=CeilToInt(light.z*Pixels*1.36f);
            int u=RoundToInt((20+light.x)*Pixels);
            int v=RoundToInt((20+light.y)*Pixels);
            float f=1/(light.z*light.z*Pixels*Pixels);
            for(int y=Max(0,v-r);y<=Min(MapSize-1,v+r);y++)
                for(int x=Max(0,u-r);x<=Min(MapSize-1,u+r);x++)
                    field[y*MapSize+x]+=light.w*Exp(-2.74f*((x-u)*(x-u)+(y-v)*(y-v))*f);
        }
        static float[] Blur(float[] field,int stride)
        {
            float[] temp=new float[field.Length];
            for(int i=stride;i<temp.Length-stride;i++)
                temp[i]=.25f*field[i-stride]+.5f*field[i]+.25f*field[i+stride];
            return temp;
        }
        partial void Bake()
        {
            var depth=new float[MapSize*MapSize];
            var contact=new float[depth.Length];var light=new float[depth.Length];
            foreach(var obj in casters) {
                var mesh=obj.sharedMesh;
                var v=mesh.vertices;var tris=mesh.triangles;
                Matrix4x4 toWorld=obj.transform.localToWorldMatrix;
                Vector2[] uv=new Vector2[v.Length];
                for(int j=0;j<v.Length;j++){
                    v[j]=toWorld.MultiplyPoint3x4(v[j]);uv[j]=CastToFloor(v[j]);
                }
                for(int j=0;j<tris.Length;j+=3){
                    int a=tris[j],f=tris[j+1],g=tris[j+2];
                    if(v[a].y+v[f].y+v[g].y<.12f)continue;
                    Deposit(depth,uv[a],uv[f],uv[g]);
                }
            }
            foreach(var p in shades)Stamp(contact,p);
            foreach(var p in lamps)Stamp(light,p);
            depth=Blur(Blur(Blur(Blur(depth,MapSize),1),2*MapSize),2);
            var pixels=new Color32[depth.Length];
            for(int j=0;j<depth.Length;j++)
                pixels[j]=new Color(Exp(-contact[j]*1.55f),Clamp01(light[j]),1-depth[j],1);
            var tex=new Texture2D(MapSize,MapSize,TextureFormat.RGBA32,true,true){name="Pier shadows",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            tex.SetPixels32(pixels);tex.Apply(true);
            tex=Keep(tex,"Pier shadows.asset");
            foreach(var m in library.Values)if(m.HasProperty("_Baked"))m.SetTexture("_Baked",tex);
            Report("Etching static="+casters.Count+" lamps="+lamps.Count+" contacts="+shades.Count);
        }
    }
}
