// V4.5 continuous evidence: scripted Editor capture of walk, train arrival, rain/puddles and the full 14.65s transit.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TokyoPlatform.Udon;

public static class V45Sequence
{
    const string Scene = "Assets/TokyoPlatform/Astra02Candidate/Candidate.unity";
    static string root = @"E:\TokyoPlatformXR";
    static string outDir;
    static Camera cam;
    static TokyoEraController era;
    static StationEnvironmentController env;
    static StationTrainController train;
    static int W = 960, H = 540;

    static void Log(string s) { Debug.Log("V45 VRC SEQ " + s); }

    static void Shoot(string file)
    {
        var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 2);
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        try
        {
            cam.targetTexture = rt;
            cam.Render(); cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0, false); tex.Apply(false, false);
            File.WriteAllBytes(Path.Combine(outDir, file + ".png"), tex.EncodeToPNG());
        }
        finally
        {
            cam.targetTexture = null; RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(rt); UnityEngine.Object.DestroyImmediate(tex);
        }
    }

    static void Pose(Vector3 p, Vector3 look) { cam.transform.position = p; cam.transform.LookAt(look, Vector3.up); }

    public static void Run()
    {
        outDir = Path.Combine(root, "builds/V4.5-VRC/sequence");
        Directory.CreateDirectory(outDir);
        EditorSceneManager.OpenScene(Scene);
        era = UnityEngine.Object.FindObjectOfType<TokyoEraController>();
        env = UnityEngine.Object.FindObjectOfType<StationEnvironmentController>();
        train = UnityEngine.Object.FindObjectOfType<StationTrainController>();
        if (!era || !env) throw new Exception("VRC scene controllers missing");
        Shader.SetGlobalVector("_UdonTPCine", new Vector4(1f, 0f, 0f, 0f));

        var go = new GameObject("V45 sequence camera");
        cam = go.AddComponent<Camera>();
        cam.enabled = false; cam.nearClipPlane = .045f; cam.farClipPlane = 500f;
        cam.fieldOfView = 61f; cam.aspect = (float)W / H; cam.allowHDR = false; cam.allowMSAA = true;
        cam.clearFlags = CameraClearFlags.Skybox;
        if (cam.GetComponent<AudioListener>()) UnityEngine.Object.DestroyImmediate(cam.GetComponent<AudioListener>());

        if (train && train.trainRoot)
        {
            train.trainRoot.gameObject.SetActive(true);
            train.trainRoot.position = new Vector3(5.99f, 0f, 116f);
            if (train.doorsLeft) train.doorsLeft.localPosition = new Vector3(0, 0, -0.62f);
            if (train.doorsRight) train.doorsRight.localPosition = new Vector3(0, 0, 0.62f);
        }

        // 1) Continuous platform walk (2026 dusk): fixed-height eye movement along the platform.
        Astra02Render.SetEnv(era, env, false, 0, Vector4.zero, Vector4.zero);
        for (int i = 0; i < 12; i++)
        {
            float z = Mathf.Lerp(29f, -7f, i / 11f);
            Pose(new Vector3(-2.36f, 1.563f, z), new Vector3(-2.0f, 1.45f, z - 15f));
            Shoot($"walk-{i:000}");
        }
        Log("walk 12");

        // 2) Chuo Rapid arrival, stop and door opening (2026).
        Astra02Render.SetEnv(era, env, false, 0, Vector4.zero, Vector4.zero);
        float[] tz = { 360f, 290f, 230f, 175f, 136f, 120f, 116f, 116f, 116f };
        float[] door = { 0f, 0f, 0f, 0f, 0f, 0f, 0f, .45f, 1f };
        for (int i = 0; i < tz.Length; i++)
        {
            if (train && train.trainRoot) train.trainRoot.position = new Vector3(5.99f, 0f, tz[i]);
            if (train && train.doorsLeft) train.doorsLeft.localPosition = new Vector3(0, 0, -0.62f * door[i]);
            if (train && train.doorsRight) train.doorsRight.localPosition = new Vector3(0, 0, 0.62f * door[i]);
            Pose(new Vector3(-2.36f, 1.563f, 10.26f), new Vector3(5.8f, 1.28f, 9.2f));
            Shoot($"train-{i:000}");
        }
        Log("train 9");

        // 3) Rain on the 2026 platform with active puddle plane.
        Astra02Render.SetEnv(era, env, false, 1, Vector4.zero, Vector4.zero);
        if (train && train.trainRoot) train.trainRoot.position = new Vector3(5.99f, 0f, 116f);
        for (int i = 0; i < 10; i++)
        {
            float z = Mathf.Lerp(14.2f, 8.8f, i / 9f);
            Pose(new Vector3(-2.45f, 1.52f, z), new Vector3(-1.85f, .15f, z - 4.2f));
            Shoot($"rain-{i:000}");
        }
        Log("rain 10");

        // 4) Full 14.65s time transit: same clock, eclipse disk/night/wave as the Udon timeline, era swap at collapse.
        if (train && train.trainRoot) train.trainRoot.gameObject.SetActive(false);
        Vector3 axis = new Vector3(-.88f, 0f, -.48f).normalized;
        for (int i = 0; i <= 98; i++)
        {
            float t = 14.65f * i / 98f;
            float night = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(12.17f, 12.99f, t));
            float disk = (t > 2f && t < 11f) ? 1f : 0f;
            float u = Mathf.InverseLerp(12.15f, 14.65f, t);
            float wave = 67f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(11.91f, 14.65f, t));
            var e = new Vector4(night, disk, t, 10.26f);
            var w = new Vector4(axis.x, -2.36f, axis.z, wave);
            Astra02Render.SetEnv(era, env, t >= 12.15f, 0, e, w);
            Pose(new Vector3(-3.12f, 1.55f, -32f), new Vector3(-11.92f, 4.65f, -36.8f));
            Shoot($"eclipse-{i:000}");
        }
        Log("eclipse 99");

        Shader.SetGlobalVector("_UdonTPEvent", Vector4.zero);
        Shader.SetGlobalVector("_UdonTPWave", Vector4.zero);
        Shader.SetGlobalVector("_UdonTPWeather", Vector4.zero);
        UnityEngine.Object.DestroyImmediate(go);
        Log("DONE " + outDir);
    }
}
