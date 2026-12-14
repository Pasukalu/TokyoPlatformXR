using System;
using System.IO;
using UnityEngine;

namespace Koenji
{
    public sealed partial class StationGame
    {
        JourneyStore store;
        int savedPage, archivedRoutes, savedTutorial=-1, testSlot;
        bool savedRail, appPaused, focusLost, saveFailed;
        float savedBeat;
        public int ArchivedRoutes => archivedRoutes;

        void OpenJourney()
        {
            testSlot=LaunchInt("v55slot");
            bool isolated=testSlot>0;
            string root=Path.Combine(Application.persistentDataPath,"Journeys",isolated?"qa-"+testSlot:"main");
#if UNITY_EDITOR
            if (Application.isBatchMode) {
                isolated=true;
                root=UnityEditor.SessionState.GetString("V55.proof.root","");
                if(root=="") root=Path.Combine(Application.temporaryCachePath,"V55-"+Guid.NewGuid().ToString("N"));
            }
#endif
            store=new JourneyStore(root,!isolated);
        }
        void LoadChapter()
        {
            int version=Read("saveVer",0);
            savedPage=version>=6 && memories==AllMemoriesMask ? Mathf.Clamp(Read("tideStep",1),1,10):1;
            savedRail=Read("tideRail")!=0;
            savedBeat=ReadFloat("tideBeat",0);
            savedTutorial=version>=6 ? Mathf.Clamp(Read("tutorialStep",-1),-1,8):-1;
            // V5.4 recorded delivery but never recorded whether the photo was archived.
            archivedRoutes=Read("archived")&3;
            hasSave |= tideReply!=0 || echoRingHeard;
            Debug.Log("V55RESTORE version="+version+" stage="+savedPage+" reply="+tideReply+" archived="+archivedRoutes+" echoes="+memories+" heard="+echoRingHeard+" ending="+endingSeen+" era="+resumeEra);
        }
        void CommitJourney(bool anySave)
        {
            savedPage=post && post.page>=2?post.page:1;
            store.SetInt(Pref+"tideStep",savedPage);
            store.SetInt(Pref+"tideRail",post && post.rail?1:0);
            store.SetFloat(Pref+"tideBeat",post?post.Beat:0);
            store.SetInt(Pref+"archived",archivedRoutes);
            savedTutorial=tutorialStep;
            store.SetInt(Pref+"tutorialStep",savedTutorial);
            hasSave=anySave;
            saveFailed=!store.Commit();
            if(saveFailed) Hint(L("写入失败，已保留上次存档。请检查空间。","保存失敗。前回の記録を保持。空き容量を確認してください。","Save failed. Previous record kept. Check storage."),8f);
            else Debug.Log("V55SAVE rev="+store.Revision+" stage="+savedPage+" reply="+tideReply+" archived="+archivedRoutes+" echoes="+memories+" heard="+echoRingHeard+" ending="+endingSeen+" era="+lastSaveEra);
        }
#if UNITY_EDITOR
        // Isolated batch fixtures exercise the same key lookup and migration methods.
        public void VerifyLegacy(int generation)
        {
            if(!Application.isBatchMode || !store.Isolated) throw new InvalidOperationException();
            var isolated=store;
            store=new JourneyStore(Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N")),false);
            store.SetInt(Pref+"saveVer",5);
            store.SetInt(Pref+"memory",generation==54?1023:345);
            store.SetInt(Pref+"tutorialDone",1);
            store.SetInt(Pref+"endingSeen",generation==50?0:1);
            if(generation>=52) store.SetInt(Pref+"echoRingHeard",1);
            if(generation>=54) store.SetInt(Pref+"tideReply",2);
            LoadSettings();
            if(!hasSave || !tutorialDone || memories!=(generation==54?1023:345) ||
               endingSeen!=(generation!=50) || echoRingHeard!=(generation>=52) ||
               tideReply!=(generation==54?2:0) || savedPage!=1) throw new Exception("Legacy "+generation);
            store=isolated; LoadSettings();
        }
        public void VerifyChapterFile()
        {
            if(!Application.isBatchMode || !store.Isolated) throw new InvalidOperationException();
            var current=new JourneyStore(UnityEditor.SessionState.GetString("V55.proof.root",""),false);
            int stage=current.GetInt(Pref+"tideStep");
            bool rail=current.GetInt(Pref+"tideRail")!=0;
            float beat=current.GetFloat(Pref+"tideBeat");
            if(post.page!=stage || post.rail!=rail || current.GetInt(Pref+"memory")!=1023) throw new Exception("Interrupted journey mismatch");
            post.Cancel(); post.Restore(stage,rail,beat); post.Drive(true,true,lang,2,1,1);
            if(post.page!=stage || post.rail!=rail) throw new Exception("Chapter resume");
            Debug.Log("V55PROOF interrupted step="+stage+" rail="+rail+" OK");
        }
        public void VerifyResume(int routes,int reply)
        {
            if(!Application.isBatchMode || !store.Isolated || archivedRoutes!=routes || tideReply!=reply ||
               !endingSeen || !echoRingHeard || memories!=1023 || resumeEra!=2126 || store.Revision<2)
                throw new Exception("Restart mismatch "+routes+" / "+reply);
            ChooseStart(0);
        }
#endif
        void ResumeGuide()
        {
            if (tutorialDone || savedTutorial<0) return;
            tutorialStep=savedTutorial==5?4:savedTutorial==7?(future?8:6):savedTutorial;
            tutorialStepAt=Time.unscaledTime; tutorialStartYaw=Head.eulerAngles.y;
            tutorialShownStep=-99; EnsureTutorialBeacon();
        }
        string TideGoal()
        {
            if (memories!=AllMemoriesMask) return L("集齐十枚残响解锁邮局","残響を十個集める","Collect ten Echoes to unlock");
            if (!future) return L("穿越至 2126 年的邮局","2126年の郵便局へ","Travel to 2126");
            if (!post || Vector3.Distance(EyeFloor,post.transform.position)>4.5f)
                return L("靠近北端邮局 · 快捷菜单可带路","北の郵便局へ · メニューから移動","Approach the north post · use Quick Menu");
            switch(post.page) {
                case 2: return L("读完信，轻捏中央车票继续","読んだら中央の切符をピンチ","Pinch centre ticket to continue");
                case 3: return L("选左侧潮声，或右侧列车","左の波音か右の電車を選ぶ","Choose left tide or right train");
                case 4: case 5: return L("轻捏纸船启航","紙の船をピンチして出航","Pinch the paper boat to sail");
                case 6: case 7: return L("纸船航行中 · 等待重逢","航行中 · 再会を待つ","Sailing · wait for the reunion");
                case 8: case 9: return L("重逢 · 等待归档灯亮起","再会 · 保存の合図を待つ","Reunion · wait for the archive cue");
                case 10: return L("轻捏中央合照归档","中央の写真をピンチして保存","Pinch the centre photo to archive");
                default: return archivedRoutes!=0?L("轻捏车票重听或重选","切符で再生・再選択","Pinch ticket to replay either route"):L("轻捏中央车票读信","中央の切符で手紙を読む","Pinch the centre ticket to read");
            }
        }
        void PressPost(int key)
        {
            if (!post) return;
            int from=post.page;
            post.Press(key);
            if(post.page==from) { Hint(TideGoal(),2); return; }
            if(from==10) archivedRoutes |= post.rail?2:1;
            Save();
            if(!saveFailed) Hint(from==10?L("已归档 · 图鉴第五页可查看合照","保存完了 · 図鑑の5ページへ","Archived · see Guide page five"):TideGoal(),3.2f);
            tideHintKey=post.page+lang*11;
        }
    }
}
