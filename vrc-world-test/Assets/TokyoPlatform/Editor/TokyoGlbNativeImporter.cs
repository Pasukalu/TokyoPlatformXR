// WP-06B-1 Unity Editor 原生 GLB 2.0 导入器（仅编辑器期使用，运行时零外部依赖）。
// 输出 100% Unity 原生 Mesh (.asset)、Standard PBR Material (.mat)、Texture2D (.png/.jpg) 与 Prefab (.prefab)。
// 支持：glTF->Unity 坐标系转换（X 取反 + 绕序反转 + V 翻转）、metallicRoughness->Metallic(R)+Smoothness(A) 重打包、
// AO(R->G)、法线贴图与切线生成、KHR_materials_emissive_strength、OPAQUE/MASK/BLEND、doubleSided、COLOR_0 顶点色、
// 跨时代纹理内容+语义 SHA256 去重、以及绕序/法线不一致三角形精准定位。
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

public static class TokyoGlbNativeImporter
{
    const string RootAssets = "Assets/TokyoPlatform";
    const string TexDir = RootAssets + "/Textures";
    const string MatRootDir = RootAssets + "/Materials";
    const string MeshRootDir = RootAssets + "/Meshes";
    const string PrefabDir = RootAssets + "/Prefabs";
    const string LogDir = @"E:\TokyoPlatformXR\logs\WP-06B";

    const int MeshesPerAsset = 400;

    // ---- 批处理入口：Step 4 样板验证（WP-04B 2026/2126 + feature-test.glb） ----
    public static void ImportProbes()
    {
        Directory.CreateDirectory(LogDir);
        ImportGlb(@"E:\TokyoPlatformXR\reports\WP-04B-probe\2026-pc.glb", "Probe2026");
        ImportGlb(@"E:\TokyoPlatformXR\reports\WP-04B-probe\2126-pc.glb", "Probe2126");
        ImportGlb(@"E:\TokyoPlatformXR\reports\WP-06B-1-probe\feature-test.glb", "ProbeFeatures");
        VerifyProbeAssets();
    }

    // ---- 批处理入口：Step 5 分别导入 2026 / 2126 完整静态车站（不同时运行两个重负载任务） ----
    public static void ImportFull2026()
    {
        Directory.CreateDirectory(LogDir);
        ImportGlb(@"E:\TokyoPlatformXR\reports\WP-05-full\2026\2026-static.glb", "Era2026");
    }

    public static void ImportFull2126()
    {
        Directory.CreateDirectory(LogDir);
        ImportGlb(@"E:\TokyoPlatformXR\reports\WP-05-full\2126\2126-static.glb", "Era2126");
    }

    static void EnsureAssetFolder(string assetPath)
    {
        var parts = assetPath.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }

    static string ComputeSha256Hex(byte[] data, string salt = "")
    {
        using (var sha = SHA256.Create())
        {
            if (!string.IsNullOrEmpty(salt))
            {
                var sb = Encoding.UTF8.GetBytes(salt);
                var combined = new byte[data.Length + sb.Length];
                Buffer.BlockCopy(data, 0, combined, 0, data.Length);
                Buffer.BlockCopy(sb, 0, combined, data.Length, sb.Length);
                data = combined;
            }
            var hash = sha.ComputeHash(data);
            var hex = new StringBuilder(hash.Length * 2);
            for (int i = 0; i < hash.Length; i++) hex.Append(hash[i].ToString("x2"));
            return hex.ToString();
        }
    }

    class TexRequest
    {
        public string AssetPath;
        public bool IsSrgb;
        public bool IsNormal;
        public bool IsMetallicSmoothness;
    }

    class WindingMismatchRecord
    {
        public string nodeName;
        public string meshName;
        public string materialName;
        public string alphaMode;
        public bool doubleSided;
        public bool hasColor0;
        public int mismatchTris;
        public int totalTris;
    }

