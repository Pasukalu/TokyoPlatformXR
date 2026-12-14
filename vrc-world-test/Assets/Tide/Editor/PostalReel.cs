#if !UNITY_6000_0_OR_NEWER
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using TokyoPlatform.Udon;
using System.IO;
using System.Reflection;
using Object=UnityEngine.Object;

// Editorial camera ONLY. No in-game player or XR rig is moved. Metered cuts for the reprise.
public static class PostalReel {
    public static void Render() {
        EditorSceneManager.OpenScene("Assets/Tide/TideCandidate.unity");
        var p=Object.FindObjectOfType<TidePost>(true);
        var e=Object.FindObjectOfType<TokyoEraController>(true);
        var env=Object.FindObjectOfType<StationEnvironmentController>(true);
        Astra02Render.SetEnv(e,env,true,0,Vector4.zero,Vector4.zero);
        p.cabinet.gameObject.SetActive(true);
        var time=typeof(TidePost).GetField("clock",BindingFlags.NonPublic|BindingFlags.Instance);
        var c=new GameObject("Editorial Camera").AddComponent<Camera>();
        var folder=@"E:\TokyoPlatformXR\builds\Tide\film";
        Directory.CreateDirectory(folder);
        const int W=1728,H=864,F=24;
        var rt=RenderTexture.GetTemporary(W,H,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,4);
        var old=RenderTexture.active;
        var tex=new Texture2D(W,H,TextureFormat.RGB24,false);
        c.nearClipPlane=.035f; c.farClipPlane=240; c.allowHDR=false;c.targetTexture=rt;
        for (int i=0;i<30*F;i++) {
            float t=i/(float)F, age=t-9;
            time.SetValue(p,t);
            Shader.SetGlobalFloat("_TideFilmClock",t+.01f);
            int page=t<2?1:t<4.7f?2:t<7?3:t<9?4:age<6.8f?6:age<13.6f?7:age<21?8:10;
            p.Pose(page,t<2?t:t<4.7f?t-2:t<7?t-4.7f:t<9?t-7:age,false,0);
            Vector3 eye,look;
            float fov;
            if(t<2) {
                eye=new Vector3(.47f-.15f*t,1.67f,-1.38f+t*.06f);look=new Vector3(0,1.46f+.025f*t,-.245f);fov=31;
            } else if(t<4.7f) {
                float q=(t-2)/2.7f;
                eye=new Vector3(-.08f-.32f*q,1.90f,-1.55f+.15f*q);look=new Vector3(-.44f-.13f*q,1.70f,-.15f);fov=38-4*q;
            } else if(t<7) {
                float q=(t-4.7f)/2.3f;
                eye=new Vector3(.49f-.29f*q,1.72f,-1.86f-.34f*q);look=new Vector3(.43f*(1-q),1.68f-.26f*q,-.2f);fov=36;
            } else if(t<11.5f) {
                float q=(t-7)/4.5f;
                eye=new Vector3(-.29f+.49f*q,1.58f+.06f*q,-1.60f+.24f*q);
                look=new Vector3(0,1.335f+.074f*q,-.27f); fov=35-3*q;
            } else if(t<15.8f) {
                float q=(t-11.5f)/4.3f;
                eye=new Vector3(.21f-.53f*q,1.51f+.33f*q,-1.14f-.59f*q);
                look=new Vector3(-.15f+.18f*q,1.588f+.08f*q,.16f); fov=28+11*q;
            } else if(t<22.6f) {
                float q=(t-15.8f)/6.8f;
                eye=new Vector3(-.093f+.14f*q,1.55f,-2.21f+.24f*q);
                look=new Vector3(0,1.55f,-.25f);fov=39;
            } else {
                float q=(t-22.6f)/7.4f;
                eye=new Vector3(.048f+.39f*q,1.55f+.25f*q,-1.97f-1.14f*q*q);
                look=new Vector3(0,1.55f-.041f*q,-.2f);
                fov=39+5*q;
            }
            c.fieldOfView=fov;c.transform.position=p.transform.TransformPoint(eye);
            c.transform.LookAt(p.transform.TransformPoint(look));
            c.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,W,H),0,0,false);tex.Apply(false);
            File.WriteAllBytes(Path.Combine(folder,"Reel"+i.ToString("0000")+".jpg"),tex.EncodeToJPG(95));
            if(i%120==0)Debug.Log("TIDE REEL frame="+i);
        }
        Shader.SetGlobalFloat("_TideFilmClock",0);
        c.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
        Object.DestroyImmediate(tex);Object.DestroyImmediate(c.gameObject);
        Debug.Log("TIDE REEL 720 frames OK");
    }
}
#endif
