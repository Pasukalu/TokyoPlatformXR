using System;
using System.Collections.Generic;
using UnityEngine;

namespace Koenji
{
    /// UNITY-XR-V3.5：原版 CPU 端程序化场的逐行移植（同一 LCG 随机序列）。
    /// ripples.ts waveTexture、waterline.ts bankTexture/waterMargin、singularity.ts turbulence、
    /// patina.ts decayMap、surface.ts scuffMap、parts.ts random。
    public static class TokyoFields
    {
        static float Rnd(ref uint s) { s = unchecked(s * 1664525u + 1013904223u); return s / 4294967296f; }
        static int Round(float v) => Mathf.FloorToInt(v + .5f);
        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }

        // ---------- ripples.ts ----------
        public static Texture2D Waves(int n = 384)
        {
            uint seed = 51512;
            var dx = new float[n * n]; var dz = new float[n * n]; var light = new float[n * n];
            var data = new Color32[n * n];
            for (int i = 0; i < 26; i++)
            {
                float a = Rnd(ref seed) * 6.283f, frequency = 2f + Mathf.Pow(Rnd(ref seed), 1.55f) * 21f;
                float kx = Round(Mathf.Cos(a) * frequency), ky = Round(Mathf.Sin(a) * frequency);
                float phi = Rnd(ref seed) * 6.283f, weight = .33f / (1f + frequency * .025f);
                for (int z = 0; z < n; z++)
                    for (int x = 0; x < n; x++)
                    {
                        float w = weight * Mathf.Sin((kx * x + ky * z) * 2f * Mathf.PI / n + phi);
                        dx[z * n + x] += w * kx / frequency; dz[z * n + x] += w * ky / frequency;
                    }
            }
            int Ix(int x, int y) => ((x + n) % n) + ((y + n) % n) * n;
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int i = z * n + x;
                    float u = x - dx[i] * 6.4f, v = z - dz[i] * 6.4f;
                    int a = Mathf.FloorToInt(u), b = Mathf.FloorToInt(v); float s = u - a, t = v - b;
                    light[Ix(a, b)] += (1 - s) * (1 - t); light[Ix(a + 1, b)] += s * (1 - t);
                    light[Ix(a, b + 1)] += (1 - s) * t; light[Ix(a + 1, b + 1)] += s * t;
                    data[i] = new Color32((byte)Mathf.Clamp(Round(128 + dx[i] * 66), 0, 255),
                                          (byte)Mathf.Clamp(Round(128 + dz[i] * 66), 0, 255), 0, 255);
                }
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int i = z * n + x;
                    float sum = light[i] * 4 + light[Ix(x - 1, z)] + light[Ix(x + 1, z)] + light[Ix(x, z + 1)] + light[Ix(x, z - 1)];
                    var c = data[i]; c.b = (byte)Mathf.Clamp(Round(Mathf.Min(255f, sum * 5.6f)), 0, 255); data[i] = c;
                }
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { name = "TP_Waves", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
            tex.SetPixels32(data); tex.Apply(true, false);
            return tex;
        }

        // ---------- waterline.ts ----------
        static readonly Dictionary<int, List<float[]>> pockets = new Dictionary<int, List<float[]>>();
        static readonly List<float[]> empty = new List<float[]>();
        static void Pocket(float x, float z, float r, float along, float lean)
        {
            float k = r / along;
            for (int j = Mathf.FloorToInt(z - along - .7f / k); j <= z + along + .7f / k; j++)
            {
                if (!pockets.TryGetValue(j, out var list)) pockets[j] = list = new List<float[]>();
                list.Add(new[] { x, z, r, k, lean });
            }
        }
        static void BuildPockets()
        {
            if (pockets.Count > 0) return;
            foreach (var side in new[] { -1f, 1f })
                for (int i = -8; i <= 8; i++)
                {
                    float phase = i * 4.41f + side * 2.5f;
                    float z = i * 6.32f + Mathf.Sin(phase) * .87f + (side < 0 ? 1.14f : 0f);
                    float x = side * (2.13f + .54f * Mathf.Sin(phase * 1.62f));
                    if (i == 1 || i == 0) continue;
                    float r = .75f + .26f * Mathf.Cos(phase * 1.41f);
                    Pocket(x, z, r, 1.63f + .48f * Mathf.Sin(phase), .2f * Mathf.Cos(phase));
                    Pocket(x - .67f * side, z + .82f, .34f, .83f, -.31f);
                    Pocket(x + .44f * side, z - 2.41f, .34f, .44f, .17f);
                }
            Pocket(2.08f, 5.24f, 1.06f, 2.14f, -.14f); Pocket(1.29f, 6.31f, .47f, .55f, .11f);
            Pocket(2.53f, 9.17f, .61f, .68f, 0f); Pocket(1.78f, .1f, .72f, 1.17f, .23f);
            Pocket(2.64f, -.43f, .33f, .58f, .09f); Pocket(-2.17f, 6.44f, 1.02f, 1.72f, .32f);
            Pocket(-2.76f, 8.34f, .57f, .47f, .02f); Pocket(-1.45f, 3.55f, .38f, .51f, 0f);
            Pocket(-2.53f, .15f, .91f, 1.92f, -.25f);
        }
        public static float WaterMargin(float x, float z)
        {
            BuildPockets();
            float shore = -.66f;
            if (!pockets.TryGetValue(Mathf.FloorToInt(z), out var list)) list = empty;
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                float dx = x - p[0] - (z - p[1]) * p[4], dz = (z - p[1]) * p[3];
                shore = Mathf.Max(shore, p[2] - Mathf.Sqrt(dx * dx + dz * dz));
            }
            if (Mathf.Abs(shore) < .56f)
                shore += .123f * Mathf.Sin(z * 4.34f + x * 3.2f) + .081f * Mathf.Cos(x * 11.53f - z * 6.48f) +
                         .046f * Mathf.Sin(z * 13.7f + Mathf.Sin(x * 17.9f) * 2.6f) + .033f * Mathf.Cos(x * 29.4f + z * 24.6f);
            return Mathf.Min(shore, 3.98f - Mathf.Abs(x), 53.57f - Mathf.Abs(z), Mathf.Max(Mathf.Abs(x) - 1.19f, z + 11.81f, -19.93f - z));
        }
        public static Texture2D Bank(int width = 384, int length = 4096)
        {
            var data = new Color32[width * length];
            for (int j = 0; j < length; j++)
            {
                float z = ((j + .5f) / length - .5f) * 108f;
                for (int i = 0; i < width; i++)
                {
                    float x = ((i + .5f) / width - .5f) * 8.5f;
                    data[i + width * j] = new Color32((byte)Mathf.Clamp(Round(127.5f + WaterMargin(x, z) * 205f), 0, 255), 0, 0, 255);
                }
            }
            var tex = new Texture2D(width, length, TextureFormat.R8, false, true) { name = "TP_Bank", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(data); tex.Apply(false, false);
            return tex;
        }

        // ---------- singularity.ts ----------
        public static Texture2D Turbulence(int n = 256)
        {
            uint seed = 4413;
            var data = new Color32[n * n];
            for (int i = 0; i < data.Length; i++)
                data[i] = new Color32((byte)Mathf.FloorToInt(Rnd(ref seed) * 256f), (byte)Mathf.FloorToInt(Rnd(ref seed) * 256f),
                                      (byte)Mathf.FloorToInt(Rnd(ref seed) * 256f), (byte)Mathf.FloorToInt(Rnd(ref seed) * 256f));
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { name = "TP_Eddies", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
            tex.SetPixels32(data); tex.Apply(true, false);
            return tex;
        }

        // ---------- patina.ts decayMap ----------
        static void Stroke(float[] alpha, int n, float x, float y, float px, float py, float width)
        {
            float half = width * .5f;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(x, px) - half - 1)), x1 = Mathf.Min(n - 1, Mathf.CeilToInt(Mathf.Max(x, px) + half + 1));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(y, py) - half - 1)), y1 = Mathf.Min(n - 1, Mathf.CeilToInt(Mathf.Max(y, py) + half + 1));
            float dx = px - x, dy = py - y, len2 = Mathf.Max(1e-6f, dx * dx + dy * dy);
            for (int j = y0; j <= y1; j++)
                for (int i = x0; i <= x1; i++)
                {
                    float t = ((i + .5f - x) * dx + (j + .5f - y) * dy) / len2;
                    if (t < 0 || t > 1) continue;
                    float cx = x + dx * t - (i + .5f), cy = y + dy * t - (j + .5f);
                    float cover = Mathf.Clamp01(half - Mathf.Sqrt(cx * cx + cy * cy) + .5f);
                    if (cover <= 0) continue;
                    int k = j * n + i;
                    alpha[k] = cover + alpha[k] * (1 - cover);
                }
        }
        static void Fracture(float[] alpha, int n, ref uint seed, float x, float y, float a, int d, float w)
        {
            for (int i = 0; i < d; i++)
            {
                a += (Rnd(ref seed) - .5f) * 1.18f;
                float len = 3f + 15f * Rnd(ref seed);
                float px = x + Mathf.Cos(a) * len, py = y + Mathf.Sin(a) * len;
                Stroke(alpha, n, x, y, px, py, w * (1f - (float)i / d) + .36f);
                if (w > 1.12f && Rnd(ref seed) < .17f)
                {
                    float branch = Rnd(ref seed) < .5f ? -1f : 1f;
                    Fracture(alpha, n, ref seed, px, py, a + branch, Mathf.CeilToInt(12 + Rnd(ref seed) * 8), w * .52f);
                }
                x = px; y = py;
            }
        }
        public static Texture2D Erosion(int n = 1024)
        {
            uint seed = 101027;
            var alpha = new float[n * n];
            for (int i = 0; i < 22; i++)
                Fracture(alpha, n, ref seed, Rnd(ref seed) * n, Rnd(ref seed) * n, Rnd(ref seed) * 6.28f,
                    Mathf.CeilToInt(17 + Rnd(ref seed) * 33), .97f + 3f * Rnd(ref seed));
            var sum = new float[n * n];
            for (int j = 0; j < 8; j++)
            {
                int k = 4 << j, step = n / k;
                var field = new float[k * k];
                for (int i = 0; i < field.Length; i++) field[i] = Rnd(ref seed) - .5f;
                float weight = 158f * Mathf.Pow(.694f, j);
                for (int y = 0; y < n; y++)
                {
                    int y0 = y / step, y1 = (y0 + 1) % k; float v = Smooth((float)y / step - y0);
                    for (int x = 0; x < n; x++)
                    {
                        int x0 = x / step, x1 = (x0 + 1) % k; float u = Smooth((float)x / step - x0);
                        sum[y * n + x] += weight * Mathf.Lerp(Mathf.Lerp(field[y0 * k + x0], field[y0 * k + x1], u),
                                                              Mathf.Lerp(field[y1 * k + x0], field[y1 * k + x1], u), v);
                    }
                }
            }
            var data = new Color32[n * n];
            for (int i = 0; i < data.Length; i++)
                data[i] = new Color32((byte)Mathf.Clamp(Round(128 + sum[i]), 0, 255), (byte)Mathf.Clamp(Round(alpha[i] * 255f), 0, 255),
                                      (byte)Mathf.FloorToInt(Rnd(ref seed) * 256f), 255);
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { name = "TP_Erosion", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
            tex.SetPixels32(data); tex.Apply(true, false);
            return tex;
        }

        // ---------- surface.ts scuffMap ----------
        struct Canvas
        {
            public int n; public float[] r, g, b;
            public Canvas(int size) { n = size; r = new float[size * size]; g = new float[size * size]; b = new float[size * size]; }
            public void Fill(float cr, float cg, float cb, float a, int x0, int y0, int x1, int y1)
            {
                x0 = Mathf.Max(0, x0); y0 = Mathf.Max(0, y0); x1 = Mathf.Min(n, x1); y1 = Mathf.Min(n, y1);
                for (int y = y0; y < y1; y++)
                    for (int x = x0; x < x1; x++)
                    {
                        int k = y * n + x;
                        r[k] = r[k] * (1 - a) + cr * a; g[k] = g[k] * (1 - a) + cg * a; b[k] = b[k] * (1 - a) + cb * a;
                    }
            }
            public void Disc(float cx, float cy, float radius, float cr, float cg, float cb, float a)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - radius - 1)), x1 = Mathf.Min(n - 1, Mathf.CeilToInt(cx + radius + 1));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - radius - 1)), y1 = Mathf.Min(n - 1, Mathf.CeilToInt(cy + radius + 1));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float d = Mathf.Sqrt((x + .5f - cx) * (x + .5f - cx) + (y + .5f - cy) * (y + .5f - cy));
                        float cover = Mathf.Clamp01(radius - d + .5f) * a;
                        if (cover <= 0) continue;
                        int k = y * n + x;
                        r[k] = r[k] * (1 - cover) + cr * cover; g[k] = g[k] * (1 - cover) + cg * cover; b[k] = b[k] * (1 - cover) + cb * cover;
                    }
            }
            public void RotRect(float tx, float ty, float rot, float x0, float y0, float w, float h, float cr, float cg, float cb, float a)
            {
                float c = Mathf.Cos(rot), s = Mathf.Sin(rot), rad = Mathf.Sqrt(w * w + h * h) * .5f + 2;
                int bx0 = Mathf.Max(0, Mathf.FloorToInt(tx - rad)), bx1 = Mathf.Min(n - 1, Mathf.CeilToInt(tx + rad));
                int by0 = Mathf.Max(0, Mathf.FloorToInt(ty - rad)), by1 = Mathf.Min(n - 1, Mathf.CeilToInt(ty + rad));
                for (int y = by0; y <= by1; y++)
                    for (int x = bx0; x <= bx1; x++)
                    {
                        float lx = x + .5f - tx, ly = y + .5f - ty;
                        float ux = lx * c + ly * s, uy = -lx * s + ly * c;
                        if (ux < x0 || ux > x0 + w || uy < y0 || uy > y0 + h) continue;
                        int k = y * n + x;
                        r[k] = r[k] * (1 - a) + cr * a; g[k] = g[k] * (1 - a) + cg * a; b[k] = b[k] * (1 - a) + cb * a;
                    }
            }
        }
        public static Texture2D Scuffs(int n = 1024)
        {
            uint seed = 912;
            float k = n / 2048f;
            var cv = new Canvas(n);
            for (int i = 0; i < cv.r.Length; i++) { cv.r[i] = cv.g[i] = cv.b[i] = 1f; }
            for (int i = 0; i < 760; i++)
            {
                float x = Rnd(ref seed) * n, y = Rnd(ref seed) * n, angle = Rnd(ref seed) * 6.28f, radius = (Rnd(ref seed) * 350f + 18f) * k;
                float span = Rnd(ref seed) * .47f, alpha = .04f + Rnd(ref seed) * .17f, width = (.4f + Rnd(ref seed) * 3f) * k;
                int stepsCount = Mathf.Max(2, Mathf.CeilToInt(radius * span / Mathf.Max(.5f, width * .5f)));
                for (int s = 0; s <= stepsCount; s++)
                {
                    float a = angle + span * s / stepsCount;
                    cv.Disc(x + Mathf.Cos(a) * radius, y + Mathf.Sin(a) * radius, width * .5f, 20f / 255f, 15f / 255f, 5f / 255f, alpha);
                }
            }
            for (int i = 0; i < 100; i++)
            {
                float tx = Rnd(ref seed) * n, ty = Rnd(ref seed) * n, rot = Rnd(ref seed) * .8f - .4f, alpha = .015f + Rnd(ref seed) * .05f;
                for (int j = 0; j < 11; j++)
                {
                    float w = (j > 6 ? 13f : 17f) * (.8f + Rnd(ref seed) * .2f) * k, h = Rnd(ref seed) * 3f * k;
                    cv.RotRect(tx, ty, rot, -7f * k, j * 4f * k, w, h, 40f / 255f, 25f / 255f, 10f / 255f, alpha);
                }
            }
            for (int i = 0; i < 3700; i++)
            {
                float alpha = Rnd(ref seed) * .6f, x = Rnd(ref seed) * n, y = Rnd(ref seed) * n;
                float w = (.5f + Mathf.Pow(Rnd(ref seed), 4f) * 4f) * k, h = (.8f + Mathf.Pow(Rnd(ref seed), 3f) * 4f) * k;
                cv.Fill(20f / 255f, 15f / 255f, 0f, alpha, Mathf.FloorToInt(x), Mathf.FloorToInt(y), Mathf.CeilToInt(x + w), Mathf.CeilToInt(y + h));
            }
            var data = new Color32[n * n];
            for (int i = 0; i < data.Length; i++)
                data[i] = new Color32((byte)Mathf.Clamp(Round(cv.r[i] * 255f), 0, 255), (byte)Mathf.Clamp(Round(cv.g[i] * 255f), 0, 255),
                                      (byte)Mathf.Clamp(Round(cv.b[i] * 255f), 0, 255), 255);
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { name = "TP_Scuffs", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
            tex.SetPixels32(data); tex.Apply(true, false);
            return tex;
        }
    }
}
