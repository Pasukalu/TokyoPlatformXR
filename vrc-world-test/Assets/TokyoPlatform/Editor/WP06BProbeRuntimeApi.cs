// WP-06B 探针 2：反射导出运行时组件 API（VRCPlayerApi / VRCStation / UdonSharpBehaviour 等）。
// 仅用于开发期确认 API 签名，不参与运行时。
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class WP06BProbeRuntimeApi
{
    static readonly string[] Targets = {
        "VRC.SDKBase.VRCPlayerApi",
        "VRC.SDK3.Components.VRCStation",
        "VRC.SDK3.Components.VRCObjectSync",
        "VRC.SDKBase.VRCStation",
        "VRC.SDKBase.Networking",
        "UdonSharp.UdonSharpBehaviour",
        "VRC.SDK3.Components.VRCSpatialAudioSource",
        "VRC.SDKBase.VRC_Pickup",
        "VRC.SDK3.Components.VRCUiShape",
        "VRC.SDKBase.VRC_AvatarPedestal",
        "VRC.SDK3.Components.VRCMirrorReflection",
    };

    public static void Run()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("# VRChat 运行时 API 探针");
        sb.AppendLine("生成时间: " + DateTime.Now.ToString("o"));
        sb.AppendLine("Unity: " + Application.unityVersion);
        sb.AppendLine();

        const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic |
                               BindingFlags.Static | BindingFlags.Instance |
                               BindingFlags.DeclaredOnly;

        foreach (var name in Targets)
        {
            Type t = null;
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                t = a.GetType(name, false);
                if (t != null) break;
            }
            sb.AppendLine();
            if (t == null) { sb.AppendLine("## " + name + "  —— 未找到"); continue; }

            sb.AppendLine("## " + t.FullName + "   [" + t.Assembly.GetName().Name + "]");
            sb.AppendLine("  baseType: " + (t.BaseType == null ? "(none)" : t.BaseType.FullName));
            sb.AppendLine("  isPublic: " + t.IsPublic + "  isAbstract: " + t.IsAbstract);

            foreach (var m in t.GetMethods(F).OrderBy(m => m.Name))
            {
                if (m.Name.StartsWith("<")) continue;
                if (m.Name.StartsWith("get_") || m.Name.StartsWith("set_")) continue;
                var ps = string.Join(", ", m.GetParameters().Select(p => p.ParameterType.Name + " " + p.Name));
                sb.AppendLine("  M " + (m.IsStatic ? "static " : "") + (m.IsVirtual ? "virtual " : "")
                              + m.ReturnType.Name + " " + m.Name + "(" + ps + ")");
            }
            foreach (var p in t.GetProperties(F).OrderBy(p => p.Name))
                sb.AppendLine("  P " + p.PropertyType.Name + " " + p.Name);
            foreach (var f in t.GetFields(F).OrderBy(f => f.Name))
                sb.AppendLine("  F " + (f.IsStatic ? "static " : "") + f.FieldType.Name + " " + f.Name);
            foreach (var e in t.GetEvents(F).OrderBy(e => e.Name))
                sb.AppendLine("  E " + e.EventHandlerType.Name + " " + e.Name);
        }

        // UdonSharp 特性类型
        sb.AppendLine();
        sb.AppendLine("## UdonSharp 特性");
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] types;
            try { types = a.GetTypes(); }
            catch (ReflectionTypeLoadException rtle) { types = rtle.Types.Where(x => x != null).ToArray(); }
            catch { continue; }
            foreach (var t in types)
            {
                if (t == null || !t.IsClass) continue;
                if (t.Name.IndexOf("Udon", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (!t.Name.EndsWith("Attribute", StringComparison.Ordinal)) continue;
                sb.AppendLine("  " + t.FullName + "  [" + a.GetName().Name + "]");
            }
        }

        var path = @"E:\TokyoPlatformXR\logs\WP-06B\probe-runtime-api.md";
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
        System.IO.File.WriteAllText(path, sb.ToString());
        Debug.Log("[WP06B] 运行时探针输出: " + path);
        EditorApplication.Exit(0);
    }
}
