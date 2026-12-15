using UnityEngine;

namespace Koenji
{
    public sealed partial class StationGame
    {
        readonly ReleaseClick click=new ReleaseClick();
        Vector3 pressPoint;
        float chipCooldown, clickedAt=-8f;
        void CancelPointer()
        {
            click.Cancel(); input.Suspend(); intent.Reset();
            menuDwell=skipDwell=startDwell=dwell=0;
            lastKey=""; chipCooldown=Time.unscaledTime+.45f;
        }
        bool ReleasedOn(string key)
        {
            if(input.began) pressTime=Time.unscaledTime;
            bool fire=click.Step(key,input.pointer,input.began,input.released,input.pressed,Time.unscaledDeltaTime);
            if(click.Cancelled || input.released && !fire) {
                cancelClicks++;
                if(store.Isolated)Debug.Log("V55MISS "+key+" cancelled="+click.Cancelled+" count="+cancelClicks);
            }
            if(click.Cancelled) Hint(L("已取消 · 对准后再捏合","キャンセル · 狙い直してピンチ","Cancelled · aim and pinch again"),1.4f);
            if (fire) {
                dispatchMs=(float)((Time.realtimeSinceStartupAsDouble-sampleBegan)*1000);
                goodClicks++;clickMs=1000*(Time.unscaledTime-pressTime);
                input.Click(); clickedAt=Time.unscaledTime;
                Debug.Log("V55CLICK source="+input.InputMode+" pointer="+input.pointer+" action="+key+" holdMs="+clickMs+" dispatchMs="+dispatchMs);
            }
            return fire;
        }
        void ShowPanel(int tab)
        {
            menuTab=tab; customEditor=false;
            if(!MenuOpen) ToggleMenu(); else RefreshMenu();
        }
        void OpenQuick()
        {
            ShowPanel(5);
        }
        string[] Shortcuts()
        {
            if(menuTab==6) {
                bool local=post && future && Vector3.Distance(EyeFloor,post.transform.position)<=4.5f;
                bool unlocked=memories==AllMemoriesMask;
                int step=post?post.page:0;
                return new[]{
                    !unlocked?L("查看缺少的残响","残響の一覧","Review Echoes"):!future?L("穿越至 2126","2126年へ","Travel to 2126"):
                        !local?L("前往邮局柜台","窓口に移動","Go to counter"):step==3?L("左 · 潮声","左 · 波音","Left · Tide"):
                        step>=6 && step<10?L("继续观看","続きを見る","Resume scene"):TideGoal(),
                    local && unlocked && step==3?L("右 · 列车","右 · 電車","Right · Train"):L("回信图鉴","返信の図鑑","Letter archive"),
                    L("残响清单","残響の一覧","Echo checklist"),L("操作帮助","操作ガイド","Controls"),
                    L("声音与画质","音声と画質","Sound & visuals"),L("舒适与字幕","快適と字幕","Comfort & captions"),
                    L("返回快捷菜单","クイックメニュー","Quick menu"),L("保存旅程","旅を保存","Save journey"),
                    L("回到主菜单","メインメニュー","Main menu"),L("继续探索","探索に戻る","Continue")
                };
            }
            return new[]{
                future?L("穿越至 2026","2026年へ","Travel to 2026"):L("穿越至 2126","2126年へ","Travel to 2126"),
                L("潮汐邮局 · 任务","潮汐郵便局","Tide Post · tasks"),
                L("向左转 30°","左へ 30°","Turn left 30°"),L("向右转 30°","右へ 30°","Turn right 30°"),
                chair?L("起身","立つ","Stand up"):L("选择地面传送","床を選んで移動","Teleport to floor"),
                held?L("放下手中物品","手から離す","Put down"):L("回到站台起点","出発点へ","Return to start"),
                held?L("使用手中物品","使う","Use item"):L("保存旅程","旅を保存","Save journey"),
                TutorialActive?L("跳过教学","ガイドを省略","Skip tutorial"):L("掌心 · 练习与设置","手のひら · 練習","Palm · Practice"),
                L("主菜单 · 探索","メインメニュー","Main menu"),L("继续探索","探索に戻る","Continue")
            };
        }
        void QuickCommand(int slot)
        {
            if(slot==9) { ToggleMenu(); return; }
            if(slot==8) { ShowPanel(0); return; }
            if(menuTab==6) {
                switch(slot) {
                    case 0: case 1:
                        if(slot==1 && !(future && post.page==3 && Vector3.Distance(EyeFloor,post.transform.position)<=4.5f))
                        { codexPage=4; ShowPanel(2); return; }
                        if(memories!=AllMemoriesMask) { ShowPanel(1); return; }
                        if(!future) { BeginTransit(); return; }
                        ToggleMenu();
                        if(Vector3.Distance(EyeFloor,post.transform.position)>4.5f) {
                            if(chair) Stand();
                            if(!Place(post.transform.TransformPoint(new Vector3(0,0,-2.06f)))) { Hint(TideGoal()); return; }
                            Save(); Hint(L("请转向邮局柜台","窓口の方を向いてください","Turn towards the counter")); return;
                        }
                        if(post.page>=6 && post.page<10) return;
                        post.Drive(true,true,lang,Vector3.Distance(EyeFloor,post.transform.position),volMaster*musicLevel/25f,volMaster*volSfx/25f);
                        PressPost(post.page==3?(slot==0?-1:1):0); return;
                    case 2: ShowPanel(1); return;
                    case 3: ShowControls(); return;
                    case 4: ShowPanel(3); return;
                    case 5: ShowPanel(4); return;
                    case 6: OpenQuick(); return;
                    case 7: ManualSave(); return;
                }
                return;
            }
            switch(slot) {
                case 0: BeginTransit(); break;
                case 1: ShowPanel(6); break;
                case 2: case 3:
                    ToggleMenu();
                    rig.RotateAround(Head.position,Vector3.up,slot==2?-30f:30f); break;
                case 4: ToggleMenu(); if(chair) Stand(); else { warpArmed=true; Hint(L("轻捏地面青色落点","青い着地点でピンチ","Pinch the teal landing point")); } break;
                case 5: ToggleMenu(); if(held) Drop(); else Home(); break;
                case 6: if(held) { ToggleMenu(); UseItem(); } else ManualSave(); break;
                case 7: if(TutorialActive) { ToggleMenu(); SkipTutorial(); } else ShowPanel(7); break;
            }
        }
        void ManualSave()
        {
            ToggleMenu(); Save();
            if (!saveFailed) Hint(L("旅程已保存","旅を保存しました","Journey saved"));
        }
        void ShowControls()
        {
            ToggleMenu();
            Hint(L("单手指向，捏住再松开确认。移开取消。轻捏地面传送，右上打开菜单。",
                   "片手で狙い、ピンチして離す。外すと取消。床で移動、右上でメニュー。",
                   "Aim, pinch and release. Move off to cancel. Pinch floor to travel. Menu at top right."),8f);
        }
    }
}
