using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using TokyoPlatform.Udon;
using UdonSharp;
using UdonSharpEditor;
using VRC.Udon;
using Object = UnityEngine.Object;

/// <summary>
/// V3.6 VRChat PC/PCVR 精品内容与高级 HDR 天空装配脚本：
/// - 恢复真实 2048px HDR 全景天空（FAST01_sunrise / FAST01_summer）并融入 Koenji/Sky（完整保留细雨/晨雾/暮夜星空/14.65s 黑洞日食）
/// - 升级 E233-0 系 12 节中央线快速列车（56cm 真纵深开门车厢、トレインチャンネル双屏、中吊广告、つり革、立体车头、受电弓与拉丝不锈钢着色器）
/// - 升级 5 件日式手工 PBR 叙事道具（折纸鹤、桧木+JR珐琅牌纪念章台与可显现红章、曲木柄雨伞、中空江户玻璃风铃与俳句短冊、苔藓锈蚀铜铭牌时间胶囊与金票、接触阴影贴花）
/// - 添加 VR 安全解析体积光柱（2026 黄昏东檐 + 2126 正午雨棚缺口）与 24 轨升级版连读日语广播/空间音
/// </summary>
public static class Astra02Upgrade
{
    const string ScenePath = "Assets/TokyoPlatform/Astra02Candidate/Candidate.unity";
    const string OutDir    = "Assets/TokyoPlatform/Astra02Candidate";
    const string AudioDir  = "Assets/TokyoPlatform/Audio";
    const string CraftDir  = "Assets/TokyoPlatform/Textures/Craft/";

