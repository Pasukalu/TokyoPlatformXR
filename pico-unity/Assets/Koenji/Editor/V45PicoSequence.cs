// V4.5 continuous play evidence for PICO: walk, train arrival, rain puddles and the full 14.65s transit.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Koenji.Editor
{
    [InitializeOnLoad]
    public static class V45PicoSequence
    {
        const string Key = "Koenji.V45Sequence.Running";
        const string OutDir = @"E:\TokyoPlatformXR\builds\V4.5-PICO\sequence";
        static int step, frame;
        static double from;

        static V45PicoSequence() { EditorApplication.update += Tick; }

        public static void Start()
        {
            if (!Application.isBatchMode) throw new Exception("Batch mode only");
            Directory.CreateDirectory(OutDir);
            EditorSceneManager.OpenScene(StationAssembly.Scene);
            SessionState.SetBool(Key, true);
            from = EditorApplication.timeSinceStartup;
            EditorApplication.EnterPlaymode();
        }

        static void Capture(StationGame g, string file, Vector3 pos, Vector3 look, int w = 960, int h = 540)
        {
            var cam = g.view;
            var t = cam.transform; Vector3 op = t.position; Quaternion oq = t.rotation;
            var prev = RenderTexture.active; var old = cam.targetTexture; var fov = cam.fieldOfView;
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 2);
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            try
            {
                cam.fieldOfView = 61f;
                t.position = pos; t.rotation = Quaternion.LookRotation(look - pos, Vector3.up);
                Canvas.ForceUpdateCanvases();
                cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false); tex.Apply(false, false);
                File.WriteAllBytes(Path.Combine(OutDir, file + ".png"), tex.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture = old; RenderTexture.active = prev; cam.fieldOfView = fov;
                t.SetPositionAndRotation(op, oq); RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(tex);
            }
        }

        static void Tick()
        {
            if (!SessionState.GetBool(Key, false)) return;
            try
            {
                if (EditorApplication.timeSinceStartup - from > 180) throw new TimeoutException("sequence timeout");
                if (!EditorApplication.isPlaying || EditorApplication.isCompiling || Time.frameCount < frame) return;
                var g = Object.FindFirstObjectByType<StationGame>();
                if (!g || !g.Ready) return;
                frame = Time.frameCount + 3;
                switch (step++)
                {
                    case 0:
                        g.SkipStartGate();
                        g.SkipTutorial(true);
                        g.SetWeather(0); g.CheckHide(); g.Home();
                        Debug.Log("V45 PICO SEQ begin");
                        break;
                    case 1:
                        for (int i = 0; i < 12; i++)
                        {
                            float z = Mathf.Lerp(29f, -7f, i / 11f);
                            Capture(g, $"walk-{i:000}", new Vector3(-2.36f, 1.563f, z), new Vector3(-2.0f, 1.45f, z - 15f));
                        }
                        Debug.Log("V45 PICO SEQ walk 12");
                        break;
                    case 2:
                        float[] tt = { 11.5f, 12.2f, 12.8f, 13.4f, 13.9f, 14.5f, 15.2f, 16.2f, 17.4f };
                        foreach (float t in tt)
                        {
                            g.CheckTrainAt(t);
                            Capture(g, $"train-{Mathf.RoundToInt(t * 10f):000}", new Vector3(-2.36f, 1.563f, 10.26f), new Vector3(6.5f, 1.26f, 9f));
                        }
                        Debug.Log("V45 PICO SEQ train 9");
                        break;
                    case 3:
                        g.SetWeather(1); g.TickAtmosphere(.1f);
                        for (int i = 0; i < 10; i++)
                        {
                            float z = Mathf.Lerp(14.2f, 8.8f, i / 9f);
                            Capture(g, $"rain-{i:000}", new Vector3(-2.45f, 1.52f, z), new Vector3(-1.85f, .15f, z - 4.2f));
                        }
                        g.SetWeather(0); g.CheckLong(); g.BeginTransit();
                        Debug.Log("V45 PICO SEQ rain 10");
                        break;
                    case 4:
                        for (int i = 0; i <= 98; i++)
                        {
                            if (i > 0) g.TickAtmosphere(14.65f / 98f);
                            Capture(g, $"eclipse-{i:000}", new Vector3(-3.12f, 1.55f, -32f), new Vector3(-11.92f, 4.65f, -36.8f));
                        }
                        Debug.Log("V45 PICO SEQ eclipse 99");
                        break;
                    case 5:
                        Debug.Log("V45 PICO SEQUENCE DONE " + OutDir);
                        Finish(0);
                        break;
                }
            }
            catch (Exception e) { Debug.LogException(e); Finish(1); }
        }

        static void Finish(int n)
        {
            SessionState.SetBool(Key, false);
            EditorApplication.Exit(n);
        }
    }
}
