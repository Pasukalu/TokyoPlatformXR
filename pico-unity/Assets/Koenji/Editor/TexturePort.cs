using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Koenji.Editor
{
    // UNITY-XR-V3.5：把原版 KTX2 纹理（BC6H 天空全景 / BC7 表面细节）转写为 Unity 可导入的 .hdr / .png。
    // 原版：src/ktx.ts（BC6H_UFLOAT / BC7_SRGB + Zstd）、src/daylight.ts skyGLSL、src/patina.ts ageMaps。
    public static class TexturePort
    {
        const string Source = @"E:\XR-Dev\v35\";
        const string Sky = "Assets/Koenji/Sky/", Port = "Assets/Koenji/Port/";
        static readonly string[] Surfaces = { "asphalt_02", "rusty_metal_04", "concrete_moss", "forest_floor" };

        [MenuItem("高円寺/V35 转换原版纹理")]
        public static void Convert()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Koenji/Sky")) AssetDatabase.CreateFolder("Assets/Koenji", "Sky");
            if (!AssetDatabase.IsValidFolder("Assets/Koenji/Port")) AssetDatabase.CreateFolder("Assets/Koenji", "Port");
            foreach (var name in new[] { "sunrise", "summer" }) Sky_(name);
            foreach (var name in Surfaces) Surface(name);
            AssetDatabase.SaveAssets();
        }

        static Color[] Read(string name, out int w, out int h)
        {
            var meta = JsonUtility.FromJson<Meta>(File.ReadAllText(Source + name + ".json"));
            w = meta.width; h = meta.height;
            var raw = File.ReadAllBytes(Source + name + "." + meta.format);
            if (raw.Length != 16 * ((w + 3) / 4) * ((h + 3) / 4)) throw new Exception("压缩块数不符 " + name);
            var fmt = meta.format == "bc6h" ? TextureFormat.BC6H : TextureFormat.BC7;
            var src = new Texture2D(w, h, fmt, false, true);
            src.LoadRawTextureData(raw); src.Apply(false, false);
            var px = src.GetPixels();
            if (px.Length != w * h) throw new Exception("读回失败 " + name + " / " + src.format);
            UnityEngine.Object.DestroyImmediate(src);
            return px;
        }
        [Serializable] class Meta { public string name, format; public int width, height, levels; }

        static void Sky_(string name)
        {
            string hdr = Sky + name + ".hdr";
            if (!File.Exists(hdr))
            {
                var px = Read(name, out int w, out int h);
                double top = 0, bottom = 0, mid = 0; float max = 0; int nTop = 0, nBottom = 0, nMid = 0;
                for (int y = 0; y < h; y++)
                {
                    bool isTop = y >= h * 3 / 4, isBottom = y < h / 4, isMid = y > h * 45 / 100 && y < h * 55 / 100;
                    for (int x = 0; x < w; x++)
                    {
                        var c = px[y * w + x];
                        float l = .2126f * c.r + .7152f * c.g + .0722f * c.b;
                        if (l > max) max = l;
                        if (isTop) { top += l; nTop++; } else if (isBottom) { bottom += l; nBottom++; }
                        if (isMid && (x & 15) == 0) { mid += l; nMid++; }
                    }
                }
                Debug.Log($"KOENJI SKY {name} {w}x{h} max={max:F3} topQuarter={top / nTop:F4} bottomQuarter={bottom / nBottom:F4} mid={mid / nMid:F4}");
                WriteRadiance(hdr, px, w, h);
            }
            AssetDatabase.ImportAsset(hdr, ImportAssetOptions.ForceSynchronousImport);
            var ti = (TextureImporter)AssetImporter.GetAtPath(hdr);
            ti.sRGBTexture = false; ti.mipmapEnabled = false;
            ti.wrapModeU = TextureWrapMode.Repeat; ti.wrapModeV = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = 2048;
            var android = ti.GetPlatformTextureSettings("Android");
            android.overridden = true; android.maxTextureSize = 2048; android.format = TextureImporterFormat.RGBAHalf;
            ti.SetPlatformTextureSettings(android);
            ti.SaveAndReimport();
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(hdr);
            Debug.Log($"KOENJI SKY OK {name} {tex.width}x{tex.height} {tex.format}");
        }

        static void Surface(string name)
        {
            string png = Port + "tex_" + name + ".png";
            if (!File.Exists(png))
            {
                var px = Read(name, out int w, out int h);
                var dst = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
                dst.SetPixels(px); dst.Apply();
                File.WriteAllBytes(png, ImageConversion.EncodeToPNG(dst));
                UnityEngine.Object.DestroyImmediate(dst);
            }
            AssetDatabase.ImportAsset(png, ImportAssetOptions.ForceSynchronousImport);
            var ti = (TextureImporter)AssetImporter.GetAtPath(png);
            ti.sRGBTexture = true; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Repeat;
            ti.filterMode = FilterMode.Trilinear;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.maxTextureSize = 2048;
            var android = ti.GetPlatformTextureSettings("Android");
            android.overridden = true; android.maxTextureSize = 1024; android.format = TextureImporterFormat.ASTC_6x6;
            ti.SetPlatformTextureSettings(android);
            ti.SaveAndReimport();
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(png);
            Debug.Log($"KOENJI PORT OK {name} {tex.width}x{tex.height} {tex.format}");
        }

        // Radiance RGBE（未压缩扫描线）。Unity 6 已移除 EncodeToHDR，这里按格式规范直接写出。
        static void WriteRadiance(string path, Color[] px, int w, int h)
        {
            using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
            var head = System.Text.Encoding.ASCII.GetBytes($"#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n-Y {h} +X {w}\n");
            fs.Write(head, 0, head.Length);
            var row = new byte[w * 4];
            for (int y = h - 1; y >= 0; y--)       // 文件首行 = 图像顶部
            {
                for (int x = 0; x < w; x++)
                {
                    var c = px[y * w + x];
                    float v = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                    if (!(v > 1e-30f)) { row[x * 4] = row[x * 4 + 1] = row[x * 4 + 2] = row[x * 4 + 3] = 0; continue; }
                    int e = Mathf.CeilToInt(Mathf.Log(v, 2));
                    float s = Mathf.Pow(2, e) / 256f;
                    row[x * 4] = (byte)Mathf.Clamp(Mathf.RoundToInt(c.r / s), 0, 255);
                    row[x * 4 + 1] = (byte)Mathf.Clamp(Mathf.RoundToInt(c.g / s), 0, 255);
                    row[x * 4 + 2] = (byte)Mathf.Clamp(Mathf.RoundToInt(c.b / s), 0, 255);
                    row[x * 4 + 3] = (byte)Mathf.Clamp(e + 128, 0, 255);
                }
                fs.Write(row, 0, row.Length);
            }
        }
    }
}
