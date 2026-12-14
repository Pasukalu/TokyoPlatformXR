using System.IO;
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;

namespace Koenji.Editor
{
    public static class V55Art
    {
        public static void Prepare()
        {
            foreach(var path in new[]{"Assets/Tide/Media/letter0.png","Assets/Tide/Media/letter1.png","Assets/Tide/Media/letter2.png","Assets/Resources/Brand/Reunion55.png"})
            {
                var i=(TextureImporter)AssetImporter.GetAtPath(path);
                if(!i) throw new Exception(path);
                i.GetSourceTextureWidthAndHeight(out int w,out int h);
                var a=i.GetPlatformTextureSettings("Android");
                Debug.Log("V55ART before "+path+" source="+w+"x"+h+" override="+a.overridden+" baseLimit="+i.maxTextureSize+" aniso="+i.anisoLevel);
                i.wrapMode=TextureWrapMode.Clamp; i.mipmapEnabled=true; i.anisoLevel=4;
                i.filterMode=FilterMode.Trilinear; i.npotScale=TextureImporterNPOTScale.None;
                a.overridden=true; a.maxTextureSize=h>2048?4096:2048;
                a.format=TextureImporterFormat.ASTC_5x5;
                i.SetPlatformTextureSettings(a); i.SaveAndReimport();
                var art=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Debug.Log("V55ART final "+path+" "+art.width+"x"+art.height+" format="+art.format+" mipmaps="+art.mipmapCount+" aniso="+art.anisoLevel+" bytes="+Profiler.GetRuntimeMemorySizeLong(art));
            }
        }
        public static void BakeTrees() => GrovePress.Bake();
        public static void Grove()
        {
            SessionState.SetBool("Koenji.Tide.GroveProof",true);
            var dir=Path.GetFullPath("../builds/V55/Grove");
            Directory.CreateDirectory(dir);
            SessionState.SetString("V55.shots",dir);
            PlayCheck.Start();
        }
        public static void Regression()
        {
            var dir=Path.GetFullPath("../builds/V55/Editor");
            Directory.CreateDirectory(dir);
            SessionState.SetString("V55.shots",dir);
            PlayCheck.Start();
        }
    }
}
