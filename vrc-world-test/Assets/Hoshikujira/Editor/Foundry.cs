// Hoshikujira · tooling only. All dimensions in metres, +Z opens out to sea.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using static UnityEngine.Mathf;

namespace Hoshi
{
    public partial class Studio
    {
        const float Tau=PI*2;
        static readonly Vector3 X=Vector3.right, Y=Vector3.up, Z=Vector3.forward, O=Vector3.zero;
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static Vector2 U(float x,float y)=>new Vector2(x,y);
        static Vector3 D(float a)=>X*Sin(a)+Z*Cos(a);
        static Quaternion Yaw(float a)=>Quaternion.AngleAxis(a,Y);
        static Vector3 P(float a,float r,float h=0)=>D(a)*r+Y*h;
        static Color32 C(int c,float value=1,byte alpha=255)=>new Color32(
            (byte)Clamp((c>>16&255)*value,0,255),(byte)Clamp((c>>8&255)*value,0,255),(byte)Clamp((c&255)*value,0,255),alpha);
        static Color Lit(int rgb,float k=1)=>((Color)C(rgb)).linear*k;
        static Vector3 Bezier(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float t)
        { float v=1-t;return v*v*v*a+3*v*v*t*b+3*v*t*t*c+t*t*t*d; }
        readonly System.Random random=new System.Random(21260831);
        float Rand(float a=0,float b=1)=>Lerp(a,b,(float)random.NextDouble());
        int Pick(params int[] c)=>c[random.Next(c.Length)];

        const int Ink=0x112b39, Soot=0x271d2a, Slate=0x274054, Lac=0x155465, Sea=0x278589,
            Oak=0xb06b42, Walnut=0x773a2e, Black=0x17182b, Mint=0x70e8d4, Glass=0x40e5ff, Pearl=0xffe8b6,
            Sun=0xffb65d, Gold=0xeda951, Rose=0xff7972, Copper=0xbd653c, Red=0xb63633, Lilac=0xc6a4ff,
            Teal=0x139d9a, Silver=0xa1c6ca, Shadow=0x131735, White=0xffffff;
        const float Paint=0, Wood=1, Metal=2, Light=3, Glaze=4, Leaf=5, Dial=6, Deck=7, Detail=8,
            Distant=9, Star=10, Silk=11, Atlas=12, Reed=13, Backlit=14, Print=15;
        static readonly int[] Lights={Glass,Sun,Rose};
        static readonly int[] Lacquers={0x128998,0xc25314,0xab3454};

