using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDKBase.Editor;

// FAST-01: 用官方 SDK 实际构建/测试流程的异步完成回调和回调等待，
// 不再在 RunExportSceneResource 返回后立即 -quit 终止 Unity。
public static class Astra02Build
{
    const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static double start;
    static bool done;
    static int exitCode = 3;
    static string output;
    static string scene = "Assets/TokyoPlatform/Astra02Candidate/Candidate.unity";
    static string logPath = @"E:\TokyoPlatformXR\logs\V2-VRC\vrc-build.log";
    static string outPath = @"E:\TokyoPlatformXR\builds\V2-VRC\TokyoPlatform-V2-final.vrcw";

    public static void Run()
    {
        var args = Environment.GetCommandLineArgs();
        // V5.4: prevent the legacy builder from silently packaging the old V5.2 scene for the Tide chapter.
        // Use TideBuild.Run (Assets/Tide/TideCandidate.unity) for V5.4; pass -astraOld only to reproduce V5.2.
        if (Array.IndexOf(args, "-astraOld") < 0 && scene.Contains("Astra02Candidate/Candidate.unity"))
            throw new Exception("Legacy V5.2 builder guard: use TideBuild.Run for V5.4 TideCandidate; pass -astraOld for V5.2 evidence.");
        int i = Array.IndexOf(args, "-astraFormal");
        if (i >= 0) scene = "Assets/TokyoPlatform/Scenes/TokyoPlatformXR.unity";
        int j = Array.IndexOf(args, "-astraLog");
        if (j >= 0 && j + 1 < args.Length) logPath = args[j + 1];
        int k = Array.IndexOf(args, "-astraOut");
        if (k >= 0 && k + 1 < args.Length) outPath = args[k + 1];
        Directory.CreateDirectory(Path.GetDirectoryName(logPath));
        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
        start = EditorApplication.timeSinceStartup;
        File.AppendAllText(logPath, $"[{DateTime.Now:O}] FAST01 build start scene={scene}\n");
        try
        {
            EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
            var t = typeof(VRC_SdkBuilder);
            t.GetMethod("ClearCallbacks", All).Invoke(null, null);
            var successType = typeof(EventHandler<>).MakeGenericType(typeof(ValueTuple<string, string>));
            var errorType = typeof(EventHandler<>).MakeGenericType(typeof(string));
            var onSuccess = Delegate.CreateDelegate(successType, typeof(Astra02Build).GetMethod(nameof(OnSuccess), All));
            var onError = Delegate.CreateDelegate(errorType, typeof(Astra02Build).GetMethod(nameof(OnError), All));
            t.GetMethod("RegisterBuildSuccessCallback", All).Invoke(null, new object[] { onSuccess });
            t.GetMethod("RegisterBuildErrorCallback", All).Invoke(null, new object[] { onError });
            try { t.GetMethod("SetCurrentBuilder", All).Invoke(null, null); }
            catch (Exception e) { File.AppendAllText(logPath, $"SetCurrentBuilder skipped: {e.Message}\n"); }
            VRC_SdkBuilder.shouldBuildUnityPackage = false;
            VRC_SdkBuilder.PreBuildBehaviourPackaging();
            bool started = VRC_SdkBuilder.RunExportSceneResource();
            File.AppendAllText(logPath, $"[{DateTime.Now:O}] RunExportSceneResource={started}\n");
            if (!started) { done = true; exitCode = 4; }
            EditorApplication.update += Tick;
        }
        catch (Exception e)
        {
            File.AppendAllText(logPath, $"[{DateTime.Now:O}] EXCEPTION {e}\n");
            done = true; exitCode = 9;
            EditorApplication.update += Tick;
        }
    }

    public static void OnSuccess(object sender, (string path, string signature) result)
    {
        output = result.path;
        string msg = $"[{DateTime.Now:O}] SUCCESS path={result.path} sig={result.signature}";
        File.AppendAllText(logPath, msg + "\n");
        Debug.Log("[Astra02Build] " + msg);
        try
        {
            if (File.Exists(result.path))
            {
                File.Copy(result.path, outPath, true);
                string cpMsg = $"COPIED {outPath} {new FileInfo(outPath).Length} bytes";
                File.AppendAllText(logPath, cpMsg + "\n");
                Debug.Log("[Astra02Build] " + cpMsg);
            }
        }
        catch (Exception e) { File.AppendAllText(logPath, $"COPY FAILED {e.Message}\n"); Debug.LogError("[Astra02Build] COPY FAILED: " + e.Message); }
        done = true; exitCode = 0;
    }

    public static void OnError(object sender, string error)
    {
        File.AppendAllText(logPath, $"[{DateTime.Now:O}] ERROR {error}\n");
        Debug.LogError("[Astra02Build] ERROR: " + error);
        done = true; exitCode = 5;
    }

    static void Tick()
    {
        if (!done && EditorApplication.timeSinceStartup - start < 300) return;
        if (!done) { File.AppendAllText(logPath, $"[{DateTime.Now:O}] TIMEOUT\n"); exitCode = 3; }
        EditorApplication.update -= Tick;
        File.AppendAllText(logPath, $"[{DateTime.Now:O}] EXIT {exitCode} output={output}\n");
        EditorApplication.Exit(exitCode);
    }
}
