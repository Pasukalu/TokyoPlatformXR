using UnityEngine;
using System.Collections.Generic;

namespace Koenji
{
    public sealed partial class StationGame
    {
        sealed class Prop
        {
            public Transform t;
            public Vector3 pos;
            public Quaternion rot;
            public BoxCollider collider;
            public Rigidbody body;
            public bool can;
            public int step, kind;
            public Renderer skin;
        }
        readonly List<Prop> props = new List<Prop>();
        readonly Dictionary<string, BoxCollider> interactive = new Dictionary<string, BoxCollider>();
        Transform held;
        Prop item;
        Transform terminal;
        Light torch;

        // V3.6 animated story prop transforms
        Transform windChimeT, stampHandleT, stampStampedT, capsuleLidT, capsuleLedLockT, capsuleLedOpenT, capsuleTicketT;
        float chimeExcite, stampPressTimer, capsuleOpenAnim;

        readonly Color[] cans = { new Color(.09f, .5f, .71f), new Color(.56f, .24f, .08f), new Color(.08f, .59f, .35f), new Color(.85f, .65f, .15f) };
        public BoxCollider FindSite(string key) => interactive[key];
        public bool TorchLit => torch && torch.enabled;

        void Gather()
        {
            terminal = world.Find("SharedInteraction/StationInfoTerminal");
            Vector3 shift = new Vector3(-.37f, 0, 8.49f) - terminal.position;
            terminal.position += shift;
            foreach (var node in new[] { "Item_Ticket_2026", "Item_OldPhoto_2126", "Item_ICCard", "Item_Flashlight" })
            {
                Transform t = node == "Item_Ticket_2026" ? day.transform.Find("Props_2026/" + node) :
                    node == "Item_OldPhoto_2126" ? ruins.transform.Find("Props_2126/" + node) : world.Find("SharedInteraction/CrossEraProps/" + node);
                t.position += shift;
            }
            Show(terminal, "BilingualLegendPlaque", false);
            var box = terminal.Find("MainCabinet").gameObject;
            if (!box.GetComponent<BoxCollider>()) box.AddComponent<BoxCollider>();
            foreach (var c in world.GetComponentsInChildren<BoxCollider>(true))
            {
                if (c.gameObject.layer != 8) continue;
                interactive[c.name] = c;
                if (!c.name.StartsWith("DrinkCan_") && !c.name.StartsWith("Item_")) continue;
                var p = new Prop { t = c.transform, collider = c, pos = c.transform.position, rot = c.transform.rotation, can = c.name.StartsWith("DrinkCan_") };
                p.body = p.t.gameObject.AddComponent<Rigidbody>(); p.body.isKinematic = true; p.body.mass = p.can ? .34f : .12f;
                p.body.interpolation = RigidbodyInterpolation.None;
                p.skin = p.t.GetComponentInChildren<MeshRenderer>(true);
                props.Add(p);
            }
            torch = FindSite("Item_Flashlight").GetComponentInChildren<Light>(true);

            // Cache V3.6 animated story prop nodes if present
            if (interactive.TryGetValue("Prop_WindChime_2126", out var wc)) windChimeT = wc.transform;
            if (interactive.TryGetValue("StationStampDesk_2026", out var sd))
            {
                stampHandleT = sd.transform.Find("StampHandle");
                stampStampedT = sd.transform.Find("StampSheetStamped");
            }
            if (interactive.TryGetValue("Prop_TimeCapsule_2126", out var tc))
            {
                capsuleLidT = tc.transform.Find("CapsuleLid");
                capsuleLedLockT = tc.transform.Find("SealLedLocked");
                capsuleLedOpenT = tc.transform.Find("SealLedOpen");
                capsuleTicketT = tc.transform.Find("GoldenTicketInside");
            }

            ResetItems();
            Debug.Log($"KOENJI SITES {interactive.Count} props={props.Count}");
        }

