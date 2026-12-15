using UnityEngine;
using UnityEngine.UI;

namespace Koenji
{
    /// <summary>
    /// V3.6 精致立体安全纯手势与空间射线视觉层：
    /// - 12 段平滑二次贝塞尔微弯曲磁吸射线（悬停目标柔和转向、捏合橙色高光）
    /// - 动态捏合光环（拇指与食指靠近时平滑收紧发亮，直观反馈纯手势触发）
    /// - 柔和圆角 JR 左掌菜单胶囊（含橙色装饰条）+ 呼吸感传送落点双环
    /// </summary>
    public sealed class HandVisuals : MonoBehaviour
    {
        LineRenderer beam, arc, ring, ringInner, pinchHalo;
        readonly Transform[] leftNodes = new Transform[7];
        readonly Transform[] rightNodes = new Transform[7];
        RectTransform palmPill;
        Text palmLabel;
        RectTransform turnLPill, turnRPill, dropPill;
        Text turnLLabel, turnRLabel, dropLabel;
        LineRenderer ghostHalo, ghostThumb, ghostIndex, ghostWrist, ghostLinkA, ghostLinkB;
        Transform ghostRoot;
        readonly LineRenderer[] folded=new LineRenderer[3];
        LineRenderer socket55,marker55,preview55,target55;
        bool occupied55;
        public int lesson=-1;
        Material lineMat, nodeMat, tipMat;

        static readonly Color ColIdle   = new Color(0.94f, 0.96f, 0.92f, 0.52f);
        static readonly Color ColTarget = new Color(0.92f, 0.36f, 0.12f, 0.94f);
        static readonly Color ColWarp   = new Color(0.22f, 0.94f, 0.78f, 0.92f);

