using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDKBase.Editor;

// UNITY-XR V5.4: build the real Tide chapter world from Assets/Tide/TideCandidate.unity (never old Candidate.unity).
public static class TideBuild
{
    const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static double start;
    static bool done;
    static int exitCode = 3;
    static string output;
    static string scene = "Assets/Tide/TideCandidate.unity";
    static string logPath = @"E:\TokyoPlatformXR\logs\V5\vrc-v54-build.log";
    static string outPath = @"E:\TokyoPlatformXR\builds\V5-VRC\TokyoPlatform-V5.4.vrcw";

    public static void Run()
    {
        var args = Environment.GetCommandLineArgs();
        int j = Array.IndexOf(args, "-astraLog");
        if (j >= 0 && j + 1 < args.Length) logPath = args[j + 1];
        int k = Array.IndexOf(args, "-astraOut");
        if (k >= 0 && k + 1 < args.Length) outPath = args[k + 1];
        int s = Array.IndexOf(args, "-tideScene");
        if (s >= 0 && s + 1 < args.Length) scene = args[s + 1];
        Directory.CreateDirectory(Path.GetDirectoryName(logPath));
        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
        start = EditorApplication.timeSinceStartup;
        File.AppendAllText(logPath, $"[{DateTime.Now:O}] V5.4 Tide build start scene={scene}\n");
        try
        {
            if (!File.Exists(scene)) throw new Exception("Missing TideCandidate scene: " + scene);
            EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
            var t = typeof(VRC_SdkBuilder);
            t.GetMethod("ClearCallbacks", All).Invoke(null, null);
            var successType = typeof(EventHandler<>).MakeGenericType(typeof(ValueTuple<string, string>));
            var errorType = typeof(EventHandler<>).MakeGenericType(typeof(string));
            var onSuccess = Delegate.CreateDelegate(successType, typeof(TideBuild).GetMethod(nameof(OnSuccess), All));
            var onError = Delegate.CreateDelegate(errorType, typeof(TideBuild).GetMethod(nameof(OnError), All));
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
        Debug.Log("[TideBuild] " + msg);
        try
        {
            if (File.Exists(result.path))
            {
                File.Copy(result.path, outPath, true);
                string cpMsg = $"COPIED {outPath} {new FileInfo(outPath).Length} bytes";
                File.AppendAllText(logPath, cpMsg + "\n");
                Debug.Log("[TideBuild] " + cpMsg);
            }
        }
        catch (Exception e) { File.AppendAllText(logPath, $"COPY FAILED {e.Message}\n"); Debug.LogError("[TideBuild] COPY FAILED: " + e.Message); }
        done = true; exitCode = 0;
    }

    public static void OnError(object sender, string error)
    {
        File.AppendAllText(logPath, $"[{DateTime.Now:O}] ERROR {error}\n");
        Debug.LogError("[TideBuild] ERROR: " + error);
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