        void SyncCapsuleVisual()
        {
            bool unlocked = (memories & 512) != 0;
            if (capsuleLedLockT) capsuleLedLockT.gameObject.SetActive(!unlocked);
            if (capsuleLedOpenT) capsuleLedOpenT.gameObject.SetActive(unlocked);
            if (capsuleTicketT) capsuleTicketT.gameObject.SetActive(unlocked);
            if (unlocked && capsuleOpenAnim < 0.01f) capsuleOpenAnim = 1f;
            if (stampStampedT) stampStampedT.gameObject.SetActive((memories & 64) != 0);
        }

        void TickStoryPropAnimations(float dt)
        {
            if (windChimeT && future)
            {
                chimeExcite = Mathf.Max(0f, chimeExcite - dt * 0.45f);
                float amp = (weather == 1 ? 8.5f : 3.2f) + chimeExcite * 22f;
                float ang = Mathf.Sin(Time.time * (2.6f + chimeExcite * 3f)) * amp;
                windChimeT.localRotation = Quaternion.Euler(ang * 0.4f, 0f, ang);
            }
            if (stampHandleT && !future && stampPressTimer > 0f)
            {
                stampPressTimer = Mathf.Max(0f, stampPressTimer - dt * 2.4f);
                float arc = Mathf.Sin(stampPressTimer * Mathf.PI);
                // Smoothly swings from ink pad (+0.145) over to stamp card (-0.09) and presses down!
                float sx = Mathf.Lerp(0.145f, -0.09f, arc);
                float sy = 0.972f + 0.045f * Mathf.Sin(stampPressTimer * Mathf.PI * 2f) * (stampPressTimer > 0.5f ? 1f : -0.35f) - 0.032f * arc * arc;
                stampHandleT.localPosition = new Vector3(sx, sy, 0.035f);
            }
            if (capsuleLidT && future)
            {
                float target = (memories & 512) != 0 ? 1f : 0f;
                capsuleOpenAnim = Mathf.MoveTowards(capsuleOpenAnim, target, dt * 1.4f);
                capsuleLidT.localRotation = Quaternion.Euler(-106f * capsuleOpenAnim, 0f, 0f);
                if (capsuleTicketT && capsuleTicketT.gameObject.activeSelf)
                {
                    capsuleTicketT.localPosition = new Vector3(0, 0.865f + 0.018f * Mathf.Sin(Time.time * 2.2f), 0.01f);
                }
            }
        }

