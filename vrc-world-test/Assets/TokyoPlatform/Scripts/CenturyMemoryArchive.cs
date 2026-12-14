using UdonSharp;
using UnityEngine;
using VRC.SDK3.Persistence;
using VRC.SDKBase;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// V3 扩展版 10 枚百年记忆图鉴与跨时代轻度解谜控制器（PlayerData 个人云存档，1:1 匹配 PICO Unity V3）。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class CenturyMemoryArchive : UdonSharpBehaviour
    {
        public const int BIT_GATE_STAMP = 1 << 0;      // 01
        public const int BIT_ECLIPSE_PAPER = 1 << 1;   // 02
        public const int BIT_CENTURY_ECHO = 1 << 2;    // 03
        public const int BIT_RUST_FLASHLIGHT = 1 << 3; // 04
        public const int BIT_OLD_PHOTO = 1 << 4;       // 05
        public const int BIT_ORIGAMI_CRANE = 1 << 5;   // 06
        public const int BIT_EKI_STAMP = 1 << 6;       // 07
        public const int BIT_WATCH_RAPID = 1 << 7;     // 08
        public const int BIT_WIND_CHIME = 1 << 8;      // 09
        public const int BIT_TIME_CAPSULE = 1 << 9;    // 10
        public const int ALL_MASK = 1023;

        private const string K_SAVE_VER = "tp_save_ver";
        private const string K_MEM_MASK = "tp_save_mem_mask";

        public LocalAudioSettings audioSettings;
        public PersonalMenuController personalMenu;
        public StoryPropInteractable timeCapsuleProp;
        public ParticleSystem finaleBurstParticles;
        public AudioClip memoryUnlockClip;
        public AudioClip centuryFinaleClip;

        public int unlockedMask = 0;
        public bool hasRestored = false;

        public override void OnPlayerRestored(VRCPlayerApi player)
        {
            if (player == null || !player.isLocal) return;
            int saved = 0;
            if (PlayerData.TryGetInt(player, K_MEM_MASK, out saved))
            {
                unlockedMask = (unlockedMask | saved) & ALL_MASK;
            }
            hasRestored = true;
            if (unlockedMask != 0)
            {
                PlayerData.SetInt(K_SAVE_VER, 2);
                PlayerData.SetInt(K_MEM_MASK, unlockedMask);
            }
            if (timeCapsuleProp != null) timeCapsuleProp.SyncCapsuleState();
            if (personalMenu != null) personalMenu.RefreshCurrentPage();
        }

        public void UnlockMemory(int bit)
        {
            bool fresh = (unlockedMask & bit) == 0;
            unlockedMask = (unlockedMask | bit) & ALL_MASK;

            if (fresh)
            {
                if (hasRestored)
                {
                    PlayerData.SetInt(K_SAVE_VER, 2);
                    PlayerData.SetInt(K_MEM_MASK, unlockedMask);
                }
                if (unlockedMask == ALL_MASK)
                {
                    PlayMemoryAudio(centuryFinaleClip, 0.90f);
                    if (finaleBurstParticles != null)
                    {
                        VRCPlayerApi local = Networking.LocalPlayer;
                        Vector3 pos = (local != null && local.IsValid()) ? (local.GetPosition() + Vector3.up * 1.2f) : new Vector3(-1f, 1.2f, 9f);
                        finaleBurstParticles.transform.position = pos;
                        finaleBurstParticles.Emit(65);
                    }
                }
                else
                {
                    PlayMemoryAudio(memoryUnlockClip, 0.78f);
                }
            }
            if (timeCapsuleProp != null) timeCapsuleProp.SyncCapsuleState();
            if (personalMenu != null) personalMenu.RefreshCurrentPage();
        }

        private void PlayMemoryAudio(AudioClip clip, float gain)
        {
            if (audioSettings == null || clip == null) return;
            if (audioSettings.cinematicSource != null)
            {
                float v = Mathf.Clamp01(audioSettings.masterVolume) * Mathf.Clamp01(audioSettings.cinematicVolume) * gain;
                if (v > 0.001f) audioSettings.cinematicSource.PlayOneShot(clip, v);
            }
        }

        public int GetUnlockedCount()
        {
            int c = 0;
            for (int i = 0; i < 10; i++)
                if ((unlockedMask & (1 << i)) != 0) c++;
            return c;
        }

        public string BuildArchiveText(LocalizationManager loc)
        {
            if (loc == null) return "Memories: " + GetUnlockedCount() + "/10";
            int cnt = GetUnlockedCount();
            string header = (cnt >= 10 ? "★ " : "") + loc.Tr("百年记忆收集进度：", "百年の記憶 収集進捗：", "Century Memories: ") + cnt + " / 10\n";
            string s = header +
                Row(BIT_GATE_STAMP, loc, "01 改札刻印 (2026 验票)", "01 改札の刻印 (2026)", "01 Gate Stamp (2026)") + "  |  " +
                Row(BIT_ECLIPSE_PAPER, loc, "02 日食夕刊 (2026 晚报)", "02 日食の夕刊 (2026)", "02 Eclipse Paper (2026)") + "\n" +
                Row(BIT_CENTURY_ECHO, loc, "03 百年反响 (2026 回收)", "03 百年の反響 (2026)", "03 Century Echo (2026)") + "  |  " +
                Row(BIT_ORIGAMI_CRANE, loc, "06 遗落纸鹤 (2026 长椅)", "06 忘れ物の折り鶴 (2026)", "06 Origami Crane (2026)") + "\n" +
                Row(BIT_EKI_STAMP, loc, "07 纪念站章 (2026 印章台)", "07 高円寺駅スタンプ (2026)", "07 Kōenji Eki Stamp (2026)") + "  |  " +
                Row(BIT_WATCH_RAPID, loc, "08 黄昏候车 (2026 坐候开门)", "08 夕暮れの中央線 (2026)", "08 Dusk Rapid Bench (2026)") + "\n" +
                Row(BIT_RUST_FLASHLIGHT, loc, "04 锈光谜题 (2126 手电+锈机)", "04 錆びた光 (2126 懐中電灯)", "04 Light in Rust (2126)") + "  |  " +
                Row(BIT_OLD_PHOTO, loc, "05 百年回信 (2126 旧照背面)", "05 百年の手紙 (2126 古写真)", "05 By That Pillar (2126)") + "\n" +
                Row(BIT_WIND_CHIME, loc, "09 雨后风铃 (2126 玻璃风铃)", "09 廃墟のガラス風鈴 (2126)", "09 Glass Fūrin (2126)") + "  |  " +
                Row(BIT_TIME_CAPSULE, loc, "10 百年胶囊 (2126 启封胶囊)", "10 タイムカプセル (2126)", "10 Time Capsule (2126)");

            string footer = (unlockedMask == ALL_MASK)
                ? "\n\n★ " + loc.Tr("【JC 07 旅人金徽】高圆寺百年的十枚记忆已圆满！下一班中央线仍会在这里停靠。", "【JC 07 旅人金章】高円寺の十の記憶が揃いました！次の電車もここに止まります。", "[JC 07 GOLD CREST] All 10 Kōenji memories complete! The next train still stops here.")
                : "\n\n" + loc.Tr("线索：手电筒与 KOENJI PASS 交通卡可跨时代携带；在 2026 长椅就座看列车开门可触发记忆 #08。", "ヒント：懐中電灯とICカードは時代を越えられます。2026年のベンチで停車を待つと記憶#08解放。", "Tip: Torch & IC Pass travel across eras; sit on a 2026 bench while Rapid opens doors for #08.");

            if (unlockedMask == ALL_MASK) {
                int answer = 0;
                if (hasRestored) PlayerData.TryGetInt(Networking.LocalPlayer, "tp_tide_reply", out answer);
                footer = "\n\n" + loc.Tr("2126 · 北端潮汐邮局   轻触车票，替アオイ回信。","2126・北端の潮汐郵便局　切符を押して返事を送ろう。","2126 · Tide Post, north end. Press the ticket to reply.");
                if (answer == 1) footer += "\n" + loc.Tr("澪　我回来了。鞋里还进了点沙子。","澪　ただいま。靴にね、砂が入っちゃった。","Mio   I’m home. I’ve got a little sand in my shoes.");
                if (answer == 2) footer += "\n" + loc.Tr("澪　我回来了。这次，我也坐到了靠窗那一侧。","澪　ただいま。今度は私も窓側に座れたよ。","Mio   I’m home. I finally got the window seat.");
            }
            return s + footer;
        }

        private string Row(int bit, LocalizationManager loc, string zh, string ja, string en)
        {
            return ((unlockedMask & bit) != 0 ? "● " : "○ ") + loc.Tr(zh, ja, en);
        }
    }
}
