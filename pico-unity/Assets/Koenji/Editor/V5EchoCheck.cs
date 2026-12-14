// V5.1: verify the Ring of Echoes -> true ending -> persistence path in PlayMode (no physical touch needed).
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Koenji.Editor
{
    [InitializeOnLoad]
    public static class V5EchoCheck
    {
        const string Key = "Koenji.V5Echo.Running";
        const string OutDir = @"E:\TokyoPlatformXR\builds\Tide";
        static int step, frame, route;
        static float after;
        public static void ArtProof() {
            TideAtelier.Proof();
            try { GrovePress.Bake(); SessionState.SetBool("Koenji.Tide.GroveProof",true); }
            catch(Exception e) { Debug.LogWarning("GROVE not baked "+e); }
            Start();
        }
        static double from;
        static V5EchoCheck() { EditorApplication.update += Tick; }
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
                if (!file.StartsWith("Title") && !file.StartsWith("Journal")) {
                    t.position = g.PostOffice.transform.TransformPoint(new Vector3(.02f,1.56f,-2.06f));
                    t.rotation = Quaternion.LookRotation(g.PostOffice.transform.TransformPoint(new Vector3(0,1.52f,0)) - t.position);
                }
                cam.fieldOfView = file.StartsWith("Title")?61:47; cam.targetTexture = rt;
                if(file.StartsWith("Title")) g.CheckPlaceStart(); Canvas.ForceUpdateCanvases(); cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1440, 810), 0, 0, false); tex.Apply(false, false);
                File.WriteAllBytes(Path.Combine(OutDir, file + ".png"), tex.EncodeToPNG());
                Debug.Log("V5 ECHO SHOT " + file);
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
                if (EditorApplication.timeSinceStartup - from > 120) throw new TimeoutException("echo check timeout");
                if (!EditorApplication.isPlaying || EditorApplication.isCompiling || Time.frameCount < frame) return;
                var g = Object.FindFirstObjectByType<StationGame>(); if (!g || !g.Ready) return;
                if (Time.time<after) return;
                var post=g.PostOffice;
                if(!post)throw new Exception("Missing prefab");
                frame=Time.frameCount+2; after=Time.time+.58f;
                switch(step++) {
                    case 0: g.CheckStartChoose(); break;
                    case 1: Shot(g,"Title"); g.CheckEchoRing();
                        if(!g.Place(post.transform.TransformPoint(new Vector3(0,0,-2.06f))))throw new Exception("Approach blocked");
                        break;
                    case 2:
                        if (post.page!=2)throw new Exception("Not on Mio letter "+post.page);
                        g.Touch(post.center); after=Time.time+1.45f;break;
                    case 3:
                        if(post.page!=3 || !post.waves.enabled || !post.wheels.enabled || post.center.enabled)throw new Exception("Reply keys");
                        Shot(g,"Question");g.Touch(route==0?post.waves:post.wheels);after=Time.time+1.33f;break;
                    case 4:
                        if(post.page!=(route==0?4:5))throw new Exception("Incorrect sound");
                        Shot(g,"Boat"+route);g.Touch(post.center);break;
                    case 5:
                        if(post.page<6)throw new Exception("Boat never launched");
                        if(post.page<7){step--;break;}
                        Shot(g,"Welcome"+route);break;
                    case 6:
                        if(post.page<8){step--;break;}
                        if(post.page!=8+route || !g.EchoRingHeard)throw new Exception("Reply did not arrive");
                        Shot(g,"Home"+route); Debug.Log("TIDE DELIVERED route="+route+" heard="+g.EchoRingHeard);break;
                    case 7:
                        if(post.page!=10){step--;break;}
                        g.Touch(post.center);
                        if(post.page!=1)throw new Exception("Cannot file letter");
                        if(route++==0){step=9;}else{g.CheckPanel(2);for(int i=0;i<4;i++)g.Command(12);}
                        break;
                    case 9: g.Touch(post.center);step=2;break;
                    case 8: Shot(g,"Journal");Debug.Log("TIDE BOTH REPLIES PASS");Finish(0);break;
                }
            }
            catch (Exception e) { Debug.LogException(e); Finish(1); }
        }
        static void Finish(int n) { SessionState.SetBool("Koenji.Tide.GroveProof",false); SessionState.SetBool(Key, false); EditorApplication.Exit(n); }
    }
}
