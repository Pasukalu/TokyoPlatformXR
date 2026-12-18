using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Koenji.Editor
{
    [InitializeOnLoad]
    public static class PlayCheck
    {
        const string Key = "Koenji.Smoke.Running";
        static int step, frame;
        static double from;
        static PlayCheck() { EditorApplication.update += Tick; from = EditorApplication.timeSinceStartup; }
        public static void Start()
        {
            if (!Application.isBatchMode) throw new Exception("请在批处理运行，脚本将退出编辑器。");
            Directory.CreateDirectory(KoenjiBuild.Output);
            EditorSceneManager.OpenScene(StationAssembly.Scene);
            SessionState.SetBool(Key, true); from = EditorApplication.timeSinceStartup;
            EditorApplication.EnterPlaymode();
        }
        static void Check(bool ok, string what)
        {
            if (!ok) throw new Exception(what);
            Debug.Log("KOENJI PASS " + what);
        }
        public static void Capture(StationGame g, string file, Vector3 pos, Vector3 to, bool hud = false)
        {
            var cam = g.view;
            var t = cam.transform; Vector3 p = t.position; Quaternion q = t.rotation;
            var prev = RenderTexture.active; var old = cam.targetTexture; var fov = cam.fieldOfView;
            var rt = RenderTexture.GetTemporary(1440, 810, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 2);
            var tex = new Texture2D(1440, 810, TextureFormat.RGB24, false, false);
            try
            {
                if (!hud) { t.position = pos; t.rotation = Quaternion.LookRotation(to - pos); }
                cam.fieldOfView = 61; cam.targetTexture = rt;
                Canvas.ForceUpdateCanvases();
                cam.Render(); RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
                var captureDir=System.Environment.GetEnvironmentVariable("V55_PROOF_DIR");
                if(string.IsNullOrEmpty(captureDir))captureDir=SessionState.GetString("V55.shots",KoenjiBuild.Output);
                Directory.CreateDirectory(captureDir);
                File.WriteAllBytes(Path.Combine(captureDir,file+".png"),tex.EncodeToPNG());
                var pixels = tex.GetPixels32(); long dark = 0, light = 0, pink = 0;
                foreach (var c in pixels) { if (c.r + c.g + c.b < 40) dark++; if (c.r + c.g + c.b > 755) light++; if (c.r > 242 && c.b > 242 && c.g < 16) pink++; }
                Debug.Log($"KOENJI IMAGE {file} dark={dark} white={light} pink={pink} pixels={pixels.Length}");
                Check(dark < pixels.Length * .99f && pink < 1000, file + " visible");
            }
            finally
            {
                cam.targetTexture = old; RenderTexture.active = prev; cam.fieldOfView = fov;
                t.SetPositionAndRotation(p, q); RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(tex);
            }
        }
        static void Tick()
        {
            if (!SessionState.GetBool(Key, false)) return;
            try
            {
                if (EditorApplication.timeSinceStartup - from > 180) throw new TimeoutException("没有进入稳定播放状态");
                if (!EditorApplication.isPlaying || EditorApplication.isCompiling || Time.frameCount < frame) return;
                var g = Object.FindFirstObjectByType<StationGame>(); if (!g || !g.Ready) return;
                frame = Time.frameCount + 3;
                var p = new Vector3(-2.36f, 1.563f, 10.26f);
                void Shot(string file, Vector3 q) => Capture(g, file, p, q);
                void Tap(string label) => g.Touch(g.FindSite(label));
                switch (step++)
                {
                    case 0:
                        g.SkipStartGate();
                        g.SkipTutorial(true);
                        Check(!g.Future && g.day.activeSelf && !g.ruins.activeSelf, "2026 start");
                        Check(!g.Place(new Vector3(7, 0, 12)) && g.Place(p), "safety + spawn");
                        Check(g.Place(new Vector3(2.21f, 0, 14.46f)), "teleport"); g.Home();
                        g.SetWeather(0); g.CheckHide(); break;
                    case 1:
                        Shot("01-station", new Vector3(-2, 1.45f, -5));
                        Capture(g, "02-roof", new Vector3(-1.6f, 1.563f, 22), new Vector3(0, 4.25f, 15));
                        Shot("03-tactile", new Vector3(-3.06f, 0, 9.05f)); Shot("04-signs", new Vector3(1.5f, 2.45f, 6));
                        // 4-tab JR spatial menu
                        g.CheckPanel(0); break;
                    case 2:
                        Capture(g, "07-board", p, p, true); Check(g.MenuOpen, "menu tab0");
                        g.CheckPanel(2); // Field Guide & Pure Hand Guide tab
                        Capture(g, "13-codex", p, p, true);
                        g.Command(13); // Close
                        // Memory #1: Ticket + Card Reader
                        Tap("Item_Ticket_2026"); Check(g.HasItem, "pickup ticket"); Tap("CardReaderFacility_2026"); g.ResetItems();
                        // Memory #2: Evening Paper
                        Tap("Item_Newspaper_2026"); g.UseItem(); g.ResetItems();
                        // Memory #3: Vending + Sip x2 + Recycle
                        Tap("Btn_Drink_Coffee"); Check(g.HasItem, "vend"); g.UseItem(); g.UseItem(); Tap("RecycleBinInteractive_2026");
                        Check(!g.HasItem && g.Recycled > 0, "recycle");
                        // Memory #6: Origami Crane, #7: Eki Stamp Desk, Umbrella
                        Tap("Prop_OrigamiCrane_2026"); Tap("StationStampDesk_2026"); Tap("Prop_Umbrella_2026");
                        Capture(g, "14-stamp-desk", new Vector3(-1.65f, 1.48f, 17.75f), new Vector3(-0.36f, 0.95f, 16.5f));
                        // Memory #8: Sit on bench while Chuo Rapid stops with open doors!
                        g.CheckTrainAt(15.2f);
                        Tap("Seat_2026_North_West"); Check(g.Sitting, "sit");
                        g.TickAtmosphere(0.1f);
                        Check((g.Memories & 128) != 0, "memory #8 watching rapid");
                        g.Stand(); Check(!g.Sitting, "stand"); g.Home();
                        // Photo shutter verification
                        g.SnapPhotograph(); Check(g.PhotosTaken >= 1, "photo shutter");
                        g.CheckHide(); g.CheckTrainAt(15.2f); break;
                    case 3:
                        Check(g.DoorOpenRatio > 0.9f, "train doors open");
                        Shot("08-rapid-doors", new Vector3(6.5f, 1.26f, 9));
                        g.SetWeather(1); g.TickAtmosphere(0.1f);
                        Shot("10-rain", new Vector3(-2, 1.45f, -5));
                        g.SetWeather(3); g.TickAtmosphere(0.1f);
                        Shot("11-twilight", new Vector3(-2, 1.45f, -5));
                        g.SetWeather(0);
                        // Carry lit Flashlight across the century!
                        Tap("Item_Flashlight"); g.UseItem(); Check(g.TorchLit, "torch on");
                        g.CheckLong(); g.BeginTransit(); g.BeginTransit(); g.TickAtmosphere(4.25f); break;
                    case 4:
                        Check(g.Crossing && !g.Future, "transit single trigger");
                        Capture(g, "09-eclipse", new Vector3(-3.12f, 1.55f, -32), new Vector3(-11.92f, 4.65f, -36.8f));
                        g.TickAtmosphere(11.5f); g.CheckHide(); break;
                    case 5:
                        Check(g.Future && !g.day.activeSelf && g.ruins.activeSelf && !g.Crossing, "2126");
                        Check(g.TorchLit, "torch carried across eras");
                        Shot("05-leaves", new Vector3(-2, 1.45f, -5)); Shot("06-water", new Vector3(-2.1f, 0, 12.7f));
                        // Memory #4: Torch on Rusted Vending
                        Tap("DamagedVendingTrigger"); Check((g.Memories & 8) != 0, "puzzle #4 flashlight rusted vending");
                        g.ResetItems();
                        // Memory #5: Faded Photo, #9: Glass Wind-Chime, #10: Century Time Capsule!
                        Tap("Item_OldPhoto_2126"); g.UseItem();
                        Tap("Prop_WindChime_2126");
                        Tap("Prop_TimeCapsule_2126");
                        g.TickAtmosphere(1.0f); // Let capsule lid hinge open
                        Check(g.Memories == 1023 && g.MemoryCount == 10, "memories 10/10 grand finale");
                        Capture(g, "15-time-capsule", new Vector3(-1.60f, 1.42f, 17.65f), new Vector3(-0.36f, 0.90f, 16.5f));
                        g.CheckPanel(1); break;
                    case 6:
                        Capture(g, "12-memories", p, p, true);
                        g.Command(13);
                        g.BeginTransit(); g.TickAtmosphere(15); break;
                    case 7:
                        Check(!g.Future && g.day.activeSelf, "return to 2026");
                        foreach (var shader in new[] { "Koenji/Sky", "Koenji/Rain", "Koenji/Car", "Koenji/Sign", "Koenji/Sunbeams", "TokyoPlatform/Astra02/Opaque", "TokyoPlatform/Astra02/Cutout", "TokyoPlatform/Astra02/Transparent" })
                        {
                            var sh = Shader.Find(shader); Check(sh && sh.isSupported && !ShaderUtil.ShaderHasError(sh), shader);
                        }
                        Debug.Log("KOENJI PLAY OK"); Finish(0); break;
                }
            }
            catch (Exception e) { Debug.LogException(e); Finish(1); }
        }
        static void Finish(int n) { SessionState.SetBool(Key, false); EditorApplication.Exit(n); }
    }
}
