using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TokyoPlatform.Udon;

// V3 VRChat 候选世界 12 机位渲染验证（2026黄昏/2126废墟水潭/带内饰开门列车/细雨/夜景/14.65s日食/纪念章台/百年时间胶囊）。
public static class Astra02Render
{
    class View { public string id; public int era; public float[] p; public float[] q; }
    static string root = @"E:\TokyoPlatformXR";
    static string logDir = Path.Combine(root, "builds/V5-VRC/vrc-shots");
    static Vector3 V(float[] a) => new Vector3(-a[0], a[1], a[2]);

    public static void SetEnv(TokyoEraController c, StationEnvironmentController env, bool future, int weather, Vector4 evt, Vector4 wave)
    {
        c.era2026Root.SetActive(!future);
        c.era2126Root.SetActive(future);
        Vector3 dusk = new Vector3(-0.55f, 0.245f, -0.8f).normalized;
        Vector3 noon = new Vector3(-0.729f, 1.0f, 0.534f).normalized;
        Vector3 sunDir = future ? noon : dusk;

        float overcast = weather == 1 ? 1f : (weather == 2 ? 0.35f : 0f);
        float rain = weather == 1 ? 1f : 0f;
        float twilight = weather == 3 ? 1f : 0f;
        float mist = weather == 2 ? 1f : 0f;

        Shader.SetGlobalVector("_UdonTPSun", new Vector4(sunDir.x, sunDir.y, sunDir.z, future ? 1f : 0f));
        Shader.SetGlobalVector("_UdonTPWeather", new Vector4(overcast, rain, twilight, mist));
        Shader.SetGlobalVector("_UdonTPEvent", evt);
        Shader.SetGlobalVector("_UdonTPWave", wave);

        if (env && env.sharedSkyMaterial) RenderSettings.skybox = env.sharedSkyMaterial;
        if (env && env.puddlePlane) env.puddlePlane.SetActive(future || weather == 1);
        if (env && env.canopyNightLight) env.canopyNightLight.intensity = (!future && weather == 3) ? 1.45f : (future && weather == 3 ? 0.45f : 0f);

        var l = c.mainDirectionalLight;
        if (l)
        {
            l.transform.rotation = Quaternion.LookRotation(-sunDir);
            Color baseCol = future ? new Color(1f, 0.977f, 0.936f) : new Color(1f, 0.895f, 0.774f);
            if (weather == 1) baseCol = Color.Lerp(baseCol, new Color(0.68f, 0.76f, 0.84f), 0.72f);
            else if (weather == 3) baseCol = new Color(0.36f, 0.46f, 0.72f);
            l.color = baseCol;
            float wScale = weather == 1 ? 0.58f : (weather == 3 ? 0.28f : 1f);
            l.intensity = (future ? 1.56f : 1.76f) * wScale * (1f - 0.96f * evt.x);
            l.shadows = LightShadows.Soft; l.shadowStrength=.76f;
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = weather == 1 ? new Color(0.42f, 0.47f, 0.52f) : (weather == 3 ? new Color(0.09f, 0.11f, 0.19f) : (future ? new Color(0.735f, 0.831f, 0.857f) : new Color(0.895f, 0.762f, 0.654f)));
        RenderSettings.fogDensity = weather == 1 ? 0.0135f : (future ? 0.0085f : 0.0068f);
    }

    static void Shoot(Camera cam, RenderTexture rt, string name, Vector3 pos, Vector3 lookAt)
    {
        cam.transform.position = pos;
        cam.transform.LookAt(lookAt, Vector3.up);
        cam.Render(); cam.Render();
        var img = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        RenderTexture.active = rt;
        img.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); img.Apply();
        var path = Path.Combine(logDir, name + ".png");
        File.WriteAllBytes(path, img.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(img);
        Debug.Log($"V3 VRC SHOT {name} {path}");
    }

    public static void Run()
    {
        bool tide = Environment.GetEnvironmentVariable("V54_TIDE") == "1";
        // V4.5: capture the VRC cinematic tier by default; V45_CINE=0 renders the standard tier for A/B evidence.
        bool cine = Environment.GetEnvironmentVariable("V45_CINE") != "0";
        Shader.SetGlobalVector("_UdonTPCine", new Vector4(cine ? 1f : 0f, 0f, 0f, 0f));
        logDir = Path.Combine(root, tide ? "builds/V5-VRC/v5.4-shots" : (cine ? "builds/V5-VRC/vrc-shots" : "builds/V5-VRC/vrc-shots-standard"));
        Directory.CreateDirectory(logDir);
        EditorSceneManager.OpenScene(tide ? "Assets/Tide/TideCandidate.unity" : "Assets/TokyoPlatform/Astra02Candidate/Candidate.unity");
        var c = UnityEngine.Object.FindObjectOfType<TokyoEraController>();
        var env = UnityEngine.Object.FindObjectOfType<StationEnvironmentController>();
        var train = UnityEngine.Object.FindObjectOfType<StationTrainController>();
        var tidePost = UnityEngine.Object.FindObjectOfType<TidePost>(true);
        if (!c) throw new Exception("TokyoEraController missing");
        var views = Newtonsoft.Json.JsonConvert.DeserializeObject<List<View>>(File.ReadAllText(Path.Combine(root, "tools/wp06r/views.json")));

        var camGo = new GameObject("V3_Camera");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = false; cam.nearClipPlane = .045f; cam.farClipPlane = 500f; cam.fieldOfView = 61f; cam.aspect = 16f / 9f;
        var rt = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 2);
        cam.targetTexture = rt;

        if (train && train.trainRoot)
        {
            train.trainRoot.gameObject.SetActive(true);
            train.trainRoot.position = new Vector3(5.99f, 0f, 116f);
            if (train.doorsLeft) train.doorsLeft.localPosition = new Vector3(0, 0, -0.62f);
            if (train.doorsRight) train.doorsRight.localPosition = new Vector3(0, 0, 0.62f);
        }

        foreach (var v in views)
        {
            bool future = v.era == 2126;
            if (train && train.trainRoot) train.trainRoot.gameObject.SetActive(!future);
            SetEnv(c, env, future, 0, Vector4.zero, Vector4.zero);
            if (tidePost) {
                tidePost.cabinet.gameObject.SetActive(future);
                if (future) tidePost.Pose(1, 0, false, 0);
            }
            Shoot(cam, rt, $"vrc-{v.id}-{(future ? "2126" : "2026")}", V(v.p), V(v.q));
        }

        // V5.4 Tide Post chapter plates (VRC candidate scene, real Udon links).
        if (tidePost)
        {
            SetEnv(c, env, true, 0, Vector4.zero, Vector4.zero);
            if (train && train.trainRoot) train.trainRoot.gameObject.SetActive(false);
            tidePost.cabinet.gameObject.SetActive(true);
            var tr = tidePost.transform;
            Shoot(cam, rt, "tide-01-letter", tr.TransformPoint(new Vector3(-.06f, 1.61f, -2.01f)), tr.TransformPoint(new Vector3(0, 1.515f, 0)));
            tidePost.Pose(3, 2f, false, 0);
            Shoot(cam, rt, "tide-02-question", tr.TransformPoint(new Vector3(-.06f, 1.61f, -2.01f)), tr.TransformPoint(new Vector3(0, 1.515f, 0)));
            tidePost.Pose(4, 2f, false, 0);
            Shoot(cam, rt, "tide-03-sea", tr.TransformPoint(new Vector3(-.06f, 1.61f, -2.01f)), tr.TransformPoint(new Vector3(0, 1.515f, 0)));
            tidePost.Pose(5, 2f, true, 0);
            Shoot(cam, rt, "tide-04-train", tr.TransformPoint(new Vector3(-.06f, 1.61f, -2.01f)), tr.TransformPoint(new Vector3(0, 1.515f, 0)));
            tidePost.Pose(8, 14.3f, false, 0);
            Shoot(cam, rt, "tide-05-reunion", tr.TransformPoint(new Vector3(-.06f, 1.61f, -2.01f)), tr.TransformPoint(new Vector3(0, 1.515f, 0)));
            tidePost.Pose(10, 22f, false, 0);
            Shoot(cam, rt, "tide-06-home", tr.TransformPoint(new Vector3(-.06f, 1.61f, -2.01f)), tr.TransformPoint(new Vector3(0, 1.515f, 0)));
            tidePost.cabinet.gameObject.SetActive(false);
        }

        if (train && train.trainRoot) train.trainRoot.gameObject.SetActive(true);
        SetEnv(c, env, false, 0, Vector4.zero, Vector4.zero);
        Shoot(cam, rt, "vrc-07-train-interior-doors", new Vector3(-2.36f, 1.563f, 10.26f), new Vector3(6.5f, 1.26f, 9f));
        // Reveal freshly stamped red hanko card for close-up inspection
        var desk = GameObject.Find("StationStampDesk_2026");
        if (desk) { var st = desk.transform.Find("StampSheetStamped"); if (st) st.gameObject.SetActive(true); }
        Shoot(cam, rt, "vrc-11-stamp-desk", new Vector3(-1.35f, 1.44f, 17.55f), new Vector3(-0.36f, 0.96f, 16.5f));
        if (desk) { var st = desk.transform.Find("StampSheetStamped"); if (st) st.gameObject.SetActive(false); }

        SetEnv(c, env, false, 1, Vector4.zero, Vector4.zero);
        Shoot(cam, rt, "vrc-08-rain-2026", new Vector3(-2.36f, 1.563f, 10.26f), new Vector3(-2f, 1.45f, -5f));

        SetEnv(c, env, false, 3, Vector4.zero, Vector4.zero);
        Shoot(cam, rt, "vrc-09-twilight-2026", new Vector3(-2.36f, 1.563f, 10.26f), new Vector3(-2f, 1.45f, -5f));

        Vector3 axis = new Vector3(-0.88f, 0f, -0.48f).normalized;
        SetEnv(c, env, false, 0, new Vector4(1f, 1.02f, 4.25f, 10.26f), new Vector4(axis.x, -2.36f, axis.z, 0f));
        Shoot(cam, rt, "vrc-10-eclipse", new Vector3(-3.12f, 1.55f, -32f), new Vector3(-11.92f, 4.65f, -36.8f));

        // 2126 Time Capsule & Wind Chime showcase (open lid + golden ticket visible)
        if (train && train.trainRoot) train.trainRoot.gameObject.SetActive(false);
        SetEnv(c, env, true, 0, Vector4.zero, Vector4.zero);
        var cap = GameObject.Find("Prop_TimeCapsule_2126");
        if (cap)
        {
            var lid = cap.transform.Find("CapsuleLid"); if (lid) lid.localRotation = Quaternion.Euler(-106f, 0f, 0f);
            var gt = cap.transform.Find("GoldenTicketInside"); if (gt) gt.gameObject.SetActive(true);
            var l1 = cap.transform.Find("SealLedLocked"); if (l1) l1.gameObject.SetActive(false);
            var l2 = cap.transform.Find("SealLedOpen"); if (l2) l2.gameObject.SetActive(true);
        }
        Shoot(cam, rt, "vrc-12-time-capsule-2126", new Vector3(-1.35f, 1.40f, 17.55f), new Vector3(-0.36f, 0.85f, 16.5f));
        if (cap)
        {
            var lid = cap.transform.Find("CapsuleLid"); if (lid) lid.localRotation = Quaternion.identity;
            var gt = cap.transform.Find("GoldenTicketInside"); if (gt) gt.gameObject.SetActive(false);
            var l1 = cap.transform.Find("SealLedLocked"); if (l1) l1.gameObject.SetActive(true);
            var l2 = cap.transform.Find("SealLedOpen"); if (l2) l2.gameObject.SetActive(false);
        }

        Shader.SetGlobalVector("_UdonTPEvent", Vector4.zero);
        Shader.SetGlobalVector("_UdonTPWave", Vector4.zero);
        Shader.SetGlobalVector("_UdonTPWeather", Vector4.zero);
        cam.targetTexture = null; RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(rt);
        UnityEngine.Object.DestroyImmediate(camGo);
        Debug.Log("V3 VRC RENDER DONE");
    }
}
