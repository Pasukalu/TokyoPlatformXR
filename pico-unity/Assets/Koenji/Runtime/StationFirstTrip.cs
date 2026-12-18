using UnityEngine;

namespace Koenji
{
    public sealed partial class StationGame
    {
        // The prompt, input capture and action all use the same live objective.
        enum GuideAction { None, Stay, Return, ClearAisle, Approach, Coffee, Drop, Travel }
        GuideAction shownAction;
        bool PostFootprint(Vector3 p) => post && Mathf.Abs(p.x+1.9f)<1.26f && p.z>3.56f && p.z<5.22f;
        const string CoffeeSite="Btn_Drink_Coffee";
        BoxCollider CoffeeButton => interactive.TryGetValue(CoffeeSite,out var coffee) &&
            coffee && coffee.enabled && coffee.gameObject.activeInHierarchy ? coffee : null;

        GuideAction NextGuideAction()
        {
            if(!TutorialActive || Crossing || photo || trainingStep>=0 || MenuOpen)return GuideAction.None;
            if(tutorialStep==2 || tutorialStep==3)return GuideAction.Stay;
            if(tutorialStep==6 && !future)return PostFootprint(EyeFloor)?GuideAction.ClearAisle:GuideAction.Travel;
            if(tutorialStep!=4 && tutorialStep!=5)return GuideAction.None;
            if(held)return GuideAction.Drop;
            if(future)return GuideAction.Return;
            var button=CoffeeButton;
            if(!button)return GuideAction.None;
            var d=Vector3.ProjectOnPlane(button.bounds.center-EyeFloor,Vector3.up);
            return !chair && d.sqrMagnitude<=4f && d.x>0f ? GuideAction.Coffee:GuideAction.Approach;
        }
        string HereLabel => L("原地取咖啡","ここで受け取る","Get coffee here");
        string GuideKey => shownAction switch {
            GuideAction.Stay=>"guide-stay",GuideAction.ClearAisle=>"guide-clear",
            GuideAction.Return=>"guide-return",GuideAction.Approach=>"guide-approach",
            GuideAction.Coffee=>"guide-coffee",GuideAction.Drop=>"guide-drop",
            GuideAction.Travel=>"guide-travel",_=>""
        };
        string GuideLabel => shownAction switch {
            GuideAction.Stay=>L("原地继续","その場で続ける","Stay here"),
            GuideAction.ClearAisle=>L("移到旁边的空地","通路に移動","Move to clear floor"),
            GuideAction.Return=>L("返回 2026 · 继续教学","2026 年へ戻る","Return to 2026"),
            GuideAction.Approach=>L("前往售货机","自販機へ移動","Go to vending machine"),
            GuideAction.Coffee=>L("取一罐咖啡","コーヒーを受け取る","Get coffee"),
            GuideAction.Drop=>L("放下手中物品","手から離す","Put down"),
            GuideAction.Travel=>L("穿越至 2126","2126 年へ","Travel to 2126"),
            _=>""
        };
        void UseGuideAction(bool inPlace)
        {
            var action=NextGuideAction();
            if(action==GuideAction.None || action!=shownAction)return;
            if(inPlace){
                if(action!=GuideAction.Approach)return;
                action=GuideAction.Coffee;
            }
            if(store.Isolated)Debug.Log("V55ASSIST action="+action+" step="+tutorialStep+" era="+(future?2126:2026));
            switch(action){
                case GuideAction.Stay:
                    if(tutorialBeacon)tutorialBeacon.SetActive(false);
                    tutorialStep=4;tutorialStepAt=Time.unscaledTime;Save();
                    break;
                case GuideAction.Return:case GuideAction.Travel:
                    BeginTransit();return;
                case GuideAction.Drop:
                    Drop(); break;
                case GuideAction.Coffee:
                    Touch(CoffeeButton); break;
                case GuideAction.ClearAisle:case GuideAction.Approach:
                    // Station's vending bank opens onto the -X aisle. Never rotate the XR rig.
                    var button=CoffeeButton;
                    if(!button)return;
                    if(chair)Stand();
                    var point=button.bounds.center;
                    bool placed=false;
                    for(int j=0;j<5 && !placed;j++) {
                        // Positive Z offsets stay clear of the future cabinet and face the aisle.
                        var landing=point+new Vector3(-1.12f-.22f*(j%2),0,1.16f-.20f*(j/2));
                        placed=!PostFootprint(landing) && Place(landing);
                    }
                    if(!placed){
                        Hint(L("落点受阻，请指向机器前方空地传送","自販機の前の床に移動してください","Blocked. Aim at clear floor by the machine."));return;
                    }
                    if(store.Isolated)Debug.Log("V55ASSIST landing="+EyeFloor+" coffee="+point);
                    warpArmed=false;Save();
                    break;
            }
            Sound("sfx_ui_click",Head.position,.48f);
            RefreshGuideAfterInteraction();
        }
        void RefreshGuideAfterInteraction()
        {
            if(!TutorialActive || Crossing || MenuOpen || trainingStep>=0)return;
            AdvanceDrinkStep();
            ShowTutorialStep();
            TickTutorialFocus();
        }
        void AdvanceDrinkStep(bool released=false)
        {
            bool can=held && item!=null && item.can;
            if(tutorialStep==4 && can) {
                tutorialStep=5;
            } else if(tutorialStep==5 && (!can || released)) {
                // An era switch or safety restore can remove a prop without a player release.
                tutorialStep=released?6:4;
            } else return;
            tutorialStepAt=Time.unscaledTime;tutorialShownStep=-99;
            Debug.Log("V55DRINK step="+tutorialStep+" held="+can);
            Save();
        }
        void SetDrinkPrompt(ref string title,ref string body)
        {
            if(shownAction==GuideAction.None){
                title=L("等待售货机就绪","自販機の準備中","Waiting for the machine");
                body=L("可用右下角按钮跳过教学。","右下でガイドを省略できます。","Use Skip at bottom right to continue.");
            } else if(shownAction==GuideAction.Return) {
                title=L("售货机在 2026 年","自販機は 2026 年にあります","The machine is in 2026");
                body=L("提前到了未来。轻捏下方按钮再松开，返回站台继续。\n已收集的残响会保留。","下のボタンをピンチして離すと駅に戻れます。\n集めた残響は残ります。","Pinch and release below to go back.\nYour collected Echoes stay with you.");
            } else if(shownAction==GuideAction.Drop) {
                title=item!=null && item.can?L("饮料已拿到","飲み物を受け取りました","Drink in hand"):L("先腾出一只手","手を空けよう","Free your hand");
                body=L("轻捏下方「放下手中物品」再松开。\n握拳拿起的物品也可以张手放下。","下のボタンで置けます。\n握って取った物は手を開いて置けます。","Pinch and release Put down.\nIf you grabbed with a fist, open your hand.");
            } else if(shownAction==GuideAction.Approach) {
                body=L("选「前往售货机」靠近咖啡键。\n不想移动时，选「原地取咖啡」。","自販機へ移動するか、\nその場でコーヒーを受け取れます。","Choose Go to vending machine, or get coffee\nright here without moving.");
            } else if(shownAction==GuideAction.Coffee) {
                body=L("指向金环里的咖啡键，捏合再松开。\n也可直接使用下方大按钮。","金の輪のボタンをピンチして離します。\n下の大きなボタンでも取れます。","Pinch the coffee key inside the gold ring.\nOr use the large button below.");
            }
        }
    }
}