        static void Show(Transform t, string name, bool yes)
        {
            var child = t.Find(name);
            if (child) child.gameObject.SetActive(yes);
        }
        static void PhysicsMode(Prop p, bool sim)
        {
            if (!sim)
            {
                if (!p.body.isKinematic) { p.body.linearVelocity = Vector3.zero; p.body.angularVelocity = Vector3.zero; }
                p.body.collisionDetectionMode = CollisionDetectionMode.Discrete; p.body.isKinematic = true;
                p.collider.isTrigger = true;
            }
            else
            {
                p.collider.isTrigger = false; p.body.isKinematic = false;
                p.body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            }
        }
        void Restore(Prop p)
        {
            PhysicsMode(p, false); p.collider.enabled = true; p.t.SetPositionAndRotation(p.pos, p.rot);
            p.step = 0;
            if (p.can) p.t.gameObject.SetActive(false);
            else
            {
                foreach (string n in new[] { "StateFront", "StateFrontPhoto", "Newspaper_Folded" }) Show(p.t, n, true);
                foreach (string n in new[] { "StateBack", "StateBackNote", "Newspaper_Unfolded", "TicketValidatedStamp", "FlashlightBeamCone" }) Show(p.t, n, false);
            }
        }
        public void ResetItems()
        {
            held = null; item = null;
            if (torch) torch.enabled = false;
            foreach (var p in props) Restore(p);
            Physics.SyncTransforms(); // Immediately invalidate the previous near-grab locations.
        }
        void Take(Prop p)
        {
            if (held) ReleaseItem(false);
            held = p.t; item = p; PhysicsMode(p, false); p.collider.enabled = false;
            Sound("sfx_paper_rustle", held.position, .45f);
            Hint(Title(held.name) + (input.hand
                ? L("  /  捏合空处使用 · 菜单「放下」", "  /  人差し指で使う・手首の「置く」", "  /  Pinch empty space to use · Menu to drop")
                : L("  /  点击使用 · 握把/G 放下", "  /  選択で使う・グリップで置く", "  /  Select: Use · Grip/G: Drop")));
        }
        public void Drop()=>ReleaseItem(true);
        void ReleaseItem(bool deliberate)
        {
            if (!held) return;
            var p = item;
            held = null; item = null;
            if(deliberate && tutorialStep==5 && p.can)AdvanceDrinkStep(true);
            Vector3 at = p.t.position;
            if (at.y < .12f || Mathf.Abs(at.x) > 3.22f || Mathf.Abs(at.z) > 53.06f || Physics.CheckSphere(at, .08f, Solid, QueryTriggerInteraction.Ignore))
            { Restore(p); if (p.t.name == "Item_Flashlight" && torch) torch.enabled = false; return; }
            p.collider.enabled = true; PhysicsMode(p, true);
            p.body.linearVelocity = Vector3.down * .12f;
        }
        void UpdateItems()
        {
            foreach (var p in props)
                if (!p.body.isKinematic && p.t.gameObject.activeInHierarchy && (p.t.position.y < -.5f || Mathf.Abs(p.t.position.x) > 3.38f || Mathf.Abs(p.t.position.z) > 53.3f)) Restore(p);
            if (!held) return;
            Vector3 hp = held.position;
            if (float.IsNaN(hp.x) || float.IsNaN(hp.y) || float.IsNaN(hp.z) || !held.gameObject.activeInHierarchy || hp.y < -.6f || Mathf.Abs(hp.x) > 3.5f || Mathf.Abs(hp.z) > 53.5f)
            {
                string nm = held.name;
                if (item != null) Restore(item);
                if (nm == "Item_Flashlight" && torch) torch.enabled = false;
                held = null; item = null;
                Hint(L("物品已自动归位（检测到异常位置）", "アイテムを自動的に元の位置へ戻しました", "Item returned to its original spot (invalid position detected)"), 4f);
                Debug.Log("V5ITEMRECOVER " + nm);
                return;
            }
            if(MenuOpen || trainingStep>=0) return;
            if(intent.action==HandAction55.Carry && !intent.gripValid) return;
            var ray = input.ray;
            var at = ray.GetPoint(input.gaze ? .48f : .18f);
            if (input.gaze) at += Head.right * .105f - Head.up * .13f;
            if(intent.gripValid) at=intent.gripPoint;
            else if(input.hand && input.nearValid) at=input.pinchPoint+ray.direction*.047f;
            Quaternion q = input.grip;
            if (item.can) q *= Quaternion.Euler(-10, 0, 0);
            else if (held.name != "Item_Flashlight") q *= Quaternion.Euler(-69, 180, 0);
            float follow=input.hand?1f-Mathf.Exp(-24f*Time.unscaledDeltaTime):1f;
            if ((at-held.position).sqrMagnitude>.18f) follow=1f;
            held.SetPositionAndRotation(Vector3.Lerp(held.position,at,follow),Quaternion.Slerp(held.rotation,q,follow));
        }
        Collider Pick(Ray ray, ref Vector3 dot)
        {
            // Near grab only with tracked thumb and index. A distant large collider must not steal the ray.
            if (input.hand && input.nearValid)
            {
                Collider near = null; float nearD = gestureSettings.reach;
                float reach2=nearD*nearD;
                foreach (var kv in interactive)
                {
                    var c = kv.Value;
                    if (!c || !c.enabled || !c.gameObject.activeInHierarchy) continue;
                    if(c.bounds.SqrDistance(input.pinchPoint)>reach2)continue;
                    float d = Vector3.Distance(input.pinchPoint, c.ClosestPoint(input.pinchPoint));
                    if(click.Owns(c.name,input.pointer) && d<gestureSettings.reach) {near=c;break;}
                    if (d < nearD) { nearD = d; near = c; }
                }
                if (near) { dot = near.bounds.center; return near; }
                if(hoverProp>0 && !held && !click.Pressed) {
                    var close=props[hoverProp-1].collider;
                    if(close.enabled && close.gameObject.activeInHierarchy) { dot=close.bounds.center;return close; }
                }
            }
            float max = 4.5f;
            if (Physics.Raycast(ray, out var wall, max, Solid, QueryTriggerInteraction.Ignore)) max = wall.distance + .29f;
            int n = Physics.SphereCastNonAlloc(ray, input.hand ? .075f : .038f, hits, max, 1 << 8, QueryTriggerInteraction.Collide);
            Collider best = null; float score = 99;
            for (int i = 0; i < n; i++)
            {
                var h = hits[i]; var c = h.collider;
                float radial=Vector3.Cross(c.bounds.center-ray.origin,ray.direction).magnitude;
                float x=h.distance+radial*.47f;
                if(input.hand && c.name.StartsWith("Btn_Drink_",System.StringComparison.Ordinal)){
                    x+=radial*2.5f;
                    if(click.Owns(c.name,input.pointer))x-=.10f;
                }
                if(h.distance>3.2f && (!post || c!=post.center && c!=post.waves && c!=post.wheels)) continue;
                if (x >= score || h.distance < .015f) continue;
                score = x; best = c; dot = ray.GetPoint(h.distance + .018f);
            }
            return best;
        }

