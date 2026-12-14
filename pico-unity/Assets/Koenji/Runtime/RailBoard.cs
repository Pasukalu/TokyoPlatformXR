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
        readonly Image[] tabs = new Image[4];
        readonly Image[] tabBars = new Image[4];
        readonly Text[] tabLabels = new Text[4];
        readonly Image[] keys = new Image[10];
        readonly Text[] labels = new Text[10];
        readonly RectTransform journalBox;
        readonly Text journalLeft, journalRight, journalFull;

        // Restrained Japanese railway palette (washi cream, deep slate-teal, Chuo vermilion, enamel forest)
        readonly Color ink = C("10262C"), frame = C("0A191E"), paper = C("FAF5E8"), cardBg = C("EFE8D5");
        readonly Color green = C("0D6E60"), orange = C("E45714"), mist = C("E2E8DC"), tabIdle = C("1B3B44"), gold = C("B87E1E"), rule = C("C8D0C6");
        static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
        public bool Visible => sheet.gameObject.activeSelf;
        int hover = -1, currentTab;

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

            // Outer framed spatial tablet with soft drop border (eliminates harsh raw rectangle)
            sheet = Plane("高円寺  /  旅程", null, 1004, 884, .00130f, 44);
            Box(sheet, 0, 0, 1004, 884, new Color(frame.r, frame.g, frame.b, 0.96f), roundBox);
            Box(sheet, 10, 10, 984, 864, paper, roundBox);
            // Deep slate header band + Chuo vermilion transit stripe
            Box(sheet, 10, 10, 984, 132, ink, roundBox);
            Part<Image>(sheet, 10, 126, 984, 18, ink); // square lower header join
            Part<Image>(sheet, 10, 138, 984, 7, orange);

            // Authentic JR JC 07 rounded square emblem
            Box(sheet, 44, 30, 88, 86, orange, roundBox);
            Box(sheet, 50, 36, 76, 74, paper, roundBox);
            Type(sheet, "JC", 50, 38, 76, 30, 22, ink, TextAnchor.MiddleCenter);
            Type(sheet, "07", 50, 62, 76, 46, 40, orange, TextAnchor.MiddleCenter);

            title = Type(sheet, "", 156, 20, 480, 68, 50, paper);
            Type(sheet, "KŌENJI  /  JR CHŪŌ RAPID", 158, 88, 460, 30, 20, C("B8D4CA"));
            year = Type(sheet, "2026", 650, 22, 308, 100, 72, paper, TextAnchor.MiddleRight);

            // Top 4 rounded navigation tabs (cmd 0..3) with active vermilion indicator underline
            for (int i = 0; i < 4; i++)
            {
                int tx = 44 + i * 231;
                tabs[i] = Box(sheet, tx, 160, 220, 56, tabIdle, roundBox);
                tabBars[i] = Part<Image>(sheet, tx + 24, 211, 172, 5, orange);
                tabLabels[i] = Type(sheet, "", tx + 10, 160, 200, 52, 23, paper, TextAnchor.MiddleCenter);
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
            journalBox.gameObject.SetActive(false);

            Part<Image>(sheet, 44, 768, 916, 2, rule);
            help = Type(sheet, "", 44, 778, 916, 76, 20, green);

            // Sleek rounded floating HUD toast caption
            caption = Plane("案内", eye.transform, 1140, 76, .00076f, 52);
            caption.localPosition = new Vector3(0, -.335f, 1.25f);
            Box(caption, 0, 0, 1140, 76, new Color(.035f, .092f, .108f, .92f), roundPill);
            Box(caption, 14, 14, 8, 48, orange, roundBox);
            status = Type(caption, "", 36, 0, 1084, 76, 26, paper, TextAnchor.MiddleCenter);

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
            display.text = future ? "2126" : "2026";
            route.text = step;
            service.text = lang == 0 ? "高圆寺 4 号站台  ·  中央线快速 东京行  |  请站在黄色安全线内" :
                           lang == 1 ? "高円寺 4番線  ·  中央線快速 東京行  |  黄色い安全線の内側でお待ちください" :
                                       "KŌENJI PLATFORM 4  ·  CHŪŌ RAPID FOR TOKYO  |  Please stand behind the yellow line";
            string[] lines = lang == 0 ? new[] { "2026", "2126", "起点", "摄影", "菜单", "舒适", "语言" } :
                             lang == 1 ? new[] { "2026", "2126", "起点", "撮影", "案内", "演出", "言語" } :
                                         new[] { "2026", "2126", "START", "PHOTO", "MENU", "FX", "LANG" };
            for (int i = 0; i < 7; i++) buttons[i].text = lines[i];
        }

        public void UpdateTrainStatus(string statusLine)
        {
            if (trainLive && trainLive.text != statusLine) trainLive.text = statusLine;
        }

        public void Open(bool visible)
        {
            sheet.gameObject.SetActive(visible); hover = -1;
            if (!visible) return;
            var dir = Vector3.ProjectOnPlane(eye.transform.forward, Vector3.up).normalized;
            if (dir.sqrMagnitude < .5f) dir = eye.transform.parent.forward;
            sheet.position = eye.transform.position + dir * 1.43f - Vector3.up * .058f;
            sheet.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        public void Paint(int tab, bool future, int stamps, int recycle, string[] tabNames, string[] lines,
            string leftCol, string rightCol, string fullBody, string name, string goal, string guidance)
        {
            currentTab = tab;
            title.text = name; year.text = future ? "2126" : "2026";
            quest.text = goal;
            progress.text = (stamps >= 10 ? "★ " : "") + stamps + " / 10   +" + recycle;
            progress.color = stamps >= 10 ? gold : green;
            help.text = guidance;
            for (int i = 0; i < 4; i++) tabLabels[i].text = tabNames[i];

            bool isCard = (tab == 1 || tab == 2);
            journalBox.gameObject.SetActive(isCard);
            if (isCard)
            {
                bool twoCol = (tab == 1);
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
            for (int i = 0; i < 4; i++)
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
                bool hov = (hover == i + 4);
                bool primary = (currentTab == 0 && i == 0) || ((currentTab == 1 || currentTab == 2) && i == 8);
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
                for (int i = 0; i < 4; i++)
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
                        if (r.rect.Contains(r.InverseTransformPoint(pos))) { choice = i + 4; break; }
                    }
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

        public void Cursor(bool show, Vector3 p, bool valid, float held)
        {
            if (marker.gameObject.activeSelf != show) marker.gameObject.SetActive(show);
            if (!show) return;
            marker.position = Vector3.Lerp(p, eye.transform.position, .018f); marker.rotation = eye.transform.rotation;
            marker.localScale = Vector3.one * (.00073f * Vector3.Distance(eye.transform.position, p));
            dot.color = valid ? new Color(.28f, .96f, .80f) : paper;
            bar.rectTransform.sizeDelta = new Vector2(40 * Mathf.Clamp01(held), 4);
        }

        public void Caption(string text, bool notice)
        {
            bool active = text.Length > 0;
            if (caption.gameObject.activeSelf != active) caption.gameObject.SetActive(active);
            if (!active) return;
            if (status.text != text) status.text = text;
            status.color = notice ? paper : mist;
        }
    }
}
