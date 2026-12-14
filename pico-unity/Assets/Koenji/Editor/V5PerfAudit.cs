// V5 performance audit: scene renderer counts/triangles by shader and top-level zone.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Koenji.Editor
{
    public static class V5PerfAudit
    {
        public static void Dump()
        {
            EditorSceneManager.OpenScene("Assets/Station.unity");
            var world = GameObject.Find("WorldRoot");
            if (world)
            {
                var d26 = world.transform.Find("Era2026"); var r26 = world.transform.Find("Era2126");
                if (d26) d26.gameObject.SetActive(false);
                if (r26) r26.gameObject.SetActive(true);
            }
            var rs = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            var byShader = new Dictionary<string, int[]>();
            var byRoot = new Dictionary<string, int[]>();
            int totalTri = 0;
            foreach (var r in rs)
            {
                int tri = 0;
                var mf = r.GetComponent<MeshFilter>();
                var smr = r as SkinnedMeshRenderer;
                if (mf && mf.sharedMesh) tri = mf.sharedMesh.triangles.Length / 3;
                else if (smr && smr.sharedMesh) tri = smr.sharedMesh.triangles.Length / 3;
                totalTri += tri;
                string sh = r.sharedMaterial && r.sharedMaterial.shader ? r.sharedMaterial.shader.name : "null";
                if (!byShader.TryGetValue(sh, out var a)) { a = new int[2]; byShader[sh] = a; }
                a[0]++; a[1] += tri;
                Transform t = r.transform; while (t.parent && t.parent.name != "WorldRoot") t = t.parent;
                string root = t.parent ? t.name : t.name;
                if (r.name.StartsWith("Sunbeam")) root = "Sunbeams";
                if (!byRoot.TryGetValue(root, out var b)) { b = new int[2]; byRoot[root] = b; }
                b[0]++; b[1] += tri;
            }
            Debug.Log("V5AUDIT renderers=" + rs.Length + " totalTris=" + totalTri);
            foreach (var kv in byShader.OrderByDescending(k => k.Value[1]).Take(14))
                Debug.Log("V5AUDIT shader " + kv.Key + " renderers=" + kv.Value[0] + " tris=" + kv.Value[1]);
            foreach (var kv in byRoot.OrderByDescending(k => k.Value[1]).Take(25))
                Debug.Log("V5AUDIT root " + kv.Key + " renderers=" + kv.Value[0] + " tris=" + kv.Value[1]);
            var sb = new System.Text.StringBuilder();
            foreach (var r in rs)
            {
                if (!r.sharedMaterial || !r.sharedMaterial.shader) continue;
                string sh = r.sharedMaterial.shader.name;
                if (!sh.Contains("Cutout") && !sh.Contains("Transparent")) continue;
                int tri = 0; var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) tri = mf.sharedMesh.triangles.Length / 3;
                string path = r.name; Transform t = r.transform; int d = 0; while (t.parent && d < 4) { path = t.parent.name + "/" + path; t = t.parent; d++; }
                sb.Append(path + "[" + tri + "] ");
            }
            Debug.Log("V5AUDIT cutout/transparent: " + sb.ToString().Substring(0, Mathf.Min(3500, sb.Length)));
            foreach (float th in new[] { 1.8f, 4f, 8f, 14f, 24f })
            {
                int cnt = 0, triS = 0;
                foreach (var r in rs)
                {
                    if (!r.enabled || r.bounds.size.magnitude < th) continue;
                    cnt++; var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) triS += mf.sharedMesh.triangles.Length / 3;
                }
                Debug.Log("V5AUDIT shadow-candidate >= " + th + "m renderers=" + cnt + " tris=" + triS);
            }
            EditorApplication.Exit(0);
        }
    }
}
