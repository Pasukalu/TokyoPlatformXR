using UdonSharp;
using UnityEngine;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// WP-06UI / WP-06P 统一本地音频设置控制器（严格本地，绝不控制其他玩家 VRChat 语音）。
    /// 采用「主音量 × 分类音量」乘法控制所有注册的 AudioSource，并统一承载 WP-06P 物品与设施音效。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class LocalAudioSettings : UdonSharpBehaviour
    {
        [Header("Verified Active Audio Sources (WP-06UI/06P CC0 Procedural)")]
        public AudioSource[] ambientSources;
        public AudioSource sfxSource;
        public AudioSource cinematicSource;
        public AudioClip uiClickClip;
        public AudioClip vendingDispenseClip;
        public AudioClip eraChimeClip;

        [Header("WP-06P Item & Facility SFX Clips (CC0 Procedural)")]
        public AudioClip canOpenClip;
        public AudioClip bottleCapClip;
        public AudioClip drinkSipClip;
        public AudioClip paperRustleClip;
        public AudioClip flashlightClickClip;
        public AudioClip icCardBeepClip;
        public AudioClip ticketPunchClip;
        public AudioClip recycleChimeClip;

        [Header("Reserved Category Sources (WP-07C Spatial Audio)")]
        public AudioSource[] bgmSources;
        public AudioSource[] trainSources;
        public AudioSource[] announceSources;
        public AudioSource[] footstepSources;

        [Header("Active Category Volumes [0..1]")]
        [Range(0f, 1f)] public float masterVolume = 0.85f;
        [Range(0f, 1f)] public float ambientVolume = 0.75f;
        [Range(0f, 1f)] public float sfxVolume = 0.80f;
        [Range(0f, 1f)] public float cinematicVolume = 0.85f;

        [Header("Reserved Category Volumes (WP-07C)")]
        [Range(0f, 1f)] public float bgmVolume = 0.70f;
        [Range(0f, 1f)] public float trainVolume = 0.80f;
        [Range(0f, 1f)] public float announceVolume = 0.80f;
        [Range(0f, 1f)] public float footstepVolume = 0.65f;

        private float _lastClickTime = -1f;
        private float _lastItemSfxTime = -1f;

        void Start()
        {
            ApplyAllVolumes();
        }

        public void ApplyAllVolumes()
        {
            float m = Mathf.Clamp01(masterVolume);
            ApplyArrayVolume(ambientSources, m * Mathf.Clamp01(ambientVolume));
            ApplyArrayVolume(bgmSources, m * Mathf.Clamp01(bgmVolume));
            ApplyArrayVolume(trainSources, m * Mathf.Clamp01(trainVolume));
            ApplyArrayVolume(announceSources, m * Mathf.Clamp01(announceVolume));
            ApplyArrayVolume(footstepSources, m * Mathf.Clamp01(footstepVolume));

            if (sfxSource != null) sfxSource.volume = m * Mathf.Clamp01(sfxVolume);
            if (cinematicSource != null) cinematicSource.volume = m * Mathf.Clamp01(cinematicVolume);
        }

        private void ApplyArrayVolume(AudioSource[] list, float vol)
        {
            if (list == null) return;
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i] != null) list[i].volume = vol;
            }
        }

        public void PlayUiClick()
        {
            if (sfxSource == null || uiClickClip == null) return;
            if (Time.time - _lastClickTime < 0.04f) return;
            _lastClickTime = Time.time;
            float vol = Mathf.Clamp01(masterVolume) * Mathf.Clamp01(sfxVolume);
            if (vol > 0.001f) sfxSource.PlayOneShot(uiClickClip, vol);
        }

        public void PlayVendingDispense()
        {
            PlayItemSfx(vendingDispenseClip);
        }

        public void PlayEraChime()
        {
            if (cinematicSource == null || eraChimeClip == null) return;
            float vol = Mathf.Clamp01(masterVolume) * Mathf.Clamp01(cinematicVolume);
            if (vol > 0.001f) cinematicSource.PlayOneShot(eraChimeClip, vol);
        }

        public void PlayItemSfx(AudioClip clip)
        {
            if (sfxSource == null || clip == null) return;
            if (Time.time - _lastItemSfxTime < 0.03f) return;
            _lastItemSfxTime = Time.time;
            float vol = Mathf.Clamp01(masterVolume) * Mathf.Clamp01(sfxVolume);
            if (vol > 0.001f) sfxSource.PlayOneShot(clip, vol);
        }

        public void PlayCanOpen() { PlayItemSfx(canOpenClip); }
        public void PlayBottleCap() { PlayItemSfx(bottleCapClip); }
        public void PlayDrinkSip() { PlayItemSfx(drinkSipClip); }
        public void PlayPaperRustle() { PlayItemSfx(paperRustleClip); }
        public void PlayFlashlightClick() { PlayItemSfx(flashlightClickClip); }
        public void PlayIcCardBeep() { PlayItemSfx(icCardBeepClip); }
        public void PlayTicketPunch() { PlayItemSfx(ticketPunchClip); }
        public void PlayRecycleChime() { PlayItemSfx(recycleChimeClip); }
    }
}