        public void Initialize(Camera eye, Font font, Material uiOverlay, Sprite roundedSprite = null)
        {
            Shader sh = Shader.Find("Sprites/Default");
            lineMat = new Material(sh);
            nodeMat = new Material(sh) { color = new Color(0.32f, 0.86f, 0.76f, 0.72f) };
            tipMat  = new Material(sh) { color = new Color(0.98f, 0.88f, 0.68f, 0.92f) };

            socket55=MakeLine("Wrist socket",.004f,.004f,41);
            marker55=MakeLine("Stamp",.006f,.006f,22);
            preview55=MakeLine("Placement preview",.008f,.008f,5);
            target55=MakeLine("Practice target",.007f,.007f,49);
            beam      = MakeLine("SpatialBeam", 0.0042f, 0.0018f, 12);
            arc       = MakeLine("TeleportArc", 0.0072f, 0.0062f, 18);
            ring      = MakeLine("TeleportRing", 0.011f, 0.011f, 28); ring.loop = true;
            ringInner = MakeLine("TeleportRingInner", 0.005f, 0.005f, 24); ringInner.loop = true;
            pinchHalo = MakeLine("PinchHalo", 0.0032f, 0.0032f, 20); pinchHalo.loop = true;

            for (int i = 0; i < 7; i++)
            {
                bool isTip = (i == 2 || i == 3); // Thumb / Index primary pinch tips
                float sz = i < 2 ? 0.014f : (isTip ? 0.012f : 0.0085f);
                leftNodes[i]  = MakeNode("L_" + i, sz, isTip ? tipMat : nodeMat);
                rightNodes[i] = MakeNode("R_" + i, sz, isTip ? tipMat : nodeMat);
            }

            // Rounded JR frosted left-palm spatial menu pill
            var pillGo = new GameObject("PalmMenuPill", typeof(RectTransform), typeof(Canvas));
            pillGo.transform.SetParent(transform, false);
            palmPill = pillGo.GetComponent<RectTransform>();
            palmPill.sizeDelta = new Vector2(268, 74);
            palmPill.localScale = Vector3.one * 0.00054f;
            var cv = pillGo.GetComponent<Canvas>();
            cv.renderMode = RenderMode.WorldSpace;
            cv.worldCamera = eye;
            cv.sortingOrder = 55;

            var bg = new GameObject("Bg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            bg.rectTransform.SetParent(palmPill, false);
            bg.rectTransform.anchorMin = Vector2.zero; bg.rectTransform.anchorMax = Vector2.one;
            bg.rectTransform.offsetMin = Vector2.zero; bg.rectTransform.offsetMax = Vector2.zero;
            bg.color = new Color(0.06f, 0.16f, 0.19f, 0.94f);
            if (roundedSprite) { bg.sprite = roundedSprite; bg.type = Image.Type.Sliced; }
            bg.material = uiOverlay; bg.raycastTarget = false;

            var accent = new GameObject("Accent", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            accent.rectTransform.SetParent(palmPill, false);
            accent.rectTransform.anchorMin = new Vector2(0, 0.16f); accent.rectTransform.anchorMax = new Vector2(0, 0.84f);
            accent.rectTransform.pivot = new Vector2(0, 0.5f);
            accent.rectTransform.anchoredPosition = new Vector2(14, 0); accent.rectTransform.sizeDelta = new Vector2(8, 0);
            accent.color = new Color(0.89f, 0.34f, 0.08f, 1f);
            accent.material = uiOverlay; accent.raycastTarget = false;

            var tx = new GameObject("Txt", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text)).GetComponent<Text>();
            tx.rectTransform.SetParent(palmPill, false);
            tx.rectTransform.anchorMin = Vector2.zero; tx.rectTransform.anchorMax = Vector2.one;
            tx.rectTransform.offsetMin = new Vector2(28, 0); tx.rectTransform.offsetMax = new Vector2(-12, 0);
            tx.font = font; tx.fontSize = 25; tx.alignment = TextAnchor.MiddleCenter;
            tx.color = new Color(0.98f, 0.96f, 0.91f, 1f); tx.material = uiOverlay; tx.raycastTarget = false;
            tx.text = "JC07  MENU";
            palmLabel = tx;
            palmPill.gameObject.SetActive(false);

            turnLPill = MakePill("WristTurnLeft", 88, 58, "←", font, uiOverlay, roundedSprite, out turnLLabel);
            turnRPill = MakePill("WristTurnRight", 88, 58, "→", font, uiOverlay, roundedSprite, out turnRLabel);
            dropPill = MakePill("WristDrop", 190, 54, "放下  DROP", font, uiOverlay, roundedSprite, out dropLabel);

            // Tutorial ghost hand: two fingertips closing with a halo, shown when no real hands are tracked yet.
            ghostRoot = new GameObject("TutorialGhostHand").transform;
            ghostRoot.SetParent(transform, false);
            ghostHalo = MakeLine("GhostHalo", 0.004f, 0.004f, 28); ghostHalo.loop = true;
            ghostThumb = MakeLine("GhostThumb", 0.0036f, 0.0036f, 18); ghostThumb.loop = true;
            ghostIndex = MakeLine("GhostIndex", 0.0036f, 0.0036f, 18); ghostIndex.loop = true;
            ghostWrist = MakeLine("GhostWrist", 0.003f, 0.003f, 18); ghostWrist.loop = true;
            ghostLinkA = MakeLine("GhostLinkA", 0.0026f, 0.0026f, 2);
            ghostLinkB = MakeLine("GhostLinkB", 0.0026f, 0.0026f, 2);
            ghostLinkA.positionCount=4; ghostLinkB.positionCount=5;
            for(int j=0;j<3;j++) folded[j]=MakeLine("FoldedFinger"+j,.006f,.0036f,5);
            SetGhostActive(false);
        }

        void SetGhostActive(bool on)
        {
            if (!ghostHalo) return;
            foreach(var finger in folded) finger.enabled=on;
            ghostHalo.enabled = ghostThumb.enabled = ghostIndex.enabled = ghostWrist.enabled = ghostLinkA.enabled = ghostLinkB.enabled = on;
        }
        void SetLoop(LineRenderer lr, Vector3 center, Vector3 u, Vector3 v, float radius)
        {
            int n = lr.positionCount;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / Mathf.Max(1, n - 1);
                lr.SetPosition(i, center + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * radius);
            }
        }
        void RenderGhost(Transform head,bool left)
        {
            if (!ghostHalo || !head) return;
            SetGhostActive(true);
            float cyc = Mathf.Repeat(Time.unscaledTime, 2.6f) / 2.6f;
            float pinch = Mathf.Clamp01(1f - Mathf.Abs(cyc - .58f) / .22f);
            pinch = pinch * pinch * (3f - 2f * pinch);
            Vector3 fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (fwd.sqrMagnitude < .1f) fwd = head.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            Vector3 up = Vector3.up;
            if(left) right=-right;
            Vector3 basePos = head.position + fwd*.75f + right*(lesson>=0?.322f:.26f) - up*(lesson>=0?-.016f:.052f);
            if(lesson==0 || lesson==1 || lesson==5)pinch=0;
            if(lesson==6 || lesson==7 || lesson==8)
                basePos+=(lesson==6?fwd:right)*Mathf.SmoothStep(-.05f,.06f,pinch);
            float gap = Mathf.Lerp(.085f, .018f, pinch);
            Vector3 thumb = basePos - right * (gap * .5f) + up * .012f;
            Vector3 index = basePos + right * (gap * .5f) + up * .012f;
            if(lesson==4) index=Vector3.Lerp(index,basePos-up*.058f,pinch);
            Vector3 wrist = basePos - up * .17f - right * .015f;
            Vector3 u = Vector3.Cross(fwd, up).normalized;
            Vector3 v = Vector3.Cross(u, fwd).normalized;
            Color cA = Color.Lerp(new Color(.42f, .94f, .86f, .86f), ColTarget, pinch);
            ghostHalo.startColor = ghostHalo.endColor = new Color(cA.r, cA.g, cA.b, Mathf.Lerp(.28f, .95f, pinch));
            SetLoop(ghostHalo, (thumb + index) * .5f, u, v, Mathf.Lerp(.052f, .030f, pinch));
            ghostThumb.startColor = ghostThumb.endColor = new Color(.98f, .92f, .74f, .95f);
            ghostIndex.startColor = ghostIndex.endColor = new Color(.98f, .92f, .74f, .95f);
            ghostWrist.startColor = ghostWrist.endColor = new Color(.42f, .86f, .78f, .8f);
            SetLoop(ghostThumb, thumb, u, v, .022f);
            SetLoop(ghostIndex, index, u, v, .022f);
            SetLoop(ghostWrist, wrist, u, v, .030f);
            Vector3 knuckle=basePos+right*.043f-up*.083f-fwd*.032f;
            ghostLinkA.SetPosition(0,wrist);
            ghostLinkA.SetPosition(1,wrist-right*.028f+up*.064f);
            ghostLinkA.SetPosition(2,thumb-up*.035f-right*.013f);
            ghostLinkA.SetPosition(3,thumb);
            ghostLinkB.SetPosition(0,wrist); ghostLinkB.SetPosition(1,knuckle);
            ghostLinkB.SetPosition(2,knuckle+up*.060f+fwd*.012f);
            ghostLinkB.SetPosition(3,index+right*.017f+up*.008f);
            ghostLinkB.SetPosition(4,index);
            for(int j=0;j<3;j++) {
                var finger=folded[j];
                var root=knuckle+right*(.018f*(j+1))-up*(.008f*j);
                finger.SetPosition(0,wrist+right*(.012f*(j+1))); finger.SetPosition(1,root);
                finger.SetPosition(2,root+up*(.043f-.005f*j)+fwd*.02f);
                finger.SetPosition(3,root+up*.034f+fwd*.049f);
                finger.SetPosition(4,root+up*.009f+fwd*.05f);
                if(lesson==0 || lesson==5 || lesson==8) {
                    finger.SetPosition(3,root+up*.08f);
                    finger.SetPosition(4,root+up*(.105f-j*.008f)+right*.007f*j);
                }
                if(((lesson==6 || lesson==7) && j==0) || lesson==9 && j==2){
                    finger.SetPosition(3,root+up*.072f);
                    finger.SetPosition(4,Vector3.Lerp(root+up*.10f,thumb,pinch));
                    ghostLinkB.SetPosition(4,knuckle+up*.13f);
                }
                finger.startColor=finger.endColor=new Color(.44f,.86f,.75f,.61f);
            }
            Color lc = new Color(.42f, .86f, .78f, .55f);
            ghostLinkA.startColor = ghostLinkA.endColor = lc;
            ghostLinkB.startColor = ghostLinkB.endColor = lc;
        }

