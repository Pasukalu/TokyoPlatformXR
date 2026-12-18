using UnityEngine;
using UnityEngine.UI;

namespace Koenji
{
    // V3.6 JR 中央线站牌风格 9-slice 圆角空间菜单（旅程 / 10枚记忆 / 图鉴手势 / 设置）+ 实时列车到站指示 + 35mm 旁轴摄影取景框（三分构图线 + 3-2-1 倒计时）。
    // 命令编号：0..3 = 顶部四标签（Tab 0/1/2/3），4..13 = 主区 10 个真实功能按钮。
    public sealed class RailBoard
    {
        readonly Camera eye;
        readonly Font font;
        readonly Sprite roundBox, roundPill;
        Material face;
        Text display, service, route, trainLive;
        readonly Text[] buttons = new Text[7];
        public bool SupportsKanji => font && font.HasCharacter('高');
        readonly RectTransform sheet, caption, marker, viewfinder;
        readonly Text title, year, quest, progress, help, status, viewfinderLabel, timerBig;
        readonly Image dot, bar, flashOverlay;
        readonly RectTransform objective, tutorialCard, menuChip, skipChip;
        readonly Image guideButton,hereButton;
        readonly Text guideLabel,hereLabel;
        public Vector3 GuidePoint => guideButton.rectTransform.TransformPoint(guideButton.rectTransform.rect.center);
        public bool GuideVisible => guideButton.gameObject.activeInHierarchy;
        public Vector3 HerePoint => hereButton.rectTransform.TransformPoint(hereButton.rectTransform.rect.center);
        public void Guide(string label,string here)
        {
            guideButton.gameObject.SetActive(label.Length>0);
            hereButton.gameObject.SetActive(here.Length>0);
            hereLabel.text=here;
            guideLabel.text=label; GuideHover(-1,false);
        }
        public void GuideHover(int chip,bool pressed)
        {
            var colour=chip==2?(pressed?orange:green):ink;
            hereButton.color=chip==3?(pressed?orange:green):ink;
            if(guideButton.color!=colour)guideButton.color=colour;
        }
        readonly Text objectiveText, objectiveSub, tutorialTitle, tutorialBody, tutorialProgress, menuChipText, skipChipText;
        readonly Image menuChipBg, skipChipBg, utilTutorial, utilReset;
        readonly Text utilTutorialText, utilResetText;
        readonly Image[] tabs = new Image[5];
        readonly Image[] tabBars = new Image[5];
        readonly Text[] tabLabels = new Text[5];
        readonly Image[] keys = new Image[10];
        readonly Text[] labels = new Text[10];
        readonly RectTransform journalBox;
        readonly Text journalLeft, journalRight, journalFull;
        // V5 polish: branded boot/start gate, two-line objective HUD, hidden diagnostics.
        readonly RectTransform startCard, diagPanel;
        readonly Text startTitle, startSubtitle, startState, startBody, startProgress, startFooter;
        readonly Image startPrimary, startSecondary;
        readonly Text startPrimaryText, startSecondaryText;
        readonly Image startBar;
        readonly Image startLogo, brandMark;
        readonly RawImage chapter, cover;
        readonly Text diagText;
        bool startLoading;

        // Restrained Japanese railway palette (washi cream, deep slate-teal, Chuo vermilion, enamel forest)
        readonly Color ink = C("123B36"), frame = C("0B2727"), paper = C("FFF4DF"), cardBg = C("F3E5CB");
        readonly Color green = C("125F58"), orange = C("BF481F"), mist = C("E0E8DC"), tabIdle = C("234C45"), gold = C("B87E1E"), rule = C("C8D0C6");
        static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
        public bool Visible => sheet.gameObject.activeSelf;
        int hover = -1, currentTab;
        public Vector3 StartWorld => startCard.position;
        public Vector3 MenuChipWorld => menuChip.position;
        public Vector3 SkipChipWorld => skipChip.position;
        public Vector3 StartCardWorld => startCard.position;
        public Quaternion StartCardRotation => startCard.rotation;
        public bool TutorialShown => tutorialCard.gameObject.activeSelf;

