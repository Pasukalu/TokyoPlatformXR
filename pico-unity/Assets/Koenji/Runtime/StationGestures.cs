using UnityEngine;

namespace Koenji
{
    public sealed partial class StationGame
    {
        public GestureTuning gestureSettings=new GestureTuning();
        readonly GestureIntent intent=new GestureIntent();
        HandPose55 leftPose,rightPose;
        bool pausedByPlayer,priorPause;
        float oldTimeScale;
        bool gestureWalk=true;
        int musicLevel=5;
        int menuCount,lastMenu=-1,goodClicks,cancelClicks,takes,puts;
        string lastHit="-";
        float pressTime,clickMs;
        double sampleBegan;
        float dispatchMs;
        void PauseWorld(bool pause)
        {
            if(pausedByPlayer==pause)return;
            if(pause){oldTimeScale=Time.timeScale; priorPause=AudioListener.pause;}
            Time.timeScale=pause?0:oldTimeScale;
            AudioListener.pause=pause || priorPause;
            pausedByPlayer=pause;
        }
        string GestureStats()
        {
            return "L/R "+(leftPose.valid?"OK":"--")+"/"+(rightPose.valid?"OK":"--")+"  aim "+input.LeftReady+"/"+input.RightReady+"\n"+
                intent.action+"  hand "+intent.owner+"  "+lastHit+"\n"+
                "UI "+lastMenu+" opens "+menuCount+"  hit/cancel "+goodClicks+"/"+cancelClicks+"\n"+
                "Loss "+intent.losses+"  acquired "+intent.recoveries+"  carry "+takes+"/"+puts+"\n"+
                "Hold "+clickMs.ToString("0")+"ms  CPU dispatch "+dispatchMs.ToString("0.00")+"ms\n"+
                "Index "+(input.pressed?"down":"up")+"  "+(MenuOpen?"UI":held?"item":"world")+"  "+(seatedMode?"seat":"stand");
        }
        string[] ActionLabels() => new[]{
            pausedByPlayer?L("恢复时间","再開する","Resume time"):L("暂停游戏","一時停止","Pause"),
            L("当前任务 · 邮局","今の目標","Current task"),
            L("回信图鉴","手紙の図鑑","Archive"),
            L("快速设置","クイック設定","Quick settings"),
            L("手势练习 · 十步","手の練習","Hand practice"),
            L("音乐  ","音楽  ","Music  ")+(musicLevel*20)+"%",
            gestureWalk?L("移动 · 手势与传送","移動 · 手とワープ","Move · Hand + warp"):L("移动 · 仅传送","移動 · ワープのみ","Move · Warp only"),
            store.Isolated?"QA · "+(diagOn?"ON":"OFF"):L("操作帮助","操作ガイド","Controls"),
            L("返回主菜单","メインメニュー","Main menu"),
            L("继续探索","探索に戻る","Continue")
        };
        void ActionCommand(int slot)
        {
            switch(slot) {
                case 0: PauseWorld(!pausedByPlayer);break;
                case 1: ShowPanel(6);return;
                case 2: codexPage=4;ShowPanel(2);return;
                case 3: ShowPanel(3);return;
                case 4: BeginPractice();return;
                case 5: musicLevel=(musicLevel+1)%6; Save();break;
                case 6: gestureWalk=!gestureWalk; Save();break;
                case 7: if(store.Isolated) ToggleDiagnostics(); else {ShowControls();return;}break;
                case 8: ShowPanel(0);return;
                case 9: ToggleMenu();return;
            }
            RefreshMenu();
        }