        internal static T Keep<T>(T asset,string file) where T:Object
        {
            string path=Dir+"Works/"+file;
            var previous=AssetDatabase.LoadAssetAtPath<T>(path);
            if(!previous){ AssetDatabase.CreateAsset(asset,path);return asset; }
            EditorUtility.CopySerialized(asset,previous);
            Object.DestroyImmediate(asset);EditorUtility.SetDirty(previous);
            return previous;
        }
        readonly Dictionary<string,Material> library=new Dictionary<string,Material>();
        Material Finish(string name,string shader,params string[] pairs)
        {
            if(library.TryGetValue(name,out var result))return result;
            var code=Load<Shader>(Dir+"Shaders/"+shader+".shader");
            Check(!ShaderUtil.ShaderHasError(code),"Broken "+shader);
            var m=new Material(code){name=name};
            for(int i=0;i<pairs.Length;i+=2)
            {
                string tex=pairs[i+1];
                m.SetTexture(pairs[i],Load<Texture2D>(tex.StartsWith("Assets/")?tex:Dir+"Art/"+tex+".png"));
            }
            result=Keep(m,name+".mat");library.Add(name,result);return result;
        }
        Transform world,dynamicRoot,physicsRoot;
        Material shell,brass,glow,sea,sky,cetacean;
        static Transform Node(Transform root,string name,Vector3 pos=default)
        {
            var t=new GameObject(name).transform;
            if(root)t.SetParent(root,false);
            t.localPosition=pos;
            return t;
        }
        // Local frame stack is independent of renderer grouping, allowing an entire
        // colonnade or instrument to share a single mesh, shader and draw.
        readonly Stack<(Vector3,Quaternion)> frames=new Stack<(Vector3,Quaternion)>();
        Vector3 baseP;
        Quaternion baseQ=Quaternion.identity;
        Vector3 At(Vector3 p)=>baseP+baseQ*p;
        void Push(Vector3 p,Quaternion q)
        {
            frames.Push((baseP,baseQ));baseP=At(p);baseQ*=q;
        }
        void Push(Vector3 p,float yaw=0)=>Push(p,Yaw(yaw));
        void Pop(){ (baseP,baseQ)=frames.Pop(); }
        Transform Place(Transform root,string name,Vector3 local)
        {
            var t=Node(root,name,At(local));t.localRotation=baseQ;return t;
        }
        readonly List<MeshFilter> casters=new List<MeshFilter>();
        readonly List<Vector4> lamps=new List<Vector4>();
        readonly List<Vector4> shades=new List<Vector4>();
        int triangles;
        static MeshRenderer MeshObject(Transform where,Mesh mesh,Material mat)
        {
            where.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=where.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial=mat;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return r;
        }
        static BoxCollider Collider(Transform t,Vector3 size,bool trigger=false,Vector3 center=default)
        {
            var b=t.gameObject.AddComponent<BoxCollider>();
            b.size=size;b.isTrigger=trigger;b.center=center;
            return b;
        }
        BoxCollider Block(string name,Vector3 p,Vector3 size,bool ground=false)
        {
            var t=Place(physicsRoot,name,p);
            t.gameObject.layer=ground?0:11;
            var b=Collider(t,size);
            if(!ground && size.y>.24f && size.x<5 && size.z<5 && p.y-size.y*.5f<.3f)
                Shade(p,Min(1.6f,.32f+.56f*Max(size.x,size.z)),.63f);
            return b;
        }
        void Shade(Vector3 p,float radius,float strength=.65f)
        {
            Vector3 a=At(p);shades.Add(new Vector4(a.x,a.z,radius,strength));
        }
        void Pool(Vector3 p,float radius,float strength=1)
        {
            Vector3 a=At(p);lamps.Add(new Vector4(a.x,a.z,radius,strength));
        }
        sealed class Batch
        {
            public readonly List<Vector3> pos=new List<Vector3>(),normal=new List<Vector3>();
            public readonly List<Vector2> uv=new List<Vector2>(),kind=new List<Vector2>();
            public readonly List<Color32> tint=new List<Color32>();
            public readonly List<int> idx=new List<int>();
            public int Add(Vector3 p,Vector3 n,Vector2 tex,Color32 color,Vector2 meta)
            {
                int i=pos.Count;pos.Add(p);normal.Add(n);uv.Add(tex);kind.Add(meta);tint.Add(color);return i;
            }
            public void Tri(int a,int b,int c){idx.Add(a);idx.Add(b);idx.Add(c);}
            public void Quad(int a,int b,int c,int d){Tri(a,b,c);Tri(a,c,d);}
            public Mesh FinishMesh(string name,float expansion)
            {
                Check(pos.Count>0,"Empty batch "+name);
                var m=new Mesh{name=name,indexFormat=pos.Count>65530?IndexFormat.UInt32:IndexFormat.UInt16};
                m.SetVertices(pos);m.SetNormals(normal);m.SetUVs(0,uv);m.SetUVs(1,kind);
                m.SetColors(tint);m.SetTriangles(idx,0);m.RecalculateBounds();
                if(expansion>0){var b=m.bounds;b.Expand(expansion);m.bounds=b;}
                pos.Clear();normal.Clear();uv.Clear();kind.Clear();tint.Clear();idx.Clear();
                return Keep(m,name+".asset");
            }
        }
        readonly Batch b=new Batch(),halos=new Batch(),dust=new Batch();
        float channel;
        Transform Seal(string name,Material mat=null,Transform parent=null,float margin=0,bool cast=true,Batch batch=null)
        {
            var use=batch??b;
            triangles+=use.idx.Count/3;
            var mesh=use.FinishMesh(name,margin);
            Transform t=Node(parent?parent:world,name);
            var r=MeshObject(t,mesh,mat?mat:brass);
            if(cast)casters.Add(r.GetComponent<MeshFilter>());
            return t;
        }
        void Halo(Vector3 p,float size,int color,float energy=.45f,float flare=0,Batch target=null)
        {
            var h=target??halos;int j=h.pos.Count;
            var c=C(color,1,(byte)RoundToInt(255*Clamp01(energy)));
            var q=At(p);var type=U(size,flare);
            for(int i=0;i<4;i++)h.Add(q,Y,U(i==0||i==3?-1:1,i<2?-1:1),c,type);
            h.Quad(j,j+1,j+2,j+3);
        }
        void Quad(Vector3 a,Vector3 f,Vector3 g,Vector3 h,int rgb,float type=Paint,float scale=1,Vector2? lo=null,Vector2? hi=null)
        {
            var n=baseQ*Vector3.Cross(f-a,h-a).normalized;
            if(n.sqrMagnitude<.1f)n=baseQ*Vector3.Cross(g-f,a-f).normalized;
            var c=C(rgb,scale);var k=U(type,channel);
            var l=lo??Vector2.zero;var r=hi??Vector2.one;
            int j=b.Add(At(a),n,l,c,k);
            b.Add(At(f),n,U(r.x,l.y),c,k);b.Add(At(g),n,r,c,k);b.Add(At(h),n,U(l.x,r.y),c,k);
            b.Quad(j,j+1,j+2,j+3);
        }
        void Tri(Vector3 a,Vector3 f,Vector3 g,int rgb,float type=Paint,float scale=1)
        {
            var n=baseQ*Vector3.Cross(f-a,g-a).normalized;var c=C(rgb,scale);var k=U(type,channel);
            int j=b.Add(At(a),n,U(0,0),c,k);
            b.Add(At(f),n,U(1,0),c,k);b.Add(At(g),n,U(.5f,1),c,k);b.Tri(j,j+1,j+2);
        }
        void Face(Vector3 p,Vector3 u,Vector3 v,int rgb,float type=Paint,float scale=1)
        {
            u*=.5f;v*=.5f;Quad(p-u-v,p+u-v,p+u+v,p-u+v,rgb,type,scale);
        }
        void Beam(Vector3 p,Vector3 x,Vector3 y,Vector3 z,int rgb,float type=Paint)
        {
            Face(p-z*.5f,x,y,rgb,type);Face(p+z*.5f,-x,y,rgb,type);
            Face(p+y*.5f,x,z,rgb,type);Face(p-y*.5f,-x,z,rgb,type);
            Face(p+x*.5f,z,y,rgb,type);Face(p-x*.5f,-z,y,rgb,type);
        }
        void Box(Vector3 p,float x,float y,float z,int rgb,float type=Paint)=>Beam(p,X*x,Y*y,Z*z,rgb,type);
        void Box(float x,float y,float z,float w,float h,float d,int rgb,float type=Paint)=>Box(V(x,y,z),w,h,d,rgb,type);
        void Span(Vector3 a,Vector3 f,float width,float height,int rgb,float type=Paint)
        {
            var u=(f-a).normalized;
            var w=Vector3.Cross(u,Abs(u.y)>.99f?Z:Y).normalized;
            Beam((f+a)*.5f,f-a,Vector3.Cross(w,u)*height,w*width,rgb,type);
        }
        // Continuous sweep with parallel-transported frames. Explicit normals keep
        // the bell lips, whale fins and thin metalwork smooth in both eyes.
        void Sweep(Func<float,Vector3> path,int steps,Func<float,float> radius,int color,float type=Metal,int sides=6,bool closed=false)
        {
            var seed=Y;
            int first=b.pos.Count;
            for(int j=0;j<=steps;j++)
            {
                float u=(float)j/steps;float du=.24f/steps;
                var p=path(u);
                var tangent=(path(closed?u+du:Min(u+du,1))-path(closed?u-du:Max(0,u-du))).normalized;
                if(Abs(Vector3.Dot(seed,tangent))>.998f)seed=Abs(tangent.x)>.99f?Z:X;
                var side=Vector3.Cross(seed,tangent).normalized;
                seed=Vector3.Cross(tangent,side).normalized;
                var r=radius(u);
                for(int k=0;k<sides;k++)
                {
                    float t=Tau*k/sides;
                    var n=seed*Cos(t)+side*Sin(t);
                    int i=b.Add(At(p+n*r),baseQ*n,U(u,(float)k/sides),C(color),U(type,channel));
                    if(j>0){int next=k+1==sides?i+1-sides:i+1;b.Quad(i-sides,i,next,next-sides);}
                }
            }
        }
        void Rod(Vector3 a,Vector3 f,float r,int color,float type=Metal,int sides=7,float taper=1)
        {
            if((a-f).sqrMagnitude<1e-10f)return;
            Sweep(t=>Vector3.Lerp(a,f,t),1,t=>r*Lerp(1,taper,t),color,type,sides);
        }
        void Curve(Vector3 a,Vector3 f,Vector3 g,Vector3 h,float radius,int rgb,float type=Metal,int steps=16,int sides=6,float taper=1)
            =>Sweep(t=>Bezier(a,f,g,h,t),steps,t=>radius*Lerp(1,taper,t),rgb,type,sides);
        void Ring(Vector3 p,Vector3 u,Vector3 v,float r,int rgb,float type=Metal,int steps=48,int sides=6,float a=0,float arc=Tau)
            =>Sweep(t=>p+u*Cos(a+arc*t)+v*Sin(a+arc*t),steps,t=>r,rgb,type,sides,Abs(arc-Tau)<.0001f);
        void Hoop(Vector3 p,float radius,float wire,int rgb=Gold,float type=Metal,int steps=32)
            =>Ring(p,X*radius,Z*radius,wire,rgb,type,steps);
        void Lathe(Vector3 p,int rgb,float type,int sides,params (float h,float radius)[] line)
        {
            for(int j=0;j<line.Length-1;j++)
            {
                var l=line[j];var h=line[j+1];
                Vector2 slope=U(h.h-l.h,l.radius-h.radius).normalized;
                for(int i=0;i<=sides;i++)
                {
                    float t=(float)i/sides;var v=D(t*Tau);
                    Vector3 n=baseQ*(slope.x*v+slope.y*Y);
                    var c=C(rgb);var k=U(type,channel);
                    int q=b.Add(At(p+l.h*Y+v*l.radius),n,U(t,(float)j/(line.Length-1)),c,k);
                    b.Add(At(p+h.h*Y+v*h.radius),n,U(t,(float)(j+1)/(line.Length-1)),c,k);
                    if(i>0){
                        if(l.radius>.00001f)b.Tri(q-2,q,q+1);
                        if(h.radius>.00001f)b.Tri(q-2,q+1,q-1);
                    }
                }
            }
        }
        void Cylinder(Vector3 p,float radius,float height,int rgb,float type=Metal,int sides=24)
            =>Lathe(p,rgb,type,sides,(-height/2,0),(-height/2,radius),(height/2,radius),(height/2,0));
        void Oval(Vector3 p,Vector3 size,int rgb,float type=Paint,int n=12,int m=8)
        {
            for(int j=0;j<=m;j++)
            {
                float h=(float)j/m;float a=PI*(h-.5f);
                for(int i=0;i<=n;i++)
                {
                    float u=(float)i/n;
                    var f=D(u*Tau)*Cos(a)+Y*Sin(a);
                    var normal=V(f.x/size.x,f.y/size.y,f.z/size.z).normalized;
                    int k=b.Add(At(p+Vector3.Scale(f,size)),baseQ*normal,U(u,h),C(rgb),U(type,channel));
                    if(i>0 && j>0){
                        if(j>1)b.Tri(k-n-2,k-n-1,k);
                        if(j<m)b.Tri(k-n-2,k,k-1);
                    }
                }
            }
        }
        void Bead(Vector3 p,float radius,int rgb=Gold,float type=Metal,int n=8)=>Oval(p,Vector3.one*radius,rgb,type,n,n/2+1);
        void Jewel(Vector3 p,Vector3 u,Vector3 v,int rgb,float type=Light,float inner=.35f)
        {
            Vector3 tip=p+Vector3.Cross(u,v).normalized*u.magnitude*inner;
            for(int i=0;i<4;i++){
                Vector3 a=i==0?u:i==1?v:i==2?-u:-v;
                Vector3 f=i==0?v:i==1?-u:i==2?-v:u;
                Tri(p+a,p+f,tip,rgb,type,i%2==0?1:.85f);
            }
        }
        void Recast(string path,Vector3 p,float scale,int tint=White,float type=Atlas)
        {
            var mesh=Load<Mesh>(Tide+"Edition/"+path+".asset");
            int n=b.pos.Count;
            var pos=mesh.vertices;var uv=mesh.uv;var colors=mesh.colors32;var normals=mesh.normals;
            for(int i=0;i<pos.Length;i++){
                Color32 c=(Color)colors[i]*(Color)C(tint);
                b.Add(At(p+pos[i]*scale),baseQ*normals[i],uv[i],c,U(c.a<126?Light:type,channel));
            }
            foreach(int index in mesh.triangles)b.idx.Add(index+n);
        }
    }
}
