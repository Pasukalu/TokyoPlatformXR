// WP-06B 探针：反射枚举 VRChat SDK 编辑器程序集中的构建相关 API。
// 仅用于开发期探测，不参与运行时；可随时删除。
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class WP06BProbeSdkApi
{
    public static void Run()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("# VRChat SDK 构建 API 探针");
        sb.AppendLine("生成时间: " + DateTime.Now.ToString("o"));
        sb.AppendLine("Unity: " + Application.unityVersion);
        sb.AppendLine();

        Assembly[] asms;
        try { asms = AppDomain.CurrentDomain.GetAssemblies(); }
        catch (Exception e) { sb.AppendLine("枚举程序集失败: " + e); asms = new Assembly[0]; }

        sb.AppendLine("## 相关程序集");
        foreach (var a in asms)
        {
            var n = a.GetName().Name;
            if (n.IndexOf("VRC", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Udon", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                sb.AppendLine("- " + n + "  (" + a.Location + ")");
            }
        }
        sb.AppendLine();

        sb.AppendLine("## 含 Build/Sdk/ControlPanel 的类型及其公开/非公开静态成员");
        foreach (var a in asms)
        {
            Type[] types;
            try { types = a.GetTypes(); }
            catch (ReflectionTypeLoadException rtle) { types = rtle.Types.Where(t => t != null).ToArray(); }
            catch { continue; }

            foreach (var t in types)
            {
                if (t == null) continue;
                var full = t.FullName ?? t.Name;
                bool interesting =
                    full.IndexOf("Builder", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    full.IndexOf("ControlPanel", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    full.IndexOf("Exporter", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    full.IndexOf("SceneDescriptor", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!interesting) continue;

                sb.AppendLine();
                sb.AppendLine("### " + full + "   [" + a.GetName().Name + "]");
                const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic |
                                       BindingFlags.Static | BindingFlags.Instance |
                                       BindingFlags.DeclaredOnly;
                foreach (var m in t.GetMethods(F).OrderBy(m => m.Name))
                {
                    if (m.Name.StartsWith("<") || m.Name.StartsWith("get_") || m.Name.StartsWith("set_")) continue;
                    var ps = string.Join(", ", m.GetParameters().Select(p => p.ParameterType.Name + " " + p.Name));
                    sb.AppendLine("  M " + (m.IsStatic ? "static " : "") + m.ReturnType.Name + " " + m.Name + "(" + ps + ")");
                }
                foreach (var f in t.GetFields(F).OrderBy(f => f.Name))
                {
                    sb.AppendLine("  F " + (f.IsStatic ? "static " : "") + f.FieldType.Name + " " + f.Name);
                }
                foreach (var p in t.GetProperties(F).OrderBy(p => p.Name))
                {
                    sb.AppendLine("  P " + p.PropertyType.Name + " " + p.Name);
                }
            }
        }

        var path = @"E:\TokyoPlatformXR\logs\WP-06B\probe-sdk-api.md";
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
        System.IO.File.WriteAllText(path, sb.ToString());
        Debug.Log("[WP06B] 探针输出: " + path);
        EditorApplication.Exit(0);
    }
}