        string Title(string n)
        {
            if (n.StartsWith("Seat_")) return chair ? L("起身", "立つ", "Stand") : L("坐下候车", "ベンチに座る", "Sit on Bench");
            if (n.StartsWith("DrinkCan_")) return L("饮料", "ドリンク", "Drink");
            switch (n)
            {
                case "EchoRing": return L("潮汐邮局 · 投递","潮汐郵便局・投函","Tide Post · Send");
                case "TideSea": return L("寄回潮声","波音を送る","Send the tide");
                case "TideRail": return L("寄回末班车","終電を送る","Send the train");
                case "Item_Ticket_2026": return L("高圆寺车票", "高円寺の切符", "Kōenji Ticket");
                case "Item_ICCard": return L("KOENJI PASS 交通卡", "KOENJI PASS 交通IC", "KOENJI PASS IC Card");
                case "Item_Newspaper_2026": return L("高圆寺夕刊", "高円寺夕刊", "Evening Paper");
                case "Item_Flashlight": return L("跨时代手电筒", "懐中電灯", "Torch");
                case "Item_OldPhoto_2126": return L("褪色的百年旧照", "色あせた古写真", "Faded Photo");
                case "CardReaderFacility_2026": return L("验票 · 请出示车票或交通卡", "改札 · 切符か IC", "Scan Ticket or IC Pass");
                case "Btn_Drink_Water": return L("买一瓶矿泉水", "天然水", "Mineral Water");
                case "Btn_Drink_Coffee": return L("买一罐咖啡", "缶コーヒー", "Canned Coffee");
                case "Btn_Drink_GreenTea": return L("买一瓶绿茶", "緑茶", "Green Tea");
                case "Btn_Drink_Cider": return L("买一罐汽水", "サイダー", "Soda");
                case "RecycleBinInteractive_2026": return L("回收空罐", "空き缶回収", "Recycle Bin");
                case "DamagedVendingTrigger": return TorchLit ? L("用手电照亮生锈投币口", "ライトで錆びた投入口を照らす", "Shine Torch into Rusted Slot") : L("生锈的售货机（暗处似有反光）", "錆びた自販機（奥に光る何か）", "Rusted Vending Machine (Glint Inside)");
                case "Prop_OrigamiCrane_2026": return L("长椅上的朱红折纸鹤", "ベンチの赤い折り鶴", "Forgotten Origami Crane");
                case "StationStampDesk_2026": return L("高圆寺 駅スタンプ 纪念章台", "高円寺 駅スタンプ台", "Kōenji Eki-Stamp Desk");
                case "Prop_Umbrella_2026": return L("站台立柱旁的透明雨伞", "柱の横のビニール傘", "Platform Vinyl Umbrella");
                case "Prop_WindChime_2126": return L("荒废雨棚下的玻璃风铃", "廃墟の軒下のガラス風鈴", "Glass Wind-Chime (Fūrin)");
                case "Prop_TimeCapsule_2126": return (memories & 512) != 0 ? L("已启封的百年时间胶囊", "開封済のタイムカプセル", "Opened Century Time Capsule") : L("苔藓覆盖的百年时间胶囊", "苔むしたタイムカプセル", "Sealed Century Time Capsule");
                case "Btn_Era2026": return "2026"; case "Btn_Era2126": return "2126";
                case "Btn_Respawn": return L("返回起点", "出発点", "Return");
                case "Btn_PhotoMode": return L("35mm 摄影模式", "35mm 撮影モード", "35mm Photo Mode");
                case "Btn_Language": return "中文 / 日本語 / EN";
                case "Btn_Comfort": return L("画质", "画質", "Graphics");
                default: return L("打开菜单", "メニュー", "Menu");
            }
        }

