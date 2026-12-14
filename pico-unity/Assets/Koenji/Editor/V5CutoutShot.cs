// V5.1: visual LOD comparison for 2126 Cutout foliage (32m cull vs probe-off vs 14m/8m cull).
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Koenji.Editor
{
    [InitializeOnLoad]
    public static class V5CutoutShot
    {
        const string Key = "Koenji.V5Cutout.Running";
        const string OutDir = @"E:\TokyoPlatformXR\builds\V5-PICO\cutout";
        static int step, frame;
        static double from;
        static V5CutoutShot() { EditorApplication.update += Tick; }
        public static void Start()
        {
            if (!Application.isBatchMode) throw new Exception("Batch mode only");
            Directory.CreateDirectory(OutDir);
            EditorSceneManager.OpenScene(StationAssembly.Scene);
            SessionState.SetBool(Key, true); from = EditorApplication.timeSinceStartup;
            EditorApplication.EnterPlaymode();
        }
        static void Shot(StationGame g, string file, Vector3 pos, Vector3 look)
        {
            var cam = g.view; var t = cam.transform; Vector3 op = t.position; Quaternion oq = t.rotation;
            var prev = RenderTexture.active; var old = cam.targetTexture; float fov = cam.fieldOfView;
            var rt = RenderTexture.GetTemporary(1440, 810, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 2);
            var tex = new Texture2D(1440, 810, TextureFormat.RGB24, false);
            try
            {
                g.CheckHide();
                t.position = pos; t.rotation = Quaternion.LookRotation(look - pos);
                cam.fieldOfView = 61; cam.targetTexture = rt;
                g.CheckPlaceStart(); Canvas.ForceUpdateCanvases(); cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1440, 810), 0, 0, false); tex.Apply(false, false);
                File.WriteAllBytes(Path.Combine(OutDir, file + ".png"), tex.EncodeToPNG());
                Debug.Log("V5 CUTOUT SHOT " + file);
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
                if (EditorApplication.timeSinceStartup - from > 150) throw new TimeoutException("cutout shots timeout");
                if (!EditorApplication.isPlaying || EditorApplication.isCompiling || Time.frameCount < frame) return;
                var g = Object.FindFirstObjectByType<StationGame>(); if (!g || !g.Ready) return;
                frame = Time.frameCount + 5;
                Vector3 p = new Vector3(-2.36f, 1.563f, 10.26f);
                switch (step++)
                {
                    case 0: g.CheckStartChoose(); break;
                    case 1: g.SkipStartGate(); g.SkipTutorial(true); g.CheckEra(2126); break;
                    case 2: Shot(g, "2126-cull32-spawn", p, new Vector3(-2f, 1.45f, -5f)); break;
                    case 3: Shot(g, "2126-cull32-mid", new Vector3(-2.36f, 1.563f, 6.6f), new Vector3(-2f, 1.45f, -6f)); break;
                    case 4: g.CheckProbeOn(); break;
                    case 5: Shot(g, "2126-cutout-off-spawn", p, new Vector3(-2f, 1.45f, -5f)); break;
                    case 6: g.CheckCutoutDist(14f); break;
                    case 7: Shot(g, "2126-cull14-spawn", p, new Vector3(-2f, 1.45f, -5f)); break;
                    case 8: g.CheckCutoutDist(8f); break;
                    case 9: Shot(g, "2126-cull8-spawn", p, new Vector3(-2f, 1.45f, -5f)); break;
                    case 10: Debug.Log("V5 CUTOUT SHOTS OK"); Finish(0); break;
                }
            }
            catch (Exception e) { Debug.LogException(e); Finish(1); }
        }
        static void Finish(int n) { SessionState.SetBool(Key, false); EditorApplication.Exit(n); }
    }
}
