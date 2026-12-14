using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TokyoPlatform.Udon;

public static class FAST01Sky
{
    public static void Run()
    {
        var sc = EditorSceneManager.OpenScene("Assets/TokyoPlatform/Astra02Candidate/Candidate.unity");
        Setup("Assets/TokyoPlatform/Textures/Sky/FAST01_sunrise.hdr");
        Setup("Assets/TokyoPlatform/Textures/Sky/FAST01_summer.hdr");
        var tex26 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TokyoPlatform/Textures/Sky/FAST01_sunrise.hdr");
        var tex126 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TokyoPlatform/Textures/Sky/FAST01_summer.hdr");
        if (!tex26 || !tex126) throw new System.Exception("HDR missing");
        var sh = Shader.Find("Skybox/Panoramic");
        if (!sh) throw new System.Exception("Skybox/Panoramic missing");
        var mat26 = MaterialOf("FAST01_Sky2026", sh, tex26, 1.0f);
        var mat126 = MaterialOf("FAST01_Sky2126", sh, tex126, 1.05f);
        var c = Object.FindObjectOfType<TokyoEraController>();
        if (!c) throw new System.Exception("controller missing");
        c.skybox2026 = mat26; c.skybox2126 = mat126; EditorUtility.SetDirty(c);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(sc, "Assets/TokyoPlatform/Astra02Candidate/Candidate.unity")) throw new System.Exception("save failed");
        Debug.Log("FAST01 SKY ASSIGNED HDR 2026/2126");
    }

    static void Setup(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!imp) return;
        imp.maxTextureSize = 1024;
        imp.sRGBTexture = false;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
        imp.SaveAndReimport();
    }

    static Material MaterialOf(string name, Shader sh, Texture2D tex, float exposure)
    {
        string path = "Assets/TokyoPlatform/Materials/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat) { mat = new Material(sh) { name = name }; AssetDatabase.CreateAsset(mat, path); }
        mat.SetTexture("_MainTex", tex);
        mat.SetFloat("_Exposure", exposure);
        mat.SetFloat("_Mapping", 1f);
        mat.SetFloat("_ImageType", 0f);
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