        static Sprite MakeRoundedSprite(int size, int radius, bool borderOnly = false)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            float r = radius;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Min(x, size - 1 - x);
                float py = Mathf.Min(y, size - 1 - y);
                float d = (px < r && py < r) ? (r - Vector2.Distance(new Vector2(px, py), new Vector2(r, r))) : Mathf.Min(px, py);
                float a = Mathf.Clamp01(d + 0.5f);
                if (borderOnly) a *= Mathf.Clamp01(2.2f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            int b = radius + 2;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        RectTransform Plane(string name, Transform parent, float w, float h, float scale, int order)
        {
            var t = new GameObject(name, typeof(RectTransform), typeof(Canvas)).GetComponent<RectTransform>();
            t.SetParent(parent, false); t.sizeDelta = new Vector2(w, h); t.localScale = Vector3.one * scale;
            var cv = t.GetComponent<Canvas>(); cv.renderMode = RenderMode.WorldSpace; cv.worldCamera = eye; cv.sortingOrder = order;
            return t;
        }
        T Part<T>(RectTransform root, float x, float y, float w, float h, Color color) where T : Graphic
        {
            var g = new GameObject(typeof(T).Name, typeof(RectTransform), typeof(CanvasRenderer), typeof(T)).GetComponent<T>();
            var r = g.rectTransform; r.SetParent(root, false); r.anchorMin = r.anchorMax = new Vector2(0, 1);
            r.pivot = new Vector2(0, 1); r.sizeDelta = new Vector2(w, h); r.anchoredPosition = new Vector2(x, -y);
            g.color = color; g.raycastTarget = false; g.material = face;
            return g;
        }
        Image Box(RectTransform root, float x, float y, float w, float h, Color color, Sprite sp = null)
        {
            var img = Part<Image>(root, x, y, w, h, color);
            if (sp != null) { img.sprite = sp; img.type = Image.Type.Sliced; }
            return img;
        }
        Text Type(RectTransform root, string s, float x, float y, float w, float h, int pt, Color c, TextAnchor align = TextAnchor.MiddleLeft, bool bestFit = true)
        {
            var t = Part<Text>(root, x, y, w, h, c);
            t.font = font; t.alignment = align; t.fontSize = pt;
            t.resizeTextForBestFit = bestFit; t.resizeTextMinSize = 13; t.resizeTextMaxSize = pt;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            t.lineSpacing = 1.18f;
            t.supportRichText = false; t.text = s; return t;
        }

        public Font ActiveFont => font;
        public Sprite RoundedSprite => roundBox;

        public RailBoard(Camera camera, Font fallback, Material overlay = null)
        {
            eye = camera; face = overlay;
            font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei UI", "Yu Gothic UI", "Noto Sans CJK SC", "Noto Sans CJK JP", "Droid Sans Fallback", "Noto Sans SC", "Arial" }, 44);
            if (!font || !font.HasCharacter('高')) font = fallback;

            roundBox = MakeRoundedSprite(64, 14);
            roundPill = MakeRoundedSprite(64, 24);
            Sprite brandEmblem = null, brandLogo = null;
            var gallery=Resources.Load<GameObject>("TidePost");
            Texture2D Plate(string path) {
                if(!gallery)return null;
                var tr=gallery.transform.Find("Automaton/"+path);
                return tr ? tr.GetComponent<MeshRenderer>().sharedMaterial.mainTexture as Texture2D : null;
            }
            var embTex = Plate("Case/mark") ?? Resources.Load<Texture2D>("Brand/emblem");
            if (embTex) brandEmblem = Sprite.Create(embTex, new Rect(0, 0, embTex.width, embTex.height), new Vector2(.5f, .5f), 100f);
            var logoTex = Resources.Load<Texture2D>("Brand/title");
            if (logoTex) brandLogo = Sprite.Create(logoTex, new Rect(0, 0, logoTex.width, logoTex.height), new Vector2(.5f, .5f), 100f);

            // Outer framed spatial tablet with soft drop border (eliminates harsh raw rectangle)
            sheet = Plane("高円寺  /  旅程", null, 1004, 884, .00130f, 44);
            Box(sheet, 0, 0, 1004, 884, new Color(frame.r, frame.g, frame.b, 0.96f), roundBox);
            Box(sheet, 10, 10, 984, 864, paper, roundBox);
            // Deep slate header band + Chuo vermilion transit stripe
            Box(sheet, 10, 10, 984, 132, ink, roundBox);
            Part<Image>(sheet, 10, 126, 984, 18, ink); // square lower header join
            Part<Image>(sheet, 10, 138, 984, 7, orange);

            // Original brand mark: eclipse + echo arcs (《百年の残響 — Echoes of a Century》)
            brandMark = Part<Image>(sheet, 36, 22, 108, 108, Color.white);
            brandMark.sprite = brandEmblem; brandMark.preserveAspect = true; brandMark.raycastTarget = false;
            brandMark.gameObject.SetActive(brandEmblem != null);

            title = Type(sheet, "", 158, 20, 480, 68, 46, paper);
            Type(sheet, "ECHOES OF A CENTURY  ·  KŌENJI 2026 — 2126", 160, 88, 460, 30, 17, C("B9D9E3"));
            year = Type(sheet, "2026", 628, 22, 172, 96, 64, paper, TextAnchor.MiddleRight);
            utilTutorial = Box(sheet, 814, 26, 144, 42, tabIdle, roundBox);
            utilTutorialText = Type(sheet, "教学", 814, 26, 144, 42, 20, paper, TextAnchor.MiddleCenter);
            utilReset = Box(sheet, 814, 74, 144, 42, C("5A2E1E"), roundBox);
            utilResetText = Type(sheet, "重置", 814, 74, 144, 42, 20, paper, TextAnchor.MiddleCenter);

            // Top 5 rounded navigation tabs (cmd 0..4) with active vermilion indicator underline
            for (int i = 0; i < 5; i++)
            {
                int tx = 44 + i * 183;
                tabs[i] = Box(sheet, tx, 160, 175, 56, tabIdle, roundBox);
                tabBars[i] = Part<Image>(sheet, tx + 18, 211, 139, 5, orange);
                tabLabels[i] = Type(sheet, "", tx + 6, 160, 163, 52, 20, paper, TextAnchor.MiddleCenter);
            }

            // Current goal & collectible status bar
            Box(sheet, 44, 228, 916, 48, C("F2ECDC"), roundBox);
            quest = Type(sheet, "", 62, 228, 668, 48, 22, ink);
            progress = Type(sheet, "", 738, 228, 206, 48, 23, green, TextAnchor.MiddleRight);

            // Main 10 rounded action cards (2 cols x 5 rows, cmd 4..13)
            for (int i = 0; i < 10; i++)
            {
                int x = 44 + (i % 2) * 468, y = 290 + (i / 2) * 92;
                keys[i] = Box(sheet, x, y, 448, 78, mist, roundBox);
                labels[i] = Type(sheet, "", x + 22, y + 2, 404, 74, 25, ink);
            }

            // Journal / Codex reading card (fixed typography & generous padding, ZERO glyph boxes!)
            var jb = Box(sheet, 44, 290, 916, 362, cardBg, roundBox);
            journalBox = jb.rectTransform;
            Part<Image>(journalBox, 0, 0, 8, 362, green); // calm Japanese book-spine accent
            journalLeft  = Type(journalBox, "", 28, 18, 418, 326, 21, ink, TextAnchor.UpperLeft, false);
            journalRight = Type(journalBox, "", 472, 18, 418, 326, 21, ink, TextAnchor.UpperLeft, false);
            journalFull  = Type(journalBox, "", 32, 20, 856, 322, 23, ink, TextAnchor.UpperLeft, false);
            chapter=Part<RawImage>(journalBox,442,69,446,223,Color.white);
            chapter.texture=Plate("Mio/portraits");
            journalBox.gameObject.SetActive(false);

            Part<Image>(sheet, 44, 768, 916, 2, rule);
            help = Type(sheet, "", 44, 778, 916, 76, 20, green);

            // Sleek rounded floating HUD toast caption
            caption = Plane("案内", eye.transform, 1140, 76, .00076f, 52);
            caption.localPosition = new Vector3(0, -.335f, 1.25f);
            Box(caption, 0, 0, 1140, 76, new Color(.035f, .092f, .108f, .92f), roundPill);
            Box(caption, 14, 14, 8, 48, orange, roundBox);
            status = Type(caption, "", 36, 0, 1084, 76, 26, paper, TextAnchor.MiddleCenter);

            // V5 always-available gaze menu chip + skip chip + persistent objective + tutorial card.
            objective = Plane("当前目标", eye.transform, 940, 88, .00074f, 51);
            objective.localPosition = new Vector3(-.17f, .245f, 1.20f);
            Box(objective, 0, 0, 940, 88, new Color(.035f, .092f, .108f, .88f), roundPill);
            Box(objective, 12, 18, 8, 50, orange, roundBox);
            objectiveText = Type(objective, "", 36, 4, 880, 44, 24, paper);
            objectiveSub = Type(objective, "", 36, 45, 880, 36, 18, C("B9D9E3"), TextAnchor.MiddleLeft, false);
            objective.gameObject.SetActive(false);

            // V5 start gate: a branded JR poster in front of the spawn, used for boot splash + continue/new journey.
            startCard = Plane("开始界面", null, 1180, 720, .00105f, 60);
            Box(startCard, 0, 0, 1180, 720, new Color(.039f, .086f, .099f, .985f), roundBox);
            Box(startCard, 12, 12, 1156, 696, paper, roundBox);
            Box(startCard, 12, 12, 1156, 286, ink, roundBox);
            Part<Image>(startCard, 12, 298, 1156, 8, orange);
            cover=Part<RawImage>(startCard,591,12,577,286,Color.white);
            cover.texture=Plate("Mio/portraits"); cover.gameObject.SetActive(cover.texture!=null);
            startLogo = Part<Image>(startCard, 15, 26, 573, 255, Color.white);
            startLogo.sprite = brandLogo; startLogo.preserveAspect = true; startLogo.raycastTarget = false;
            startLogo.gameObject.SetActive(brandLogo != null);
            // Fallback text (hidden when the original wordmark image is available).
            startTitle = Type(startCard, "百年の残響", 176, 26, 700, 88, 68, paper);
            startSubtitle = Type(startCard, "ECHOES OF A CENTURY", 180, 116, 850, 40, 25, C("B9D9E3"));
            startTitle.gameObject.SetActive(brandLogo == null);
            startSubtitle.gameObject.SetActive(brandLogo == null);
            startState = Type(startCard, "", 64, 318, 1052, 50, 28, green);
            startBody = Type(startCard, "", 64, 366, 1052, 112, 24, ink, TextAnchor.UpperLeft, false);
            startProgress = Type(startCard, "", 64, 486, 1052, 48, 29, ink, TextAnchor.MiddleLeft, false);
            startBar = Box(startCard, 64, 536, 1052, 10, C("D9D2BF"), roundPill);
            startPrimary = Box(startCard, 64, 560, 500, 86, green, roundBox);
            startPrimaryText = Type(startCard, "开始旅程", 64, 560, 500, 86, 34, paper, TextAnchor.MiddleCenter);
            startSecondary = Box(startCard, 596, 560, 520, 86, C("E7DFC9"), roundBox);
            startSecondaryText = Type(startCard, "跳过引导", 596, 560, 520, 86, 28, ink, TextAnchor.MiddleCenter);
            startFooter = Type(startCard, "", 64, 660, 1052, 38, 18, C("5D6E63"), TextAnchor.MiddleLeft, false);
            startCard.gameObject.SetActive(false);

            // Hidden diagnostics overlay (default off; toggled from Comfort & Access or launch flag).
            diagPanel = Plane("诊断", eye.transform, 520, 310, .00078f, 57);
            diagPanel.localPosition = new Vector3(-.37f, -.07f, 1.16f);
            Box(diagPanel, 0, 0, 520, 310, new Color(.02f, .05f, .06f, .88f), roundBox);
            diagText = Type(diagPanel, "", 18, 12, 484, 286, 17, C("B8F0E0"), TextAnchor.UpperLeft, false);
            diagPanel.gameObject.SetActive(false);

            // World-space gaze beacons: they stay where you look, and re-center only when you look away.
            menuChip = Plane("菜单键", null, 238, 64, .00108f, 53);
            menuChip.position = eye.transform.position + eye.transform.forward * 1.15f + eye.transform.up * .34f + eye.transform.right * .22f;
            menuChip.rotation = eye.transform.rotation;
            menuChipBg = Box(menuChip, 0, 0, 238, 64, ink, roundPill);
            menuChipText = Type(menuChip, "菜单", 0, 0, 238, 64, 25, paper, TextAnchor.MiddleCenter);

            skipChip = Plane("跳过引导", null, 250, 62, .00080f, 55);
            skipChip.position = eye.transform.position + eye.transform.forward * 1.15f - eye.transform.up * .28f + eye.transform.right * .26f;
            skipChip.rotation = eye.transform.rotation;
            skipChipBg = Box(skipChip, 0, 0, 250, 62, C("5A2E1E"), roundPill);
            skipChipText = Type(skipChip, "跳过引导", 0, 0, 250, 62, 23, paper, TextAnchor.MiddleCenter);
            skipChip.gameObject.SetActive(false);

            // A short ticket card above the action. Keep the central view and landing ring clear.
            tutorialCard = Plane("新手引导", eye.transform, 900, 246, .00092f, 56);
            tutorialCard.localPosition = new Vector3(-.245f, .34f, 1.24f);
            Box(tutorialCard, 0, 0, 900, 246, ink, roundBox);
            Box(tutorialCard, 6, 72, 888, 168, paper, roundBox);
            Part<Image>(tutorialCard, 6, 68, 888, 6, orange);
            tutorialTitle = Type(tutorialCard, "", 28, 7, 554, 56, 34, paper);
            tutorialProgress = Type(tutorialCard, "", 590, 8, 282, 55, 24, C("FFDA91"), TextAnchor.MiddleRight);
            tutorialBody = Type(tutorialCard, "", 30, 83, 840, 146, 31, ink, TextAnchor.MiddleLeft);
            guideButton=Box(tutorialCard,0,257,486,90,ink,roundPill);
            Box(guideButton.rectTransform,20,22,46,46,gold,roundPill);
            Type(guideButton.rectTransform,"›",20,18,46,46,36,paper,TextAnchor.MiddleCenter);
            guideLabel=Type(guideButton.rectTransform,"",78,3,386,84,32,paper,TextAnchor.MiddleCenter);
            hereButton=Box(tutorialCard,508,257,392,90,ink,roundPill);
            hereLabel=Type(hereButton.rectTransform,"",8,3,376,84,31,paper,TextAnchor.MiddleCenter);
            hereButton.gameObject.SetActive(false);
            guideButton.gameObject.SetActive(false);
            tutorialCard.gameObject.SetActive(false);

            // Authentic 35mm Rangefinder Viewfinder (rule-of-thirds hairline grid + center focus brackets + 3-2-1 timer!)
            viewfinder = Plane("取景框", eye.transform, 1280, 760, .00092f, 54);
            viewfinder.localPosition = new Vector3(0, 0, 1.15f);
            Color corner = new Color(0.99f, 0.96f, 0.88f, 0.72f);
            Color gridCol = new Color(0.99f, 0.96f, 0.88f, 0.16f);
            // Outer L-corners
            Part<Image>(viewfinder, 44, 44, 54, 4, corner); Part<Image>(viewfinder, 44, 44, 4, 54, corner);
            Part<Image>(viewfinder, 1182, 44, 54, 4, corner); Part<Image>(viewfinder, 1232, 44, 4, 54, corner);
            Part<Image>(viewfinder, 44, 712, 54, 4, corner); Part<Image>(viewfinder, 44, 662, 4, 54, corner);
            Part<Image>(viewfinder, 1182, 712, 54, 4, corner); Part<Image>(viewfinder, 1232, 662, 4, 54, corner);
            // Rule-of-thirds composition hairlines
            Part<Image>(viewfinder, 44, 268, 1192, 1.5f, gridCol);
            Part<Image>(viewfinder, 44, 492, 1192, 1.5f, gridCol);
            Part<Image>(viewfinder, 442, 44, 1.5f, 672, gridCol);
            Part<Image>(viewfinder, 838, 44, 1.5f, 672, gridCol);
            // Subtle center rangefinder focus bracket
            Part<Image>(viewfinder, 616, 378, 16, 2, corner); Part<Image>(viewfinder, 648, 378, 16, 2, corner);
            Part<Image>(viewfinder, 639, 358, 2, 14, corner); Part<Image>(viewfinder, 639, 388, 2, 14, corner);
            // Film stock & exposure bar + big 3-2-1 timer overlay
            Box(viewfinder, 320, 664, 640, 44, new Color(0.05f, 0.08f, 0.10f, 0.62f), roundPill);
            viewfinderLabel = Type(viewfinder, "", 336, 664, 608, 44, 21, corner, TextAnchor.MiddleCenter);
            timerBig = Type(viewfinder, "", 540, 260, 200, 200, 148, new Color(1f, 0.94f, 0.78f, 0.92f), TextAnchor.MiddleCenter);
            flashOverlay = Part<Image>(viewfinder, 0, 0, 1280, 760, new Color(1, 1, 1, 0));
            viewfinder.gameObject.SetActive(false);

            // Refined circular focus reticle with charge bar
            marker = Plane("焦点", null, 44, 44, .001f, 58);
            Box(marker, 12, 12, 20, 20, ink, roundPill);
            dot = Box(marker, 16, 16, 12, 12, paper, roundPill);
            bar = Box(marker, 2, 36, 0, 4, orange, roundBox);
            marker.gameObject.SetActive(false);
            Open(false); Caption("", false);
        }

        public void Install(Transform terminal)
        {
            var prev = face; face = null;
            var kiosk = Plane("駅案内", terminal, 1640, 880, .0005f, 0);
            kiosk.localPosition = new Vector3(0, 1.44f, .118f); kiosk.localRotation = Quaternion.Euler(0, 180, 0);
            // V4.5 JR cream station board: warm paper, ink typography and the Chūō orange / green livery.
            Box(kiosk, 0, 0, 1640, 880, paper, roundBox);
            Part<Image>(kiosk, 0, 0, 1640, 36, orange);
            Box(kiosk, 62, 86, 250, 224, orange, roundBox);
            Box(kiosk, 74, 98, 226, 200, paper, roundBox);
            Type(kiosk, "JC", 74, 106, 226, 70, 56, ink, TextAnchor.MiddleCenter);
            Type(kiosk, "07", 74, 172, 226, 118, 104, orange, TextAnchor.MiddleCenter);

            Type(kiosk, SupportsKanji ? "高 円 寺" : "KŌENJI", 364, 58, 760, 170, 122, ink);
            Type(kiosk, "KŌENJI   /   JR CHŪŌ LINE   ·   PLATFORM 4", 370, 228, 820, 74, 42, C("5D6E63"));
            display = Type(kiosk, "", 1080, 62, 480, 230, 158, ink, TextAnchor.MiddleRight);
            Part<Image>(kiosk, 62, 344, 1516, 6, green);

            // Live LED-style train arrival ticker bar!
            Box(kiosk, 62, 372, 1516, 116, C("08191E"), roundBox);
            trainLive = Type(kiosk, "", 96, 376, 1448, 108, 60, C("FFAA44"));

            service = Type(kiosk, "", 76, 514, 1488, 148, 58, ink);
            route = Type(kiosk, "", 76, 678, 1488, 154, 54, C("125C46"));

            string[] names = { "Btn_Era2026", "Btn_Era2126", "Btn_Respawn", "Btn_PhotoMode", "Btn_GuideToggle", "Btn_Comfort", "Btn_Language" };
            for (int i = 0; i < names.Length; i++)
            {
                var b = terminal.Find(names[i]); float width = i < 3 ? 464 : 348;
                var t = Plane("表示 " + i, terminal, width, 132, .0005f, 1);
                t.localRotation = kiosk.localRotation; t.localPosition = b.localPosition + Vector3.forward * .016f;
                Box(t, 0, 0, width, 132, i == 0 ? green : i == 1 ? C("C84B16") : C("1F3B3A"), roundBox);
                buttons[i] = Type(t, "", 12, 0, width - 24, 132, 64, paper, TextAnchor.MiddleCenter);
            }
            face = prev;
        }

        public void Display(bool future, int lang, string step)
        {
            menuChipText.text=lang==0?"菜单  ·  捏合":lang==1?"メニュー · ピンチ":"MENU · PINCH";
            skipChipText.text=lang==0?"跳过教学":lang==1?"スキップ":"SKIP GUIDE";
            display.text = future ? "2126" : "2026";
            route.text = step;
            service.text = lang == 0 ? "高圆寺 4 号站台  ·  中央线快速 东京行  |  请站在黄色安全线内" :
                           lang == 1 ? "高円寺 4番線  ·  中央線快速 東京行  |  黄色い安全線の内側でお待ちください" :
                                       "KŌENJI PLATFORM 4  ·  CHŪŌ RAPID FOR TOKYO  |  Please stand behind the yellow line";
            string[] lines = lang == 0 ? new[] { "2026", "2126", "起点", "摄影", "菜单", "画质", "语言" } :
                             lang == 1 ? new[] { "2026", "2126", "起点", "撮影", "案内", "画質", "言語" } :
                                         new[] { "2026", "2126", "START", "PHOTO", "MENU", "QUALITY", "LANG" };
            for (int i = 0; i < 7; i++) buttons[i].text = lines[i];
        }

        public void UpdateTrainStatus(string statusLine)
        {
            if (trainLive && trainLive.text != statusLine) trainLive.text = statusLine;
        }

        public void SetArchive(bool unlocked) {
            if (unlocked && chapter.texture==cover.texture) {
                var art=Resources.Load<Texture2D>("Brand/Reunion55");
                if(art) chapter.texture=art;
            } else if(!unlocked) chapter.texture=cover.texture;
        }
        public void SetUtilityText(string tutorial, string reset)
        {
            if (utilTutorialText && utilTutorialText.text != tutorial) utilTutorialText.text = tutorial;
            if (utilResetText && utilResetText.text != reset) utilResetText.text = reset;
        }

        public void SetObjective(string text, string sub = "")
        {
            if (!objectiveText) return;
            bool on = !string.IsNullOrEmpty(text) && !sheet.gameObject.activeSelf;
            if (objective.gameObject.activeSelf != on) objective.gameObject.SetActive(on);
            if (on && objectiveText.text != text) objectiveText.text = text;
            if (on && objectiveSub.text != sub) objectiveSub.text = sub;
        }

        public void ShowMenuChip(bool show)
        {
            show = show && !sheet.gameObject.activeSelf;
            if (menuChip.gameObject.activeSelf != show) menuChip.gameObject.SetActive(show);
        }

        public void ShowTutorial(bool show, string title = "", string body = "", string progress = "", bool showSkip = true)
        {
            if (tutorialCard.gameObject.activeSelf != show) tutorialCard.gameObject.SetActive(show);
            guideButton.gameObject.SetActive(false);hereButton.gameObject.SetActive(false);
            if (show)
            {
                if (tutorialTitle.text != title) tutorialTitle.text = title;
                if (tutorialBody.text != body) tutorialBody.text = body;
                if (tutorialProgress.text != progress) tutorialProgress.text = progress;
            }
            bool skip = show && showSkip;
            if (skipChip.gameObject.activeSelf != skip) skipChip.gameObject.SetActive(skip);
        }

        public void SetGaze(float menu, float skip)
        {
            menu = Mathf.Clamp01(menu); skip = Mathf.Clamp01(skip);
            if (menuChipBg) menuChipBg.color = Color.Lerp(ink, orange, menu);
            if (skipChipBg) skipChipBg.color = Color.Lerp(C("5A2E1E"), orange, skip);
        }

        public void SetAccessibility(bool large)
        {
            void Sz(Text t, int pt) { if (!t) return; t.fontSize = pt; t.resizeTextMaxSize = pt; }
            Sz(tutorialTitle, large ? 42 : 36);
            Sz(tutorialBody, large ? 37 : 31);
            Sz(tutorialProgress, large ? 25 : 22);
            Sz(objectiveText, large ? 28 : 24);
            Sz(objectiveSub, large ? 21 : 18);
            Sz(status, large ? 30 : 26);
            Sz(help, large ? 22 : 20);
            Sz(journalFull, large ? 25 : 23);
            Sz(journalLeft, large ? 23 : 21);
            Sz(journalRight, large ? 23 : 21);
        }

        public void SetDiagnostic(bool show, string text)
        {
            if (!diagPanel) return;
            if (diagPanel.gameObject.activeSelf != show) diagPanel.gameObject.SetActive(show);
            if (show && diagText.text != text) diagText.text = text;
        }

        public void PlaceStart(Transform head)
        {
            Vector3 fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (fwd.sqrMagnitude < .1f) fwd = head.forward;
            Vector3 pos = head.position + fwd * 1.42f - Vector3.up * .015f;
            startCard.position = pos;
            startCard.rotation = Quaternion.LookRotation(pos - head.position, Vector3.up);
        }

        public void ShowStart(bool show, bool loading, string state, string body, string primary, string secondary, string footer)
        {
            startLoading = loading;
            if (startCard.gameObject.activeSelf != show) startCard.gameObject.SetActive(show);
            if (!show) return;
            startState.text = state; startBody.text = body; startFooter.text = footer;
            startPrimary.gameObject.SetActive(!loading); startPrimaryText.gameObject.SetActive(!loading);
            startSecondary.gameObject.SetActive(!loading); startSecondaryText.gameObject.SetActive(!loading);
            startProgress.gameObject.SetActive(loading); startBar.gameObject.SetActive(loading);
            if (!loading)
            {
                startPrimaryText.text = primary; startSecondaryText.text = secondary;
                SetStartHover(-1, 0f);
            }
        }
        public void HideStart()
        {
            startLoading = false;
            if (startCard && startCard.gameObject.activeSelf) startCard.gameObject.SetActive(false);
        }

        public void SetStartProgress(float p, string text)
        {
            p = Mathf.Clamp01(p);
            if (startBar) startBar.rectTransform.sizeDelta = new Vector2(1052f * p, 10f);
            if (startProgress && startProgress.text != text) startProgress.text = text;
        }

        public void SetStartHover(int choice, float dwell)
        {
            if (startLoading) return;
            startPrimary.color = choice == 0 ? Color.Lerp(green, orange, .35f + .65f * Mathf.Clamp01(dwell)) : green;
            startSecondary.color = choice == 1 ? Color.Lerp(C("E7DFC9"), orange, .35f + .65f * Mathf.Clamp01(dwell)) : C("E7DFC9");
            startPrimaryText.color = choice == 0 ? paper : paper;
            startSecondaryText.color = choice == 1 ? paper : ink;
        }

        public int StartPoint(Ray ray)
        {
            if (startLoading || !startCard.gameObject.activeSelf) return -1;
            var plane = new UnityEngine.Plane(startCard.forward, startCard.position);
            if (!plane.Raycast(ray, out float t) || t > 5f) return -1;
            Vector3 pos = ray.GetPoint(t);
            if (startPrimary.rectTransform.rect.Contains(startPrimary.rectTransform.InverseTransformPoint(pos))) return 0;
            if (startSecondary.rectTransform.rect.Contains(startSecondary.rectTransform.InverseTransformPoint(pos))) return 1;
            return -1;
        }

        // Keep gaze targets in the user's comfortable field of view only when they are not being looked at.
        bool postalLayout;
        public void UsePostLayout(bool enabled)
        {
            if(enabled==postalLayout) return;
            postalLayout=enabled;
            objective.localPosition=enabled?new Vector3(-.17f,.50f,1.20f):new Vector3(-.17f,.245f,1.20f);
            caption.localPosition=new Vector3(0,enabled?-.53f:-.335f,1.25f);
            PlaceGazeChips(eye.transform,false,true);
        }
        public void PlaceGazeChips(Transform head, bool showSkip, bool force = false)
        {
            Vector3 fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (fwd.sqrMagnitude < .1f) fwd = head.forward;
            // Unity is left-handed: screen-right = up × forward (for a -Z-facing head this is world -X).
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            PlaceChip(menuChip,head,head.position+(postalLayout
                ? fwd*.99f+right*.50f+Vector3.up*.33f
                : fwd*.94f+right*.32f+Vector3.up*.225f),force);
            if (showSkip) PlaceChip(skipChip, head, head.position + fwd * 1.12f + right * .28f - Vector3.up * .30f, force);
        }
        void PlaceChip(RectTransform chip, Transform head, Vector3 desired, bool force = false)
        {
            Vector3 to = chip.position - head.position;
            float dist = to.magnitude;
            float dot = dist > .01f ? Vector3.Dot(head.forward, to / dist) : 1f;
            if (force || dist > 1.6f || dist < .55f || dot < (postalLayout?.76f:.845f))
            {
                chip.position = desired;
                chip.rotation = Quaternion.LookRotation(desired - head.position, Vector3.up);
            }
        }

        public int ChipPoint(Ray ray,out Vector3 point)
        {
            point=default;
            for(int i=0;i<4;i++) {
                var t=i==0?menuChip:i==1?skipChip:i==2?guideButton.rectTransform:hereButton.rectTransform;
                if(!t.gameObject.activeInHierarchy) continue;
                var plane=new UnityEngine.Plane(t.forward,t.position);
                if(plane.Raycast(ray,out float d) && d<2f) {
                    var p=ray.GetPoint(d); Vector2 xy=(Vector2)t.InverseTransformPoint(p)-t.rect.center;
                    if(Mathf.Abs(xy.x)<=t.rect.width*(i>=2?.5f:.55f) && Mathf.Abs(xy.y)<=t.rect.height*.76f) { point=p; return i; }
                }
            }
            return -1;
        }
        public void Open(bool visible)
        {
            sheet.gameObject.SetActive(visible); hover = -1;
            if (!visible) return;
            SetObjective(""); ShowMenuChip(false); ShowTutorial(false); Caption("",false);
            var dir = Vector3.ProjectOnPlane(eye.transform.forward, Vector3.up).normalized;
            if (dir.sqrMagnitude < .5f) dir = eye.transform.parent.forward;
            sheet.position = eye.transform.position + dir * 1.43f - Vector3.up * .058f;
            sheet.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        RectTransform practiceTicket;
        Image ticketSeal;
        public void PracticeTicket(bool show,bool held,Vector3 center)
        {
            if(show && !practiceTicket) {
                practiceTicket=Plane("乗車練習券",null,380,192,.00027f,51);
                Box(practiceTicket,0,0,380,192,paper,roundBox);
                Box(practiceTicket,0,0,380,49,ink,roundBox);
                Type(practiceTicket,"JC   07      KŌENJI    /    04",17,4,348,39,24,paper);
                Type(practiceTicket,"2026  →  2126",18,53,255,80,39,ink);
                for(int j=0;j<7;j++)Box(practiceTicket,274,58+j*18,2,10,gold);
                ticketSeal=Box(practiceTicket,290,80,70,70,orange,roundPill);
                Type(practiceTicket,"百",290,80,70,70,40,paper,TextAnchor.MiddleCenter);
                Box(practiceTicket,20,134,232,3,orange);
                Type(practiceTicket,"高 円 寺         17 : 18",21,139,230,40,22,green);
            }
            if(!practiceTicket)return;
            practiceTicket.gameObject.SetActive(show);
            if(!show)return;
            practiceTicket.SetPositionAndRotation(center,eye.transform.rotation);
            ticketSeal.color=held?green:orange;
        }
        public void PlaceAction(Vector3 point)
        {
            Vector3 away=Vector3.ProjectOnPlane(point-eye.transform.position,Vector3.up);
            if(away.sqrMagnitude<.8f || away.sqrMagnitude>3.5f) return;
            sheet.position=point;
            sheet.rotation=Quaternion.LookRotation(away,Vector3.up);
        }

        public void Paint(int tab, bool future, int stamps, int recycle, string[] tabNames, string[] lines,
            string leftCol, string rightCol, string fullBody, string name, string goal, string guidance, int page=0)
        {
            currentTab = tab;
            title.text = name; year.text = future ? "2126" : "2026";
            quest.text = goal;
            progress.text = (stamps >= 10 ? "★ " : "") + stamps + " / 10   +" + recycle;
            progress.color = stamps >= 10 ? gold : green;
            help.text = guidance;
            for (int i = 0; i < 5; i++) tabLabels[i].text = tabNames[i];

            bool isCard = (tab == 1 || tab == 2);
            journalBox.gameObject.SetActive(isCard);
            if (isCard)
            {
                bool twoCol = (tab == 1);
                bool illustrated=tab==2 && page==4 && chapter.texture!=null;
                chapter.gameObject.SetActive(illustrated);
                journalFull.rectTransform.sizeDelta=new Vector2(illustrated?398:856,322);
                journalFull.resizeTextForBestFit=illustrated; journalFull.resizeTextMinSize=17;
                journalFull.resizeTextMaxSize=23;
                journalLeft.gameObject.SetActive(twoCol);
                journalRight.gameObject.SetActive(twoCol);
                journalFull.gameObject.SetActive(!twoCol);
                if (twoCol) { journalLeft.text = leftCol; journalRight.text = rightCol; }
                else { journalFull.text = fullBody; }
            }
            for (int i = 0; i < 10; i++)
            {
                bool show = !isCard || i >= 8;
                keys[i].gameObject.SetActive(show);
                labels[i].gameObject.SetActive(show);
                if (show) labels[i].text = lines[i];
            }
            RefreshStyles();
        }

        void RefreshStyles()
        {
            if (utilTutorial) utilTutorial.color = hover == 14 ? orange : tabIdle;
            if (utilReset) utilReset.color = hover == 15 ? orange : C("5A2E1E");
            for (int i = 0; i < 5; i++)
            {
                bool hov = (hover == i);
                bool active = (i == currentTab);
                tabs[i].color = hov ? orange : (active ? green : tabIdle);
                tabBars[i].gameObject.SetActive(active || hov);
                tabLabels[i].color = paper;
            }
            for (int i = 0; i < 10; i++)
            {
                if (!keys[i].gameObject.activeSelf) continue;
                bool hov = (hover == (i==0 ? 16 : i+4));
                bool primary = (currentTab == 5 && i == 1) || (currentTab == 6 && i == 0) || (currentTab == 0 && i == 0) || ((currentTab == 1 || currentTab == 2) && i == 8);
                bool closeBtn = (i == 9);
                keys[i].color = hov ? orange : primary ? green : closeBtn ? ink : mist;
                labels[i].color = (hov || primary || closeBtn) ? paper : ink;
            }
        }

        public int Point(Ray ray, out Vector3 pos)
        {
            int choice = -1; pos = ray.GetPoint(1.1f);
            var plane = new UnityEngine.Plane(sheet.forward, sheet.position);
            if (plane.Raycast(ray, out float t) && t < 4)
            {
                pos = ray.GetPoint(t);
                for (int i = 0; i < 5; i++)
                {
                    var r = tabs[i].rectTransform;
                    if (r.rect.Contains(r.InverseTransformPoint(pos))) { choice = i; break; }
                }
                if (choice < 0)
                {
                    for (int i = 0; i < 10; i++)
                    {
                        if (!keys[i].gameObject.activeSelf) continue;
                        var r = keys[i].rectTransform;
                        if (r.rect.Contains(r.InverseTransformPoint(pos))) { choice = i==0 ? 16 : i+4; break; }
                    }
                }
                if (choice < 0)
                {
                    if (utilTutorial.rectTransform.rect.Contains(utilTutorial.rectTransform.InverseTransformPoint(pos))) choice = 14;
                    else if (utilReset.rectTransform.rect.Contains(utilReset.rectTransform.InverseTransformPoint(pos))) choice = 15;
                }
            }
            if (choice != hover) { hover = choice; RefreshStyles(); }
            return choice;
        }

        public void SetPhotoOverlay(bool show, string label, float flashAlpha, string countdownText = "")
        {
            if (viewfinder.gameObject.activeSelf != show) viewfinder.gameObject.SetActive(show);
            if (!show) return;
            if (viewfinderLabel.text != label) viewfinderLabel.text = label;
            if (timerBig && timerBig.text != countdownText) timerBig.text = countdownText;
            flashOverlay.color = new Color(1f, 0.98f, 0.94f, Mathf.Clamp01(flashAlpha));
        }

        public void Cursor(bool show, Vector3 p, bool valid, float held,bool pressed=false,bool confirmed=false)
        {
            if (marker.gameObject.activeSelf != show) marker.gameObject.SetActive(show);
            if (!show) return;
            Vector3 mp = Vector3.Lerp(p, eye.transform.position, .018f);
            if ((marker.position - mp).sqrMagnitude > 1e-8f) marker.position = mp;
            marker.rotation = eye.transform.rotation;
            float sc = .00073f * Vector3.Distance(eye.transform.position, p);
            if (Mathf.Abs(marker.localScale.x - sc) > 1e-5f) marker.localScale = Vector3.one * sc;
            Color dc = confirmed ? gold : pressed ? orange : valid ? new Color(.28f, .96f, .80f) : paper;
            if (dot.color != dc) dot.color = dc;
            Vector2 sd = new Vector2(40 * Mathf.Clamp01(held), 4);
            if (bar.rectTransform.sizeDelta != sd) bar.rectTransform.sizeDelta = sd;
        }

        public void Caption(string text, bool notice)
        {
            bool active = text.Length > 0;
            if (caption.gameObject.activeSelf != active) caption.gameObject.SetActive(active);
            if (!active) return;
            if (status.text != text) status.text = text;
            Color sc = notice ? paper : mist;
            if (status.color != sc) status.color = sc;
        }
    }
}
