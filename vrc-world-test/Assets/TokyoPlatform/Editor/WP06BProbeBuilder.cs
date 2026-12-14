// WP-06B 探针 3：确认 VRCSdkControlPanel.TryGetBuilder<T> 的泛型约束，
// 以及通过 VRCSdkControlPanelBuilderAttribute 注册的构建器类型。
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class WP06BProbeBuilder
{
    public static void Run()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("# 构建器获取方式探针");
        sb.AppendLine("生成时间: " + DateTime.Now.ToString("o"));
        sb.AppendLine();

        const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic |
                               BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        Type panelType = null;
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
        {
            var t = a.GetType("VRCSdkControlPanel", false);
            if (t != null) { panelType = t; break; }
        }
        sb.AppendLine("panelType: " + (panelType == null ? "(未找到)" : panelType.FullName + " [" + panelType.Assembly.GetName().Name + "]"));

        if (panelType != null)
        {
            sb.AppendLine();
            sb.AppendLine("## TryGetBuilder 泛型约束");
            foreach (var m in panelType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
            {
                if (m.Name != "TryGetBuilder") continue;
                sb.AppendLine("- " + m + "  generic=" + m.IsGenericMethodDefinition);
                if (m.IsGenericMethodDefinition)
                {
                    foreach (var ga in m.GetGenericArguments())
                    {
                        sb.AppendLine("    泛型参数 " + ga.Name);
                        foreach (var c in ga.GetGenericParameterConstraints())
                            sb.AppendLine("      约束: " + c.FullName);
                        var attrs = ga.GenericParameterAttributes;
                        sb.AppendLine("      attributes: " + attrs);
                    }
                }
            }

            sb.AppendLine();
            sb.AppendLine("## GetSdkBuilderTypesFromAttribute()");
            var getTypes = panelType.GetMethod("GetSdkBuilderTypesFromAttribute",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (getTypes != null)
            {
                try
                {
                    var list = getTypes.Invoke(null, null) as System.Collections.IEnumerable;
                    if (list != null)
                        foreach (var o in list)
                            sb.AppendLine("- " + ((Type)o).FullName + "  [" + ((Type)o).Assembly.GetName().Name + "]");
                }
                catch (Exception e) { sb.AppendLine("调用异常: " + e.Message); }
            }
            else sb.AppendLine("(未找到该方法)");
        }

        sb.AppendLine();
        sb.AppendLine("## 标注了 VRCSdkControlPanelBuilderAttribute 的类型");
        Type attrType = null;
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
        {
            var t = a.GetType("VRC.SDKBase.Editor.VRCSdkControlPanelBuilderAttribute", false);
            if (t != null) { attrType = t; break; }
        }
        sb.AppendLine("attribute 类型: " + (attrType == null ? "(未找到)" : attrType.FullName));

        if (attrType != null)
        {
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = a.GetTypes(); }
                catch (ReflectionTypeLoadException rtle) { types = rtle.Types.Where(x => x != null).ToArray(); }
                catch { continue; }
                foreach (var t in types)
                {
                    if (t == null) continue;
                    var attrs = t.GetCustomAttributes(attrType, false);
                    if (attrs.Length == 0) continue;
                    sb.AppendLine();
                    sb.AppendLine("### " + t.FullName + "  [" + a.GetName().Name + "]");
                    sb.AppendLine("  baseType: " + (t.BaseType == null ? "(none)" : t.BaseType.FullName));
                    sb.AppendLine("  interfaces: " + string.Join(", ", t.GetInterfaces().Select(i => i.FullName)));
                    foreach (var c in t.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
                        sb.AppendLine("  Ctor(" + string.Join(", ", c.GetParameters().Select(p => p.ParameterType.Name + " " + p.Name)) + ")");
                    foreach (var m in t.GetMethods(F).OrderBy(m => m.Name))
                    {
                        if (m.Name.StartsWith("<") || m.Name.StartsWith("get_") || m.Name.StartsWith("set_")) continue;
                        sb.AppendLine("  M " + (m.IsStatic ? "static " : "") + m.ReturnType.Name + " " + m.Name + "(" +
                                      string.Join(", ", m.GetParameters().Select(p => p.ParameterType.Name + " " + p.Name)) + ")");
                    }
                    foreach (var p in t.GetProperties(F).OrderBy(p => p.Name))
                        sb.AppendLine("  P " + p.PropertyType.Name + " " + p.Name);
                    foreach (var f in t.GetFields(F).OrderBy(f => f.Name))
                        sb.AppendLine("  F " + (f.IsStatic ? "static " : "") + f.FieldType.Name + " " + f.Name);
                }
            }
        }

        sb.AppendLine();
        sb.AppendLine("## IVRCSdkBuilderApi 的实现类型");
        Type apiType = null;
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
        {
            var t = a.GetType("VRC.SDKBase.Editor.IVRCSdkBuilderApi", false);
            if (t != null) { apiType = t; break; }
        }
        if (apiType != null)
        {
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = a.GetTypes(); }
                catch (ReflectionTypeLoadException rtle) { types = rtle.Types.Where(x => x != null).ToArray(); }
                catch { continue; }
                foreach (var t in types)
                {
                    if (t == null || t.IsInterface) continue;
                    if (apiType.IsAssignableFrom(t))
                        sb.AppendLine("- " + t.FullName + "  [" + a.GetName().Name + "]  abstract=" + t.IsAbstract);
                }
            }
        }

        var path = @"E:\TokyoPlatformXR\logs\WP-06B\probe-builder.md";
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
        System.IO.File.WriteAllText(path, sb.ToString());
        Debug.Log("[WP06B] 构建器探针输出: " + path);
        EditorApplication.Exit(0);
    }
}
