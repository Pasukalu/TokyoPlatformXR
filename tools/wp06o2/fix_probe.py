from pathlib import Path
p=Path(r"E:\TokyoPlatformXR\vrc-world-test\Assets\TokyoPlatform\Editor\WP06O2Probe.cs")
s=p.read_text(encoding="utf-8")
s=s.replace("using UnityEngine.Profiling;\n","using UnityEngine.Profiling;\nusing Unity.Profiling;\n")
s=s.replace("    static GameObject[] Expanded(Transform parent,Data d,List<Inst> list,Mesh mesh,Material mat,string name){\n        var g=Parent(parent,name);var objs=new GameObject[list.Count];\n        for(int i=0;i<list.Count;i++){\n            var c=new GameObject(\"stud_\"+i);c.transform.SetParent(g.transform,false);\n            c.transform.localPosition=V(list[i].position);c.transform.localRotation=Quaternion.identity;\n            c.AddComponent<MeshFilter>().sharedMesh=mesh;var r=c.AddComponent<MeshRenderer>();\n            r.sharedMaterial=mat;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;objs[i]=c;\n        }\n        return objs;\n    }",
"    static GameObject Expanded(Transform parent,Data d,List<Inst> list,Mesh mesh,Material mat,string name){\n        var g=Parent(parent,name);\n        for(int i=0;i<list.Count;i++){\n            var c=new GameObject(\"stud_\"+i);c.transform.SetParent(g.transform,false);\n            c.transform.localPosition=V(list[i].position);c.transform.localRotation=Quaternion.identity;\n            c.AddComponent<MeshFilter>().sharedMesh=mesh;var r=c.AddComponent<MeshRenderer>();\n            r.sharedMaterial=mat;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;\n        }\n        return g;\n    }")
s=s.replace("        foreach(var x in instanced){x.GetComponent<MeshRenderer>().sharedMaterial=mat;}\n","")
p.write_text(s,encoding="utf-8")
print("patched",p)
