// V5: capture the first-run tutorial cards and verify menu->tutorial transitions in PlayMode.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Koenji.Editor
{
    [InitializeOnLoad]
    public static class V5TutorialShots
    {
        const string Key = "Koenji.V5Tutorial.Running";
        const string OutDir = @"E:\TokyoPlatformXR\builds\V5-PICO\tutorial";
        static int step, frame;
        static double from;
        static V5TutorialShots() { EditorApplication.update += Tick; }
        public static void Start()
        {
            if (!Application.isBatchMode) throw new Exception("Batch mode only");
            Directory.CreateDirectory(OutDir);
            EditorSceneManager.OpenScene(StationAssembly.Scene);
            SessionState.SetBool(Key, true); from = EditorApplication.timeSinceStartup;
            EditorApplication.EnterPlaymode();
        }
        static void Shot(StationGame g, string file)
        {
            var cam = g.view; var t = cam.transform; Vector3 op = t.position; Quaternion oq = t.rotation;
            var prev = RenderTexture.active; var old = cam.targetTexture; float fov = cam.fieldOfView;
            var rt = RenderTexture.GetTemporary(1440, 810, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 2);
            var tex = new Texture2D(1440, 810, TextureFormat.RGB24, false);
            try
            {
                t.position = new Vector3(-2.36f, 1.563f, 10.26f); t.rotation = Quaternion.LookRotation(new Vector3(-2f, 1.45f, -5f) - t.position);
                cam.fieldOfView = 61; cam.targetTexture = rt;
                g.CheckPlaceStart(); g.CheckPlaceGazeChips(); Canvas.ForceUpdateCanvases(); cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1440, 810), 0, 0, false); tex.Apply(false, false);
                File.WriteAllBytes(Path.Combine(OutDir, file + ".png"), tex.EncodeToPNG());
                Debug.Log("V5 TUTORIAL SHOT " + file);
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
                if (EditorApplication.timeSinceStartup - from > 150) throw new TimeoutException("tutorial shots timeout");
                if (!EditorApplication.isPlaying || EditorApplication.isCompiling || Time.frameCount < frame) return;
                var g = Object.FindFirstObjectByType<StationGame>(); if (!g || !g.Ready) return;
                frame = Time.frameCount + 3;
                switch (step++)
                {
                    case 0:
                        g.CheckStartChoose();
                        break;
                    case 1: Shot(g, "00-start"); g.SkipStartGate(); g.SkipTutorial(true); g.StartTutorial(false); break;
                    case 2: Shot(g, "01-welcome"); break;
                    case 3:
                        g.CheckPanel(0); // real menu entry; tutorial step 1 should advance to 2 while menu is open
                        break;
                    case 4: Shot(g, "02-menu-open"); g.Command(13); break; // close menu
                    case 5: Shot(g, "03-teleport-beacon"); g.Place(new Vector3(-2.36f, 0, 7.9f)); break;
                    case 6: g.CheckTutorialSet(3); break;
                    case 7: Shot(g, "04-turn"); g.CheckTutorialSet(4); break;
                    case 8: Shot(g, "05-grab-umbrella"); g.Touch(g.FindSite("Btn_Drink_Coffee")); break;
                    case 9: Shot(g, "06-drop-pill"); g.ResetItems(); g.CheckTutorialSet(6); break;
                    case 10: Shot(g, "07-transit-prompt"); g.CheckTutorialSet(8); break;
                    case 11: Shot(g, "08-journey-begins"); g.SkipTutorial(); break;
                    case 12: Shot(g, "09-hud-objective"); break;
                    case 13: Debug.Log("V5 TUTORIAL SHOTS OK"); Finish(0); break;
                }
            }
            catch (Exception e) { Debug.LogException(e); Finish(1); }
        }
        static void Finish(int n) { SessionState.SetBool(Key, false); EditorApplication.Exit(n); }
    }
}