        int NearGrab(HandPose55 p)
        {
            if(!p.valid || !p.fist)return 0;
            if(trainingStep>=0) return trainingStep==4 && (p.palm-practicePoint).sqrMagnitude<.0225f?1:0;
            int hit=0;float best=gestureSettings.reach;
            for(int i=0;i<props.Count;i++) {
                var col=props[i].collider;
                if(!col.enabled || !col.gameObject.activeInHierarchy) continue;
                float d=(col.ClosestPoint(p.palm)-p.palm).magnitude;
                if(d<best){best=d;hit=i+1;}
            }
            return hit;
        }
        BoxCollider ContactTarget(int key)
        {
            if(key==1)return post.center;
            if(key==2)return post.waves;
            if(key==3)return post.wheels;
            interactive.TryGetValue(key==4?"StationStampDesk_2026":"Prop_TimeCapsule_2126",out var col);
            return col;
        }
        int Contact(HandPose55 p)
        {
            if(!p.valid || !p.pointing || trainingStep>=0 || !post)return 0;
            int hit=0; float best=gestureSettings.touch;
            for(int k=1;k<=5;k++) {
                var col=ContactTarget(k);
                if(!col || !col.enabled || !col.gameObject.activeInHierarchy)continue;
                float d=(col.ClosestPoint(p.index)-p.index).magnitude;
                if(d<best){best=d;hit=k;}
            }
            return hit;
        }
        bool ResolveHands() => SampleHands(Time.unscaledDeltaTime);
        bool SampleHands(float sampleTime)
        {
            leftPose=HandPose55.Read(input.leftPoints,input.leftTracked,true,Head.position,gestureSettings);
            rightPose=HandPose55.Read(input.rightPoints,input.rightTracked,false,Head.position,gestureSettings);
            bool lesson=trainingStep>=0;
            bool ui=click.Pressed || board.ChipPoint(input.ray,out _)>=0 || photo || Crossing || endingActive || warpArmed;
            if(!lesson && !MenuOpen && !ui)
                ui=input.LeftReady && board.ChipPoint(input.LeftRay,out _)>=0 || input.RightReady && board.ChipPoint(input.RightRay,out _)>=0;
            var prev=intent.action;
            Vector3 ahead=Flat(Head.forward);
            var context=new HandContext55 {
                eye=Head.position,forward=ahead,right=Vector3.Cross(Vector3.up,ahead),
                ui=ui,menu=MenuOpen,held=lesson?trainingStep==5:HasItem,
                motion=lesson?trainingStep==6 || trainingStep==7:gestureWalk && !chair && !PostPlaying,
                snap=snap,training=lesson,indexDown=input.indexActive,
                nearLeft=NearGrab(leftPose),nearRight=NearGrab(rightPose),
                touchLeft=Contact(leftPose),touchRight=Contact(rightPose)
            };
            if(lesson && trainingStep<4)context.ui=true;
            if(!lesson && (Crossing || photo || endingActive || input.menu || input.back)) intent.Reset();
            else intent.Step(leftPose,rightPose,context,gestureSettings,sampleTime);
            if(prev!=intent.action && store.Isolated)
                Debug.Log("V55POSE "+prev+" -> "+intent.action+" event="+intent.fired+" owner="+intent.owner+" loss="+intent.losses);
            handVis.RenderGesture(intent,Head,gestureSettings,lesson);
            if(!intent.consumed)return false;
            click.Cancel(); menuDwell=skipDwell=dwell=0; lastKey="";
            input.pressed=input.began=input.select=input.released=input.pinching=false;
            input.use=input.drop=input.shutter=input.warp=false;
            input.move=intent.move; input.turn=intent.turn;
            board.Cursor(false,default,false,0);
            if(lesson)return true;
            if(intent.fired!=HandEvent55.None) {
                Debug.Log("V55ACTION "+intent.fired+" target="+intent.target);
                switch(intent.fired) {
                    case HandEvent55.Main: ShowPanel(0);break;
                    case HandEvent55.Close: if(MenuOpen) ToggleMenu();break;
                    case HandEvent55.Quick:
                        var dropPoint=intent.placement; ShowPanel(7); board.PlaceAction(dropPoint); break;
                    case HandEvent55.Take:
                        if(!held && intent.target>0 && intent.target<=props.Count){
                            Touch(props[intent.target-1].collider); if(held)takes++;
                        }
                        break;
                    case HandEvent55.Drop: if(held){Drop(); puts++;Sound("sfx_paper_rustle",Head.position,.38f);}break;
                    case HandEvent55.Touch: Touch(ContactTarget(intent.target));break;
                }
            }
            handVis.Render(input,false,false,false,false,Head.position,"");
            string cue="";
            switch(intent.action){
                case HandAction55.Wrist:cue=L("腕上圆点移入金环 · 主菜单","手首の点を輪へ","Move wrist dot into ring · Menu");break;
                case HandAction55.Preview:cue=MenuOpen?L("松开关闭","離して閉じる","Release to close"):L("松开放置掌心菜单","離して配置","Release to place palm menu");break;
                case HandAction55.Palm:case HandAction55.Push:cue=L("保持 · 主菜单","そのまま · メニュー","Hold · Menu");break;
                case HandAction55.Grab:case HandAction55.Carry:
                    cue=(!intent.gripValid && intent.action==HandAction55.Carry)?
                        L("物品已保留 · 请抬手","持ち物を保持 · 手を上げて","Item safe · Raise hand"):
                        (held?Title(held.name):"")+L(" · 张手放下"," · 開いて置く"," · Open to drop");break;
                case HandAction55.Move:cue=L("移动 · 松开停止","移動 · 離すと停止","Moving · Release to stop");break;
                case HandAction55.Turn:cue=L("转向 · 松开停止","旋回 · 離すと停止","Turning · Release to stop");break;
                case HandAction55.Contact:cue=L("轻触 · 移开取消","タッチ · 外して取消","Touch · Move off to cancel");break;
            }
            board.Caption(cue,false);
            return true;
        }
    }
}