        public void Touch(Collider c)
        {
            if (!c || !c.enabled || !c.gameObject.activeInHierarchy || Crossing) return;
            var n = c.name;
            foreach (var p in props) if (p.collider == c) { Take(p); return; }
            if (n.StartsWith("Seat_")) { Sit(c.transform); return; }
            if (n.StartsWith("Btn_Drink_"))
            {
                if (held) { Hint(L("请先腾出手", "手を空けてください", "Free your hand first")); return; }
                foreach (var p in props) if (p.can && !p.t.gameObject.activeSelf)
                {
                    p.kind = n.EndsWith("Coffee") ? 1 : n.EndsWith("GreenTea") ? 2 : n.EndsWith("Cider") ? 3 : 0;
                    p.step = 0; p.t.gameObject.SetActive(true);
                    p.t.SetPositionAndRotation(p.pos, p.rot);
                    var block = new MaterialPropertyBlock();
                    block.SetColor("_Color", cans[p.kind]); if (p.skin) p.skin.SetPropertyBlock(block);
                    CanParts(p); Sound("sfx_vending_clunk", p.pos); Take(p); return;
                }
                Hint(L("饮料已售完，回收空罐可以补货", "売切れ · 空き缶を回収", "Recycle a can to restock")); return;
            }
            switch (n)
            {
                case "RecycleBinInteractive_2026":
                    if (item != null && item.can && item.step == 2)
                    {
                        Sound("sfx_recycle_chime", c.transform.position); Restore(item); item = null; held = null; recycled++;
                        Remember(4, L("03  拉环落进去，回声却晚了一百年。（带上手电去 2126 照亮这台机器）", "03  百年遅れの反響。（懐中電灯を持って2126年の自販機へ）", "03  Its echo takes a century. (Bring the Torch to 2126's rusted machine)"));
                    }
                    else Hint(L("只能回收喝完的饮料", "空の容器だけ", "Empty containers only"));
                    break;
                case "CardReaderFacility_2026":
                    if (held && (held.name == "Item_Ticket_2026" || held.name == "Item_ICCard"))
                    {
                        Show(held, "TicketValidatedStamp", true);
                        Sound(held.name == "Item_ICCard" ? "sfx_ic_card_beep" : "sfx_ticket_punch", c.transform.position);
                        Remember(1, L("01  高圆寺 17:18 快速 — 翻开站台上的夕刊看看吧", "01  高円寺 17:18 快速 — 夕刊を広げてみよう", "01  17:18 Rapid — Check the evening paper on the platform"));
                    }
                    else Hint(Title(n));
                    break;
                case "DamagedVendingTrigger":
                    if (TorchLit)
                        Remember(8, L("04  手电照亮锈蚀投币口：藏着刻有「2026.12.14」的黄铜纪念币！", "04  錆びた投入口の奥に「2026.12.14」真鍮メダルを見つけた！", "04  Torchlight reveals a brass token stamped '2026.12.14' behind the fern!"));
                    else
                        Hint(L("投币口里长出小蕨，暗处似有金属反光……需要手电筒照亮。", "投入口からシダが伸び、奥に光る何か……懐中電灯で照らそう。", "A fern grows in the slot; something glints inside — shine the Torch!"), 4.8f);
                    break;
                case "Prop_OrigamiCrane_2026":
                    Sound("sfx_paper_rustle", c.transform.position, .6f);
                    Remember(32, L("06  朱红折纸鹤翅膀内写着：「愿百年后的高圆寺，依然吹着电车经过的风。」", "06  赤い折り鶴の羽に：「百年後の高円寺にも、電車の風が吹きますように。」", "06  Inside the origami crane: 'May train breezes still blow through Kōenji a century from now.'"));
                    break;
                case "StationStampDesk_2026":
                    stampPressTimer = 1f;
                    if (stampStampedT) stampStampedT.gameObject.SetActive(true);
                    Sound("sfx_eki_stamp", c.transform.position, .88f);
                    Remember(64, L("07  咔哒！印下「JC 07 高円寺 · 阿波踊与古书之街」高圆寺纪念车站印章。", "07  ポン！「JC 07 高円寺・阿波おどりと古着の街」駅スタンプを押した。", "07  Stamped! 'JC 07 Kōenji — Town of Awa Odori & Vintage Books' Eki Stamp."));
                    break;
                case "Prop_Umbrella_2026":
                    Sound("sfx_paper_rustle", c.transform.position, .4f);
                    Hint(weather == 1
                        ? L("雨滴打在透明伞面上噼啪作响，有人把它留给了下一位忘带伞的旅人。", "雨粒がビニール傘を叩く。次の旅人のために置かれた忘れ物。", "Raindrops patter on the vinyl umbrella left for the next traveler.")
                        : L("一把安静靠在立柱旁的透明雨伞，似乎在等东京的下一场阵雨。", "柱に立てかけられたビニール傘。次の東京の雨を待っている。", "A clear vinyl umbrella leaning quietly against the pillar, waiting for Tokyo rain."), 4.5f);
                    break;
                case "Prop_WindChime_2126":
                    chimeExcite = 1f;
                    Sound("sfx_bell_shrine", c.transform.position, .85f);
                    Remember(256, L("09  叮铃……清脆的玻璃风铃声穿过百年藤蔓，短册上写着「夏日的中央线」。", "09  チリン……百年越しのガラス風鈴が鳴り響く。短冊には「夏の中央線」。", "09  Chime… A crisp glass fūrin rings through the vines. Its slip reads: 'Summer Chūō Line.'"));
                    break;
                case "Prop_TimeCapsule_2126":
                    if ((memories & 512) != 0)
                    {
                        Sound("sfx_bell_shrine", c.transform.position, .55f);
                        Hint(L("时间胶囊内珍藏着 2026 年高圆寺的金色纪念车票。", "タイムカプセルの中には2026年の金色記念切符が輝いている。", "Inside rests a gleaming golden 2026 commemorative Kōenji ticket."));
                    }
                    else if (MemoryCount >= 3 || (held && held.name == "Item_ICCard"))
                    {
                        Sound("sfx_ic_card_beep", c.transform.position, .85f);
                        Remember(512, L("10  百年时间胶囊启封！盒盖缓缓打开，露出 2026 年封存的金色高圆寺纪念车票！", "10  タイムカプセル開封！2026年に封じられた金色の高円寺記念切符が姿を現した！", "10  Time Capsule unsealed! The lid opens to reveal a glowing golden 2026 Kōenji ticket!"));
                        SyncCapsuleVisual();
                    }
                    else
                    {
                        Sound("sfx_ui_click", c.transform.position, .6f);
                        Hint(L("时间胶囊三枚锁灯闪烁：需要集齐至少 3 枚记忆，或携带 2026 交通卡刷开。", "封印されたタイムカプセル：記憶を3つ集めるか、2026年の交通ICカードで開錠。", "Time Capsule locked: collect 3+ memories or tap the 2026 KOENJI PASS IC Card."), 5f);
                    }
                    break;
                case "Btn_Era2026": case "Btn_Era2126": if (future != n.EndsWith("2126")) BeginTransit(); else Hint(n.Substring(7)); break;
                case "Btn_Respawn": Home(); break;
                case "Btn_PhotoMode": SetPhotoMode(true); break;
                case "Btn_Language": CycleLanguage(); Hint(Title(n)); break;
                case "Btn_Comfort": CycleQuality(); break;
                case "EchoRing": TouchEchoRing(); break;
                case "TideSea": PressPost(-1); break;
                case "TideRail": PressPost(1); break;
                default: ToggleMenu(); break;
            }
        }
        void CanParts(Prop p)
        {
            bool bottle = p.kind == 0 || p.kind == 2, closed = p.step == 0;
            Show(p.t, "CanTab_Closed", !bottle && closed); Show(p.t, "CanTab_Opened", !bottle && !closed);
            Show(p.t, "BottleCap_Closed", bottle && closed); Show(p.t, "BottleCap_Opened", bottle && !closed);
            Show(p.t, "EmptyBadge", p.step == 2);
        }
        public void UseItem()
        {
            if (!held) return;
            if (item.can)
            {
                if (item.step < 2)
                {
                    Sound(item.step == 1 ? "sfx_drink_sip" : item.kind % 2 == 0 ? "sfx_bottle_cap" : "sfx_can_open", held.position);
                    item.step++; CanParts(item);
                }
                Hint(item.step == 1 ? L("再点一次喝饮料", "もう一度選んで飲む", "Select again to sip") : L("空了。投到售货机旁的回收口。", "自販機の横で回収", "Empty. Recycle beside the machine.")); return;
            }
            item.step = 1 - item.step;
            bool read = item.step == 1;
            if (held.name == "Item_Flashlight")
            {
                if (torch) torch.enabled = read;
                Show(held, "FlashlightBeamCone", read);
                Sound("sfx_flashlight_click", held.position);
                Hint(read ? L("手电筒已开启（可携带穿越至 2126）", "懐中電灯オン（2126年へ持ち運び可）", "Torch ON (carries across eras)") : L("手电筒已关闭", "懐中電灯オフ", "Torch OFF"));
                return;
            }
            Sound("sfx_paper_rustle", held.position);
            Show(held, "StateFront", !read); Show(held, "StateFrontPhoto", !read); Show(held, "StateBack", read); Show(held, "StateBackNote", read);
            Show(held, "Newspaper_Folded", !read); Show(held, "Newspaper_Unfolded", read);
            if (read && held.name == "Item_Newspaper_2026")
                Remember(2, L("02  高圆寺夕刊：今晚东京罕见日食，页边写着「在4号柱旁的售货机留了热咖啡」", "02  夕刊：今夜東京で日食。余白に「自販機で温かいコーヒーを」", "02  Evening paper: Eclipse tonight. Margin note: 'Left warm coffee by the vending machine.'"));
            else if (read && held.name == "Item_OldPhoto_2126")
                Remember(16, L("05  照片背面写着：「还是在那根柱子旁等你，下一班车见。」", "05  写真の裏：「あの柱の横で待ってる。次の電車で。」", "05  Photo back: 'I'll wait by that pillar. See you on the next train.'"));
            else Hint(Title(held.name));
        }
    }
}
