using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using Koenji;

// Clip cross-card spans to the alpha extrema without adding geometry. Measure the original
// alpha, not a resized Android mip. Only paired horizontal atlas edges are inset. Unmatched tips stay intact.
public static class GrovePress {
    struct V {
        public Vector3 p,n;
        public Vector2 u;
        public Color c;
        public V(Vector3 p,Vector3 n,Vector2 u,Color c){this.p=p;this.n=n;this.u=u;this.c=c;}
        public static V Mix(V a,V b,float t){
            return new V(Vector3.Lerp(a.p,b.p,t),Vector3.Lerp(a.n,b.n,t).normalized,Vector2.Lerp(a.u,b.u,t),Color.Lerp(a.c,b.c,t));
        }
    }
    class Cell {
        public List<Vector3> p=new List<Vector3>(),n=new List<Vector3>();
        public List<Vector2> u=new List<Vector2>(); public List<Color32> c=new List<Color32>();
        public List<int> tris=new List<int>();
        public Dictionary<V,int> indices=new Dictionary<V,int>();
        public int Add(V a) {
            if(indices.TryGetValue(a,out int index))return index;
            index=p.Count; indices[a]=index;p.Add(a.p);n.Add(a.n);c.Add(a.c);u.Add(a.u);return index;
        }
        // Preserve whole connected leaf islands. Removing isolated triangles would
        // create tears in the silhouette. Limit discarded area and triangle count per tile.
        public Mesh Far(string label) {
            int[] parent=new int[p.Count];
            for(int j=0;j<p.Count;j++)parent[j]=j;
            int Root(int ix) {
                while(parent[ix]!=ix) { parent[ix]=parent[parent[ix]]; ix=parent[ix]; }
                return ix;
            }
            for(int i=0;i<tris.Count;i+=3) {
                int a=Root(tris[i]); parent[Root(tris[i+1])]=a; parent[Root(tris[i+2])]=a;
            }
            var areas=new Dictionary<int,float>(); var count=new Dictionary<int,int>();
            float total=0;
            for(int i=0;i<tris.Count;i+=3) {
                int a=tris[i],key=Root(a);
                float size=.5f*Vector3.Cross(p[tris[i+1]]-p[a],p[tris[i+2]]-p[a]).magnitude;
                if(!areas.ContainsKey(key)) {areas[key]=0; count[key]=0;}
                areas[key]+=size; count[key]++; total+=size;
            }
            var order=new List<int>(areas.Keys);
            order.Sort((a,b)=>{int diff=areas[a].CompareTo(areas[b]);return diff==0?a.CompareTo(b):diff;});
            var omit=new HashSet<int>(); float removed=0; int dropped=0;
            foreach(int j in order) {
                if(removed+areas[j]>.115f*total || (dropped+count[j])*3>tris.Count*.43f) break;
                omit.Add(j); removed+=areas[j]; dropped+=count[j];
            }
            farInput+=total; farRemoved+=removed; farDropped+=dropped;
            if(dropped==0) return null;
            var far=new Cell();
            foreach(int j in tris) if(!omit.Contains(Root(j))) far.tris.Add(far.Add(new V(p[j],n[j],u[j],c[j])));
            return far.Bake(label+"_Far");
        }
        public Mesh Bake(string label){
            var m=new Mesh{name=label};
            if (p.Count>65534)m.indexFormat=IndexFormat.UInt32;
            m.SetVertices(p);m.SetNormals(n);m.SetUVs(0,u);m.SetColors(c);m.SetTriangles(tris,0,true);
            m.UploadMeshData(true); return m;
        }
    }
    static float[] lo=new float[4], hi=new float[4];
    static int Tile(Vector2 uv){return (uv.x>.5f?1:0)+(uv.y>.5f?2:0);}
    static void Fit(string path) {
        var tex=new Texture2D(2,2);
        if (!tex.LoadImage(File.ReadAllBytes(path))) throw new Exception("Atlas");
        for (int k=0;k<4;k++) {lo[k]=1;hi[k]=0;}
        var data=tex.GetPixels32();
        int samples=0;
        for(int j=0;j<data.Length;j++) {
            if(data[j].a<47)continue;
            samples++;
            var uv=new Vector2((j%tex.width+.5f)/tex.width,(j/tex.width+.5f)/tex.height);
            int q=Tile(uv);
            lo[q]=Mathf.Min(lo[q],uv.x-5f/tex.width);hi[q]=Mathf.Max(hi[q],uv.x+5f/tex.width);
        }
        Debug.Log("GROVE coverage alpha>=47 "+((float)samples/data.Length));
        UnityEngine.Object.DestroyImmediate(tex);
    }
    static float Area(V a,V b,V c){return Vector3.Cross(b.p-a.p,c.p-a.p).magnitude*.5f;}
    static double farInput,farRemoved;
    static int farDropped;
    public static void Bake() {
        farInput=farRemoved=farDropped=0;
        var distant=new List<Mesh>();
        EditorSceneManager.OpenScene("Assets/Station.unity");
        var trees=GameObject.Find("WorldRoot").transform.Find("Era2126");
        var meshes=new List<Mesh>();var names=new List<string>();
        double input=0,output=0;int tri=0,next=0,source=0;
        var mat=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath("d31db7ae6b6368445916f1f97e650a5f"));
        Fit(AssetDatabase.GetAssetPath(mat.mainTexture));
        var a=new V[3];
        foreach(var renderer in trees.GetComponentsInChildren<MeshRenderer>(true)) {
            if(renderer.sharedMaterial!=mat || renderer.sharedMaterials.Length!=1)continue;
            var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
            if(!mesh || !mesh.isReadable || mesh.subMeshCount!=1 || mesh.vertexCount<300)continue;
            var v=mesh.vertices;var n=mesh.normals;var co=mesh.colors;var uv=mesh.uv;var ii=mesh.triangles;
            if(co.Length!=v.Length || uv.Length!=v.Length || n.Length!=v.Length)continue;
            // Preserve the bent midrib and all normals, including staggered grass tips.
            V[] trimmed=new V[v.Length];
            for(int h=0;h<v.Length;h++)trimmed[h]=new V(v[h],n[h],uv[h],co[h]);
            for(int t=0;t<ii.Length;t+=3)for(int h=0;h<3;h++){
                int l=ii[t+h],r=ii[t+(h+1)%3];
                if(uv[l].x>uv[r].x){int z=l;l=r;r=z;}
                int q=Tile(uv[l]); float width=uv[r].x-uv[l].x;
                if(q!=Tile(uv[r]) || width<.4f || Mathf.Abs(uv[l].y-uv[r].y)>.0001f)continue;
                var x=new V(v[l],n[l],uv[l],co[l]);var y=new V(v[r],n[r],uv[r],co[r]);
                trimmed[l]=V.Mix(x,y,Mathf.Clamp01((lo[q]-uv[l].x)/width));
                trimmed[r]=V.Mix(x,y,Mathf.Clamp01((hi[q]-uv[l].x)/width));
            }
            var cells=new Dictionary<Vector2Int,Cell>();
            for(int j=0;j<ii.Length;j+=3){
                for(int h=0;h<3;h++){int ix=ii[j+h];a[h]=new V(v[ix],n[ix],uv[ix],co[ix]);}
                input+=Area(a[0],a[1],a[2]);tri++;
                var mid=renderer.transform.TransformPoint((a[0].p+a[1].p+a[2].p)/3f);
                var key=new Vector2Int(Mathf.FloorToInt(mid.x/7f),Mathf.FloorToInt(mid.z/7f));
                if(!cells.TryGetValue(key,out var cell)) cells.Add(key,cell=new Cell());
                for(int k=0;k<3;k++)a[k]=trimmed[ii[j+k]];
                output+=Area(a[0],a[1],a[2]);next++;
                for(int k=0;k<3;k++)cell.tris.Add(cell.Add(a[k]));
            }
            source++;
            foreach(var pair in cells) {
                if(pair.Value.tris.Count==0)continue;
                string label=renderer.name+"_"+pair.Key.x+"_"+pair.Key.y;
                names.Add(renderer.name);meshes.Add(pair.Value.Bake(label));
                distant.Add(pair.Value.Far(label));
            }
        }
        if (next!=tri || meshes.Count==0 || input<=output || output<input*.25)throw new Exception("Grove output invalid");
        var dataAsset=ScriptableObject.CreateInstance<GroveTiles>();
        dataAsset.distant=distant.ToArray();
        dataAsset.parents=names.ToArray();dataAsset.sections=meshes.ToArray();
        var shade=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Tide/GroveCanopy.shader");
        if (!shade || ShaderUtil.ShaderHasError(shade))throw new Exception("Canopy shader");
        dataAsset.canopy=new Material(shade){name="Midsummer",mainTexture=mat.mainTexture};
        dataAsset.canopy.SetColor("_Color",mat.GetColor("_Color"));
        dataAsset.canopy.SetFloat("_EraGain",mat.GetFloat("_EraGain"));
        const string path="Assets/Resources/TideGrove.asset";
        AssetDatabase.CreateAsset(dataAsset,path);
        foreach(var m in meshes) AssetDatabase.AddObjectToAsset(m,dataAsset);
        foreach(var m in distant) if(m) AssetDatabase.AddObjectToAsset(m,dataAsset);
        AssetDatabase.AddObjectToAsset(dataAsset.canopy,dataAsset);
        Debug.Log("V55GROVE near="+tri+" far="+(tri-farDropped)+" dropped="+farDropped+" discardedAreaRatio="+(farRemoved/farInput));
        AssetDatabase.SaveAssets();
        Debug.Log("GROVE original="+source+" sections="+meshes.Count+" tri="+tri+" -> "+next+" area="+input+" -> "+output+" removed="+(1-output/input));
    }
}