        RectTransform MakePill(string name, int w, int h, string text, Font font, Material uiOverlay, Sprite rounded, out Text label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(transform, false);
            rt.sizeDelta = new Vector2(w, h);
            rt.localScale = Vector3.one * 0.00054f;
            var cv = go.GetComponent<Canvas>();
            cv.renderMode = RenderMode.WorldSpace;
            cv.worldCamera = Camera.main;
            cv.sortingOrder = 55;
            var bg = new GameObject("Bg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            bg.rectTransform.SetParent(rt, false);
            bg.rectTransform.anchorMin = Vector2.zero; bg.rectTransform.anchorMax = Vector2.one;
            bg.rectTransform.offsetMin = Vector2.zero; bg.rectTransform.offsetMax = Vector2.zero;
            bg.color = new Color(0.06f, 0.16f, 0.19f, 0.94f);
            if (rounded) { bg.sprite = rounded; bg.type = Image.Type.Sliced; }
            bg.material = uiOverlay; bg.raycastTarget = false;
            var tx = new GameObject("Txt", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text)).GetComponent<Text>();
            tx.rectTransform.SetParent(rt, false);
            tx.rectTransform.anchorMin = Vector2.zero; tx.rectTransform.anchorMax = Vector2.one;
            tx.rectTransform.offsetMin = new Vector2(6, 0); tx.rectTransform.offsetMax = new Vector2(-6, 0);
            tx.font = font; tx.fontSize = 24; tx.alignment = TextAnchor.MiddleCenter;
            tx.color = new Color(0.98f, 0.96f, 0.91f, 1f); tx.material = uiOverlay; tx.raycastTarget = false; tx.text = text;
            label = tx;
            go.SetActive(false);
            return rt;
        }

