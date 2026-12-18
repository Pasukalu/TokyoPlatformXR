using UnityEngine;
namespace Koenji
{
    public sealed partial class StationGame
    {
        int trainingStep=-1;
        float lessonAt, practiceDwell, practiceAim, practiceSuccess;
        Vector3 practicePoint,practiceBase,practiceRight;
        bool practiceCarried;
        void BeginPractice()
        {
            if(MenuOpen)ToggleMenu();
            PauseWorld(false);CancelPointer();
            StopTutorialVoice();
            practiceRight=Flat(Head.right);
            practiceBase=Head.position+Flat(Head.forward)*.99f-Vector3.up*.09f;
            board.SetObjective("");board.ShowMenuChip(false);board.PlaceGazeChips(Head,true,true);
            if(tutorialFocus)tutorialFocus.SetActive(false);
            if(tutorialBeacon)tutorialBeacon.SetActive(false);
            if(goalBeacon)goalBeacon.SetActive(false);
            if(post)post.Drive(future,memories==AllMemoriesMask,lang,Vector3.Distance(EyeFloor,post.transform.position),0,0,true);
            NextLesson(0);
        }
        void NextLesson(int n)
        {
            if(n>trainingStep && n>0){Sound("sfx_ui_click",Head.position,.8f);practiceSuccess=Time.unscaledTime+.55f;}
            trainingStep=n;practiceDwell=practiceAim=0;lessonAt=Time.unscaledTime;
            practicePoint=n==4 || n==5?Head.position+Flat(Head.forward)*.38f-Vector3.up*.047f:
                practiceBase+practiceRight*(n==3?.185f:-.085f);
            if(n!=5)practiceCarried=false;
            if(n!=5)CancelPointer();
            if(n==0)practiceSuccess=0;
            Debug.Log("V55PRACTICE step="+n);
            if(n<0 || n>9) {
                trainingStep=-1;
                board.ShowTutorial(false);board.ShowMenuChip(true);board.Caption("",false);
                board.PracticeTicket(false,false,default);
                handVis.Practice(-1,Head,default,false);tutorialShownStep=-99;objectiveCache="";
                if(n>9) { ShowPanel(7); Hint(L("手势练习完成","練習完了","Practice complete")); }
                return;
            }
            string line;
            switch(n){
                case 0:line=L("展开一只手，五指自然分开。","片手を開き、指を広げましょう。","Open one hand and spread your fingers.");break;
                case 1:line=L("伸出食指，收起其余三指。让光线穿过金环。","人差し指を伸ばし、金の輪を狙います。","Point with your index finger. Aim through the ring.");break;
                case 2:line=L("对准金环，拇指与食指捏合，再松开。","輪を狙い、親指と人差し指でピンチして離す。","Aim at the ring. Pinch index and thumb, then release.");break;
                case 3:line=L("移到右边的新环，捏合、松开选中。","右の輪に移り、ピンチして離す。","Move the ray to the new ring. Pinch and release.");break;
                case 4:line=L("先张开手，再靠近练习票，轻轻握拳拿起。","手を開き、切符に近づけて握ります。","Open your hand. Make a fist around the ticket.");break;
                case 5:line=L("移动练习票，展开刚才的手放下。","切符を動かし、手を開いて置きます。","Move the ticket, then open that hand to let go.");break;
                case 6:line=L("左手掌朝上，中指与拇指捏合，向前移。","左手を上に向け、中指と親指を合わせ前へ。","Left palm up. Pinch middle and thumb. Move forward.");break;
                case 7:line=L("右手中指与拇指捏合，向左或右移。","右の中指と親指を合わせ、左右に動かす。","Right middle finger to thumb. Move sideways.");break;
                case 8:line=L("张开手掌朝自己，等金环亮起。把腕上青点移入环。","手のひらを向け、光った輪に手首の点を入れます。","Face an open palm towards you. Move wrist dot into lit ring.");break;
                default:line=L("右掌朝自己，拇指碰小指。看到框后松开。也可选右上菜单。","右手を向け親指と小指を合わせ、枠で離す。右上でも可。","Right palm facing you. Touch pinky to thumb. Release at frame, or use MENU.");break;
            }
            board.ShowTutorial(true,L("站台练习室","ホームの練習室","Platform practice"),line,(n+1).ToString("00")+" / 10");
            board.ShowMenuChip(n==9);
        }
        void TickPractice()=>PracticeSample(Mathf.Min(.05f,Time.unscaledDeltaTime));
        void PracticeSample(float dt)
        {
            board.PlaceGazeChips(Head,true);
            int chip=board.ChipPoint(input.ray,out var dot);
            bool skip=chip==1, quick=chip==0 && trainingStep==9;
            practiceDwell=Vector3.Dot(Head.forward,(board.SkipChipWorld-Head.position).normalized)>.997f?
                practiceDwell+dt:0;
            board.SetGaze(quick?.65f:0,practiceDwell/1.35f);
            if(trainingStep==5 && intent.gripValid)practicePoint=intent.gripPoint;
            bool inRing=false;
            if(!skip && !quick) {
                float distance=Vector3.Dot(input.ray.direction,practicePoint-input.ray.origin);
                dot=input.ray.GetPoint(Mathf.Max(.1f,distance));
                inRing=input.hand && distance>0 && (dot-practicePoint).sqrMagnitude<.0144f;
            }
            string key=skip?"skip-practice":quick?"practice-menu":inRing?"practice-ring":"";
            bool confirm=!intent.consumed && ReleasedOn(key);
            if(practiceDwell>1.35f || skip && confirm || input.back){NextLesson(-1);return;}
            board.PracticeTicket(trainingStep==4 || trainingStep==5,practiceCarried,practicePoint);
            handVis.Practice(trainingStep,Head,practicePoint,inRing || practiceCarried);
            handVis.Render(input,false,inRing || skip || quick,false,false,dot,"",true,Head);
            board.Cursor(!intent.consumed && (input.hand || skip || quick),dot,key!="",0,click.Pressed);
            string help=Time.unscaledTime<practiceSuccess?L("完成","できました","Good"):
                input.handLost?L("张开手，抬回视野","手を開き視野へ","Open hand in view"):
                Time.unscaledTime-lessonAt>9?L("先张开手，再试一次 · 朝右下停留可跳过","手を開いて再試行 · 右下を見て省略","Open your hand and retry · Face lower right to skip"):"";
            board.Caption(help,false);
            bool passed=false;
            switch(trainingStep) {
                case 0:case 1:
                    bool correct=trainingStep==0?leftPose.spread || rightPose.spread:
                        inRing && (input.pointer==1 || input.pointer==11?leftPose.pointing:rightPose.pointing);
                    practiceAim=correct?practiceAim+dt:0;passed=practiceAim>.23f;break;
                case 2:case 3:passed=inRing && confirm;break;
                case 4:passed=practiceCarried=intent.fired==HandEvent55.Take;break;
                case 5:
                    passed=intent.fired==HandEvent55.Drop;
                    if(!passed && intent.action!=HandAction55.Carry){NextLesson(4);return;}break;
                case 6:passed=intent.move.y>.22f;break;
                case 7:passed=Mathf.Abs(intent.turn)>.045f;break;
                case 8:passed=intent.fired==HandEvent55.Main;break;
                case 9:passed=intent.fired==HandEvent55.Quick || quick && confirm;break;
            }
            if(passed)NextLesson(trainingStep+1);
        }
    }
}
