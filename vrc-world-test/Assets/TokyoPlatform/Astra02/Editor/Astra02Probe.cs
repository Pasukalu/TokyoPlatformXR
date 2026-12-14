using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
public static class Astra02Probe {
 public static void Run(){
  var t=typeof(VRC.SDKBase.Editor.VRC_SdkBuilder);
  foreach(var m in t.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance))
   if(m.Name.Contains("Build")||m.Name.Contains("Scene")||m.Name.Contains("Builder")||m.Name.Contains("Callback"))
    Debug.Log("FAST01 M "+m.Name+" pub="+m.IsPublic+" params="+string.Join(";",m.GetParameters().Select(p=>p.ParameterType.FullName)));
  foreach(var f in t.GetFields(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static))
   Debug.Log("FAST01 F "+f.Name+" "+f.FieldType.FullName);
 }
}
