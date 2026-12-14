// ASTRA-V4 diagnostic only: isolate which renderer/shader group produces non-finite pixels in VRC bake plate 5.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class V4Probe
{
    const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Static;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static int W = 2048, H = 256;

    struct Probe { public int bad; public int badR; public int badG; public int badB; public int badA; public double mean; public float min; public float max; }

    static Probe Render()
    {
        RenderTexture.active = null;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0, false);
        tex.Apply(false, false);
        var p = tex.GetPixels();
        var s = new Probe { min = float.PositiveInfinity, max = float.NegativeInfinity };
        double sum = 0;
        for (int i = 0; i < p.Length; i++)
        {
            Color c = p[i];
            bool br = !float.IsFinite(c.r), bg = !float.IsFinite(c.g), bb = !float.IsFinite(c.b), ba = !float.IsFinite(c.a);
            if (br || bg || bb || ba) { s.bad++; if (br) s.badR++; if (bg) s.badG++; if (bb) s.badB++; if (ba) s.badA++; }
            if (float.IsFinite(c.g)) { sum += c.g; if (c.g < s.min) s.min = c.g; if (c.g > s.max) s.max = c.g; }
        }
        s.mean = sum / p.Length;
        RenderTexture.active = null;
        cam.targetTexture = null;
        return s;
    }

    static void Log(string msg) => Debug.Log("V4 PROBE " + msg);

    public static void Run()
    {
        string root = Environment.GetEnvironmentVariable("KOENJI_ROOT");
        if (!Application.isBatchMode || string.IsNullOrEmpty(root)) throw new InvalidOperationException("Use batchmode with KOENJI_ROOT");
        Directory.CreateDirectory(System.IO.Path.Combine(root, "logs/ASTRA-V4"));
        EditorSceneManager.OpenScene("Assets/TokyoPlatform/Astra02Candidate/Candidate.unity");

        var t = typeof(V4Baker);
        var prepare = t.GetMethod("Prepare", F);
        var state = t.GetMethod("State", F);
        if (prepare == null || state == null) throw new Exception("V4Baker internals missing");
        prepare.Invoke(null, null);
        var beam = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/TokyoPlatform/Astra02Candidate/VRC_SunbeamShaft.asset");
        if (beam) V4Baker.Volume(beam);
        else Log("WARN sunbeam asset missing");
        state.Invoke(null, new object[] { true, 0, true, -1f });

        var go = new GameObject("V4 probe only");
        cam = go.AddComponent<Camera>();
        cam.enabled = false;
        cam.orthographic = true; cam.orthographicSize = 8; cam.aspect = 8; cam.allowHDR = true;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.48f, .57f, .665f);
        cam.transform.SetPositionAndRotation(new Vector3(0, 1.8f, 0), Quaternion.LookRotation(Vector3.up, Vector3.right));
        cam.farClipPlane = 5f; cam.nearClipPlane = .028f;
        cam.renderingPath = RenderingPath.Forward; cam.useOcclusionCulling = false;
        cam.stereoTargetEye = StereoTargetEyeMask.None;
        QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowDistance = 48;
        QualitySettings.shadowResolution = ShadowResolution.High; QualitySettings.shadowCascades = 2;

        rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
        tex = new Texture2D(W, H, TextureFormat.RGBAHalf, false, true);
        var all = UnityEngine.Object.FindObjectsOfType<Renderer>(true)
            .Where(r => r != null && r.enabled && r.gameObject.activeInHierarchy).ToList();
        var groups = all.GroupBy(r => (r.sharedMaterial && r.sharedMaterial.shader) ? r.sharedMaterial.shader.name : "<none>")
                        .OrderByDescending(g => g.Count()).ToList();
        Log($"BEGIN renderers={all.Count} groups={groups.Count} shaders={string.Join(",", groups.Select(g => g.Key + ":" + g.Count()))}");

        var full = Render();
        Log($"FULL bad={full.bad} R={full.badR} G={full.badG} B={full.badB} A={full.badA} meanG={full.mean:F4} gRange=[{full.min:F4},{full.max:F4}]");
        foreach (var r in all.Where(r => r.name == "EdoGlassDome"))
        {
            var b = r.bounds;
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            Log($"EDO pos={r.transform.position} root={r.transform.root.name} boundsC={b.center} boundsS={b.size} inFrustum={GeometryUtility.TestPlanesAABB(planes, b)} screen={cam.WorldToViewportPoint(r.transform.position)} mat={(r.sharedMaterial ? r.sharedMaterial.name + "/" + r.sharedMaterial.shader.name : "null")}");
        }
        // locate non-finite pixels and sample their neighborhood
        {
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0, false); tex.Apply(false, false);
            var pp = tex.GetPixels();
            int shown = 0;
            for (int y = 0; y < H && shown < 8; y++)
                for (int x = 0; x < W && shown < 8; x++)
                {
                    var c = pp[y * W + x];
                    if (!float.IsFinite(c.r) || !float.IsFinite(c.g) || !float.IsFinite(c.b))
                    {
                        Log($"BADPIX x={x} y={y} rgba=({c.r},{c.g},{c.b},{c.a})");
                        shown++;
                    }
                }
        }
        // close-up of the wind chime object: does the Standard glass itself produce NaN?
        {
            var ed = all.FirstOrDefault(r => r.name == "EdoGlassDome");
            if (ed != null)
            {
                var oldPos = cam.transform.position; var oldRot = cam.transform.rotation; float oldFar = cam.farClipPlane; bool oldOrtho = cam.orthographic;
                cam.orthographic = false; cam.fieldOfView = 61; cam.farClipPlane = 30;
                cam.transform.position = new Vector3(-0.55f, 1.8f, 14.5f);
                cam.transform.LookAt(ed.bounds.center);
                var close = Render();
                Log($"EDO_CLOSE bad={close.bad} meanG={close.mean:F4}");
                cam.transform.position = oldPos; cam.transform.rotation = oldRot; cam.farClipPlane = oldFar; cam.orthographic = oldOrtho;
            }
        }

        // 1) broad classes first
        foreach (var name in new[] { "Sunbeam", "Rain", "Era2126", "Sky", "Puddle" })
        {
            var objs = all.Where(r => r.name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0 || (r.transform.parent && r.transform.parent.name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0)).ToList();
            if (objs.Count == 0) continue;
            foreach (var r in objs) r.enabled = false;
            var q = Render();
            foreach (var r in objs) r.enabled = true;
            Log($"ALLOFF {name} n={objs.Count} bad={q.bad} meanG={q.mean:F4}");
        }

        // 2) shader-group A/B
        foreach (var g in groups)
        {
            var list = g.ToList();
            foreach (var r in list) r.enabled = false;
            var q = Render();
            foreach (var r in list) r.enabled = true;
            if (q.bad != full.bad || Math.Abs(q.mean - full.mean) > 1e-4)
                Log($"SHADER_OFF {g.Key} n={list.Count} bad={q.bad} meanG={q.mean:F4}");
        }

        // 3) per-object isolation within each group that looks suspicious (large bad reduction or group > 30% pixels)
        foreach (var g in groups)
        {
            var list = g.ToList();
            foreach (var r in list) r.enabled = false;
            var q = Render();
            foreach (var r in list) r.enabled = true;
            if (q.bad == full.bad) continue;
            foreach (var r in list)
            {
                r.enabled = false;
                var o = Render();
                r.enabled = true;
                if (o.bad != full.bad)
                    Log($"OBJ_OFF shader={g.Key} name={r.name} path={r.transform.root.name}/{r.name} bad={o.bad} meanG={o.mean:F4}");
            }
        }
        Log("END");
        RenderTexture.active = null; cam.targetTexture = null;
        RenderTexture.ReleaseTemporary(rt);
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(go);
    }
}