    public static void ImportGlb(string glbPath, string targetName)
    {
        var sw = Stopwatch.StartNew();
        Debug.Log($"[TokyoGlbImporter] === Start importing {targetName} from {glbPath} ===");

        if (!File.Exists(glbPath))
            throw new FileNotFoundException("GLB not found: " + glbPath);

        EnsureAssetFolder(TexDir);
        EnsureAssetFolder(MatRootDir + "/" + targetName);
        EnsureAssetFolder(MeshRootDir + "/" + targetName);
        EnsureAssetFolder(PrefabDir);

        // 1. 解析 GLB 二进制头 + JSON + BIN
        JObject gltf;
        byte[] binData;
        using (var fs = File.OpenRead(glbPath))
        using (var br = new BinaryReader(fs))
        {
            uint magic = br.ReadUInt32();
            uint version = br.ReadUInt32();
            uint totalLen = br.ReadUInt32();
            if (magic != 0x46546C67 || version != 2)
                throw new InvalidDataException($"Invalid GLB header: magic=0x{magic:X}, ver={version}");

            uint jsonLen = br.ReadUInt32();
            uint jsonType = br.ReadUInt32();
            if (jsonType != 0x4E4F534A)
                throw new InvalidDataException("First chunk is not JSON");
            string jsonStr = Encoding.UTF8.GetString(br.ReadBytes((int)jsonLen));
            gltf = JObject.Parse(jsonStr);

            if (fs.Position < totalLen)
            {
                uint binLen = br.ReadUInt32();
                uint binType = br.ReadUInt32();
                if (binType != 0x004E4942)
                    throw new InvalidDataException("Second chunk is not BIN");
                binData = br.ReadBytes((int)binLen);
            }
            else
            {
                binData = Array.Empty<byte>();
            }
        }

        var bufferViews = (JArray)gltf["bufferViews"] ?? new JArray();
        var accessors = (JArray)gltf["accessors"] ?? new JArray();
        var images = (JArray)gltf["images"] ?? new JArray();
        var textures = (JArray)gltf["textures"] ?? new JArray();
        var materials = (JArray)gltf["materials"] ?? new JArray();
        var meshes = (JArray)gltf["meshes"] ?? new JArray();
        var nodes = (JArray)gltf["nodes"] ?? new JArray();
        var scenes = (JArray)gltf["scenes"] ?? new JArray();

        // 2. 提取原始图像字节
        var imageBytes = new byte[images.Count][];
        var imageMimes = new string[images.Count];
        for (int i = 0; i < images.Count; i++)
        {
            var img = (JObject)images[i];
            int bvIdx = img.Value<int>("bufferView");
            var bv = (JObject)bufferViews[bvIdx];
            int off = bv.Value<int?>("byteOffset") ?? 0;
            int len = bv.Value<int>("byteLength");
            var bytes = new byte[len];
            Buffer.BlockCopy(binData, off, bytes, 0, len);
            imageBytes[i] = bytes;
            imageMimes[i] = img.Value<string>("mimeType") ?? "image/png";
        }

        // 3. 收集所有需要的纹理并按「内容 SHA256 + 语义」跨时代去重
        var texRequests = new Dictionary<string, TexRequest>();
        int texCreatedCount = 0;
        int texReusedCount = 0;

        string EnsureRawTexture(int texIndex, string semantic, bool isSrgb, bool isNormal)
        {
            int imgIdx = ((JObject)textures[texIndex]).Value<int>("source");
            var raw = imageBytes[imgIdx];
            string mime = imageMimes[imgIdx];
            string ext = mime.Contains("jpeg") || mime.Contains("jpg") ? ".jpg" : ".png";
            string hash12 = ComputeSha256Hex(raw, semantic).Substring(0, 12);
            string assetPath = $"{TexDir}/tex_{hash12}_{semantic}{ext}";
            string fullPath = Path.GetFullPath(assetPath);

            if (!File.Exists(fullPath))
            {
                File.WriteAllBytes(fullPath, raw);
                texCreatedCount++;
            }
            else
            {
                texReusedCount++;
            }

            if (!texRequests.ContainsKey(assetPath))
            {
                texRequests[assetPath] = new TexRequest
                {
                    AssetPath = assetPath,
                    IsSrgb = isSrgb,
                    IsNormal = isNormal,
                    IsMetallicSmoothness = false
                };
            }
            return assetPath;
        }

        string EnsureMetallicSmoothnessTexture(int texIndex, float metallicFactor, float roughnessFactor)
        {
            int imgIdx = ((JObject)textures[texIndex]).Value<int>("source");
            var raw = imageBytes[imgIdx];
            string mfTag = Mathf.RoundToInt(metallicFactor * 1000f).ToString();
            string rfTag = Mathf.RoundToInt(roughnessFactor * 1000f).ToString();
            string salt = $"ms_{mfTag}_{rfTag}";
            string hash12 = ComputeSha256Hex(raw, salt).Substring(0, 12);
            string assetPath = $"{TexDir}/tex_{hash12}_ms.png";
            string fullPath = Path.GetFullPath(assetPath);

            if (!File.Exists(fullPath))
            {
                var srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                srcTex.LoadImage(raw, false);
                var pixels = srcTex.GetPixels32();
                for (int p = 0; p < pixels.Length; p++)
                {
                    // glTF: G = roughness, B = metallic
                    // Unity Built-in Standard: R = metallic, A = smoothness (1 - roughness)
                    float rough = (pixels[p].g / 255f) * roughnessFactor;
                    float metal = (pixels[p].b / 255f) * metallicFactor;
                    byte rOut = (byte)Mathf.Clamp(Mathf.RoundToInt(metal * 255f), 0, 255);
                    byte aOut = (byte)Mathf.Clamp(Mathf.RoundToInt((1f - rough) * 255f), 0, 255);
                    pixels[p] = new Color32(rOut, 0, 0, aOut);
                }
                var dstTex = new Texture2D(srcTex.width, srcTex.height, TextureFormat.RGBA32, false, true);
                dstTex.SetPixels32(pixels);
                dstTex.Apply(false, false);
                File.WriteAllBytes(fullPath, dstTex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(srcTex);
                UnityEngine.Object.DestroyImmediate(dstTex);
                texCreatedCount++;
            }
            else
            {
                texReusedCount++;
            }

            if (!texRequests.ContainsKey(assetPath))
            {
                texRequests[assetPath] = new TexRequest
                {
                    AssetPath = assetPath,
                    IsSrgb = false,
                    IsNormal = false,
                    IsMetallicSmoothness = true
                };
            }
            return assetPath;
        }

        string EnsureOcclusionTexture(int texIndex)
        {
            int imgIdx = ((JObject)textures[texIndex]).Value<int>("source");
            var raw = imageBytes[imgIdx];
            string hash12 = ComputeSha256Hex(raw, "occ").Substring(0, 12);
            string assetPath = $"{TexDir}/tex_{hash12}_occ.png";
            string fullPath = Path.GetFullPath(assetPath);

            if (!File.Exists(fullPath))
            {
                var srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                srcTex.LoadImage(raw, false);
                var pixels = srcTex.GetPixels32();
                for (int p = 0; p < pixels.Length; p++)
                {
                    // glTF AO is in R channel; Unity Standard reads G channel
                    byte occ = pixels[p].r;
                    pixels[p] = new Color32(occ, occ, occ, 255);
                }
                var dstTex = new Texture2D(srcTex.width, srcTex.height, TextureFormat.RGBA32, false, true);
                dstTex.SetPixels32(pixels);
                dstTex.Apply(false, false);
                File.WriteAllBytes(fullPath, dstTex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(srcTex);
                UnityEngine.Object.DestroyImmediate(dstTex);
                texCreatedCount++;
            }
            else
            {
                texReusedCount++;
            }

            if (!texRequests.ContainsKey(assetPath))
            {
                texRequests[assetPath] = new TexRequest
                {
                    AssetPath = assetPath,
                    IsSrgb = false,
                    IsNormal = false,
                    IsMetallicSmoothness = false
                };
            }
            return assetPath;
        }

        // 先扫描所有材质，落盘全部纹理
        var matBaseTexPath = new string[materials.Count];
        var matMsTexPath = new string[materials.Count];
        var matNormTexPath = new string[materials.Count];
        var matOccTexPath = new string[materials.Count];
        var matEmiTexPath = new string[materials.Count];

        for (int i = 0; i < materials.Count; i++)
        {
            var m = (JObject)materials[i];
            var pbr = (JObject)m["pbrMetallicRoughness"];
            if (pbr != null)
            {
                if (pbr["baseColorTexture"] is JObject bct)
                    matBaseTexPath[i] = EnsureRawTexture(bct.Value<int>("index"), "srgb", true, false);
                if (pbr["metallicRoughnessTexture"] is JObject mrt)
                {
                    float mf = pbr.Value<float?>("metallicFactor") ?? 1f;
                    float rf = pbr.Value<float?>("roughnessFactor") ?? 1f;
                    matMsTexPath[i] = EnsureMetallicSmoothnessTexture(mrt.Value<int>("index"), mf, rf);
                }
            }
            if (m["normalTexture"] is JObject nt)
                matNormTexPath[i] = EnsureRawTexture(nt.Value<int>("index"), "norm", false, true);
            if (m["occlusionTexture"] is JObject ot)
                matOccTexPath[i] = EnsureOcclusionTexture(ot.Value<int>("index"));
            if (m["emissiveTexture"] is JObject et)
                matEmiTexPath[i] = EnsureRawTexture(et.Value<int>("index"), "srgb", true, false);
        }

        // 批量刷新并配置 TextureImporter（sRGB / Linear / NormalMap / HQ 压缩）
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var req in texRequests.Values)
            {
                var imp = AssetImporter.GetAtPath(req.AssetPath) as TextureImporter;
                if (imp == null) continue;
                bool dirty = false;
                var targetType = req.IsNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (imp.textureType != targetType) { imp.textureType = targetType; dirty = true; }
                if (imp.sRGBTexture != req.IsSrgb) { imp.sRGBTexture = req.IsSrgb; dirty = true; }
                if (imp.maxTextureSize != 4096) { imp.maxTextureSize = 4096; dirty = true; }
                var targetComp = req.IsMetallicSmoothness
                    ? TextureImporterCompression.Uncompressed
                    : TextureImporterCompression.CompressedHQ;
                if (imp.textureCompression != targetComp) { imp.textureCompression = targetComp; dirty = true; }
                if (dirty) imp.SaveAndReimport();
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        // 4. 统计哪些材质被 COLOR_0 顶点色图元使用
        var matUsedWithVc = new HashSet<int>();
        var matUsedWithoutVc = new HashSet<int>();
        for (int mi = 0; mi < meshes.Count; mi++)
        {
            var prims = (JArray)meshes[mi]["primitives"];
            foreach (JObject prim in prims)
            {
                int matIdx = prim.Value<int?>("material") ?? -1;
                if (matIdx < 0) continue;
                var attrs = (JObject)prim["attributes"];
                if (attrs != null && attrs["COLOR_0"] != null) matUsedWithVc.Add(matIdx);
                else matUsedWithoutVc.Add(matIdx);
            }
        }

        // 5. 生成原生 Material (.mat)
        var shaderOpaque = Shader.Find("TokyoPlatform/StandardOpaque") ?? Shader.Find("Standard");
        var shaderCutout = Shader.Find("TokyoPlatform/StandardCutout") ?? Shader.Find("Standard");
        var shaderTrans = Shader.Find("TokyoPlatform/StandardTransparent") ?? Shader.Find("Standard");

        Material CreateOrUpdateMaterial(int matIdx, bool useVc)
        {
            var m = (JObject)materials[matIdx];
            string rawName = m.Value<string>("name") ?? $"mat_{matIdx}";
            string safeName = SanitizeFileName(rawName);
            string suffix = useVc ? "_vc" : "";
            string matPath = $"{MatRootDir}/{targetName}/M_{matIdx:D3}_{safeName}{suffix}.mat";

            string alphaMode = m.Value<string>("alphaMode") ?? "OPAQUE";
            bool doubleSided = m.Value<bool?>("doubleSided") ?? false;
            float alphaCutoff = m.Value<float?>("alphaCutoff") ?? 0.5f;

            Shader targetShader = alphaMode == "BLEND" ? shaderTrans
                                : alphaMode == "MASK" ? shaderCutout
                                : shaderOpaque;

            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(targetShader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = targetShader;
            }

            var pbr = (JObject)m["pbrMetallicRoughness"];
            Color baseColor = Color.white;
            float metallic = 1f;
            float roughness = 1f;
            if (pbr != null)
            {
                if (pbr["baseColorFactor"] is JArray bcf && bcf.Count >= 4)
                {
                    // glTF baseColorFactor is linear RGBA -> Unity Material.color expects sRGB (gamma) in Built-in RP
                    var lin = new Color(bcf[0].Value<float>(), bcf[1].Value<float>(), bcf[2].Value<float>(), bcf[3].Value<float>());
                    baseColor = new Color(Mathf.LinearToGammaSpace(lin.r), Mathf.LinearToGammaSpace(lin.g), Mathf.LinearToGammaSpace(lin.b), lin.a);
                }
                metallic = pbr.Value<float?>("metallicFactor") ?? 1f;
                roughness = pbr.Value<float?>("roughnessFactor") ?? 1f;
            }
            else
            {
                metallic = 0f;
                roughness = 1f;
            }

            mat.SetColor("_Color", baseColor);
            if (!string.IsNullOrEmpty(matBaseTexPath[matIdx]))
                mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(matBaseTexPath[matIdx]));
            else
                mat.SetTexture("_MainTex", null);

            if (!string.IsNullOrEmpty(matMsTexPath[matIdx]))
            {
                mat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(matMsTexPath[matIdx]));
                mat.SetFloat("_UseMetallicGlossMap", 1f);
                mat.SetFloat("_Metallic", 1f);
                mat.SetFloat("_Glossiness", 1f);
            }
            else
            {
                mat.SetTexture("_MetallicGlossMap", null);
                mat.SetFloat("_UseMetallicGlossMap", 0f);
                mat.SetFloat("_Metallic", metallic);
                mat.SetFloat("_Glossiness", Mathf.Clamp01(1f - roughness));
            }

            if (!string.IsNullOrEmpty(matNormTexPath[matIdx]))
            {
                mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(matNormTexPath[matIdx]));
                float nScale = ((JObject)m["normalTexture"])?.Value<float?>("scale") ?? 1f;
                mat.SetFloat("_BumpScale", nScale);
            }
            else
            {
                mat.SetTexture("_BumpMap", null);
                mat.SetFloat("_BumpScale", 1f);
            }

            if (!string.IsNullOrEmpty(matOccTexPath[matIdx]))
            {
                mat.SetTexture("_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(matOccTexPath[matIdx]));
                float oStr = ((JObject)m["occlusionTexture"])?.Value<float?>("strength") ?? 1f;
                mat.SetFloat("_OcclusionStrength", oStr);
            }
            else
            {
                mat.SetTexture("_OcclusionMap", null);
                mat.SetFloat("_OcclusionStrength", 1f);
            }

            // Emissive + KHR_materials_emissive_strength
            Color emiColor = Color.black;
            if (m["emissiveFactor"] is JArray ef && ef.Count >= 3)
                emiColor = new Color(ef[0].Value<float>(), ef[1].Value<float>(), ef[2].Value<float>(), 1f);
            float emiStrength = 1f;
            if (m["extensions"] is JObject exts && exts["KHR_materials_emissive_strength"] is JObject esExt)
                emiStrength = esExt.Value<float?>("emissiveStrength") ?? 1f;
            emiColor = new Color(emiColor.r * emiStrength, emiColor.g * emiStrength, emiColor.b * emiStrength, 1f);

            if (!string.IsNullOrEmpty(matEmiTexPath[matIdx]))
                mat.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(matEmiTexPath[matIdx]));
            else
                mat.SetTexture("_EmissionMap", null);
            mat.SetColor("_EmissionColor", emiColor);

            if (alphaMode == "MASK")
                mat.SetFloat("_Cutoff", alphaCutoff);
            mat.SetFloat("_Cull", doubleSided ? (float)CullMode.Off : (float)CullMode.Back);
            mat.SetFloat("_UseVertexColor", useVc ? 1f : 0f);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        var matMapNormal = new Dictionary<int, Material>();
        var matMapVc = new Dictionary<int, Material>();
        AssetDatabase.StartAssetEditing();
        try
        {
            for (int i = 0; i < materials.Count; i++)
            {
                if (matUsedWithoutVc.Contains(i) || !matUsedWithVc.Contains(i))
                    matMapNormal[i] = CreateOrUpdateMaterial(i, false);
                if (matUsedWithVc.Contains(i))
                    matMapVc[i] = CreateOrUpdateMaterial(i, true);
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        // 6. 清理旧 Mesh 容器，避免重复运行时产生重复资产
        string meshSubDir = $"{MeshRootDir}/{targetName}";
        foreach (var oldFile in Directory.GetFiles(Path.GetFullPath(meshSubDir), "*.asset"))
        {
            var rel = meshSubDir + "/" + Path.GetFileName(oldFile);
            AssetDatabase.DeleteAsset(rel);
        }

        // 7. 构建原生 Mesh 并按块存入 .asset 容器，同时审计绕序/法线不一致三角形
        var unityMeshes = new Mesh[meshes.Count];
        var meshMatMap = new Material[meshes.Count];
        var meshHasNormalMap = new bool[meshes.Count];
        long totalTriangles = 0;
        long totalVertices = 0;
        long totalWindingMismatch = 0;
        var windingRecords = new List<WindingMismatchRecord>();

        // 预建 meshIndex -> nodeName 映射便于日志定位
        var meshToNodeName = new Dictionary<int, string>();
        for (int ni = 0; ni < nodes.Count; ni++)
        {
            var n = (JObject)nodes[ni];
            if (n["mesh"] != null)
            {
                int mi = n.Value<int>("mesh");
                if (!meshToNodeName.ContainsKey(mi))
                    meshToNodeName[mi] = n.Value<string>("name") ?? $"node_{ni}";
            }
        }

        AssetDatabase.StartAssetEditing();
        try
        {
            Mesh currentMainMesh = null;
            string currentContainerPath = null;

            for (int mi = 0; mi < meshes.Count; mi++)
            {
                bool isChunkHead = (mi % MeshesPerAsset == 0);
                if (isChunkHead)
                {
                    int chunkIdx = mi / MeshesPerAsset;
                    currentContainerPath = $"{meshSubDir}/MeshChunk_{chunkIdx:D2}.asset";
                    currentMainMesh = null;
                }

                var mObj = (JObject)meshes[mi];
                string meshName = mObj.Value<string>("name") ?? $"mesh_{mi}";
                var prims = (JArray)mObj["primitives"];
                var prim = (JObject)prims[0]; // WP-05 导出器每个 mesh 含 1 个 primitive
                var attrs = (JObject)prim["attributes"];
                int matIdx = prim.Value<int?>("material") ?? -1;

                // 读取 POSITION / NORMAL / TEXCOORD_0 / COLOR_0 / indices
                Vector3[] gltfPos = ReadVec3(accessors, bufferViews, binData, attrs.Value<int>("POSITION"));
                Vector3[] gltfNorm = attrs["NORMAL"] != null
                    ? ReadVec3(accessors, bufferViews, binData, attrs.Value<int>("NORMAL"))
                    : null;
                Vector2[] gltfUv = attrs["TEXCOORD_0"] != null
                    ? ReadVec2(accessors, bufferViews, binData, attrs.Value<int>("TEXCOORD_0"))
                    : null;
                Color[] gltfCol = attrs["COLOR_0"] != null
                    ? ReadColors(accessors, bufferViews, binData, attrs.Value<int>("COLOR_0"))
                    : null;
                int[] gltfIdx = prim["indices"] != null
                    ? ReadIndices(accessors, bufferViews, binData, prim.Value<int>("indices"))
                    : Enumerable.Range(0, gltfPos.Length).ToArray();

                // 绕序与法线一致性审计（glTF 空间，不盲目反转几何体）
                if (gltfNorm != null && gltfIdx.Length >= 3)
                {
                    int mm = 0;
                    int triCount = gltfIdx.Length / 3;
                    for (int t = 0; t < triCount; t++)
                    {
                        int a = gltfIdx[t * 3];
                        int b = gltfIdx[t * 3 + 1];
                        int c = gltfIdx[t * 3 + 2];
                        Vector3 fn = Vector3.Cross(gltfPos[b] - gltfPos[a], gltfPos[c] - gltfPos[a]);
                        if (fn.sqrMagnitude < 1e-18f) continue;
                        Vector3 vn = gltfNorm[a] + gltfNorm[b] + gltfNorm[c];
                        if (Vector3.Dot(fn, vn) < 0f) mm++;
                    }
                    if (mm > 0)
                    {
                        totalWindingMismatch += mm;
                        var matJson = matIdx >= 0 ? (JObject)materials[matIdx] : null;
                        windingRecords.Add(new WindingMismatchRecord
                        {
                            nodeName = meshToNodeName.TryGetValue(mi, out var nn) ? nn : "",
                            meshName = meshName,
                            materialName = matJson?.Value<string>("name") ?? "",
                            alphaMode = matJson?.Value<string>("alphaMode") ?? "OPAQUE",
                            doubleSided = matJson?.Value<bool?>("doubleSided") ?? false,
                            hasColor0 = gltfCol != null,
                            mismatchTris = mm,
                            totalTris = triCount
                        });
                    }
                }

                // 转换至 Unity 左手系：X 取反，V 翻转，三角形绕序反转 (i0, i2, i1)
                var uPos = new Vector3[gltfPos.Length];
                for (int v = 0; v < gltfPos.Length; v++)
                    uPos[v] = new Vector3(-gltfPos[v].x, gltfPos[v].y, gltfPos[v].z);

                Vector3[] uNorm = null;
                if (gltfNorm != null)
                {
                    uNorm = new Vector3[gltfNorm.Length];
                    for (int v = 0; v < gltfNorm.Length; v++)
                        uNorm[v] = new Vector3(-gltfNorm[v].x, gltfNorm[v].y, gltfNorm[v].z);
                }

                Vector2[] uUv = null;
                if (gltfUv != null)
                {
                    uUv = new Vector2[gltfUv.Length];
                    for (int v = 0; v < gltfUv.Length; v++)
                        uUv[v] = new Vector2(gltfUv[v].x, 1f - gltfUv[v].y);
                }

                var uIdx = new int[gltfIdx.Length];
                for (int t = 0; t < gltfIdx.Length; t += 3)
                {
                    uIdx[t] = gltfIdx[t];
                    uIdx[t + 1] = gltfIdx[t + 2];
                    uIdx[t + 2] = gltfIdx[t + 1];
                }

                var mesh = new Mesh
                {
                    name = meshName,
                    indexFormat = uPos.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16
                };
                mesh.vertices = uPos;
                if (uNorm != null) mesh.normals = uNorm;
                if (uUv != null) mesh.uv = uUv;
                if (gltfCol != null) mesh.colors = gltfCol;
                mesh.triangles = uIdx;
                if (uNorm == null) mesh.RecalculateNormals();

                bool hasNormTex = matIdx >= 0 && !string.IsNullOrEmpty(matNormTexPath[matIdx]);
                meshHasNormalMap[mi] = hasNormTex;
                if (hasNormTex && uUv != null)
                    mesh.RecalculateTangents();
                mesh.RecalculateBounds();

                if (isChunkHead)
                {
                    AssetDatabase.CreateAsset(mesh, currentContainerPath);
                    currentMainMesh = mesh;
                }
                else
                {
                    AssetDatabase.AddObjectToAsset(mesh, currentMainMesh);
                }
                unityMeshes[mi] = mesh;

                if (matIdx >= 0)
                {
                    bool useVc = gltfCol != null;
                    meshMatMap[mi] = useVc && matMapVc.TryGetValue(matIdx, out var mv) ? mv
                                   : matMapNormal.TryGetValue(matIdx, out var mn) ? mn : null;
                }

                totalTriangles += uIdx.Length / 3;
                totalVertices += uPos.Length;
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        AssetDatabase.SaveAssets();

        // 8. 组装层级并保存为原生 Prefab（保留空间单元/span 结构便于后续 LOD 与分区优化）
        var rootGo = new GameObject(targetName);
        var nodeGos = new GameObject[nodes.Count];
        var boundsInit = false;
        var worldBounds = new Bounds();
        int rendererCount = 0;

        for (int ni = 0; ni < nodes.Count; ni++)
        {
            var n = (JObject)nodes[ni];
            var go = new GameObject(n.Value<string>("name") ?? $"node_{ni}");
            nodeGos[ni] = go;
        }

        // 建立父子关系
        var hasParent = new bool[nodes.Count];
        for (int ni = 0; ni < nodes.Count; ni++)
        {
            var n = (JObject)nodes[ni];
            if (n["children"] is JArray ch)
            {
                foreach (var cToken in ch)
                {
                    int ci = cToken.Value<int>();
                    nodeGos[ci].transform.SetParent(nodeGos[ni].transform, false);
                    hasParent[ci] = true;
                }
            }
        }

        // 根节点挂到 rootGo
        var sceneNodes = scenes.Count > 0 ? (JArray)scenes[0]["nodes"] : null;
        if (sceneNodes != null)
        {
            foreach (var rToken in sceneNodes)
                nodeGos[rToken.Value<int>()].transform.SetParent(rootGo.transform, false);
        }
        else
        {
            for (int ni = 0; ni < nodes.Count; ni++)
                if (!hasParent[ni]) nodeGos[ni].transform.SetParent(rootGo.transform, false);
        }

        // 应用局部变换 + 挂载 MeshFilter / MeshRenderer
        for (int ni = 0; ni < nodes.Count; ni++)
        {
            var n = (JObject)nodes[ni];
            var tf = nodeGos[ni].transform;

            if (n["matrix"] is JArray matArr && matArr.Count == 16)
            {
                // glTF column-major matrix -> apply S*M*S (S = diag(-1,1,1,1))
                var m = new Matrix4x4();
                for (int col = 0; col < 4; col++)
                    for (int row = 0; row < 4; row++)
                        m[row, col] = matArr[col * 4 + row].Value<float>();
                m[0, 1] = -m[0, 1]; m[0, 2] = -m[0, 2]; m[0, 3] = -m[0, 3];
                m[1, 0] = -m[1, 0]; m[2, 0] = -m[2, 0]; m[3, 0] = -m[3, 0];
                tf.localPosition = new Vector3(m.m03, m.m13, m.m23);
                tf.localRotation = m.rotation;
                tf.localScale = m.lossyScale;
            }
            else
            {
                if (n["translation"] is JArray t && t.Count == 3)
                    tf.localPosition = new Vector3(-t[0].Value<float>(), t[1].Value<float>(), t[2].Value<float>());
                if (n["rotation"] is JArray r && r.Count == 4)
                    tf.localRotation = new Quaternion(r[0].Value<float>(), -r[1].Value<float>(), -r[2].Value<float>(), r[3].Value<float>());
                if (n["scale"] is JArray s && s.Count == 3)
                    tf.localScale = new Vector3(s[0].Value<float>(), s[1].Value<float>(), s[2].Value<float>());
            }

            if (n["mesh"] != null)
            {
                int mi = n.Value<int>("mesh");
                var mf = nodeGos[ni].AddComponent<MeshFilter>();
                mf.sharedMesh = unityMeshes[mi];
                var mr = nodeGos[ni].AddComponent<MeshRenderer>();
                mr.sharedMaterial = meshMatMap[mi];
                rendererCount++;

                var b = mr.bounds;
                if (!boundsInit) { worldBounds = b; boundsInit = true; }
                else worldBounds.Encapsulate(b);
            }
        }

        string prefabPath = $"{PrefabDir}/{targetName}.prefab";
        PrefabUtility.SaveAsPrefabAsset(rootGo, prefabPath);
        UnityEngine.Object.DestroyImmediate(rootGo);
        AssetDatabase.SaveAssets();

        sw.Stop();

        // 9. 写出结构化导入摘要与绕序审计报告
        var summary = new
        {
            targetName,
            sourceGlb = glbPath,
            prefabPath,
            elapsedSeconds = Math.Round(sw.Elapsed.TotalSeconds, 2),
            nodes = nodes.Count,
            meshes = meshes.Count,
            renderers = rendererCount,
            triangles = totalTriangles,
            vertices = totalVertices,
            materialsCreated = matMapNormal.Count + matMapVc.Count,
            texturesNewFiles = texCreatedCount,
            texturesDeduplicatedReused = texReusedCount,
            uniqueTextureSlots = texRequests.Count,
            tangentsGeneratedMeshes = meshHasNormalMap.Count(x => x),
            windingMismatchTriangles = totalWindingMismatch,
            windingMismatchMeshes = windingRecords.Count,
            unityBoundsMin = new[] { worldBounds.min.x, worldBounds.min.y, worldBounds.min.z },
            unityBoundsMax = new[] { worldBounds.max.x, worldBounds.max.y, worldBounds.max.z }
        };
        File.WriteAllText(Path.Combine(LogDir, $"import-{targetName}.json"),
            JsonConvert.SerializeObject(summary, Formatting.Indented), Encoding.UTF8);

        if (windingRecords.Count > 0)
        {
            var byMat = windingRecords
                .GroupBy(r => new { r.materialName, r.alphaMode, r.doubleSided, r.hasColor0 })
                .Select(g => new
                {
                    g.Key.materialName,
                    g.Key.alphaMode,
                    g.Key.doubleSided,
                    g.Key.hasColor0,
                    meshCount = g.Count(),
                    mismatchTris = g.Sum(x => x.mismatchTris),
                    totalTris = g.Sum(x => x.totalTris),
                    sampleNodes = g.Take(5).Select(x => x.nodeName).ToArray()
                })
                .OrderByDescending(x => x.mismatchTris)
                .ToArray();

            var windingReport = new
            {
                targetName,
                totalMismatchTriangles = totalWindingMismatch,
                affectedMeshes = windingRecords.Count,
                groupedByMaterial = byMat,
                topMeshes = windingRecords.OrderByDescending(r => r.mismatchTris).Take(30).ToArray()
            };
            File.WriteAllText(Path.Combine(LogDir, $"winding-audit-{targetName}.json"),
                JsonConvert.SerializeObject(windingReport, Formatting.Indented), Encoding.UTF8);
        }

        Debug.Log($"[TokyoGlbImporter] === Done {targetName}: {meshes.Count} meshes, {totalTriangles} tris, " +
                  $"mats={matMapNormal.Count + matMapVc.Count}, texNew={texCreatedCount}, texReused={texReusedCount}, " +
                  $"windingMM={totalWindingMismatch} in {sw.Elapsed.TotalSeconds:F1}s ===");
    }

    static void VerifyProbeAssets()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== WP-06B-1 Probe Asset Verification ===");
        foreach (var name in new[] { "Probe2026", "Probe2126", "ProbeFeatures" })
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{name}.prefab");
            if (pf == null) { sb.AppendLine($"FAIL: missing prefab {name}"); continue; }
            var mrs = pf.GetComponentsInChildren<MeshRenderer>(true);
            int nullMeshes = 0, nullMats = 0, withTangents = 0, withVc = 0, dsCount = 0, cutoutCount = 0, blendCount = 0, msTexCount = 0;
            foreach (var mr in mrs)
            {
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) { nullMeshes++; continue; }
                if (mf.sharedMesh.tangents != null && mf.sharedMesh.tangents.Length > 0) withTangents++;
                if (mf.sharedMesh.colors != null && mf.sharedMesh.colors.Length > 0) withVc++;
                var m = mr.sharedMaterial;
                if (m == null) { nullMats++; continue; }
                if (m.shader.name.Contains("Cutout")) cutoutCount++;
                if (m.shader.name.Contains("Transparent")) blendCount++;
                if (m.HasProperty("_Cull") && m.GetFloat("_Cull") < 0.5f) dsCount++;
                if (m.HasProperty("_UseMetallicGlossMap") && m.GetFloat("_UseMetallicGlossMap") > 0.5f) msTexCount++;
            }
            sb.AppendLine($"[{name}] renderers={mrs.Length} nullMeshes={nullMeshes} nullMats={nullMats} " +
                          $"tangents={withTangents} vertexColor={withVc} doubleSided={dsCount} cutout={cutoutCount} blend={blendCount} msTex={msTexCount}");
        }
        File.WriteAllText(Path.Combine(LogDir, "probe-verification.txt"), sb.ToString(), Encoding.UTF8);
        Debug.Log(sb.ToString());
    }

    // ---- 二进制 Accessor 读取器 ----
    static Vector3[] ReadVec3(JArray accessors, JArray bufferViews, byte[] bin, int accIdx)
    {
        var acc = (JObject)accessors[accIdx];
        var bv = (JObject)bufferViews[acc.Value<int>("bufferView")];
        int count = acc.Value<int>("count");
        int off = (bv.Value<int?>("byteOffset") ?? 0) + (acc.Value<int?>("byteOffset") ?? 0);
        int stride = bv.Value<int?>("byteStride") ?? 12;
        var arr = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            int p = off + i * stride;
            arr[i] = new Vector3(
                BitConverter.ToSingle(bin, p),
                BitConverter.ToSingle(bin, p + 4),
                BitConverter.ToSingle(bin, p + 8));
        }
        return arr;
    }

