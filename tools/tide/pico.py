"""One-time source migration from the archived V5.2 runtime. Source-of-truth remains the Unity scripts."""
from pathlib import Path
base=Path(__file__).resolve().parents[2]
root=base/'pico-unity/Assets/Koenji/Runtime'
p=root/'StationGame.cs'
s=p.read_text('utf-8-sig')
if 'TidePost post;' in s:raise SystemExit('Tide already linked')
def span(start,end,new):
 global s
 l=s.index(start);r=s.index(end,l);s=s[:l]+new+s[r:]
span('        GameObject echoRing, bootRingRoot;', '        public bool TutorialActive', '''        GameObject echoRing;
        TidePost post;
        int tideReply;
        public TidePost PostOffice => post;
''')
span('        void EnsureBootRings()', '        public void SkipStartGate()', '''        void BuildEchoRing()
        {
            var prefab=Resources.Load<GameObject>("TidePost");
            if (!prefab) { Debug.LogError("TIDE missing baked prefab. Run TideAtelier.Bind."); return; }
            echoRing=Instantiate(prefab,new Vector3(-1.90f,.04f,4.6f),Quaternion.Euler(0,180,0),world);
            echoRing.name="EchoRing";
            post=echoRing.GetComponent<TidePost>();
            interactive["EchoRing"]=post.center;
            interactive["TideSea"]=post.waves;
            interactive["TideRail"]=post.wheels;
            echoRing.SetActive(false);
        }
        void TickEchoRing(float dt)
        {
            if (!post) return;
            bool available=future && !Crossing;
            float distance=Vector3.Distance(EyeFloor,post.transform.position);
            post.Drive(available, memories==AllMemoriesMask,lang,distance,volMaster/5f,volMaster*volSfx/25f);
            if (post.delivered)
            {
                post.delivered=false; echoRingHeard=true; endingSeen=true; tideReply=post.rail?2:1;
                objectiveCache=""; Save();
                Debug.Log("TIDE reply delivered "+tideReply);
            }
        }
        void TouchEchoRing()
        {
            if (!post || !future || Crossing) return;
            if (memories!=AllMemoriesMask) {
                Hint(L("集齐十枚残响，再来潮汐邮局。","十の残響を集めて、潮汐郵便局へ。","Bring ten echoes to the Tide Post Office."));return;
            }
            endingActive=endingPending=false;
            board.ShowTutorial(false); board.SetObjective(""); board.ShowMenuChip(true);
            noticeUntil=0; objectiveCache=""; PlayTheme(false,0);
            post.Press(0);
        }
''')
s='\n'.join(line for line in s.split('\n') if not any(a in line for a in ('EnsureBootRings();','TickBootRings();','if (bootRingRoot)')))
s=s.replace('Resources.Load<AudioClip>("Brand/theme_echoes")','Resources.Load<AudioClip>("Brand/watch")')
s=s.replace('PlayerPrefs.SetInt(Pref + "echoRingHeard"', 'PlayerPrefs.SetInt(Pref + "tideReply", tideReply);\n            PlayerPrefs.SetInt(Pref + "echoRingHeard"')
s=s.replace('echoRingHeard = Read(', 'tideReply = Mathf.Clamp(Read("tideReply",0),0,2);\n            echoRingHeard = Read(')
s=s.replace('echoRingHeard = false; endingVariant = 0;', 'if(post) post.Cancel(); tideReply=0; echoRingHeard = false; endingVariant = 0;')
s=s.replace('if (!suppressEnding) { endingPending = true; endingAt = Time.unscaledTime + 2.8f; }','// The tenth echo invites a reply. Only the delivered paper boat sets endingSeen.\n                    endingPending = false;')
s=s.replace('bool showObj = tutorialStep < 0','bool showObj = (!post || post.page<2) && tutorialStep < 0')
s=s.replace('            TouchEchoRing();\n            Debug.Log("V5ECHO CHECK','''            tutorialStep=-1;
            if (post) { post.Cancel(); post.Drive(true,true,lang,1.8f,.8f,.8f); }
            TouchEchoRing();
            Debug.Log("V5ECHO CHECK''')
s=s.replace('public void CloseEndingCheck()\n        {','public void CloseEndingCheck()\n        {\n            if(post) post.Cancel();')
# Physical obstacle covers wood only. Trigger volume is entirely in front of it.
s=s.replace('            p.y = 0;\n            return !Physics.CheckCapsule', '''            if (future && post && Mathf.Abs(p.x+1.9f)<1.26f && p.z>3.56f && p.z<5.22f) return false;
            p.y = 0;
            return !Physics.CheckCapsule''')