    static Color Paint(string hex, float a = 0.96f)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var c);
        c = c.linear; c.a = a; return c;
    }

    static AudioClip LoadClip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioDir}/{name}.wav");

    static Texture2D LoadCraftTex(string name, bool isNormal = false, bool alphaTrans = false)
    {
        string path = CraftDir + name;
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            bool dirty = false;
            if (isNormal && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; dirty = true; }
            if (alphaTrans && !imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }
            if (imp.maxTextureSize < 1024) { imp.maxTextureSize = 1024; dirty = true; }
            if (dirty) imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Texture2D SetupHdrSkyTex(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            bool dirty = false;
            if (imp.maxTextureSize != 2048) { imp.maxTextureSize = 2048; dirty = true; }
            if (imp.sRGBTexture) { imp.sRGBTexture = false; dirty = true; }
            if (imp.wrapModeU != TextureWrapMode.Repeat) { imp.wrapModeU = TextureWrapMode.Repeat; dirty = true; }
            if (imp.wrapModeV != TextureWrapMode.Clamp) { imp.wrapModeV = TextureWrapMode.Clamp; dirty = true; }
            if (imp.textureCompression != TextureImporterCompression.CompressedHQ) { imp.textureCompression = TextureImporterCompression.CompressedHQ; dirty = true; }
            if (dirty) imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material EnsureMat(string fileName, string shaderName)
    {
        string path = $"{OutDir}/{fileName}.mat";
        var sh = Shader.Find(shaderName);
        if (!sh) throw new Exception("Missing shader: " + shaderName);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat) { mat = new Material(sh) { name = fileName }; AssetDatabase.CreateAsset(mat, path); }
        else { mat.shader = sh; EditorUtility.SetDirty(mat); }
        return mat;
    }

    static Material CraftMat(string name, Color col, float met = 0.08f, float smooth = 0.42f,
        string albedoTex = null, string normalTex = null, float bumpScale = 0.8f, Color? emission = null, bool transparent = false)
    {
        var m = EnsureMat("V36Prop_" + name, transparent ? "Sprites/Default" : "Standard");
        m.color = col;
        if (!transparent)
        {
            m.SetFloat("_Metallic", met);
            m.SetFloat("_Glossiness", smooth);
            m.SetTexture("_MainTex", !string.IsNullOrEmpty(albedoTex) ? LoadCraftTex(albedoTex) : null);
            if (!string.IsNullOrEmpty(normalTex))
            {
                m.SetTexture("_BumpMap", LoadCraftTex(normalTex, true));
                m.SetFloat("_BumpScale", bumpScale);
                m.EnableKeyword("_NORMALMAP");
            }
            else { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }

            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                if (!string.IsNullOrEmpty(albedoTex)) m.SetTexture("_EmissionMap", LoadCraftTex(albedoTex));
            }
            else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
        }
        else if (!string.IsNullOrEmpty(albedoTex))
        {
            m.SetTexture("_MainTex", LoadCraftTex(albedoTex, false, true));
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material GlassMat(string name, Color col, float smooth = 0.94f)
    {
        var m = EnsureMat("V36Prop_" + name, "Standard");
        m.SetFloat("_Mode", 3f);
        m.SetInt("_SrcBlend", (int)BlendMode.One);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.DisableKeyword("_ALPHATEST_ON");
        m.DisableKeyword("_ALPHABLEND_ON");
        m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = 3020;
        m.color = col;
        m.SetFloat("_Metallic", 0.08f);
        m.SetFloat("_Glossiness", smooth);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", new Color(0.06f, 0.16f, 0.22f));
        EditorUtility.SetDirty(m);
        return m;
    }

    static Mesh SaveMesh(string assetName, Mesh m)
    {
        string path = $"{OutDir}/{assetName}.asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path)) AssetDatabase.DeleteAsset(path);
        m.name = assetName;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Mesh BuildOrigamiCraneMesh()
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            uv.Add(new Vector2(a.x * 4f + 0.5f, a.z * 4f + 0.5f));
            uv.Add(new Vector2(b.x * 4f + 0.5f, b.z * 4f + 0.5f));
            uv.Add(new Vector2(c.x * 4f + 0.5f, c.z * 4f + 0.5f));
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
            t.Add(i); t.Add(i + 2); t.Add(i + 1);
        }
        Vector3 top = new Vector3(0, 0.056f, 0.002f), bot = new Vector3(0, 0.002f, 0.002f);
        Vector3 fwd = new Vector3(0, 0.028f, 0.056f), bck = new Vector3(0, 0.028f, -0.052f);
        Vector3 midL = new Vector3(-0.036f, 0.034f, 0.002f), midR = new Vector3(0.036f, 0.034f, 0.002f);
        Tri(top, fwd, midL); Tri(top, midR, fwd); Tri(top, midL, bck); Tri(top, bck, midR);
        Tri(bot, midL, fwd); Tri(bot, fwd, midR); Tri(bot, bck, midL); Tri(bot, midR, bck);
        Vector3 wMidL = new Vector3(-0.082f, 0.054f, 0.014f), wTipL = new Vector3(-0.132f, 0.072f, -0.018f);
        Vector3 wMidR = new Vector3(0.082f, 0.054f, 0.014f), wTipR = new Vector3(0.132f, 0.072f, -0.018f);
        Tri(midL, fwd, wMidL); Tri(midL, wMidL, bck); Tri(wMidL, fwd, wTipL); Tri(wMidL, wTipL, bck);
        Tri(midR, wMidR, fwd); Tri(midR, bck, wMidR); Tri(wMidR, wTipR, fwd); Tri(wMidR, bck, wTipR);
        Vector3 neckTip = new Vector3(0, 0.108f, 0.086f), beakTip = new Vector3(0, 0.094f, 0.118f);
        Tri(fwd, new Vector3(-0.011f, 0.034f, 0.044f), neckTip); Tri(fwd, neckTip, new Vector3(0.011f, 0.034f, 0.044f));
        Tri(neckTip, new Vector3(-0.008f, 0.098f, 0.080f), beakTip); Tri(neckTip, beakTip, new Vector3(0.008f, 0.098f, 0.080f));
        Vector3 tailTip = new Vector3(0, 0.112f, -0.098f);
        Tri(bck, tailTip, new Vector3(-0.010f, 0.032f, -0.042f)); Tri(bck, new Vector3(0.010f, 0.032f, -0.042f), tailTip);
        var m = new Mesh(); m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
        return SaveMesh("VRC_OrigamiCrane", m);
    }

    static Mesh BuildFurinBellMesh()
    {
        var m = new Mesh();
        FillFurinBell(m);
        return SaveMesh("VRC_FurinBell", m);
    }

    // Front and back faces must own separate vertices: duplicate opposite-winding triangles on
    // shared vertices cancel in RecalculateNormals() and leave zero normals, which makes
    // Standard's normalize() emit NaN on the glass. Keep real double-sided glass geometry.
    static void FillFurinBell(Mesh m)
    {
        const int segs = 20;
        float[,] prof = { { 0.010f, 0.062f }, { 0.036f, 0.054f }, { 0.056f, 0.032f }, { 0.062f, 0.004f }, { 0.056f, -0.026f }, { 0.044f, -0.048f }, { 0.047f, -0.056f } };
        int rings = prof.GetLength(0);
        var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
        for (int r = 0; r < rings; r++)
        for (int s = 0; s <= segs; s++)
        {
            float a = (s / (float)segs) * Mathf.PI * 2f;
            verts.Add(new Vector3(Mathf.Cos(a) * prof[r, 0], prof[r, 1], Mathf.Sin(a) * prof[r, 0]));
            uvs.Add(new Vector2(s / (float)segs, r / (float)(rings - 1)));
        }
        int stride = segs + 1;
        for (int r = 0; r < rings - 1; r++)
        for (int s = 0; s < segs; s++)
        {
            int a = r * stride + s, b = a + 1, c = a + stride, d = c + 1;
            tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(b); tris.Add(d); tris.Add(c);
        }
        int frontCount = verts.Count;
        for (int i = 0; i < frontCount; i++) { verts.Add(verts[i]); uvs.Add(uvs[i]); }
        for (int r = 0; r < rings - 1; r++)
        for (int s = 0; s < segs; s++)
        {
            int a = r * stride + s, b = a + 1, c = a + stride, d = c + 1;
            tris.Add(a + frontCount); tris.Add(c + frontCount); tris.Add(b + frontCount);
            tris.Add(b + frontCount); tris.Add(c + frontCount); tris.Add(d + frontCount);
        }
        m.Clear(); m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        var ns = m.normals;
        int zero = 0;
        foreach (var n in ns)
            if (!float.IsFinite(n.x) || !float.IsFinite(n.y) || !float.IsFinite(n.z) || n.sqrMagnitude < 1e-8f) zero++;
        if (zero > 0) throw new InvalidOperationException("Furin bell has " + zero + " zero/non-finite normals");
        Debug.Log($"V4 FURIN normals={ns.Length} zero=0 verts={verts.Count} tris={tris.Count / 3}");
    }

    // One-off in-place repair for the already-serialized VRC_FurinBell asset. Uses the same
    // geometry path as BuildFurinBellMesh so future full upgrades cannot regress it.
    public static void RepairFurinAsset()
    {
        string path = OutDir + "/VRC_FurinBell.asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!m) throw new InvalidOperationException("Missing " + path);
        FillFurinBell(m);
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssets();
        Debug.Log("V4 FURIN_REPAIRED " + path);
    }

    static Mesh BuildSunbeamMesh()
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        for (int p = 0; p < 2; p++)
        {
            float ang = p * Mathf.PI * 0.5f;
            Vector3 right = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
            Vector3 norm = new Vector3(-Mathf.Sin(ang), 0, Mathf.Cos(ang));
            int i = v.Count;
            v.Add(-right * 0.45f); n.Add(norm); uv.Add(new Vector2(0, 0));
            v.Add( right * 0.45f); n.Add(norm); uv.Add(new Vector2(1, 0));
            v.Add(-right * 0.85f + Vector3.down); n.Add(norm); uv.Add(new Vector2(0, 1));
            v.Add( right * 0.85f + Vector3.down); n.Add(norm); uv.Add(new Vector2(1, 1));
            t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i + 1); t.Add(i + 3); t.Add(i + 2);
        }
        var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
        return SaveMesh("VRC_SunbeamShaft", m);
    }

    static GameObject PropPart(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 rot, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = rot;
        go.transform.localScale = scale;
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    static GameObject MeshPart(Transform parent, Mesh mesh, string name, Vector3 pos, Vector3 rot, Vector3 scale, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = rot;
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    static Texture2D SaveTex(string fileName, Texture2D tex)
    {
        string path = $"{OutDir}/{fileName}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        if (imp != null) { imp.alphaIsTransparency = true; imp.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material MakeParticleMat(string name, bool streak)
    {
        var tex = new Texture2D(streak ? 16 : 32, streak ? 64 : 32, TextureFormat.RGBA32, false);
        for (int y = 0; y < tex.height; y++)
        for (int x = 0; x < tex.width; x++)
        {
            float a;
            if (streak)
            {
                float vy = Mathf.Sin(Mathf.PI * (y / (float)(tex.height - 1)));
                float vx = 1f - Mathf.Abs((x / (float)(tex.width - 1)) * 2f - 1f);
                a = vx * vx * vy;
            }
            else
            {
                float half = (tex.width - 1) * 0.5f;
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                a = Mathf.Clamp01(1f - d); a = a * a;
            }
            tex.SetPixel(x, y, new Color(1, 1, 1, a));
        }
        tex.Apply();
        var saved = SaveTex(name + "_Tex", tex);
        var sh = Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Mobile/Particles/Alpha Blended");
        var mat = EnsureMat(name, sh.name);
        mat.mainTexture = saved;
        if (mat.HasProperty("_Mode")) mat.SetFloat("_Mode", 2f);
        mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.renderQueue = 3100;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Mesh BuildTrainMesh(string assetName, Action<Action<Color, float, float, float, float, float, float>> build)
    {
        var verts = new List<Vector3>(); var inds = new List<int>(); var cols = new List<Color32>();
        var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        var pts = cube.vertices; var tris = cube.triangles;
        void B(Color c, float x, float y, float z, float w, float h, float d)
        {
            int start = verts.Count; Color32 c32 = c;
            for (int i = 0; i < pts.Length; i++) { var v = pts[i]; verts.Add(new Vector3(x + v.x * w, y + v.y * h, z + v.z * d)); cols.Add(c32); }
            for (int i = 0; i < tris.Length; i++) inds.Add(tris[i] + start);
        }
        build(B);
        var m = new Mesh { indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        m.SetVertices(verts); m.SetTriangles(inds, 0); m.SetColors(cols);
        m.RecalculateNormals(); m.RecalculateBounds();
        return SaveMesh(assetName, m);
    }

    static Mesh CarBody(int cab)
    {
        return BuildTrainMesh("VRC_CarBody_" + (cab + 1), B =>
        {
            Color steel = Paint("c2c7c9", 0.96f), steelHi = Paint("d4d9db", 0.97f), alloy = Paint("8a9396", 0.94f);
            Color roofGrey = Paint("7b8285", 0.83f), dark = Paint("222a2f", 0.82f), bogieDark = Paint("1a1e22", 0.80f);
            Color stripe = Paint("e45714", 0.84f), glass = Paint("233b42", 0.65f);
            Color cabinWall = Paint("e6decb", 0.46f), cabinBack = Paint("cfc6b2", 0.44f), cabinCeil = Paint("eee9dc", 0.48f), cabinFloor = Paint("545c60", 0.40f);
            Color seatRed = Paint("8e322b", 0.42f), seatDark = Paint("64201c", 0.40f), strapWhite = Paint("f2efe6", 0.46f), poleSteel = Paint("cfd7da", 0.48f);
            Color adRed = Paint("d45435", 0.44f), adTeal = Paint("2c7a72", 0.44f), adCream = Paint("efe6cc", 0.46f), safetyYel = Paint("e5b422", 0.46f);
            Color headLight = Paint("fff4dc", 0.10f), tailRed = Paint("e82c22", 0.10f), cabinLamp = Paint("fff3d4", 0.14f);
            Color ledAmber = Paint("ff8a1f", 0.16f), lcdGreen = Paint("46c88a", 0.18f), lcdOrange = Paint("ff7828", 0.18f);

            B(dark, 0, -0.17f, 0, 2.74f, 0.28f, 19.65f);
            B(bogieDark, 0, -0.44f, 0.35f, 2.24f, 0.46f, 6.8f);
            B(alloy, -1.14f, -0.42f, 1.4f, 0.06f, 0.32f, 2.2f);
            B(alloy, -1.14f, -0.42f, -1.9f, 0.06f, 0.36f, 1.7f);
            B(dark, 0, 1.08f, 0, 1.88f, 2.34f, 19.96f);

            B(steel, 0.29f, 1.26f, 0, 2.14f, 2.52f, 19.55f);
            B(steel, -1.07f, 2.35f, 0, 0.58f, 0.34f, 19.55f);
            B(steel, -1.07f, 0.04f, 0, 0.58f, 0.12f, 19.55f);
            B(steel, -1.07f, 1.15f, -9.00f, 0.58f, 2.12f, 1.56f);
            B(steel, -1.07f, 1.15f, -5.00f, 0.58f, 2.12f, 3.56f);
            B(steel, -1.07f, 1.15f,  0.00f, 0.58f, 2.12f, 3.56f);
            B(steel, -1.07f, 1.15f,  5.00f, 0.58f, 2.12f, 3.56f);
            B(steel, -1.07f, 1.15f,  9.00f, 0.58f, 2.12f, 1.56f);

            B(roofGrey, 0, 2.58f, 0, 2.60f, 0.16f, 19.58f);
            B(steelHi, 0, 2.74f, 0, 1.88f, 0.26f, 5.10f);
            for (int j = -11; j <= 11; j++) B(alloy, 0, 2.88f, 0.20f * j, 1.90f, 0.032f, 0.085f);
            B(alloy, 0, 2.69f, -6.2f, 1.15f, 0.12f, 1.6f);
            B(alloy, 0, 2.69f,  6.2f, 1.15f, 0.12f, 1.6f);
            if (cab == 0)
            {
                float pz = 5.4f;
                B(dark, 0, 2.71f, pz, 1.12f, 0.08f, 0.92f);
                B(alloy, 0, 2.94f, pz - 0.18f, 0.06f, 0.44f, 0.06f);
                B(alloy, 0, 3.24f, pz + 0.05f, 0.05f, 0.42f, 0.05f);
                B(steelHi, 0, 3.44f, pz + 0.15f, 1.38f, 0.045f, 0.14f);
                B(dark, 0, 3.47f, pz + 0.15f, 1.24f, 0.025f, 0.05f);
            }

            foreach (float s in new[] { -1f, 1f })
            {
                float bz = s * 6.79f;
                B(bogieDark, 0, -0.54f, bz, 2.48f, 0.54f, 3.12f);
                foreach (float wz in new[] { -1.05f, 1.05f })
                {
                    B(alloy, -1.18f, -0.68f, bz + wz, 0.16f, 0.62f, 0.62f);
                    B(alloy,  1.18f, -0.68f, bz + wz, 0.16f, 0.62f, 0.62f);
                    B(dark,  -1.28f, -0.66f, bz + wz, 0.08f, 0.24f, 0.24f);
                }
                B(dark, -1.16f, -0.44f, bz, 0.22f, 0.22f, 0.48f);
            }

            foreach (float s in new[] { -1f, 1f })
            {
                B(stripe, s * 1.372f, 2.356f, 0, 0.024f, 0.062f, 19.53f);
                B(alloy,  s * 1.374f, 0.068f, 0, 0.032f, 0.072f, 19.56f);
                if (s > 0)
                {
                    B(stripe, 1.372f, 0.462f, 0, 0.024f, 0.218f, 19.53f);
                    foreach (float z in new[] { -7.5f, -2.5f, 2.5f, 7.5f })
                    {
                        B(dark, 1.41f, 1.10f, z, 0.032f, 2.16f, 1.42f);
                        foreach (float j in new[] { -1f, 1f })
                        {
                            float p = z + j * 0.352f;
                            B(steelHi, 1.43f, 1.10f, p, 0.026f, 2.10f, 0.664f);
                            B(dark,    1.45f, 1.395f, p, 0.024f, 1.15f, 0.485f);
                            B(glass,   1.466f, 1.394f, p, 0.018f, 1.08f, 0.418f);
                            B(stripe,  1.448f, 0.462f, p, 0.026f, 0.216f, 0.666f);
                        }
                    }
                }
                else
                {
                    B(stripe, -1.372f, 0.462f, -9.00f, 0.024f, 0.218f, 1.54f);
                    B(stripe, -1.372f, 0.462f, -5.00f, 0.024f, 0.218f, 3.54f);
                    B(stripe, -1.372f, 0.462f,  0.00f, 0.024f, 0.218f, 3.54f);
                    B(stripe, -1.372f, 0.462f,  5.00f, 0.024f, 0.218f, 3.54f);
                    B(stripe, -1.372f, 0.462f,  9.00f, 0.024f, 0.218f, 1.54f);

                    foreach (float z in new[] { -7.5f, -2.5f, 2.5f, 7.5f })
                    {
                        B(dark,     -1.362f, 1.10f, z - 0.72f, 0.045f, 2.18f, 0.055f);
                        B(dark,     -1.362f, 1.10f, z + 0.72f, 0.045f, 2.18f, 0.055f);
                        B(dark,     -1.362f, 2.18f, z,         0.045f, 0.055f, 1.48f);
                        B(safetyYel,-1.355f, 0.085f, z,        0.065f, 0.028f, 1.38f);
                        B(cabinBack,  -0.78f, 1.15f, z, 0.04f, 2.08f, 1.42f);
                        B(cabinFloor, -1.06f, 0.09f, z, 0.58f, 0.04f, 1.42f);
                        B(cabinCeil,  -1.06f, 2.15f, z, 0.58f, 0.05f, 1.42f);
                        B(cabinWall,  -1.06f, 1.15f, z - 0.69f, 0.56f, 2.04f, 0.03f);
                        B(cabinWall,  -1.06f, 1.15f, z + 0.69f, 0.56f, 2.04f, 0.03f);
                        B(dark,  -0.805f, 1.40f, z, 0.025f, 0.96f, 1.12f);
                        B(glass, -0.816f, 1.40f, z, 0.015f, 0.88f, 1.04f);
                        B(cabinLamp, -1.16f, 2.115f, z, 0.075f, 0.024f, 1.28f);
                        B(cabinLamp, -0.92f, 2.115f, z, 0.075f, 0.024f, 1.28f);
                        B(dark,      -1.29f, 2.02f, z,         0.028f, 0.21f, 0.96f);
                        B(lcdOrange, -1.308f, 2.02f, z - 0.22f, 0.012f, 0.145f, 0.36f);
                        B(lcdGreen,  -1.308f, 2.02f, z + 0.22f, 0.012f, 0.145f, 0.36f);
                        B(seatRed,  -0.89f, 0.44f, z, 0.24f, 0.12f, 1.24f);
                        B(seatDark, -0.89f, 0.34f, z, 0.22f, 0.10f, 1.22f);
                        B(seatRed,  -0.81f, 0.72f, z, 0.08f, 0.46f, 1.24f);
                        B(seatDark, -0.85f, 0.72f, z - 0.32f, 0.03f, 0.44f, 0.022f);
                        B(seatDark, -0.85f, 0.72f, z + 0.32f, 0.03f, 0.44f, 0.022f);
                        B(cabinWall, -1.04f, 0.78f, z - 0.64f, 0.36f, 0.92f, 0.032f);
                        B(cabinWall, -1.04f, 0.78f, z + 0.64f, 0.36f, 0.92f, 0.032f);
                        B(poleSteel, -1.24f, 1.12f, z - 0.61f, 0.026f, 1.96f, 0.026f);
                        B(poleSteel, -1.24f, 1.12f, z + 0.61f, 0.026f, 1.96f, 0.026f);
                        B(poleSteel, -0.92f, 1.84f, z, 0.22f, 0.018f, 1.28f);
                        B(poleSteel, -1.12f, 1.95f, z, 0.020f, 0.020f, 1.28f);
                        for (int h = -1; h <= 2; h++)
                        {
                            float hz = z + (h - 0.5f) * 0.30f;
                            B(strapWhite, -1.12f, 1.83f, hz, 0.012f, 0.14f, 0.016f);
                            B(strapWhite, -1.12f, 1.72f, hz, 0.016f, 0.088f, 0.078f);
                        }
                        B(adCream, -1.02f, 1.92f, z - 0.26f, 0.010f, 0.28f, 0.36f);
                        B(adRed,   -1.025f, 1.96f, z - 0.26f, 0.012f, 0.08f, 0.30f);
                        B(adTeal,  -1.02f, 1.92f, z + 0.28f, 0.010f, 0.26f, 0.32f);
                    }
                }
                foreach (float z in new[] { -5f, 0f, 5f })
                {
                    B(dark,    s * 1.385f, 1.39f, z, 0.032f, 1.18f, 3.04f);
                    B(glass,   s * 1.404f, 1.39f, z, 0.018f, 1.10f, 2.94f);
                    B(steelHi, s * 1.418f, 1.39f, z, 0.020f, 1.12f, 0.042f);
                    B(alloy,   s * 1.416f, 1.03f, z, 0.016f, 0.018f, 2.94f);
                    B(cabinCeil, s * 1.412f, 1.86f, z, 0.012f, 0.022f, 2.90f);
                }
                B(dark, s * 1.390f, 2.138f, -5f, 0.024f, 0.24f, 1.36f);
                B(lcdOrange, s * 1.406f, 2.14f, -5.42f, 0.014f, 0.135f, 0.32f);
                for (int k = 0; k < 7; k++)
                    B(ledAmber, s * 1.406f, 2.14f, -5.12f + k * 0.112f, 0.014f, (k % 2 == 0) ? 0.11f : 0.085f, 0.068f);
            }
            if (cab != 0)
            {
                float cz = cab;
                B(steelHi, 0, 1.28f, 9.84f * cz, 2.78f, 2.44f, 0.36f);
                B(dark,    0, 1.54f, 9.98f * cz, 2.58f, 1.54f, 0.18f);
                B(glass,   0, 1.48f, 10.07f * cz, 2.38f, 1.16f, 0.036f);
                for (int j = -1; j <= 1; j += 2)
                {
                    B(dark, j * 0.42f, 1.52f, 10.095f * cz, 0.055f, 1.28f, 0.034f);
                    B(dark, j * 0.62f, 1.12f, 10.105f * cz, 0.36f, 0.024f, 0.022f);
                }
                B(dark,      0,      2.18f, 10.075f * cz, 2.36f, 0.26f, 0.045f);
                B(lcdOrange, -0.58f, 2.18f, 10.102f * cz, 0.38f, 0.15f, 0.018f);
                for (int k = 0; k < 6; k++)
                    B(ledAmber, -0.18f + k * 0.16f, 2.18f, 10.102f * cz, 0.095f, 0.13f, 0.018f);
                B(headLight, 0.92f, 2.18f, 10.102f * cz, 0.26f, 0.11f, 0.016f);
                for (int j = -1; j <= 1; j += 2)
                {
                    B(dark, j * 1.12f, 2.36f, 10.05f * cz, 0.34f, 0.17f, 0.05f);
                    B(cab == 1 ? headLight : tailRed, j * 1.16f, 2.36f, 10.08f * cz, 0.17f, 0.11f, 0.026f);
                    B(cab == 1 ? tailRed : headLight, j * 0.98f, 2.36f, 10.08f * cz, 0.08f, 0.09f, 0.022f);
                }
                B(stripe,    0, 0.56f, 10.05f * cz, 2.76f, 0.26f, 0.06f);
                B(steelHi,   0, 0.28f, 10.03f * cz, 2.66f, 0.32f, 0.12f);
                B(bogieDark, 0, -0.04f, 10.16f * cz, 0.32f, 0.24f, 0.34f);
                B(alloy,     0, -0.22f, 9.88f * cz, 2.52f, 0.42f, 0.36f);
                B(dark,      0, -0.26f, 10.06f * cz, 0.62f, 0.26f, 0.06f);
                B(alloy, 0, 2.78f, 8.6f * cz, 0.08f, 0.28f, 0.22f);
            }
        });
    }

    static Mesh DoorLeafSet(float sideSign)
    {
        return BuildTrainMesh("VRC_CarDoors_" + (sideSign < 0 ? "L" : "R"), B =>
        {
            Color steel = Paint("b4bcbe", 0.96f), dark = Paint("222a2f", 0.82f), glass = Paint("233b42", 0.65f);
            Color stripe = Paint("e45714", 0.84f), safety = Paint("f0c428", 0.84f);
            float s = -1f;
            foreach (float z in new[] { -7.5f, -2.5f, 2.5f, 7.5f })
            {
                float p = z + sideSign * 0.345f;
                B(steel,  s * 1.418f, 1.10f,  p, 0.026f, 2.12f, 0.666f);
                B(dark,   s * 1.436f, 1.40f,  p, 0.024f, 1.14f, 0.486f);
                B(glass,  s * 1.452f, 1.40f,  p, 0.016f, 1.07f, 0.418f);
                B(stripe, s * 1.434f, 0.462f, p, 0.026f, 0.218f, 0.668f);
                B(dark,   s * 1.434f, 1.10f,  p - sideSign * 0.325f, 0.028f, 2.12f, 0.024f);
                B(safety, s * 1.462f, 1.24f,  p - sideSign * 0.16f,  0.008f, 0.075f, 0.075f);
            }
        });
    }

    static ParticleSystem MakePS(Transform parent, string name, Material mat, int maxP, float life, float minSz, float maxSz,
        Color col, Vector3 box, Vector3 pos, float speed, float grav, float rate, bool isRain, bool playOnAwake)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.maxParticles = maxP; main.startLifetime = life;
        main.startSize = new ParticleSystem.MinMaxCurve(minSz, maxSz);
        main.startSpeed = isRain ? 9.5f : speed; main.startColor = col;
        main.gravityModifier = grav; main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = playOnAwake;
        var em = ps.emission; em.rateOverTime = rate;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box;
        var vel = ps.velocityOverLifetime; vel.enabled = true;
        if (isRain) { vel.x = -0.8f; vel.y = -11.5f; vel.z = -0.4f; }
        else if (name == "EclipseSparks") { vel.x = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f); vel.y = new ParticleSystem.MinMaxCurve(0.42f, 1.25f); vel.z = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f); }
        else if (name == "Leaves2126") { vel.x = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f); vel.y = new ParticleSystem.MinMaxCurve(-0.45f, -0.15f); vel.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f); }
        else { vel.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f); vel.y = new ParticleSystem.MinMaxCurve(-0.03f, 0.06f); vel.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f); }
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        if (isRain) { r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 6.5f; r.velocityScale = 0.04f; }
        return ps;
    }

    static AudioSource MakeAudio(Transform parent, string name, AudioClip clip, bool loop, float spatial, Vector3 pos, float minDist = 2f, float maxDist = 42f)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = pos;
        var a = go.AddComponent<AudioSource>();
        a.clip = clip; a.loop = loop; a.playOnAwake = loop;
        a.spatialBlend = spatial; a.minDistance = minDist; a.maxDistance = maxDist;
        a.rolloffMode = AudioRolloffMode.Logarithmic; a.dopplerLevel = 0f;
        return a;
    }

    static Text AddMenuButton(Transform parent, string name, Vector2 anchorPos, Vector2 size, Color bgColor, UdonBehaviour targetUdon, string eventName, Font font)
    {
        var existing = parent.Find(name);
        if (existing) Object.DestroyImmediate(existing.gameObject);
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size; rt.anchoredPosition = anchorPos;
        go.GetComponent<Image>().color = bgColor;
        var btn = go.GetComponent<Button>();
        UnityEventTools.AddStringPersistentListener(btn.onClick, targetUdon.SendCustomEvent, eventName);

        var tgo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        tgo.transform.SetParent(go.transform, false);
        var trt = tgo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(12, 4); trt.offsetMax = new Vector2(-12, -4);
        var txt = tgo.GetComponent<Text>();
        txt.font = font; txt.fontSize = 21; txt.color = Color.white;
        txt.alignment = TextAnchor.MiddleCenter; txt.resizeTextForBestFit = true;
        txt.resizeTextMinSize = 13; txt.resizeTextMaxSize = 22;
        return txt;
    }

    static void EnsureProgramAssets()
    {
        string[] scripts = new[]
        {
            "Assets/TokyoPlatform/Scripts/StationEnvironmentController.cs",
            "Assets/TokyoPlatform/Scripts/StationTrainController.cs",
            "Assets/TokyoPlatform/Scripts/CenturyMemoryArchive.cs",
            "Assets/TokyoPlatform/Scripts/StoryPropInteractable.cs"
        };
        bool created = false;
        foreach (var sp in scripts)
        {
            string ap = Path.ChangeExtension(sp, ".asset");
            if (AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(ap) != null) continue;
            var ms = AssetDatabase.LoadAssetAtPath<MonoScript>(sp);
            if (!ms) throw new Exception("Missing MonoScript: " + sp);
            var prog = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
            prog.sourceCsScript = ms;
            AssetDatabase.CreateAsset(prog, ap);
            created = true;
        }
        if (created) { AssetDatabase.SaveAssets(); AssetDatabase.Refresh(); }
        UdonSharpProgramAsset.CompileAllCsPrograms(true);
    }

    static StoryPropInteractable BuildStoryProps(Transform dayRoot, Transform ruinsRoot, CenturyMemoryArchive mem,
        LocalAudioSettings audio, LocalizationManager loc, StationEnvironmentController env, StationInteractableItem icCard)
    {
        var old26 = dayRoot.Find("V3_StoryProps_2026"); if (old26) Object.DestroyImmediate(old26.gameObject);
        var old126 = ruinsRoot.Find("V3_StoryProps_2126"); if (old126) Object.DestroyImmediate(old126.gameObject);

        var g26 = new GameObject("V3_StoryProps_2026").transform; g26.SetParent(dayRoot, false);
        var g126 = new GameObject("V3_StoryProps_2126").transform; g126.SetParent(ruinsRoot, false);

        var matWood        = CraftMat("HinokiWood", Color.white, 0.04f, 0.36f, "Craft_HinokiWood.png", "Craft_HinokiWood_Normal.png", 0.75f);
        var matWoodDark    = CraftMat("HinokiDark", new Color(0.68f, 0.56f, 0.46f), 0.06f, 0.42f, "Craft_HinokiWood.png", "Craft_HinokiWood_Normal.png", 0.65f);
        var matPlaque      = CraftMat("EkiPlaque", Color.white, 0.12f, 0.54f, "Craft_EkiStampPlaque.png");
        var matCardBlank   = CraftMat("StampBlank", Color.white, 0f, 0.16f, "Craft_StampCard_Blank.png");
        var matCardStamped = CraftMat("StampDone", Color.white, 0f, 0.18f, "Craft_StampCard_Stamped.png");
        var matWashiRed    = CraftMat("OrigamiWashi", Color.white, 0.04f, 0.24f, "Craft_WashiRed.png");
        var matTanzaku     = CraftMat("FurinTanzaku", Color.white, 0f, 0.20f, "Craft_TanzakuSlip.png");
        var matMossSteel   = CraftMat("MossVault", Color.white, 0.52f, 0.44f, "Craft_MossSteel.png", "Craft_MossSteel_Normal.png", 1.0f);
        var matCapPlaque   = CraftMat("CapsulePlaque", Color.white, 0.72f, 0.52f, "Craft_CapsulePlaque.png");
        var matGoldenTkt   = CraftMat("GoldenTicketV36", Color.white, 0.35f, 0.62f, "Craft_GoldenTicket.png", null, 0f, new Color(0.32f, 0.24f, 0.08f));
        var matContactSh   = CraftMat("ContactShadow", Color.white, 0f, 0f, "Craft_ContactShadow.png", null, 0f, null, true);

        var matBrass       = CraftMat("WarmBrass", new Color(0.76f, 0.60f, 0.30f), 0.84f, 0.68f);
        var matSteel       = CraftMat("BrushedSteel", new Color(0.66f, 0.70f, 0.72f), 0.82f, 0.65f);
        var matRubber      = CraftMat("DarkRubber", new Color(0.14f, 0.15f, 0.16f), 0.05f, 0.28f);
        var matInkCase     = CraftMat("InkCaseGreen", new Color(0.08f, 0.28f, 0.23f), 0.14f, 0.52f);
        var matInkFelt     = CraftMat("InkFeltRed", new Color(0.56f, 0.12f, 0.10f), 0.02f, 0.14f);
        var matVelvet      = CraftMat("CapsuleVelvet", new Color(0.11f, 0.15f, 0.18f), 0.02f, 0.12f);
        var matGlassFurin  = GlassMat("EdoGlassBell", new Color(0.54f, 0.84f, 0.96f, 0.46f), 0.96f);
        var matUmbrella    = CraftMat("UmbrellaNavy", new Color(0.13f, 0.20f, 0.34f), 0.08f, 0.68f);
        var matLedAmber    = CraftMat("CapsuleLedAmber", new Color(0.96f, 0.62f, 0.18f), 0.1f, 0.5f, null, null, 0f, new Color(0.75f, 0.42f, 0.08f));
        var matLedGreen    = CraftMat("CapsuleLedGreen", new Color(0.18f, 0.92f, 0.65f), 0.1f, 0.5f, null, null, 0f, new Color(0.14f, 0.82f, 0.52f));

        var craneMesh = BuildOrigamiCraneMesh();
        var furinMesh = BuildFurinBellMesh();
        var shaftMesh = BuildSunbeamMesh();
        V4Baker.Volume(shaftMesh);

        // 1. Folded-facet Origami Crane (2026)
        Vector3 cranePos = new Vector3(-0.78f, 0.56f, 13.6f);
        foreach (var t in dayRoot.GetComponentsInChildren<Transform>(true))
            if (t.name == "Seat_2026_North_West") { cranePos = t.position + new Vector3(0.32f, 0.43f, 0.15f); break; }
        var crane = new GameObject("Prop_OrigamiCrane_2026"); crane.transform.SetParent(g26, false); crane.transform.position = cranePos;
        crane.transform.localEulerAngles = new Vector3(0, 32, 0);
        MeshPart(crane.transform, craneMesh, "CraneFoldedMesh", Vector3.zero, Vector3.zero, Vector3.one * 1.15f, matWashiRed);
        var bc1 = crane.AddComponent<BoxCollider>(); bc1.center = new Vector3(0, 0.06f, 0); bc1.size = new Vector3(0.32f, 0.24f, 0.32f); bc1.isTrigger = true;
        var sp1 = UdonSharpUndo.AddComponent<StoryPropInteractable>(crane);
        sp1.propKind = StoryPropInteractable.KIND_ORIGAMI; sp1.memoryArchive = mem; sp1.audioSettings = audio; sp1.loc = loc; sp1.interactClip = LoadClip("sfx_paper_rustle");

        // 2. Handcrafted Hinoki Kōenji Eki-Stamp Desk (2026)
        var desk = new GameObject("StationStampDesk_2026"); desk.transform.SetParent(g26, false); desk.transform.position = new Vector3(-0.36f, 0f, 16.5f);
        var sh1 = PropPart(desk.transform, PrimitiveType.Quad, "ContactShadow", new Vector3(0, 0.004f, 0), new Vector3(90, 0, 0), new Vector3(0.95f, 0.78f, 1f), matContactSh);
        sh1.GetComponent<Renderer>().receiveShadows = false;
        foreach (float lx in new[] { -0.22f, 0.22f })
        foreach (float lz in new[] { -0.17f, 0.17f })
        {
            PropPart(desk.transform, PrimitiveType.Cube, "Leg",  new Vector3(lx, 0.43f, lz), Vector3.zero, new Vector3(0.044f, 0.86f, 0.044f), matWoodDark);
            PropPart(desk.transform, PrimitiveType.Cube, "Foot", new Vector3(lx, 0.014f, lz), Vector3.zero, new Vector3(0.052f, 0.028f, 0.052f), matRubber);
        }
        PropPart(desk.transform, PrimitiveType.Cube, "PanelBack",     new Vector3(0, 0.56f, -0.17f), Vector3.zero, new Vector3(0.42f, 0.58f, 0.022f), matWood);
        PropPart(desk.transform, PrimitiveType.Cube, "PanelL",        new Vector3(-0.22f, 0.56f, 0), Vector3.zero, new Vector3(0.022f, 0.58f, 0.34f), matWood);
        PropPart(desk.transform, PrimitiveType.Cube, "PanelR",        new Vector3( 0.22f, 0.56f, 0), Vector3.zero, new Vector3(0.022f, 0.58f, 0.34f), matWood);
        PropPart(desk.transform, PrimitiveType.Cube, "LowerShelf",    new Vector3(0, 0.28f, 0), Vector3.zero, new Vector3(0.44f, 0.028f, 0.34f), matWoodDark);
        PropPart(desk.transform, PrimitiveType.Cube, "PamphletStack", new Vector3(-0.06f, 0.312f, 0.02f), new Vector3(0, -4, 0), new Vector3(0.17f, 0.036f, 0.13f), matCardBlank);
        PropPart(desk.transform, PrimitiveType.Cube, "PamphletTray",  new Vector3( 0.12f, 0.310f, 0.01f), new Vector3(0, 8, 0), new Vector3(0.11f, 0.030f, 0.15f), matInkCase);
        PropPart(desk.transform, PrimitiveType.Cube, "TableApron",    new Vector3(0, 0.855f, 0), Vector3.zero, new Vector3(0.49f, 0.048f, 0.39f), matWoodDark);
        PropPart(desk.transform, PrimitiveType.Cube, "TableTop",      new Vector3(0, 0.896f, 0), Vector3.zero, new Vector3(0.56f, 0.038f, 0.46f), matWood);
        PropPart(desk.transform, PrimitiveType.Cube, "BrassTrim",     new Vector3(0, 0.896f, 0.232f), Vector3.zero, new Vector3(0.56f, 0.014f, 0.008f), matBrass);
        PropPart(desk.transform, PrimitiveType.Cube, "PlaqueFrame",   new Vector3(0, 1.135f, -0.195f), Vector3.zero, new Vector3(0.54f, 0.42f, 0.032f), matWoodDark);
        PropPart(desk.transform, PrimitiveType.Quad, "PlaqueArt",     new Vector3(0, 1.135f, -0.175f), new Vector3(0, 180, 0), new Vector3(0.50f, 0.375f, 1f), matPlaque);
        PropPart(desk.transform, PrimitiveType.Cube, "PlaqueCap",     new Vector3(0, 1.352f, -0.185f), Vector3.zero, new Vector3(0.56f, 0.022f, 0.048f), matBrass);
        PropPart(desk.transform, PrimitiveType.Quad, "StampSheetBlank", new Vector3(-0.09f, 0.918f, 0.03f), new Vector3(90, 185, 0), new Vector3(0.19f, 0.19f, 1f), matCardBlank);
        var stampedCard = PropPart(desk.transform, PrimitiveType.Quad, "StampSheetStamped", new Vector3(-0.09f, 0.921f, 0.03f), new Vector3(90, 185, 0), new Vector3(0.19f, 0.19f, 1f), matCardStamped);
        stampedCard.SetActive(false);
        PropPart(desk.transform, PrimitiveType.Cube, "InkBoxOuter", new Vector3(0.145f, 0.928f, 0.04f), new Vector3(0, -6, 0), new Vector3(0.145f, 0.024f, 0.145f), matInkCase);
        PropPart(desk.transform, PrimitiveType.Cube, "InkFelt",     new Vector3(0.145f, 0.941f, 0.04f), new Vector3(0, -6, 0), new Vector3(0.118f, 0.008f, 0.118f), matInkFelt);
        PropPart(desk.transform, PrimitiveType.Cube, "InkBoxLid",   new Vector3(0.145f, 0.985f, -0.04f), new Vector3(-72, -6, 0), new Vector3(0.142f, 0.010f, 0.135f), matInkCase);
        var handle = new GameObject("StampHandle"); handle.transform.SetParent(desk.transform, false); handle.transform.localPosition = new Vector3(0.145f, 0.972f, 0.04f);
        PropPart(handle.transform, PrimitiveType.Cylinder, "StampBase",    Vector3.zero, Vector3.zero, new Vector3(0.088f, 0.014f, 0.088f), matWoodDark);
        PropPart(handle.transform, PrimitiveType.Cylinder, "BrassCollar",  new Vector3(0, 0.018f, 0), Vector3.zero, new Vector3(0.042f, 0.010f, 0.042f), matBrass);
        PropPart(handle.transform, PrimitiveType.Cylinder, "HandleStem",   new Vector3(0, 0.048f, 0), Vector3.zero, new Vector3(0.032f, 0.032f, 0.032f), matWood);
        PropPart(handle.transform, PrimitiveType.Sphere,   "HandlePommel", new Vector3(0, 0.084f, 0), Vector3.zero, new Vector3(0.052f, 0.044f, 0.052f), matWoodDark);
        var bc2 = desk.AddComponent<BoxCollider>(); bc2.center = new Vector3(0, 0.96f, 0); bc2.size = new Vector3(0.68f, 0.72f, 0.60f); bc2.isTrigger = true;
        var sp2 = UdonSharpUndo.AddComponent<StoryPropInteractable>(desk);
        sp2.propKind = StoryPropInteractable.KIND_EKI_STAMP; sp2.memoryArchive = mem; sp2.audioSettings = audio; sp2.loc = loc;
        sp2.animatedPart = handle.transform; sp2.stampedCardVisual = stampedCard; sp2.interactClip = LoadClip("sfx_eki_stamp");

        // 3. Curved J-hook Umbrella (2026)
        var umb = new GameObject("Prop_Umbrella_2026"); umb.transform.SetParent(g26, false); umb.transform.position = new Vector3(-0.62f, 0f, 8.05f); umb.transform.localEulerAngles = new Vector3(0, 22, 11);
        PropPart(umb.transform, PrimitiveType.Cylinder, "FerruleTip", new Vector3(0, 0.04f, 0), Vector3.zero, new Vector3(0.012f, 0.04f, 0.012f), matSteel);
        PropPart(umb.transform, PrimitiveType.Cylinder, "CanopyLow",  new Vector3(0, 0.34f, 0), Vector3.zero, new Vector3(0.052f, 0.28f, 0.052f), matUmbrella);
        PropPart(umb.transform, PrimitiveType.Cylinder, "CanopyTop",  new Vector3(0, 0.56f, 0), Vector3.zero, new Vector3(0.070f, 0.16f, 0.070f), matUmbrella);
        PropPart(umb.transform, PrimitiveType.Cylinder, "WrapBand",   new Vector3(0, 0.47f, 0), Vector3.zero, new Vector3(0.074f, 0.014f, 0.074f), matBrass);
        PropPart(umb.transform, PrimitiveType.Cylinder, "Shaft",      new Vector3(0, 0.44f, 0), Vector3.zero, new Vector3(0.012f, 0.42f, 0.012f), matSteel);
        PropPart(umb.transform, PrimitiveType.Cylinder, "HookA", new Vector3(0.008f, 0.855f, 0), new Vector3(0, 0, -18), new Vector3(0.020f, 0.030f, 0.020f), matWoodDark);
        PropPart(umb.transform, PrimitiveType.Cylinder, "HookB", new Vector3(0.032f, 0.880f, 0), new Vector3(0, 0, -78), new Vector3(0.020f, 0.026f, 0.020f), matWoodDark);
        PropPart(umb.transform, PrimitiveType.Cylinder, "HookC", new Vector3(0.058f, 0.865f, 0), new Vector3(0, 0, -148), new Vector3(0.020f, 0.025f, 0.020f), matWoodDark);
        var bc3 = umb.AddComponent<BoxCollider>(); bc3.center = new Vector3(0, 0.48f, 0); bc3.size = new Vector3(0.28f, 0.92f, 0.28f); bc3.isTrigger = true;
        var sp3 = UdonSharpUndo.AddComponent<StoryPropInteractable>(umb);
        sp3.propKind = StoryPropInteractable.KIND_UMBRELLA; sp3.audioSettings = audio; sp3.loc = loc; sp3.envController = env; sp3.interactClip = LoadClip("sfx_paper_rustle");

        // 4. Hollow Edo Glass Wind-Chime (2126)
        var chime = new GameObject("Prop_WindChime_2126"); chime.transform.SetParent(g126, false); chime.transform.position = new Vector3(-0.55f, 2.08f, 16.5f);
        PropPart(chime.transform, PrimitiveType.Cylinder, "CordTop",      new Vector3(0, 0.26f, 0), Vector3.zero, new Vector3(0.004f, 0.22f, 0.004f), matWashiRed);
        MeshPart(chime.transform, furinMesh, "EdoGlassDome", Vector3.zero, Vector3.zero, Vector3.one * 1.12f, matGlassFurin);
        PropPart(chime.transform, PrimitiveType.Cylinder, "Clapper",      new Vector3(0, -0.028f, 0), Vector3.zero, new Vector3(0.016f, 0.026f, 0.016f), matBrass);
        PropPart(chime.transform, PrimitiveType.Cylinder, "CordLow",      new Vector3(0, -0.095f, 0), Vector3.zero, new Vector3(0.003f, 0.065f, 0.003f), matWashiRed);
        PropPart(chime.transform, PrimitiveType.Quad,     "TanzakuFront", new Vector3(0, -0.255f,  0.001f), new Vector3(0, 18, 3), new Vector3(0.062f, 0.21f, 1f), matTanzaku);
        PropPart(chime.transform, PrimitiveType.Quad,     "TanzakuBack",  new Vector3(0, -0.255f, -0.001f), new Vector3(0, 198, -3), new Vector3(0.062f, 0.21f, 1f), matTanzaku);
        var bc4 = chime.AddComponent<BoxCollider>(); bc4.center = new Vector3(0, -0.08f, 0); bc4.size = new Vector3(0.48f, 0.68f, 0.48f); bc4.isTrigger = true;
        var sp4 = UdonSharpUndo.AddComponent<StoryPropInteractable>(chime);
        sp4.propKind = StoryPropInteractable.KIND_WIND_CHIME; sp4.memoryArchive = mem; sp4.audioSettings = audio; sp4.loc = loc; sp4.envController = env; sp4.animatedPart = chime.transform; sp4.interactClip = LoadClip("sfx_bell_shrine");

        // 5. Museum-Grade Mossy Brushed-Steel Century Time Capsule (2126)
        var cap = new GameObject("Prop_TimeCapsule_2126"); cap.transform.SetParent(g126, false); cap.transform.position = new Vector3(-0.36f, 0f, 16.5f);
        var sh2 = PropPart(cap.transform, PrimitiveType.Quad, "ContactShadow", new Vector3(0, 0.004f, 0), new Vector3(90, 0, 0), new Vector3(0.92f, 0.76f, 1f), matContactSh);
        sh2.GetComponent<Renderer>().receiveShadows = false;
        PropPart(cap.transform, PrimitiveType.Cube, "PlinthFoot",          new Vector3(0, 0.045f, 0), Vector3.zero, new Vector3(0.56f, 0.09f, 0.48f), matRubber);
        PropPart(cap.transform, PrimitiveType.Cube, "Pedestal",            new Vector3(0, 0.38f, 0), Vector3.zero, new Vector3(0.46f, 0.62f, 0.38f), matMossSteel);
        PropPart(cap.transform, PrimitiveType.Quad, "BrassMonumentPlaque", new Vector3(0, 0.48f, 0.194f), new Vector3(0, 180, 0), new Vector3(0.36f, 0.18f, 1f), matCapPlaque);
        PropPart(cap.transform, PrimitiveType.Cube, "CollarRim",           new Vector3(0, 0.70f, 0), Vector3.zero, new Vector3(0.50f, 0.04f, 0.42f), matSteel);
        PropPart(cap.transform, PrimitiveType.Cube, "BoxBody",             new Vector3(0, 0.79f, 0), Vector3.zero, new Vector3(0.40f, 0.15f, 0.30f), matMossSteel);
        PropPart(cap.transform, PrimitiveType.Cube, "VelvetBed",           new Vector3(0, 0.862f, 0), Vector3.zero, new Vector3(0.35f, 0.012f, 0.25f), matVelvet);
        foreach (float sx in new[] { -0.205f, 0.205f })
            PropPart(cap.transform, PrimitiveType.Cube, "Clasp", new Vector3(sx, 0.81f, 0), Vector3.zero, new Vector3(0.022f, 0.08f, 0.055f), matBrass);
        var lid = new GameObject("CapsuleLid"); lid.transform.SetParent(cap.transform, false); lid.transform.localPosition = new Vector3(0, 0.868f, -0.15f);
        PropPart(lid.transform, PrimitiveType.Cube, "LidPlate",  new Vector3(0, 0.022f, 0.15f), Vector3.zero, new Vector3(0.415f, 0.044f, 0.315f), matMossSteel);
        PropPart(lid.transform, PrimitiveType.Cube, "LidTrim",   new Vector3(0, 0.046f, 0.15f), Vector3.zero, new Vector3(0.34f, 0.008f, 0.24f), matBrass);
        PropPart(lid.transform, PrimitiveType.Cube, "LidHandle", new Vector3(0, 0.062f, 0.24f), Vector3.zero, new Vector3(0.13f, 0.022f, 0.024f), matBrass);
        PropPart(cap.transform, PrimitiveType.Cube, "SealBezel", new Vector3(0, 0.79f, 0.152f), Vector3.zero, new Vector3(0.19f, 0.044f, 0.014f), matRubber);
        var ledLock = PropPart(cap.transform, PrimitiveType.Cube, "SealLedLocked", new Vector3(0, 0.79f, 0.158f), Vector3.zero, new Vector3(0.16f, 0.022f, 0.012f), matLedAmber);
        var ledOpen = PropPart(cap.transform, PrimitiveType.Cube, "SealLedOpen",   new Vector3(0, 0.79f, 0.159f), Vector3.zero, new Vector3(0.16f, 0.022f, 0.012f), matLedGreen);
        ledOpen.SetActive(false);
        var goldTicket = PropPart(cap.transform, PrimitiveType.Quad, "GoldenTicketInside", new Vector3(0, 0.892f, 0.01f), new Vector3(90, 192, 0), new Vector3(0.17f, 0.085f, 1f), matGoldenTkt);
        goldTicket.SetActive(false);
        var bc5 = cap.AddComponent<BoxCollider>(); bc5.center = new Vector3(0, 0.80f, 0); bc5.size = new Vector3(0.60f, 0.64f, 0.54f); bc5.isTrigger = true;
        var sp5 = UdonSharpUndo.AddComponent<StoryPropInteractable>(cap);
        sp5.propKind = StoryPropInteractable.KIND_TIME_CAPSULE; sp5.memoryArchive = mem; sp5.audioSettings = audio; sp5.loc = loc;
        sp5.icCardItem = icCard; sp5.animatedPart = lid.transform; sp5.capsuleLedLocked = ledLock; sp5.capsuleLedOpen = ledOpen; sp5.capsuleGoldenTicket = goldTicket;
        sp5.interactClip = LoadClip("sfx_ic_card_beep");

        // 6. VR-Safe Analytical Volumetric Sunbeams (2026 Dusk Eaves + 2126 Noon Roof Gaps)
        if (Shader.Find("Koenji/Sunbeams") != null)
        {
            var sb26 = EnsureMat("V36_Sunbeams_2026", "Koenji/Sunbeams");
            sb26.SetFloat("_Era", 0f); sb26.SetFloat("_Intensity", 1.0f); EditorUtility.SetDirty(sb26);
            var sb126 = EnsureMat("V36_Sunbeams_2126", "Koenji/Sunbeams");
            sb126.SetFloat("_Era", 1f); sb126.SetFloat("_Intensity", 0.95f); EditorUtility.SetDirty(sb126);

            Quaternion rot26 = Quaternion.FromToRotation(Vector3.down, new Vector3(0.55f, -0.245f, 0.80f).normalized);
            foreach (float z in new[] { -22f, -8f, 4f, 14f, 26f })
            {
                var go = MeshPart(g26, shaftMesh, "Sunbeam2026_" + (int)z, new Vector3(-3.8f, 3.65f, z), rot26.eulerAngles, new Vector3(2.8f, 8.2f, 2.8f), sb26);
                go.GetComponent<Renderer>().receiveShadows = false;
            }
            Quaternion rot126 = Quaternion.FromToRotation(Vector3.down, new Vector3(0.729f, -1.0f, -0.534f).normalized);
            foreach (float z in new[] { -18f, -4f, 6f, 16f, 28f })
            {
                var go = MeshPart(g126, shaftMesh, "Sunbeam2126_" + (int)z, new Vector3(-1.4f, 4.15f, z), rot126.eulerAngles, new Vector3(2.4f, 5.2f, 2.4f), sb126);
                go.GetComponent<Renderer>().receiveShadows = false;
            }
        }
        return sp5;
    }

    public static void Run()
    {
        EnsureProgramAssets();
        var sc = EditorSceneManager.OpenScene(ScenePath);
        var era = Object.FindObjectOfType<TokyoEraController>();
        var menu = Object.FindObjectOfType<PersonalMenuController>();
        var audio = Object.FindObjectOfType<LocalAudioSettings>();
        var settings = Object.FindObjectOfType<LocalSettingsController>();
        var perf = Object.FindObjectOfType<PerformanceController>();
        var loc = Object.FindObjectOfType<LocalizationManager>();
        var cin = Object.FindObjectOfType<CinematicTimelineStub>();
        if (!era || !menu || !audio || !cin) throw new Exception("Core Udon controllers missing in Candidate.unity");

        // V3.6 Advanced HDR Skybox: bind real 2048px HDR sunrise/summer panoramas directly onto Koenji/Sky!
        var hdr26 = SetupHdrSkyTex("Assets/TokyoPlatform/Textures/Sky/FAST01_sunrise.hdr");
        var hdr126 = SetupHdrSkyTex("Assets/TokyoPlatform/Textures/Sky/FAST01_summer.hdr");
        var skyMat = EnsureMat("Koenji_Sky", "Koenji/Sky");
        if (hdr26 && hdr126)
        {
            skyMat.SetTexture("_Sky2026", hdr26);
            skyMat.SetTexture("_Sky2126", hdr126);
            skyMat.SetFloat("_UseHdrSky", 1.0f);
            skyMat.SetFloat("_HdrExposure2026", 0.88f);
            skyMat.SetFloat("_HdrExposure2126", 0.92f);
            EditorUtility.SetDirty(skyMat);
        }

        var rainMat = EnsureMat("Koenji_Rain", "Koenji/Rain");
        var carMat = EnsureMat("Koenji_Car", "Koenji/Car");
        carMat.enableInstancing = true;
        var softPMat = MakeParticleMat("Koenji_SoftParticle", false);
        var rainPMat = MakeParticleMat("Koenji_RainParticle", true);

        var foliageMats = era.era2126Root.GetComponentsInChildren<Renderer>(true)
            .Select(r => r.sharedMaterial).Distinct()
            .Where(m => m && m.shader.name.EndsWith("/Cutout") && m.GetFloat("_Cull") == 0f).ToList();
        foreach (var m in foliageMats) { m.SetFloat("_LeafTransmission", 0.59f); EditorUtility.SetDirty(m); }

        var oldRoot = GameObject.Find("Koenji_V2_Systems");
        if (oldRoot) Object.DestroyImmediate(oldRoot);
        var sysRoot = new GameObject("Koenji_V2_Systems").transform;

        var oldPuddle = GameObject.Find("FAST01_2126_Puddle");
        if (oldPuddle) Object.DestroyImmediate(oldPuddle);
        var puddle = GameObject.CreatePrimitive(PrimitiveType.Plane);
        puddle.name = "FAST01_2126_Puddle";
        var pcol = puddle.GetComponent<Collider>(); if (pcol) Object.DestroyImmediate(pcol);
        puddle.transform.SetParent(sysRoot, false);
        puddle.transform.position = new Vector3(0f, 0.014f, 11.8f);
        puddle.transform.localScale = new Vector3(0.69f, 1f, 2.34f);
        V4Baker.AttachWaterMesh(puddle);
        var pr = puddle.GetComponent<Renderer>();
        pr.sharedMaterial = rainMat; pr.shadowCastingMode = ShadowCastingMode.Off; pr.receiveShadows = false;
        puddle.SetActive(false);

        // V3.6 E233-0 12-car Chuo Rapid train with deep interior & animated sliding doors
        var trainRoot = new GameObject("ChuoRapidTrain").transform;
        trainRoot.SetParent(sysRoot, false);
        trainRoot.position = new Vector3(5.99f, 0f, 116f);
        var doorsL = new GameObject("DoorsLeft").transform; doorsL.SetParent(trainRoot, false);
        var doorsR = new GameObject("DoorsRight").transform; doorsR.SetParent(trainRoot, false);
        var bLead = CarBody(1); var bMid = CarBody(0); var bTail = CarBody(-1);
        var mDL = DoorLeafSet(-1f); var mDR = DoorLeafSet(1f);
        for (int k = 0; k < 12; k++)
        {
            Vector3 cp = new Vector3(0f, 0f, -10f - 20f * k);
            var car = new GameObject("Car_" + (k + 1)); car.transform.SetParent(trainRoot, false); car.transform.localPosition = cp;
            car.AddComponent<MeshFilter>().sharedMesh = k == 0 ? bLead : (k == 11 ? bTail : bMid);
            var mr = car.AddComponent<MeshRenderer>(); mr.sharedMaterial = carMat; mr.shadowCastingMode = ShadowCastingMode.Off;

            var dl = new GameObject("DoorL_" + (k + 1)); dl.transform.SetParent(doorsL, false); dl.transform.localPosition = cp;
            dl.AddComponent<MeshFilter>().sharedMesh = mDL;
            var rdl = dl.AddComponent<MeshRenderer>(); rdl.sharedMaterial = carMat; rdl.shadowCastingMode = ShadowCastingMode.Off;

            var dr = new GameObject("DoorR_" + (k + 1)); dr.transform.SetParent(doorsR, false); dr.transform.localPosition = cp;
            dr.AddComponent<MeshFilter>().sharedMesh = mDR;
            var rdr = dr.AddComponent<MeshRenderer>(); rdr.sharedMaterial = carMat; rdr.shadowCastingMode = ShadowCastingMode.Off;
        }

        var nlGo = new GameObject("CanopyNightFill"); nlGo.transform.SetParent(sysRoot, false); nlGo.transform.position = new Vector3(-0.4f, 3.3f, 9.5f);
        var nightLight = nlGo.AddComponent<Light>();
        nightLight.type = LightType.Point; nightLight.color = new Color(1.0f, 0.89f, 0.72f); nightLight.range = 19f; nightLight.intensity = 0f; nightLight.shadows = LightShadows.None;

        var psDust    = MakePS(sysRoot, "Dust2026", softPMat, 90, 8f, 0.032f, 0.065f, new Color(1f, 0.86f, 0.64f, 0.34f), new Vector3(6.2f, 2.8f, 24f), new Vector3(0, 1.9f, 10f), 0.08f, -0.015f, 11f, false, true);
        var psLeaves  = MakePS(sysRoot, "Leaves2126", softPMat, 85, 9f, 0.045f, 0.095f, new Color(0.56f, 0.72f, 0.34f, 0.78f), new Vector3(6.8f, 2.6f, 26f), new Vector3(0, 3.1f, 10f), 0.28f, 0.16f, 9f, false, false);
        var psRain    = MakePS(sysRoot, "RainStreaks", rainPMat, 260, 0.85f, 0.025f, 0.055f, new Color(0.76f, 0.86f, 0.94f, 0.42f), new Vector3(13f, 0.4f, 22f), new Vector3(0, 5.4f, 10f), 0.1f, 0f, 190f, true, false);
        var psEclipse = MakePS(sysRoot, "EclipseSparks", softPMat, 140, 4.2f, 0.035f, 0.085f, new Color(0.58f, 0.86f, 1.0f, 0.72f), new Vector3(7.4f, 1.6f, 22f), new Vector3(0, 0.6f, 10f), 0.55f, -0.22f, 38f, false, false);
        var psFinale  = MakePS(sysRoot, "FinaleBurst", softPMat, 90, 3.6f, 0.04f, 0.09f, new Color(1f, 0.88f, 0.48f, 0.88f), new Vector3(2.2f, 1.2f, 2.2f), new Vector3(0, 1.2f, 9f), 0.7f, -0.15f, 0f, false, false);

        var wheelSrc   = MakeAudio(sysRoot, "Audio_TrainWheels", LoadClip("train_wheel_loop"), true, 0.90f, new Vector3(5.99f, 1f, 10f), 4f);
        var doorSrc    = MakeAudio(sysRoot, "Audio_TrainDoors", null, false, 0.88f, new Vector3(4.5f, 1.2f, 10f), 3.5f);
        var paSrc      = MakeAudio(sysRoot, "Audio_StationPA", null, false, 0.78f, new Vector3(0f, 3.6f, 9.5f), 5.5f, 48f);
        var citySrc    = MakeAudio(sysRoot, "Audio_CityDusk", LoadClip("amb_city_dusk"), true, 0.15f, new Vector3(-8f, 2f, 6f), 4f);
        var vendHumSrc = MakeAudio(sysRoot, "Audio_VendingHum", LoadClip("amb_vending_hum"), true, 0.95f, new Vector3(-0.25f, 1.0f, 4.55f), 0.8f, 8.5f);
        var natureSrc  = MakeAudio(sysRoot, "Audio_Nature2126", LoadClip("amb_2126_nature"), true, 0.25f, new Vector3(0f, 2.5f, 10f), 4f);
        var rainSrc    = MakeAudio(sysRoot, "Audio_RainCanopy", LoadClip("amb_rain_canopy"), true, 0.35f, new Vector3(0f, 3.4f, 10f), 4f);

        audio.trainSources = new[] { wheelSrc, doorSrc };
        audio.announceSources = new[] { paSrc };
        EditorUtility.SetDirty(audio);

        var envGo = new GameObject("StationEnvironmentController"); envGo.transform.SetParent(sysRoot, false);
        var envCtrl = UdonSharpUndo.AddComponent<StationEnvironmentController>(envGo);
        envCtrl.eraController = era; envCtrl.perfController = perf; envCtrl.audioSettings = audio;
        envCtrl.mainDirectionalLight = era.mainDirectionalLight; envCtrl.canopyNightLight = nightLight;
        envCtrl.sharedSkyMaterial = skyMat; envCtrl.puddlePlane = puddle;
        envCtrl.dust2026Particles = psDust; envCtrl.leaves2126Particles = psLeaves; envCtrl.rainParticles = psRain;
        envCtrl.breeze2026Source = (audio.ambientSources != null && audio.ambientSources.Length > 0) ? audio.ambientSources[0] : null;
        envCtrl.cityDuskSource = citySrc; envCtrl.vendingHumSource = vendHumSrc;
        envCtrl.nature2126Source = natureSrc; envCtrl.rainCanopySource = rainSrc;

        var memGo = new GameObject("CenturyMemoryArchive"); memGo.transform.SetParent(sysRoot, false);
        var memArchive = UdonSharpUndo.AddComponent<CenturyMemoryArchive>(memGo);
        memArchive.audioSettings = audio; memArchive.personalMenu = menu; memArchive.finaleBurstParticles = psFinale;
        memArchive.memoryUnlockClip = LoadClip("sfx_memory_unlock"); memArchive.centuryFinaleClip = LoadClip("sfx_century_finale");

        var trainCtrlGo = new GameObject("StationTrainController"); trainCtrlGo.transform.SetParent(sysRoot, false);
        var trainCtrl = UdonSharpUndo.AddComponent<StationTrainController>(trainCtrlGo);
        trainCtrl.eraController = era; trainCtrl.audioSettings = audio; trainCtrl.memoryArchive = memArchive;
        trainCtrl.trainRoot = trainRoot; trainCtrl.doorsLeft = doorsL; trainCtrl.doorsRight = doorsR;
        trainCtrl.wheelAudioSource = wheelSrc; trainCtrl.doorAudioSource = doorSrc; trainCtrl.paSpeakerSource = paSrc;
        trainCtrl.paArrivalChimeClip = LoadClip("pa_arrival_chime");
        trainCtrl.paKoenjiStopClip = LoadClip("pa_koenji_stop");
        trainCtrl.paDepartureWarnClip = LoadClip("pa_departure_warn");
        trainCtrl.koenjiMelodyClip = LoadClip("koenji_melody");
        trainCtrl.brakeDoorsClip = LoadClip("train_brake_doors");
        trainCtrl.doorCloseClip = LoadClip("train_door_close");
        trainCtrl.trainHornClip = LoadClip("train_horn");

        cin.isCinematicImplemented = true;
        cin.eraController = era; cin.localSettings = settings; cin.audioSettings = audio;
        cin.envController = envCtrl; cin.mainDirectionalLight = era.mainDirectionalLight;
        cin.eclipseSparks = psEclipse; cin.eclipseScoreClip = LoadClip("eclipse_score");
        EditorUtility.SetDirty(cin);

        era.envController = envCtrl; era.skybox2026 = skyMat; era.skybox2126 = skyMat;
        era.fastTransitionDuration = TokyoEraController.FULL_CINEMATIC_DURATION;
        era.eraSwapOffsetSeconds = TokyoEraController.ERA_SWAP_OFFSET;
        era.cooldownSeconds = 18.0f;
        EditorUtility.SetDirty(era);

        StationInteractableItem flashlightItem = null, icCardItem = null;
        foreach (var it in Object.FindObjectsOfType<StationInteractableItem>(true))
        {
            it.memoryArchive = memArchive;
            if (it.itemKind == StationInteractableItem.KIND_FLASHLIGHT) flashlightItem = it;
            if (it.itemKind == StationInteractableItem.KIND_IC_CARD) icCardItem = it;
            EditorUtility.SetDirty(it);
        }
        foreach (var cr in Object.FindObjectsOfType<StationCardReaderFacility>(true)) { cr.memoryArchive = memArchive; EditorUtility.SetDirty(cr); }
        foreach (var rb in Object.FindObjectsOfType<StationRecycleBin>(true)) { rb.memoryArchive = memArchive; EditorUtility.SetDirty(rb); }
        foreach (var bv in Object.FindObjectsOfType<BrokenVendingInteractable>(true)) { bv.memoryArchive = memArchive; bv.flashlightItem = flashlightItem; bv.loc = loc; EditorUtility.SetDirty(bv); }
        foreach (var seat in Object.FindObjectsOfType<StationSeatController>(true)) { seat.trainController = trainCtrl; EditorUtility.SetDirty(seat); }

        var timeCapsule = BuildStoryProps(era.era2026Root.transform, era.era2126Root.transform, memArchive, audio, loc, envCtrl, icCardItem);
        memArchive.timeCapsuleProp = timeCapsule;
        EditorUtility.SetDirty(memArchive);

        menu.envController = envCtrl; menu.trainController = trainCtrl; menu.memoryArchive = memArchive;
        menu.cameraShutterClip = LoadClip("sfx_camera_shutter");
        var menuUdon = UdonSharpEditorUtility.GetBackingUdonBehaviour(menu);
        var font = menu.envTitleText ? menu.envTitleText.font : Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (menu.pageRoots != null && menu.pageRoots.Length > 1 && menu.pageRoots[1] != null)
        {
            var envPage = menu.pageRoots[1].transform;
            menu.envWeatherBtnText = AddMenuButton(envPage, "Btn_CycleWeather", new Vector2(0, -108), new Vector2(560, 50), new Color(0.06f, 0.42f, 0.36f, 1f), menuUdon, "OnBtnCycleWeather", font);
            menu.envCallTrainBtnText = AddMenuButton(envPage, "Btn_CallNextTrain", new Vector2(-145, -170), new Vector2(272, 48), new Color(0.14f, 0.35f, 0.56f, 1f), menuUdon, "OnBtnCallNextTrain", font);
            menu.envMelodyBtnText = AddMenuButton(envPage, "Btn_PlayMelody", new Vector2(145, -170), new Vector2(272, 48), new Color(0.82f, 0.35f, 0.14f, 1f), menuUdon, "OnBtnPlayMelody", font);
        }
        if (menu.pageRoots != null && menu.pageRoots.Length > 5 && menu.pageRoots[5] != null)
        {
            var photoPage = menu.pageRoots[5].transform;
            menu.photoCountdownBtnText = AddMenuButton(photoPage, "Btn_GroupPhotoCountdown", new Vector2(0, -215), new Vector2(560, 48), new Color(0.84f, 0.42f, 0.14f, 1f), menuUdon, "OnBtnGroupPhotoCountdown", font);
        }
        EditorUtility.SetDirty(menu);

        RenderSettings.skybox = skyMat;
        RenderSettings.sun = era.mainDirectionalLight;
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(sc);
        if (!EditorSceneManager.SaveScene(sc, ScenePath)) throw new Exception("Failed saving V3.6 Candidate.unity");
        Debug.Log($"ASTRA02 V3.6 UPGRADE OK hdrSky={(hdr26 && hdr126)} foliage={foliageMats.Count} train=E233-deep-interior+cab+pantograph props=5-craft sunbeams=10");
    }
}