        LineRenderer MakeLine(string name, float w0, float w1, int count)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = lineMat;
            lr.positionCount = count;
            lr.startWidth = w0; lr.endWidth = w1;
            lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.enabled = false;
            return lr;
        }

        Transform MakeNode(string name, float size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * size;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            go.SetActive(false);
            return go.transform;
        }

        public void Render(RailInput input, bool hideAll, bool hasTarget, bool landing, bool warpActive, Vector3 dot, string palmText, bool tutorialGhost = false, Transform head = null)
        {
            if (hideAll || !tutorialGhost) SetGhostActive(false);
            if (!hideAll && tutorialGhost && head) RenderGhost(head,input.leftHanded);
            if (hideAll)
            {
                beam.enabled = arc.enabled = ring.enabled = ringInner.enabled = pinchHalo.enabled = false;
                if (palmPill.gameObject.activeSelf) palmPill.gameObject.SetActive(false);
                if (turnLPill.gameObject.activeSelf) turnLPill.gameObject.SetActive(false);
                if (turnRPill.gameObject.activeSelf) turnRPill.gameObject.SetActive(false);
                if (dropPill.gameObject.activeSelf) dropPill.gameObject.SetActive(false);
                SetNodes(leftNodes, false, input.leftPoints);
                SetNodes(rightNodes, false, input.rightPoints);
                return;
            }

            SetNodes(leftNodes, input.leftTracked, input.leftPoints);
            SetNodes(rightNodes, input.rightTracked, input.rightPoints);

            // Dynamic pinch feedback halo between right/left thumb & index tip in pure hand tracking!
            bool showHalo = input.hand && input.nearValid;
            if (showHalo)
            {
                Vector3[] pts = input.pointer==1 || input.pointer==11 ? input.leftPoints : input.rightPoints;
                Vector3 center = (pts[2] + pts[3]) * 0.5f;
                float gap = Vector3.Distance(pts[2], pts[3]);
                float rHalo = Mathf.Clamp(gap * 0.42f, 0.008f, 0.032f);
                pinchHalo.enabled = true;
                Vector3 fwd = input.ray.direction.sqrMagnitude > 0.01f ? input.ray.direction : Vector3.forward;
                Vector3 u = Vector3.Cross(fwd, Vector3.up).normalized;
                if (u.sqrMagnitude < 0.01f) u = Vector3.right;
                Vector3 v = Vector3.Cross(u, fwd).normalized;
                for (int i = 0; i < 20; i++)
                {
                    float ang = i * Mathf.PI * 2f / 19f;
                    pinchHalo.SetPosition(i, center + (u * Mathf.Cos(ang) + v * Mathf.Sin(ang)) * rHalo);
                }
                Color hc = input.pinching ? ColTarget : new Color(0.98f, 0.90f, 0.72f, Mathf.Lerp(0.85f, 0.25f, Mathf.InverseLerp(0.015f, 0.075f, gap)));
                pinchHalo.startColor = hc; pinchHalo.endColor = hc;
            }
            else pinchHalo.enabled = false;

            bool showPalm = input.palmMenuVisible;
            if (palmPill.gameObject.activeSelf != showPalm) palmPill.gameObject.SetActive(showPalm);
            if (showPalm)
            {
                palmPill.position = input.palmMenuPos;
                palmPill.rotation = input.palmMenuRot;
                if (palmLabel.text != palmText) palmLabel.text = palmText;
                turnLPill.position = input.turnLPos; turnLPill.rotation = input.palmMenuRot;
                turnRPill.position = input.turnRPos; turnRPill.rotation = input.palmMenuRot;
                if (!turnLPill.gameObject.activeSelf) turnLPill.gameObject.SetActive(true);
                if (!turnRPill.gameObject.activeSelf) turnRPill.gameObject.SetActive(true);
                bool showDrop = input.wristDropVisible;
                if (dropPill.gameObject.activeSelf != showDrop) dropPill.gameObject.SetActive(showDrop);
                if (showDrop) { dropPill.position = input.dropPos; dropPill.rotation = input.palmMenuRot; }
            }
            else if (turnLPill.gameObject.activeSelf || turnRPill.gameObject.activeSelf || dropPill.gameObject.activeSelf)
            {
                turnLPill.gameObject.SetActive(false); turnRPill.gameObject.SetActive(false); dropPill.gameObject.SetActive(false);
            }

            bool showRay = !input.gaze && !occupied55;
            bool showTeleport = !occupied55 && landing && (warpActive || input.hand);

            if (showRay && !showTeleport)
            {
                beam.enabled = true;
                Vector3 p0 = input.ray.origin;
                float dist = Vector3.Distance(p0, dot);
                // Smooth curved MR pointer gently bending toward magnetic hovered target
                Vector3 p1 = p0 + input.ray.direction * (dist * 0.52f);
                for (int i = 0; i < 12; i++)
                {
                    float t = i / 11f, inv = 1f - t;
                    beam.SetPosition(i, inv * inv * p0 + 2f * inv * t * p1 + t * t * dot);
                }
                Color c = input.pinching ? ColTarget : (hasTarget ? ColTarget : ColIdle);
                beam.startColor = new Color(c.r, c.g, c.b, c.a * 0.35f);
                beam.endColor = c;
            }
            else beam.enabled = false;

            if (showTeleport)
            {
                arc.enabled = true; ring.enabled = true; ringInner.enabled = true;
                Vector3 p0 = input.ray.origin;
                Vector3 p2 = dot + Vector3.up * 0.025f;
                Vector3 mid = (p0 + p2) * 0.5f + Vector3.up * Mathf.Clamp(Vector3.Distance(p0, p2) * 0.16f, 0.18f, 0.95f);
                for (int i = 0; i < 18; i++)
                {
                    float t = i / 17f, inv = 1f - t;
                    arc.SetPosition(i, inv * inv * p0 + 2f * inv * t * mid + t * t * p2);
                }
                arc.startColor = new Color(ColWarp.r, ColWarp.g, ColWarp.b, 0.45f);
                arc.endColor = ColWarp;

                float pulse = Mathf.Sin(Time.unscaledTime * 4.5f);
                float rOuter = 0.25f + 0.018f * pulse;
                float rInner = 0.12f - 0.012f * pulse;
                for (int i = 0; i < 28; i++)
                {
                    float ang = i * Mathf.PI * 2f / 27f;
                    ring.SetPosition(i, p2 + new Vector3(Mathf.Cos(ang) * rOuter, 0.01f, Mathf.Sin(ang) * rOuter));
                }
                for (int i = 0; i < 24; i++)
                {
                    float ang = i * Mathf.PI * 2f / 23f;
                    ringInner.SetPosition(i, p2 + new Vector3(Mathf.Cos(ang) * rInner, 0.014f, Mathf.Sin(ang) * rInner));
                }
                ring.startColor = ring.endColor = ColWarp;
                ringInner.startColor = ringInner.endColor = new Color(0.98f, 0.96f, 0.88f, 0.78f);
            }
            else
            {
                arc.enabled = ring.enabled = ringInner.enabled = false;
            }
        }

