using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Koenji.Editor
{
    // UNITY-XR-V3.5：Wire 阶段的资源接线（原版纹理、程序化场、材质标记）。
    public static class V35Setup
    {
        const string Port = "Assets/Koenji/Port/";

        public static void Apply(StationGame g)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Koenji/Port")) AssetDatabase.CreateFolder("Assets/Koenji", "Port");
            g.sky2026 = Tex<Texture2D>("Assets/Koenji/Sky/sunrise.hdr");
            g.sky2126 = Tex<Texture2D>("Assets/Koenji/Sky/summer.hdr");
            g.aggregate = Tex<Texture2D>(Port + "tex_asphalt_02.png");
            g.oxide = Tex<Texture2D>(Port + "tex_rusty_metal_04.png");
            g.moss = Tex<Texture2D>(Port + "tex_concrete_moss.png");
            g.litter = Tex<Texture2D>(Port + "tex_forest_floor.png");
            g.waves = Bake("TP_Waves", TokyoFields.Waves());
            g.bank = Bake("TP_Bank", TokyoFields.Bank());
            g.eddies = Bake("TP_Eddies", TokyoFields.Turbulence());
            g.erosion = Bake("TP_Erosion", TokyoFields.Erosion());
            g.scuffs = Bake("TP_Scuffs", TokyoFields.Scuffs());
            string wp = "Assets/Koenji/Water.mat";
            var wm = AssetDatabase.LoadAssetAtPath<Material>(wp);
            if (!wm) { wm = new Material(Shader.Find("Koenji/Water")) { name = "Water" }; AssetDatabase.CreateAsset(wm, wp); }
            g.waterSurface = wm;
            g.filmShader = Shader.Find("Koenji/Film");
            if (!g.filmShader) throw new Exception("缺少着色器 Koenji/Film");
            int a = Flags(g.day.transform, 0), b = Flags(g.ruins.transform, 1);
            AssetDatabase.SaveAssets();
            Debug.Log($"KOENJI V35 fields={g.waves.width}x{g.waves.height} bank={g.bank.width}x{g.bank.height} erosion={g.erosion.width} materials 2026={a} 2126={b}");
        }

        static T Tex<T>(string path) where T : UnityEngine.Object
        {
            var t = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!t) throw new Exception("缺失 " + path);
            return t;
        }
        static Texture2D Bake(string name, Texture2D tex)
        {
            string path = Port + name + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (old) { UnityEngine.Object.DestroyImmediate(tex); return old; }
            AssetDatabase.CreateAsset(tex, path);
            return tex;
        }

        // 站台铺装判定：统计 y≈0、|x|<4.25 的朝上三角形面积
        static int Flags(Transform root, int era)
        {
            var area = new Dictionary<Material, float>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>();
                if (!mf || !mf.sharedMesh) continue;
                foreach (var m in r.sharedMaterials) if (m && !area.ContainsKey(m)) area[m] = 0;
                var mesh = mf.sharedMesh;
                var verts = mesh.vertices; var tris = mesh.triangles;
                var l2w = r.transform.localToWorldMatrix;
                var a = new Vector3(); var b = new Vector3(); var c = new Vector3();
                for (int i = 0; i < tris.Length; i += 3)
                {
                    a = l2w.MultiplyPoint3x4(verts[tris[i]]); b = l2w.MultiplyPoint3x4(verts[tris[i + 1]]); c = l2w.MultiplyPoint3x4(verts[tris[i + 2]]);
                    if (Mathf.Abs(a.y) > .03f || Mathf.Abs(b.y) > .03f || Mathf.Abs(c.y) > .03f) continue;
                    if (Mathf.Abs(a.x) > 4.25f || Mathf.Abs(b.x) > 4.25f || Mathf.Abs(c.x) > 4.25f) continue;
                    if (Mathf.Abs(a.z) > 54f) continue;
                    float s = Vector3.Cross(b - a, c - a).magnitude * .5f;
                    if (s < .01f) continue;
                    foreach (var m in r.sharedMaterials) if (m) area[m] += s;
                }
            }
            int n = 0, floors = 0, aged = 0, patina = 0;
            foreach (var kv in area)
            {
                var m = kv.Key;
                string sn = m.shader.name;
                if (!sn.StartsWith("TokyoPlatform/Astra02/")) continue;
                bool cutout = sn.EndsWith("/Cutout");
                bool organic = cutout && m.GetFloat("_Cull") == 0;
                m.SetFloat("_Era", era);
                m.SetFloat("_Finish", kv.Value > 30f ? 1f : 0f);
                if (kv.Value > 30f) floors++;
                if (era == 0)
                {
                    bool plain = !cutout && !m.GetTexture("_MainTex") && m.renderQueue < 3000 && m.GetColor("_EmissionColor").maxColorComponent <= 0f;
                    m.SetFloat("_Aged", plain ? 1f : 0f); m.SetFloat("_Patina", 0f);
                    if (plain) aged++;
                }
                else
                {
                    m.SetFloat("_Aged", 0f); m.SetFloat("_Patina", organic ? 0f : 1f);
                    if (!organic) patina++;
                }
                EditorUtility.SetDirty(m);
                n++;
            }
            Debug.Log($"KOENJI V35 FLAGS era={era} materials={n} floors={floors} aged={aged} patina={patina}");
            return n;
        }
    }
}
