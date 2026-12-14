using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object = UnityEngine.Object;

namespace Koenji.Editor
{
    // 保留源预制体，按时代、纵向格和材质做无损静态合批。只在创建工程时执行一次。
    public static class StationAssembly
    {
        const string Data = "Assets/StationData/";
        public const string Scene = "Assets/Station.unity";
        const string Batches = "Assets/Koenji/Sections";
        [MenuItem("高円寺/1  从 FAST-01 装配车站")]
        public static void Assemble()
        {
            if (File.Exists(Scene)) throw new InvalidOperationException("已存在 Station.unity，拒绝覆盖用户场景。");
            var sc=EditorSceneManager.OpenScene(Data+"Base.unity");
            var world=GameObject.Find("WorldRoot").transform;
            if (!AssetDatabase.IsValidFolder(Batches)) AssetDatabase.CreateFolder("Assets/Koenji","Sections");
            foreach (var era in new[]{"Era2026","Era2126"})
            {
                var root=world.Find(era);
                var src=root.GetComponentsInChildren<MeshFilter>(true)
                    .Select(x=>PrefabUtility.GetOutermostPrefabInstanceRoot(x.gameObject)).First(x=>x!=null);
                var all=src.GetComponentsInChildren<MeshRenderer>(true);
                long before=0,after=0;
                if(all.Length!=(era=="Era2026"?4595:7074)) throw new Exception("源预制体不完整 "+era);
                var dst=new GameObject(era+"_Static").transform; dst.SetParent(root,false);
                var pieces=new Dictionary<(Material,int,int,int),List<MeshRenderer>>();
                foreach (var r in all)
                {
                    Mesh m=r.GetComponent<MeshFilter>().sharedMesh;
                    var mat=r.sharedMaterial;
                    if (!m || m.subMeshCount!=1 || !mat || !mat.shader || !mat.GetTexture("_StationField"))
                        throw new Exception("场景资源损坏 "+r.name+" / "+mat);
                    before+=m.GetIndexCount(0);
                    var c=r.bounds.center;
                    // 透明层保留独立排序，细小物体按轨道和站台分别合并，不合并镜像变换。
                    bool skip=mat.renderQueue>=3000 || r.localToWorldMatrix.determinant<=0 || r.bounds.size.z>26;
                    var key=(mat,Mathf.FloorToInt(c.z/16),c.x < -4?-1:c.x>4?1:0,skip?pieces.Count+1:0);
                    if (!pieces.TryGetValue(key,out var group)) pieces[key]=group=new List<MeshRenderer>();
                    group.Add(r);
                }
                int count=0,merged=0;
                string path=Batches+"/"+era+".asset";
                if (File.Exists(path)) throw new Exception("分区文件已存在，请先隔离之前的输出 "+path);
                foreach(var pair in pieces)
                {
                    var group=pair.Value;
                    var a=group[0];
                    var go=new GameObject(era+"_Z"+pair.Key.Item2+"_"+count++);
                    var t=go.transform; t.SetParent(dst,false);
                    Mesh m;
                    if (group.Count==1)
                    {
                        m=a.GetComponent<MeshFilter>().sharedMesh;
                        t.SetPositionAndRotation(a.transform.position,a.transform.rotation);
                        t.localScale=a.transform.lossyScale;
                    }
                    else
                    {
                        var parts=group.Select(r=>new CombineInstance{
                            mesh=r.GetComponent<MeshFilter>().sharedMesh,
                            transform=dst.worldToLocalMatrix*r.localToWorldMatrix}).ToArray();
                        m=new Mesh{name=go.name,indexFormat=parts.Sum(v=>v.mesh.vertexCount)>=65535?IndexFormat.UInt32:IndexFormat.UInt16};
                        m.CombineMeshes(parts,true,true,false);
                        if (merged++==0) AssetDatabase.CreateAsset(m,path);
                        else AssetDatabase.AddObjectToAsset(m,path);
                    }
                    after+=m.GetIndexCount(0);
                    go.AddComponent<MeshFilter>().sharedMesh=m;
                    var mr=go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial=a.sharedMaterial;
                    mr.shadowCastingMode=a.shadowCastingMode;
                    mr.receiveShadows=true;
                    mr.lightProbeUsage=LightProbeUsage.Off;
                    mr.reflectionProbeUsage=ReflectionProbeUsage.Off;
                    mr.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
                }
                if(before!=after || before==0)throw new Exception("几何校验失败");
                Object.DestroyImmediate(src);
                AssetDatabase.SaveAssets();
                Debug.Log($"KOENJI ZONES {era} renderers={all.Length}->{count}, merged={merged}, triangles={before/3}->{after/3}");
            }
            foreach(var c in world.GetComponentsInChildren<BoxCollider>(true))
            {
                var n=c.name;
                if(n.StartsWith("Btn_") || n.StartsWith("Seat_") || n.StartsWith("Item_") || n.StartsWith("DrinkCan_") ||
                   n.StartsWith("CardReader") || n.StartsWith("RecycleBin") || n=="DamagedVendingTrigger")
                { c.isTrigger=true; c.gameObject.layer=8; }
            }
            if(!EditorSceneManager.SaveScene(sc,Scene,true))throw new Exception("保存失败");
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
            Debug.Log("KOENJI ASSEMBLY OK");
        }
    }
}