s=s.replace('goalText, helpText);','goalText, helpText, codexPage);')
s=s.replace('「残响之环」','「残响之环·潮汐邮局」').replace('「残響の輪」','「残響の輪・潮汐郵便局」').replace('Ring of Echoes','Tide Post')
s=s.replace('★ 十枚残響が揃った (10/10)  /  2126 北端の「残響の輪・潮汐郵便局」で、百年越しの手紙を聴こう。','★ 十枚残响已集齐。到 2126 北端的潮汐邮局回信。')
span('                        "【残响 5/5','            }\n        }\n','''                        "05     三日月澪  /  アオイ\\n\\n澪在最后一班车开走后，把站门的钥匙和一张单程票留给百年后的旅人。\\n\\nアオイ录下潮声，也录下列车。你想让澪听见哪一种？\\n\\n2126 年 · 潮汐邮局",
                        "05     三日月 澪  /  アオイ\\n\\n最後の電車を見送った澪は、百年後の旅人に駅の鍵と片道切符を残した。\\n\\nアオイが録った波と電車。澪にどちらを届けよう。\\n\\n2126年・潮汐郵便局",
                        "05     MIO  /  AOI\\n\\nAfter the last departure, Mio left her keys and a one-way ticket for a traveller a century away.\\n\\nAoi recorded the tide and a train. Which sound will you send home?\\n\\n2126    /    TIDE POST");
''')
# The selectable codex page shows the played route after delivery.
s=s.replace('switch (codexPage % 5)','''if (codexPage==4 && tideReply>0) return tideReply==1
                ? L("05    已投递  /  潮声\\n\\n“我回来了。鞋里还进了点沙子。”\\n\\n——三日月澪，2026 年 8 月 31 日","05    配達済  /  波音\\n\\n「ただいま。靴にね、砂が入っちゃった。」\\n\\n三日月 澪    2026.08.31","05    DELIVERED  /  TIDE\\n\\n“I’m home. I’ve got a little sand in my shoes.”\\n\\nMio Mikazuki    31 AUG 2026")
                : L("05    已投递  /  末班车\\n\\n“我回来了。这次，我也坐到了靠窗那一侧。”\\n\\n——三日月澪，2026 年 8 月 31 日","05    配達済  /  終電\\n\\n「ただいま。今度は私も窓側に座れたよ。」\\n\\n三日月 澪    2026.08.31","05    DELIVERED  /  TRAIN\\n\\n“I’m home. I finally got the window seat.”\\n\\nMio Mikazuki    31 AUG 2026");
            switch (codexPage % 5)''')
p.write_text(s,'utf-8')
p=root/'StationItems.cs';s=p.read_text('utf-8-sig')
s=s.replace('case "Item_Ticket_2026": return L(','''case "EchoRing": return L("潮汐邮局 · 投递","潮汐郵便局・投函","Tide Post · Send");
                case "TideSea": return L("寄回潮声","波音を送る","Send the tide");
                case "TideRail": return L("寄回末班车","終電を送る","Send the train");
                case "Item_Ticket_2026": return L(''',1)
s=s.replace('case "EchoRing": TouchEchoRing(); break;','''case "EchoRing": TouchEchoRing(); break;
                case "TideSea": if(post) post.Press(-1); break;
                case "TideRail": if(post) post.Press(1); break;''')
p.write_text(s,'utf-8')
p=root/'RailBoard.cs';s=p.read_text('utf-8-sig')
s=s.replace('readonly Image startLogo, brandMark;', 'readonly Image startLogo, brandMark;\n        readonly RawImage chapter, cover;')
s=s.replace('var embTex = Resources.Load<Texture2D>("Brand/emblem");','''var gallery=Resources.Load<GameObject>("TidePost");
            Texture2D Plate(string path) {
                if(!gallery)return null;
                var tr=gallery.transform.Find("Automaton/"+path);
                return tr ? tr.GetComponent<MeshRenderer>().sharedMaterial.mainTexture as Texture2D : null;
            }
            var embTex = Plate("Case/mark") ?? Resources.Load<Texture2D>("Brand/emblem");''')
s=s.replace('Resources.Load<Texture2D>("Brand/logo_start")','Resources.Load<Texture2D>("Brand/title")')
s=s.replace('startLogo = Part<Image>(startCard, 42, 18, 1096, 262, Color.white);','''cover=Part<RawImage>(startCard,591,12,577,286,Color.white);
            cover.texture=Plate("Mio/portraits"); cover.gameObject.SetActive(cover.texture!=null);
            startLogo = Part<Image>(startCard, 15, 26, 573, 255, Color.white);''')
s=s.replace('journalBox.gameObject.SetActive(false);','''chapter=Part<RawImage>(journalBox,442,69,446,223,Color.white);
            chapter.texture=Plate("Mio/portraits");
            journalBox.gameObject.SetActive(false);''',1)
s=s.replace('string name, string goal, string guidance)','string name, string goal, string guidance, int page=0)')
s=s.replace('bool twoCol = (tab == 1);','''bool twoCol = (tab == 1);
                bool illustrated=tab==2 && page==4 && chapter.texture!=null;
                chapter.gameObject.SetActive(illustrated);
                journalFull.rectTransform.sizeDelta=new Vector2(illustrated?398:856,322);
                journalFull.resizeTextForBestFit=illustrated; journalFull.resizeTextMinSize=17;
                journalFull.resizeTextMaxSize=23;''')
for x,y in {'10262C':'10243B','0A191E':'061629','FAF5E8':'FFF4DF','EFE8D5':'F3E5CB','0D6E60':'145660','E45714':'E64B29','1B3B44':'1A3853','E2E8DC':'E4E7DF','B8D4CA':'B9D9E3'}.items():s=s.replace(x,y)
p.write_text(s,'utf-8')