    static Vector2[] ReadVec2(JArray accessors, JArray bufferViews, byte[] bin, int accIdx)
    {
        var acc = (JObject)accessors[accIdx];
        var bv = (JObject)bufferViews[acc.Value<int>("bufferView")];
        int count = acc.Value<int>("count");
        int off = (bv.Value<int?>("byteOffset") ?? 0) + (acc.Value<int?>("byteOffset") ?? 0);
        int stride = bv.Value<int?>("byteStride") ?? 8;
        var arr = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            int p = off + i * stride;
            arr[i] = new Vector2(BitConverter.ToSingle(bin, p), BitConverter.ToSingle(bin, p + 4));
        }
        return arr;
    }

    static Color[] ReadColors(JArray accessors, JArray bufferViews, byte[] bin, int accIdx)
    {
        var acc = (JObject)accessors[accIdx];
        var bv = (JObject)bufferViews[acc.Value<int>("bufferView")];
        int count = acc.Value<int>("count");
        int compType = acc.Value<int>("componentType");
        string type = acc.Value<string>("type");
        int comps = type == "VEC4" ? 4 : 3;
        int elemSize = compType == 5126 ? 4 : compType == 5123 ? 2 : 1;
        int off = (bv.Value<int?>("byteOffset") ?? 0) + (acc.Value<int?>("byteOffset") ?? 0);
        int stride = bv.Value<int?>("byteStride") ?? (comps * elemSize);
        var arr = new Color[count];
        for (int i = 0; i < count; i++)
        {
            int p = off + i * stride;
            float r = ReadColorComp(bin, p, compType);
            float g = ReadColorComp(bin, p + elemSize, compType);
            float b = ReadColorComp(bin, p + elemSize * 2, compType);
            float a = comps == 4 ? ReadColorComp(bin, p + elemSize * 3, compType) : 1f;
            // glTF COLOR_0 is linear -> convert RGB to sRGB for Unity Built-in vertex color
            arr[i] = new Color(Mathf.LinearToGammaSpace(r), Mathf.LinearToGammaSpace(g), Mathf.LinearToGammaSpace(b), a);
        }
        return arr;
    }

    static float ReadColorComp(byte[] bin, int p, int compType)
    {
        if (compType == 5126) return BitConverter.ToSingle(bin, p);
        if (compType == 5123) return BitConverter.ToUInt16(bin, p) / 65535f;
        return bin[p] / 255f;
    }

    static int[] ReadIndices(JArray accessors, JArray bufferViews, byte[] bin, int accIdx)
    {
        var acc = (JObject)accessors[accIdx];
        var bv = (JObject)bufferViews[acc.Value<int>("bufferView")];
        int count = acc.Value<int>("count");
        int compType = acc.Value<int>("componentType");
        int off = (bv.Value<int?>("byteOffset") ?? 0) + (acc.Value<int?>("byteOffset") ?? 0);
        var arr = new int[count];
        if (compType == 5125) // UNSIGNED_INT
        {
            for (int i = 0; i < count; i++) arr[i] = (int)BitConverter.ToUInt32(bin, off + i * 4);
        }
        else if (compType == 5123) // UNSIGNED_SHORT
        {
            for (int i = 0; i < count; i++) arr[i] = BitConverter.ToUInt16(bin, off + i * 2);
        }
        else // UNSIGNED_BYTE
        {
            for (int i = 0; i < count; i++) arr[i] = bin[off + i];
        }
        return arr;
    }

    static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var sb = new StringBuilder(name.Length);
        foreach (var c in name)
            sb.Append(Array.IndexOf(invalid, c) >= 0 || c == ' ' ? '_' : c);
        var res = sb.ToString();
        return res.Length > 40 ? res.Substring(0, 40) : res;
    }
}
