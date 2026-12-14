using UnityEngine;

namespace Koenji
{
    /// <summary>
    /// 轻量级立体安全粒子系统：
    /// - 2026 黄昏微尘（暖金色飘尘）
    /// - 2126 飘落叶片与微光萤火
    /// - 雨天细雨斜丝（随玩家水平跟随，低粒子数高观感）
    /// - 14.65s 电影式日食转场零重力上浮星尘 + 百年记忆全收集金色礼赞
    /// </summary>
    public sealed class StationParticles : MonoBehaviour
    {
        ParticleSystem dust2026, leaves2126, rainStreaks, eclipseSparks, finaleBurst;
        Material softMat, rainMat;
        Texture2D dotTex, streakTex;

        public void Initialize()
        {
            dotTex = MakeDotTexture(32);
            streakTex = MakeStreakTexture(16, 64);

            Shader pShader = Shader.Find("Particles/Standard Unlit");
            if (!pShader) pShader = Shader.Find("Mobile/Particles/Alpha Blended");
            if (!pShader) pShader = Shader.Find("Sprites/Default");

            softMat = new Material(pShader) { mainTexture = dotTex };
            SetupAlphaMat(softMat);

            rainMat = new Material(pShader) { mainTexture = streakTex };
            SetupAlphaMat(rainMat);

            dust2026 = CreateSystem("Dust2026", softMat, 90, 8f, 0.032f, 0.065f,
                new Color(1.0f, 0.86f, 0.64f, 0.34f), new Vector3(6.2f, 2.8f, 24f), new Vector3(0, 1.8f, 0),
                0.08f, -0.015f, 11f, false);

            leaves2126 = CreateSystem("Leaves2126", softMat, 85, 9f, 0.045f, 0.095f,
                new Color(0.56f, 0.72f, 0.34f, 0.78f), new Vector3(6.8f, 2.6f, 26f), new Vector3(0, 3.2f, 0),
                0.28f, 0.16f, 9f, false);

            rainStreaks = CreateSystem("RainStreaks", rainMat, 260, 0.85f, 0.025f, 0.055f,
                new Color(0.76f, 0.86f, 0.94f, 0.42f), new Vector3(13f, 0.4f, 22f), new Vector3(0, 5.4f, 0),
                0.1f, 0f, 190f, true);

            eclipseSparks = CreateSystem("EclipseSparks", softMat, 140, 4.2f, 0.035f, 0.085f,
                new Color(0.58f, 0.86f, 1.0f, 0.72f), new Vector3(7.4f, 1.6f, 22f), new Vector3(0, 0.6f, 0),
                0.55f, -0.22f, 0f, false);

            finaleBurst = CreateSystem("FinaleBurst", softMat, 90, 3.6f, 0.04f, 0.09f,
                new Color(1.0f, 0.88f, 0.48f, 0.88f), new Vector3(2.2f, 1.2f, 2.2f), Vector3.zero,
                0.7f, -0.15f, 0f, false);
        }

        static void SetupAlphaMat(Material m)
        {
            if (m.HasProperty("_Mode")) m.SetFloat("_Mode", 2f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_ALPHABLEND_ON");
            m.renderQueue = 3100;
        }

        ParticleSystem CreateSystem(string name, Material mat, int maxP, float life, float minSz, float maxSz,
            Color col, Vector3 box, Vector3 localPos, float speed, float grav, float rate, bool isRain)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.maxParticles = maxP;
            main.startLifetime = life;
            main.startSize = new ParticleSystem.MinMaxCurve(minSz, maxSz);
            main.startSpeed = isRain ? 9.5f : speed;
            main.startColor = col;
            main.gravityModifier = grav;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;

            var em = ps.emission;
            em.rateOverTime = rate;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = box;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            if (isRain)
            {
                vel.x = -0.8f;
                vel.y = -11.5f;
                vel.z = -0.4f;
            }
            else if (name == "EclipseSparks")
            {
                vel.x = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);
                vel.y = new ParticleSystem.MinMaxCurve(0.42f, 1.25f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);
            }
            else if (name == "Leaves2126")
            {
                vel.x = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
                vel.y = new ParticleSystem.MinMaxCurve(-0.45f, -0.15f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
            }
            else
            {
                vel.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
                vel.y = new ParticleSystem.MinMaxCurve(-0.03f, 0.06f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
            }

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.78f), new GradientAlphaKey(0f, 1f) }
            );
            colLife.color = g;

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (isRain)
            {
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.lengthScale = 6.5f;
                r.velocityScale = 0.04f;
            }
            return ps;
        }

        public void Tick(Vector3 playerPos, bool future, int weather, float eclipseNight, float eclipseDisk)
        {
            float z = Mathf.Clamp(playerPos.z, -38f, 38f);
            if (dust2026)
            {
                dust2026.transform.position = new Vector3(0f, 1.9f, z);
                bool showDust = !future && weather != 1 && eclipseNight < 0.35f;
                TogglePlay(dust2026, showDust);
            }
            if (leaves2126)
            {
                leaves2126.transform.position = new Vector3(0f, 3.1f, z);
                bool showLeaves = future && eclipseNight < 0.35f;
                var main = leaves2126.main;
                // In Twilight/Night (weather==3), shift 2126 particles into warm glowing fireflies!
                main.startColor = weather == 3
                    ? new Color(1.0f, 0.90f, 0.42f, 0.85f)
                    : new Color(0.56f, 0.72f, 0.34f, 0.78f);
                TogglePlay(leaves2126, showLeaves);
            }
            if (rainStreaks)
            {
                rainStreaks.transform.position = new Vector3(playerPos.x, 5.4f, z);
                TogglePlay(rainStreaks, weather == 1 && eclipseNight < 0.65f);
            }
            if (eclipseSparks)
            {
                eclipseSparks.transform.position = new Vector3(playerPos.x, 0.45f, z);
                var em = eclipseSparks.emission;
                em.rateOverTime = eclipseNight > 0.12f ? (22f + 48f * eclipseDisk) : 0f;
                TogglePlay(eclipseSparks, eclipseNight > 0.12f);
            }
        }

        public void TriggerTransitBurst(Vector3 center)
        {
            if (!eclipseSparks) return;
            eclipseSparks.transform.position = center + Vector3.up * 1.1f;
            eclipseSparks.Emit(42);
        }

        public void TriggerFinaleBurst(Vector3 center)
        {
            if (!finaleBurst) return;
            finaleBurst.transform.position = center + Vector3.up * 1.15f;
            finaleBurst.Emit(65);
        }

        static void TogglePlay(ParticleSystem ps, bool active)
        {
            if (active) { if (!ps.isPlaying) ps.Play(); }
            else { if (ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting); }
        }

        static Texture2D MakeDotTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                float a = Mathf.Clamp01(1f - d);
                a = a * a;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return tex;
        }

        static Texture2D MakeStreakTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float vy = Mathf.Sin(Mathf.PI * (y / (float)(h - 1)));
                for (int x = 0; x < w; x++)
                {
                    float vx = 1f - Mathf.Abs((x / (float)(w - 1)) * 2f - 1f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, vx * vx * vy));
                }
            }
            tex.Apply();
            return tex;
        }

        void OnDestroy()
        {
            if (softMat) Destroy(softMat);
            if (rainMat) Destroy(rainMat);
            if (dotTex) Destroy(dotTex);
            if (streakTex) Destroy(streakTex);
        }
    }
}
