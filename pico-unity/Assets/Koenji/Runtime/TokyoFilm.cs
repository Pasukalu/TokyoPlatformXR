using UnityEngine;
using UnityEngine.XR;

namespace Koenji
{
    // 仅非 XR 编辑器摄影预览。Android 播放器不编入任何图像回调。
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class TokyoFilm : MonoBehaviour
    {
        public Shader shader;
        [Tooltip("0 仅合成 / 1 移动端档（半分辨率 AO 与体积光）/ 2 桌面全开")]
        [Range(0, 2)] public int quality = 2;
        public float exposure = 1.08f, exposureFuture = 1.15f;

#if UNITY_EDITOR || !UNITY_ANDROID
        Camera cam; Material mat; RenderTexture[] blur; RenderTexture beams, ao;
        Matrix4x4 prevVP; bool hasPrevVP; float lastTime = -1;

        void OnEnable()
        {
            if(XRSettings.isDeviceActive){enabled=false;return;}
            cam = GetComponent<Camera>();
            if (shader && !mat) mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            if (cam) { cam.allowHDR = true; cam.depthTextureMode |= DepthTextureMode.Depth; }
        }
        void OnDisable()
        {
            Shader.SetGlobalFloat("_TPLinearComposite",0f);
            Release();
            if (mat) DestroyImmediate(mat);
            mat = null;
        }
        void Release()
        {
            if (blur != null) foreach (var r in blur) if (r) { r.Release(); DestroyImmediate(r); }
            if (beams) { beams.Release(); DestroyImmediate(beams); }
            if (ao) { ao.Release(); DestroyImmediate(ao); }
            blur = null; beams = ao = null;
        }
        static RenderTexture Make(int w, int h)
        {
            var r = new RenderTexture(Mathf.Max(1, w), Mathf.Max(1, h), 0, RenderTextureFormat.ARGBHalf)
            { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false, autoGenerateMips = false };
            r.Create();
            return r;
        }
        RenderTexture Fit(ref RenderTexture r, int w, int h)
        {
            if (!r || r.width != w || r.height != h) { if (r) { r.Release(); DestroyImmediate(r); } r = Make(w, h); }
            return r;
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (!mat) { Graphics.Blit(src, dst); return; }
            int w = src.width, h = src.height;
            bool vr = XRSettings.isDeviceActive;
            bool desktop = quality >= 2 && !vr;
            float t = Time.time;
            float delta = lastTime < 0 ? 1f / 60f : Mathf.Clamp(t - lastTime, 1e-4f, .1f);
            lastTime = t;
            Vector4 sun = Shader.GetGlobalVector("_TPSun");
            Vector4 train = Shader.GetGlobalVector("_TPTrain");
            float era = sun.w > .5f ? 1f : 0f;

            if (quality >= 1)
            {
                if (blur == null) blur = new RenderTexture[5];
                RenderTexture prev = src;
                for (int i = 0; i < 5; i++)
                {
                    var b = Fit(ref blur[i], w >> (i + 1), h >> (i + 1));
                    mat.SetFloat("_First", i == 0 ? 1f : 0f);
                    mat.SetVector("_Texel", new Vector4(1f / prev.width, 1f / prev.height, 0, 0));
                    Graphics.Blit(prev, b, mat, 0);
                    prev = b;
                }
                mat.SetFloat("_First", 0f);
                mat.SetVector("_Px", new Vector4(2f / w, 2f / h, 0, 0));
                var s = Fit(ref beams, w >> 1, h >> 1);
                Graphics.Blit(src, s, mat, 1);
                int aow = desktop ? w : w >> 1, aoh = desktop ? h : h >> 1;
                var a = Fit(ref ao, aow, aoh);
                mat.SetVector("_Px", new Vector4(1f / aow, 1f / aoh, 0, 0));
                Graphics.Blit(src, a, mat, 2);
                mat.SetTexture("_Beams", s);
                mat.SetTexture("_AOTex", a);
                for (int i = 0; i < 5; i++) mat.SetTexture("_Blur" + i, blur[i]);
                mat.SetFloat("_AO", 1f);
                mat.SetFloat("_Shafts", 1f);
            }
            else
            {
                mat.SetFloat("_AO", 0f);
                mat.SetFloat("_Shafts", 0f);
                for (int i = 0; i < 5; i++) mat.SetTexture("_Blur" + i, Texture2D.blackTexture);
            }
            mat.SetFloat("_Exposure", Mathf.Lerp(exposure, exposureFuture, era));
            mat.SetFloat("_Abandoned", era);
            mat.SetFloat("_Motion", vr ? 0f : 1f);
            mat.SetFloat("_Delta", delta);
            mat.SetFloat("_MB", desktop ? 1f : 0f);
            mat.SetFloat("_LensWarp", vr ? 0f : 1f);
            mat.SetFloat("_CA", vr ? .35f : 1f);
            mat.SetFloat("_FrontZ", train.x);
            mat.SetFloat("_TrainLength", train.y);
            mat.SetFloat("_TrainSpeed", train.w);
            mat.SetVector("_SunDirW", new Vector4(sun.x, sun.y, sun.z, 0));
            if (hasPrevVP) mat.SetMatrix("_PrevVP", prevVP);
            else mat.SetMatrix("_PrevVP", GL.GetGPUProjectionMatrix(cam.projectionMatrix, false) * cam.worldToCameraMatrix);
            mat.SetVector("_Px", new Vector4(1f / w, 1f / h, 0, 0));
            Graphics.Blit(src, dst, mat, 3);
            prevVP = GL.GetGPUProjectionMatrix(cam.projectionMatrix, false) * cam.worldToCameraMatrix;
            hasPrevVP = true;
        }
#endif
    }
}