        public void RenderGesture(GestureIntent state,Transform head,GestureTuning t,bool training)
        {
            var x=head.right;var y=head.up;
            occupied55=state.consumed;
            socket55.enabled=state.ringVisible;
            marker55.enabled=state.ringVisible || state.gripValid;
            preview55.enabled=state.preview;
            if(!training){target55.enabled=false;lesson=-1;}
            if(socket55.enabled){
                SetLoop(socket55,state.socket+Vector3.up*.021f,x,y,t.ringRadius);
                socket55.startColor=socket55.endColor=state.fraction>1?ColWarp:Color.Lerp(ColIdle,new Color(1,.72f,.27f),state.fraction);
            }
            if(marker55.enabled){
                SetLoop(marker55,state.gripValid?state.gripPoint:state.marker+Vector3.up*.021f,x,y,state.gripValid?.055f:.012f);
                marker55.startColor=marker55.endColor=ColWarp;
            }
            if(preview55.enabled){
                Vector3 p=state.placement;
                x=Vector3.Cross(Vector3.up,p-head.position).normalized*.65f;
                y=Vector3.up*.57f;
                preview55.SetPosition(0,p-x-y);preview55.SetPosition(1,p+x-y);
                preview55.SetPosition(2,p+x+y);preview55.SetPosition(3,p-x+y);preview55.SetPosition(4,p-x-y);
                preview55.startColor=preview55.endColor=ColWarp;
            }
        }
        public void Practice(int step,Transform head,Vector3 point,bool hot)
        {
            lesson=step;target55.enabled=step>=0 && step<=5;
            if(!target55.enabled)return;
            var x=head.right;var y=head.up;
            var col=hot?ColWarp:new Color(1,.67f,.20f);
            float pulse=1+.04f*Mathf.Sin(Time.unscaledTime*5);
            SetLoop(target55,point,x,y,(step>=4?.070f:.109f)*pulse);
            target55.startColor=target55.endColor=col;
        }

        static void SetNodes(Transform[] nodes, bool active, Vector3[] pts)
        {
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i].gameObject.activeSelf != active) nodes[i].gameObject.SetActive(active);
                if (active) nodes[i].position = pts[i];
            }
        }

        void OnDestroy()
        {
            if (lineMat) Destroy(lineMat);
            if (nodeMat) Destroy(nodeMat);
            if (tipMat) Destroy(tipMat);
        }
    }
}
