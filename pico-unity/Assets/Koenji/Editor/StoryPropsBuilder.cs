using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace Koenji.Editor
{
    /// <summary>
    /// V3.6 精品手工质感环境叙事道具、接触阴影与体积光束构建器（彻底消除廉价原始几何体与塑料感）：
    /// - 2026: 真正折纸多面体朱红金箔纸鹤、桧木纹理+JR珐琅牌+可印红章的「高円寺駅スタンプ台」、
    ///         八棱骨J形木柄雨伞、站台东檐黄昏体积光柱与底部接触阴影贴花
    /// - 2126: 车削中空江户玻璃风铃(含短冊俳句)、拉丝锈蚀苔藓百年时间胶囊(含金票与铜铭牌)、
    ///         2126 雨棚缺口正午体积光柱与底部接触阴影贴花
    /// </summary>
    public static class StoryPropsBuilder
    {
        const string TexDir = "Assets/Koenji/Textures/Craft/";
        const string MeshDir = "Assets/Koenji/Sections/";

        static Texture2D LoadTex(string name, bool isNormal = false, bool alphaTrans = false)
        {
            string path = TexDir + name;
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

        static Material CraftMat(string name, Color col, float met = 0.08f, float smooth = 0.42f,
            string albedoTex = null, string normalTex = null, float bumpScale = 0.8f, Color? emission = null, bool transparent = false)
        {
            string path = "Assets/Koenji/Props_" + name + ".mat";
            var sh = Shader.Find(transparent ? "Sprites/Default" : "Standard");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(sh) { name = "Props_" + name }; AssetDatabase.CreateAsset(m, path); }
            else m.shader = sh;

            m.color = col;
            if (!transparent)
            {
                m.SetFloat("_Metallic", met);
                m.SetFloat("_Glossiness", smooth);
                if (!string.IsNullOrEmpty(albedoTex)) m.SetTexture("_MainTex", LoadTex(albedoTex));
                else m.SetTexture("_MainTex", null);

                if (!string.IsNullOrEmpty(normalTex))
                {
                    var nt = LoadTex(normalTex, true);
                    m.SetTexture("_BumpMap", nt);
                    m.SetFloat("_BumpScale", bumpScale);
                    m.EnableKeyword("_NORMALMAP");
                }
                else
                {
                    m.SetTexture("_BumpMap", null);
                    m.DisableKeyword("_NORMALMAP");
                }

                if (emission.HasValue)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", emission.Value);
                    if (!string.IsNullOrEmpty(albedoTex)) m.SetTexture("_EmissionMap", LoadTex(albedoTex));
                }
                else
                {
                    m.DisableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", Color.black);
                }
            }
            else if (!string.IsNullOrEmpty(albedoTex))
            {
                m.SetTexture("_MainTex", LoadTex(albedoTex, false, true));
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material GlassMat(string name, Color col, float smooth = 0.94f)
        {
            string path = "Assets/Koenji/Props_" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Standard");
            if (!m) { m = new Material(sh) { name = "Props_" + name }; AssetDatabase.CreateAsset(m, path); }
            else m.shader = sh;
            m.SetFloat("_Mode", 3f); // Transparent PBR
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

        static Mesh SaveMesh(string assetName, Mesh mesh)
        {
            string path = MeshDir + assetName + ".asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path)) AssetDatabase.DeleteAsset(path);
            mesh.name = assetName;
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        // Authentic folded-facet Japanese Origami Crane (折鶴) — zero boxy primitives!
        static Mesh BuildOrigamiCraneMesh()
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                uv.Add(new Vector2(a.x * 4f + 0.5f, a.z * 4f + 0.5f));
                uv.Add(new Vector2(b.x * 4f + 0.5f, b.z * 4f + 0.5f));
                uv.Add(new Vector2(c.x * 4f + 0.5f, c.z * 4f + 0.5f));
                // Double-sided folded paper
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
                t.Add(i); t.Add(i + 2); t.Add(i + 1);
            }

            Vector3 top  = new Vector3(0, 0.056f, 0.002f);
            Vector3 bot  = new Vector3(0, 0.002f, 0.002f);
            Vector3 fwd  = new Vector3(0, 0.028f, 0.056f);
            Vector3 bck  = new Vector3(0, 0.028f, -0.052f);
            Vector3 midL = new Vector3(-0.036f, 0.034f, 0.002f);
            Vector3 midR = new Vector3( 0.036f, 0.034f, 0.002f);

            // Diamond center body
            Tri(top, fwd, midL); Tri(top, midR, fwd);
            Tri(top, midL, bck); Tri(top, bck, midR);
            Tri(bot, midL, fwd); Tri(bot, fwd, midR);
            Tri(bot, bck, midL); Tri(bot, midR, bck);

            // Swept folded wings (arched mid-fold + lifted tips)
            Vector3 wMidL = new Vector3(-0.082f, 0.054f, 0.014f);
            Vector3 wTipL = new Vector3(-0.132f, 0.072f, -0.018f);
            Vector3 wMidR = new Vector3( 0.082f, 0.054f, 0.014f);
            Vector3 wTipR = new Vector3( 0.132f, 0.072f, -0.018f);
            Tri(midL, fwd, wMidL); Tri(midL, wMidL, bck);
            Tri(wMidL, fwd, wTipL); Tri(wMidL, wTipL, bck);
            Tri(midR, wMidR, fwd); Tri(midR, bck, wMidR);
            Tri(wMidR, wTipR, fwd); Tri(wMidR, bck, wTipR);

            // Tapered origami neck + folded head/beak
            Vector3 neckTip = new Vector3(0, 0.108f, 0.086f);
            Vector3 beakTip = new Vector3(0, 0.094f, 0.118f);
            Vector3 nL = new Vector3(-0.011f, 0.034f, 0.044f);
            Vector3 nR = new Vector3( 0.011f, 0.034f, 0.044f);
            Tri(fwd, nL, neckTip); Tri(fwd, neckTip, nR);
            Tri(neckTip, new Vector3(-0.008f, 0.098f, 0.080f), beakTip);
            Tri(neckTip, beakTip, new Vector3( 0.008f, 0.098f, 0.080f));

            // Sharp upturned origami tail
            Vector3 tailTip = new Vector3(0, 0.112f, -0.098f);
            Vector3 tL = new Vector3(-0.010f, 0.032f, -0.042f);
            Vector3 tR = new Vector3( 0.010f, 0.032f, -0.042f);
            Tri(bck, tailTip, tL); Tri(bck, tR, tailTip);

            var m = new Mesh();
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return SaveMesh("Craft_OrigamiCrane", m);
        }

        // Authentic open-bottom Edo-Fūrin glass dome (lathed bell profile)
        static Mesh BuildFurinBellMesh()
        {
            var m = new Mesh();
            FillFurinBell(m);
            return SaveMesh("Craft_FurinBell", m);
        }

        static void FillFurinBell(Mesh m)
        {
            const int segs = 20;
            // Profile (radius, y) from top hanging hole -> round bowl -> flared glass lip
            float[,] prof = {
                { 0.010f,  0.062f },
                { 0.036f,  0.054f },
                { 0.056f,  0.032f },
                { 0.062f,  0.004f },
                { 0.056f, -0.026f },
                { 0.044f, -0.048f },
                { 0.047f, -0.056f }
            };
            int rings = prof.GetLength(0);
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int r = 0; r < rings; r++)
            {
                float rad = prof[r, 0], y = prof[r, 1];
                for (int s = 0; s <= segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad));
                    uvs.Add(new Vector2(s / (float)segs, r / (float)(rings - 1)));
                }
            }
            int stride = segs + 1;
            for (int r = 0; r < rings - 1; r++)
            for (int s = 0; s < segs; s++)
            {
                int a = r * stride + s, b = a + 1, c = a + stride, d = c + 1;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(b); tris.Add(d); tris.Add(c);
            }
            // Back faces need their own vertices: opposite-winding duplicates sharing vertices
            // cancel in RecalculateNormals() and produce zero normals -> Standard normalize() NaN.
            // This keeps a real double-sided hollow glass bell with valid normals on both walls.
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
            if (zero > 0) throw new System.InvalidOperationException("Furin bell has " + zero + " zero/non-finite normals");
            Debug.Log($"V4.5 FURIN normals={ns.Length} zero=0 verts={verts.Count} tris={tris.Count / 3}");
        }

        // One-off/in-place repair for the serialized V3.6 Craft_FurinBell.asset (zero normals from shared-vertex
        // front/back faces). Uses the same geometry as BuildFurinBellMesh so future full builds stay valid.
        public static void RepairFurinAsset()
        {
            string path = MeshDir + "Craft_FurinBell.asset";
            var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!m) throw new System.InvalidOperationException("Missing " + path);
            FillFurinBell(m);
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssets();
            Debug.Log("V4.5 FURIN_REPAIRED " + path);
        }

        // Crossed volumetric light-beam card mesh (soft 3D depth from every VR viewing angle)
        static Mesh BuildSunbeamMesh()
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            // Two orthogonal vertical sheets along local Y (0 at canopy slit -> -1 at ground)
            for (int p = 0; p < 2; p++)
            {
                float ang = p * Mathf.PI * 0.5f;
                Vector3 right = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                Vector3 norm = new Vector3(-Mathf.Sin(ang), 0, Mathf.Cos(ang));
                int i = v.Count;
                v.Add(-right * 0.45f);                     n.Add(norm); uv.Add(new Vector2(0, 0));
                v.Add( right * 0.45f);                     n.Add(norm); uv.Add(new Vector2(1, 0));
                v.Add(-right * 0.85f + Vector3.down);      n.Add(norm); uv.Add(new Vector2(0, 1));
                v.Add( right * 0.85f + Vector3.down);      n.Add(norm); uv.Add(new Vector2(1, 1));
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
                t.Add(i + 1); t.Add(i + 3); t.Add(i + 2);
            }
            var m = new Mesh();
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return SaveMesh("Craft_SunbeamShaft", m);
        }

        static GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 rot, Vector3 scale, Material mat)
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

        static void AddContactShadow(Transform parent, Vector3 localPos, float sx, float sz, Material shadowMat)
        {
            var go = Part(parent, PrimitiveType.Quad, "ContactShadow", localPos + Vector3.up * 0.004f, new Vector3(90, 0, 0), new Vector3(sx, sz, 1f), shadowMat);
            go.GetComponent<Renderer>().receiveShadows = false;
        }

        static BoxCollider MakeInteractable(GameObject go, Vector3 center, Vector3 size)
        {
            go.layer = 8;
            var bc = go.AddComponent<BoxCollider>();
            bc.center = center;
            bc.size = size;
            bc.isTrigger = true;
            return bc;
        }

        public static void Install(Transform dayRoot, Transform ruinsRoot)
        {
            var old26 = dayRoot.Find("V3_StoryProps_2026");
            if (old26) Object.DestroyImmediate(old26.gameObject);
            var old126 = ruinsRoot.Find("V3_StoryProps_2126");
            if (old126) Object.DestroyImmediate(old126.gameObject);

            var g26 = new GameObject("V3_StoryProps_2026").transform;
            g26.SetParent(dayRoot, false);
            var g126 = new GameObject("V3_StoryProps_2126").transform;
            g126.SetParent(ruinsRoot, false);

            // Craft PBR materials backed by our generated Japanese textures
            var matWood        = CraftMat("HinokiWood", Color.white, 0.04f, 0.36f, "Craft_HinokiWood.png", "Craft_HinokiWood_Normal.png", 0.75f);
            var matWoodDark    = CraftMat("HinokiDark", new Color(0.68f, 0.56f, 0.46f), 0.06f, 0.42f, "Craft_HinokiWood.png", "Craft_HinokiWood_Normal.png", 0.65f);
            var matPlaque      = CraftMat("EkiPlaque", Color.white, 0.12f, 0.54f, "Craft_EkiStampPlaque.png");
            var matCardBlank   = CraftMat("StampBlank", Color.white, 0.0f, 0.16f, "Craft_StampCard_Blank.png");
            var matCardStamped = CraftMat("StampDone", Color.white, 0.0f, 0.18f, "Craft_StampCard_Stamped.png");
            var matWashiRed    = CraftMat("OrigamiWashi", Color.white, 0.04f, 0.24f, "Craft_WashiRed.png");
            var matTanzaku     = CraftMat("FurinTanzaku", Color.white, 0.0f, 0.20f, "Craft_TanzakuSlip.png");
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

            var craneMesh  = BuildOrigamiCraneMesh();
            var furinMesh  = BuildFurinBellMesh();
            var shaftMesh  = BuildSunbeamMesh();

            // 1. [2026] Folded-Facet Origami Crane on North Bench (金箔朱紅折鶴)
            Vector3 cranePos = new Vector3(-0.78f, 0.56f, 13.6f);
            foreach (var c in dayRoot.GetComponentsInChildren<Transform>(true))
            {
                if (c.name == "Seat_2026_North_West") { cranePos = c.position + new Vector3(0.32f, 0.43f, 0.15f); break; }
            }
            var crane = new GameObject("Prop_OrigamiCrane_2026");
            crane.transform.SetParent(g26, false);
            crane.transform.position = cranePos;
            crane.transform.localEulerAngles = new Vector3(0, 32, 0);
            MeshPart(crane.transform, craneMesh, "CraneFoldedMesh", Vector3.zero, Vector3.zero, Vector3.one * 1.15f, matWashiRed);
            MakeInteractable(crane, new Vector3(0, 0.06f, 0), new Vector3(0.32f, 0.24f, 0.32f));

            // 2. [2026] Handcrafted Japanese Hinoki Eki-Stamp Desk (高円寺駅 記念スタンプ台)
            var desk = new GameObject("StationStampDesk_2026");
            desk.transform.SetParent(g26, false);
            desk.transform.position = new Vector3(-0.36f, 0f, 16.5f);
            AddContactShadow(desk.transform, Vector3.zero, 0.95f, 0.78f, matContactSh);

            // Four tapered wooden legs with rubber glides + side stretchers + recessed pamphlet shelf
            foreach (float lx in new[] { -0.22f, 0.22f })
            foreach (float lz in new[] { -0.17f, 0.17f })
            {
                Part(desk.transform, PrimitiveType.Cube, "Leg", new Vector3(lx, 0.43f, lz), Vector3.zero, new Vector3(0.044f, 0.86f, 0.044f), matWoodDark);
                Part(desk.transform, PrimitiveType.Cube, "Foot", new Vector3(lx, 0.014f, lz), Vector3.zero, new Vector3(0.052f, 0.028f, 0.052f), matRubber);
            }
            // Side & back wooden panels (recessed carpenter joinery)
            Part(desk.transform, PrimitiveType.Cube, "PanelBack", new Vector3(0, 0.56f, -0.17f), Vector3.zero, new Vector3(0.42f, 0.58f, 0.022f), matWood);
            Part(desk.transform, PrimitiveType.Cube, "PanelL",    new Vector3(-0.22f, 0.56f, 0), Vector3.zero, new Vector3(0.022f, 0.58f, 0.34f), matWood);
            Part(desk.transform, PrimitiveType.Cube, "PanelR",    new Vector3( 0.22f, 0.56f, 0), Vector3.zero, new Vector3(0.022f, 0.58f, 0.34f), matWood);
            // Lower pamphlet shelf + stack of blank stamp cards
            Part(desk.transform, PrimitiveType.Cube, "LowerShelf", new Vector3(0, 0.28f, 0), Vector3.zero, new Vector3(0.44f, 0.028f, 0.34f), matWoodDark);
            Part(desk.transform, PrimitiveType.Cube, "PamphletStack", new Vector3(-0.06f, 0.312f, 0.02f), new Vector3(0, -4, 0), new Vector3(0.17f, 0.036f, 0.13f), matCardBlank);
            Part(desk.transform, PrimitiveType.Cube, "PamphletTray",  new Vector3( 0.12f, 0.310f, 0.01f), new Vector3(0, 8, 0), new Vector3(0.11f, 0.030f, 0.15f), matInkCase);

            // Beveled thick hinoki tabletop + brass front trim rail
            Part(desk.transform, PrimitiveType.Cube, "TableApron", new Vector3(0, 0.855f, 0), Vector3.zero, new Vector3(0.49f, 0.048f, 0.39f), matWoodDark);
            Part(desk.transform, PrimitiveType.Cube, "TableTop",   new Vector3(0, 0.896f, 0), Vector3.zero, new Vector3(0.56f, 0.038f, 0.46f), matWood);
            Part(desk.transform, PrimitiveType.Cube, "BrassTrim",  new Vector3(0, 0.896f, 0.232f), Vector3.zero, new Vector3(0.56f, 0.014f, 0.008f), matBrass);

            // Framed JR East Enamel Backboard displaying Craft_EkiStampPlaque (1024x768, upright & flush!)
            Part(desk.transform, PrimitiveType.Cube, "PlaqueFrame", new Vector3(0, 1.135f, -0.195f), Vector3.zero, new Vector3(0.54f, 0.42f, 0.032f), matWoodDark);
            Part(desk.transform, PrimitiveType.Quad, "PlaqueArt",   new Vector3(0, 1.135f, -0.175f), new Vector3(0, 180, 0), new Vector3(0.50f, 0.375f, 1f), matPlaque);
            // Small brass lamp rail atop plaque
            Part(desk.transform, PrimitiveType.Cube, "PlaqueCap",   new Vector3(0, 1.352f, -0.185f), Vector3.zero, new Vector3(0.56f, 0.022f, 0.048f), matBrass);

            // Textured Stamp Paper Sheet (Blank by default + Stamped vermilion card overlaid on stamp!)
            Part(desk.transform, PrimitiveType.Quad, "StampSheetBlank",   new Vector3(-0.09f, 0.918f, 0.03f), new Vector3(90, 185, 0), new Vector3(0.19f, 0.19f, 1f), matCardBlank);
            var stampedCard = Part(desk.transform, PrimitiveType.Quad, "StampSheetStamped", new Vector3(-0.09f, 0.921f, 0.03f), new Vector3(90, 185, 0), new Vector3(0.19f, 0.19f, 1f), matCardStamped);
            stampedCard.SetActive(false);

            // Lidded vermilion Ink Pad Box (スタンプ台)
            Part(desk.transform, PrimitiveType.Cube, "InkBoxOuter", new Vector3(0.145f, 0.928f, 0.04f), new Vector3(0, -6, 0), new Vector3(0.145f, 0.024f, 0.145f), matInkCase);
            Part(desk.transform, PrimitiveType.Cube, "InkFelt",     new Vector3(0.145f, 0.941f, 0.04f), new Vector3(0, -6, 0), new Vector3(0.118f, 0.008f, 0.118f), matInkFelt);
            Part(desk.transform, PrimitiveType.Cube, "InkBoxLid",   new Vector3(0.145f, 0.985f, -0.04f), new Vector3(-72, -6, 0), new Vector3(0.142f, 0.010f, 0.135f), matInkCase);

            // Turned wooden Eki-Stamp handle with brass ferrule & crimson base
            var handle = new GameObject("StampHandle");
            handle.transform.SetParent(desk.transform, false);
            handle.transform.localPosition = new Vector3(0.145f, 0.972f, 0.04f);
            Part(handle.transform, PrimitiveType.Cylinder, "StampBase",    Vector3.zero, Vector3.zero, new Vector3(0.088f, 0.014f, 0.088f), matWoodDark);
            Part(handle.transform, PrimitiveType.Cylinder, "BrassCollar",  new Vector3(0, 0.018f, 0), Vector3.zero, new Vector3(0.042f, 0.010f, 0.042f), matBrass);
            Part(handle.transform, PrimitiveType.Cylinder, "HandleStem",   new Vector3(0, 0.048f, 0), Vector3.zero, new Vector3(0.032f, 0.032f, 0.032f), matWood);
            Part(handle.transform, PrimitiveType.Sphere,   "HandlePommel", new Vector3(0, 0.084f, 0), Vector3.zero, new Vector3(0.052f, 0.044f, 0.052f), matWoodDark);
            MakeInteractable(desk, new Vector3(0, 0.96f, 0), new Vector3(0.68f, 0.72f, 0.60f));

            // 3. [2026] Platform Umbrella with curved J-hook wooden handle & chrome ferrule
            var umb = new GameObject("Prop_Umbrella_2026");
            umb.transform.SetParent(g26, false);
            umb.transform.position = new Vector3(-0.62f, 0f, 8.05f);
            umb.transform.localEulerAngles = new Vector3(0, 22, 11);
            Part(umb.transform, PrimitiveType.Cylinder, "FerruleTip", new Vector3(0, 0.04f, 0), Vector3.zero, new Vector3(0.012f, 0.04f, 0.012f), matSteel);
            Part(umb.transform, PrimitiveType.Cylinder, "CanopyLow",  new Vector3(0, 0.34f, 0), Vector3.zero, new Vector3(0.052f, 0.28f, 0.052f), matUmbrella);
            Part(umb.transform, PrimitiveType.Cylinder, "CanopyTop",  new Vector3(0, 0.56f, 0), Vector3.zero, new Vector3(0.070f, 0.16f, 0.070f), matUmbrella);
            Part(umb.transform, PrimitiveType.Cylinder, "WrapBand",   new Vector3(0, 0.47f, 0), Vector3.zero, new Vector3(0.074f, 0.014f, 0.074f), matBrass);
            Part(umb.transform, PrimitiveType.Cylinder, "Shaft",      new Vector3(0, 0.44f, 0), Vector3.zero, new Vector3(0.012f, 0.42f, 0.012f), matSteel);
            // Multi-segment curved J-hook wooden handle (no straight stick!)
            Part(umb.transform, PrimitiveType.Cylinder, "HookA", new Vector3(0.008f, 0.855f, 0), new Vector3(0, 0, -18), new Vector3(0.020f, 0.030f, 0.020f), matWoodDark);
            Part(umb.transform, PrimitiveType.Cylinder, "HookB", new Vector3(0.032f, 0.880f, 0), new Vector3(0, 0, -78), new Vector3(0.020f, 0.026f, 0.020f), matWoodDark);
            Part(umb.transform, PrimitiveType.Cylinder, "HookC", new Vector3(0.058f, 0.865f, 0), new Vector3(0, 0, -148), new Vector3(0.020f, 0.025f, 0.020f), matWoodDark);
            MakeInteractable(umb, new Vector3(0, 0.48f, 0), new Vector3(0.28f, 0.92f, 0.28f));

            // 4. [2126] Authentic Hollow Edo Glass Wind-Chime (江戸風鈴 + 短冊俳句)
            var chime = new GameObject("Prop_WindChime_2126");
            chime.transform.SetParent(g126, false);
            chime.transform.position = new Vector3(-0.55f, 2.08f, 16.5f);
            Part(chime.transform, PrimitiveType.Cylinder, "CordTop",  new Vector3(0, 0.26f, 0), Vector3.zero, new Vector3(0.004f, 0.22f, 0.004f), matWashiRed);
            MeshPart(chime.transform, furinMesh, "EdoGlassDome", Vector3.zero, Vector3.zero, Vector3.one * 1.12f, matGlassFurin);
            Part(chime.transform, PrimitiveType.Cylinder, "Clapper",  new Vector3(0, -0.028f, 0), Vector3.zero, new Vector3(0.016f, 0.026f, 0.016f), matBrass);
            Part(chime.transform, PrimitiveType.Cylinder, "CordLow",  new Vector3(0, -0.095f, 0), Vector3.zero, new Vector3(0.003f, 0.065f, 0.003f), matWashiRed);
            Part(chime.transform, PrimitiveType.Quad,     "TanzakuFront", new Vector3(0, -0.255f,  0.001f), new Vector3(0, 18, 3), new Vector3(0.062f, 0.21f, 1f), matTanzaku);
            Part(chime.transform, PrimitiveType.Quad,     "TanzakuBack",  new Vector3(0, -0.255f, -0.001f), new Vector3(0, 198, -3), new Vector3(0.062f, 0.21f, 1f), matTanzaku);
            MakeInteractable(chime, new Vector3(0, -0.08f, 0), new Vector3(0.48f, 0.68f, 0.48f));

            // 5. [2126] Museum-Grade Mossy Brushed-Steel Century Time Capsule (百年タイムカプセル)
            var cap = new GameObject("Prop_TimeCapsule_2126");
            cap.transform.SetParent(g126, false);
            cap.transform.position = new Vector3(-0.36f, 0f, 16.5f);
            AddContactShadow(cap.transform, Vector3.zero, 0.92f, 0.76f, matContactSh);

            // Stepped plinth base + weathered steel column with rivets & moss normal map + dedicated engraved brass monument plaque
            Part(cap.transform, PrimitiveType.Cube, "PlinthFoot", new Vector3(0, 0.045f, 0), Vector3.zero, new Vector3(0.56f, 0.09f, 0.48f), matRubber);
            Part(cap.transform, PrimitiveType.Cube, "Pedestal",   new Vector3(0, 0.38f, 0), Vector3.zero, new Vector3(0.46f, 0.62f, 0.38f), matMossSteel);
            Part(cap.transform, PrimitiveType.Quad, "BrassMonumentPlaque", new Vector3(0, 0.48f, 0.194f), new Vector3(0, 180, 0), new Vector3(0.36f, 0.18f, 1f), matCapPlaque);
            Part(cap.transform, PrimitiveType.Cube, "CollarRim",  new Vector3(0, 0.70f, 0), Vector3.zero, new Vector3(0.50f, 0.04f, 0.42f), matSteel);
            // Vault chest housing + side latches + dark velvet interior lining
            Part(cap.transform, PrimitiveType.Cube, "BoxBody",    new Vector3(0, 0.79f, 0), Vector3.zero, new Vector3(0.40f, 0.15f, 0.30f), matMossSteel);
            Part(cap.transform, PrimitiveType.Cube, "VelvetBed",  new Vector3(0, 0.862f, 0), Vector3.zero, new Vector3(0.35f, 0.012f, 0.25f), matVelvet);
            foreach (float sx in new[] { -0.205f, 0.205f })
                Part(cap.transform, PrimitiveType.Cube, "Clasp", new Vector3(sx, 0.81f, 0), Vector3.zero, new Vector3(0.022f, 0.08f, 0.055f), matBrass);

            var lid = new GameObject("CapsuleLid");
            lid.transform.SetParent(cap.transform, false);
            lid.transform.localPosition = new Vector3(0, 0.868f, -0.15f);
            Part(lid.transform, PrimitiveType.Cube, "LidPlate",  new Vector3(0, 0.022f, 0.15f), Vector3.zero, new Vector3(0.415f, 0.044f, 0.315f), matMossSteel);
            Part(lid.transform, PrimitiveType.Cube, "LidTrim",   new Vector3(0, 0.046f, 0.15f), Vector3.zero, new Vector3(0.34f, 0.008f, 0.24f), matBrass);
            Part(lid.transform, PrimitiveType.Cube, "LidHandle", new Vector3(0, 0.062f, 0.24f), Vector3.zero, new Vector3(0.13f, 0.022f, 0.024f), matBrass);

            // Recessed front LED seal bar
            Part(cap.transform, PrimitiveType.Cube, "SealBezel",     new Vector3(0, 0.79f, 0.152f), Vector3.zero, new Vector3(0.19f, 0.044f, 0.014f), matRubber);
            Part(cap.transform, PrimitiveType.Cube, "SealLedLocked", new Vector3(0, 0.79f, 0.158f), Vector3.zero, new Vector3(0.16f, 0.022f, 0.012f), matLedAmber);
            var ledOpen = Part(cap.transform, PrimitiveType.Cube, "SealLedOpen", new Vector3(0, 0.79f, 0.159f), Vector3.zero, new Vector3(0.16f, 0.022f, 0.012f), matLedGreen);
            ledOpen.SetActive(false);

            // Glowing commemorative Golden JR Ticket (Craft_GoldenTicket.png!)
            var goldTicket = Part(cap.transform, PrimitiveType.Quad, "GoldenTicketInside", new Vector3(0, 0.892f, 0.01f), new Vector3(90, 192, 0), new Vector3(0.17f, 0.085f, 1f), matGoldenTkt);
            goldTicket.SetActive(false);
            MakeInteractable(cap, new Vector3(0, 0.80f, 0), new Vector3(0.60f, 0.64f, 0.54f));

            // 6. VR-Safe Analytical Volumetric Sunbeams (2026 Golden Dusk Eaves + 2126 Broken Roof Gaps)
            var sbShader = Shader.Find("Koenji/Sunbeams");
            if (sbShader)
            {
                var sb26 = AssetDatabase.LoadAssetAtPath<Material>("Assets/Koenji/Sunbeams_2026.mat");
                if (!sb26) { sb26 = new Material(sbShader) { name = "Sunbeams_2026" }; AssetDatabase.CreateAsset(sb26, "Assets/Koenji/Sunbeams_2026.mat"); }
                sb26.SetFloat("_Era", 0f); sb26.SetFloat("_Intensity", 1.0f); EditorUtility.SetDirty(sb26);

                var sb126 = AssetDatabase.LoadAssetAtPath<Material>("Assets/Koenji/Sunbeams_2126.mat");
                if (!sb126) { sb126 = new Material(sbShader) { name = "Sunbeams_2126" }; AssetDatabase.CreateAsset(sb126, "Assets/Koenji/Sunbeams_2126.mat"); }
                sb126.SetFloat("_Era", 1f); sb126.SetFloat("_Intensity", 0.95f); EditorUtility.SetDirty(sb126);

                // 2026: Golden slanting shafts entering from west/east canopy eave along dusk sun vector
                Quaternion rot26 = Quaternion.FromToRotation(Vector3.down, new Vector3(0.55f, -0.245f, 0.80f).normalized);
                foreach (float z in new[] { -22f, -8f, 4f, 14f, 26f })
                {
                    var go = MeshPart(g26, shaftMesh, "Sunbeam2026_" + (int)z, new Vector3(-3.8f, 3.65f, z), rot26.eulerAngles, new Vector3(2.8f, 8.2f, 2.8f), sb26);
                    go.GetComponent<Renderer>().receiveShadows = false;
                }
                // 2126: High summer-noon shafts pouring through broken canopy roof gaps
                Quaternion rot126 = Quaternion.FromToRotation(Vector3.down, new Vector3(0.729f, -1.0f, -0.534f).normalized);
                foreach (float z in new[] { -18f, -4f, 6f, 16f, 28f })
                {
                    var go = MeshPart(g126, shaftMesh, "Sunbeam2126_" + (int)z, new Vector3(-1.4f, 4.15f, z), rot126.eulerAngles, new Vector3(2.4f, 5.2f, 2.4f), sb126);
                    go.GetComponent<Renderer>().receiveShadows = false;
                }
            }

            AssetDatabase.SaveAssets();
        }
    }
}
