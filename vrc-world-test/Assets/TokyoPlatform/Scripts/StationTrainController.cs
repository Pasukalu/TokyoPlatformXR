using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// V3 零漂移多人确定性中央线快速列车控制器：
    /// - 彻底移除本地 _freezeAccum 累加，完全由服务器时间 + TokyoEraController.GetSyncedTrainTimeOffset 解析闭式积分驱动。
    /// - 无论何时加入、帧率差异、或是否开启舒适模式，所有玩家看到的列车位置、车门开合与高圆寺广播均严格毫秒级同步。
    /// - 接入全部 3 段日语车站广播（进站/停靠/关门警示）、高圆寺发车旋律、气刹与 VVVF 离站，以及记忆 #08 就座候车触发。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class StationTrainController : UdonSharpBehaviour
    {
        private const float TRAIN_CYCLE = 42.0f;
        private const float TRAIN_STOP_Z = 116.0f;

        [Header("Scene Links")]
        public TokyoEraController eraController;
        public LocalAudioSettings audioSettings;
        public CenturyMemoryArchive memoryArchive;
        public Transform trainRoot;
        public Transform doorsLeft;
        public Transform doorsRight;

        [Header("Spatial Audio Sources & Clips")]
        public AudioSource wheelAudioSource;
        public AudioSource doorAudioSource;
        public AudioSource paSpeakerSource;
        public AudioClip paArrivalChimeClip;
        public AudioClip paKoenjiStopClip;
        public AudioClip paDepartureWarnClip;
        public AudioClip koenjiMelodyClip;
        public AudioClip brakeDoorsClip;
        public AudioClip doorCloseClip;
        public AudioClip trainHornClip;

        public float doorOpenRatio = 0f;

        private float _lastCyc = -1f;
        private bool _paPlayed = false;
        private bool _hornPlayed = false;
        private bool _brakePlayed = false;
        private bool _stopPaPlayed = false;
        private bool _melodyPlayed = false;
        private bool _warnPaPlayed = false;
        private bool _closePlayed = false;
        private bool _isLocalSeated = false;

        private float Smooth(float t, float a, float b)
        {
            float x = Mathf.InverseLerp(a, b, t);
            return x * x * (3f - 2f * x);
        }

        public void SetLocalSeatedState(bool seated) { _isLocalSeated = seated; }

        private void ResetCues()
        {
            _paPlayed = false; _hornPlayed = false; _brakePlayed = false;
            _stopPaPlayed = false; _melodyPlayed = false; _warnPaPlayed = false; _closePlayed = false;
        }

        void Update()
        {
            if (trainRoot == null) return;
            bool is2026 = (eraController == null || eraController.GetDisplayedEra() == TokyoEraController.ERA_2026);

            double serverNow = Networking.GetServerTimeInSeconds();
            double syncedOffset = (eraController != null) ? eraController.GetSyncedTrainTimeOffset(serverNow) : 0.0;
            double railTime = serverNow - syncedOffset;
            float cyc = (float)(railTime % TRAIN_CYCLE);
            if (cyc < 0f) cyc += TRAIN_CYCLE;

            if (_lastCyc > 0f && (cyc < _lastCyc - 0.5f || Mathf.Abs(cyc - _lastCyc) > 8.0f))
            {
                ResetCues();
            }
            _lastCyc = cyc;

            // Compute instantaneous train speed scale (0 during eclipse peak) for audio pitch
            float rate = 1f;
            if (eraController != null && eraController.syncedTransitionState == TokyoEraController.STATE_TRANSITIONING)
            {
                float el = (float)(serverNow - eraController.syncedServerTimeBase);
                rate = Mathf.Clamp01(1f - Smooth(el, 0.05f, 1.12f) + Smooth(el, 12.25f, 12.91f));
            }

            float nose = -190f;
            float speedNorm = 0f;
            doorOpenRatio = 0f;

            if (cyc < 10.5f)
            {
                float u = cyc / 10.5f;
                float ease = 1f - (1f - u) * (1f - u);
                nose = Mathf.Lerp(-190f, TRAIN_STOP_Z, ease);
                speedNorm = (1f - u) * 1.1f;

                if (is2026 && !_paPlayed && cyc >= 0.6f && cyc < 3.0f) { _paPlayed = true; PlayPA(paArrivalChimeClip, 0.96f); }
                if (is2026 && !_hornPlayed && cyc >= 2.8f && cyc < 4.5f) { _hornPlayed = true; PlayDoorSfx(trainHornClip, 0.36f); }
                if (is2026 && !_brakePlayed && cyc >= 8.4f && cyc < 10.4f) { _brakePlayed = true; PlayDoorSfx(brakeDoorsClip, 0.85f); }
            }
            else if (cyc < 22.8f)
            {
                nose = TRAIN_STOP_Z;
                speedNorm = 0f;
                if (cyc < 12.0f) doorOpenRatio = Smooth(cyc, 10.6f, 11.9f);
                else if (cyc < 21.1f) doorOpenRatio = 1f;
                else doorOpenRatio = 1f - Smooth(cyc, 21.2f, 22.6f);

                if (is2026 && !_stopPaPlayed && cyc >= 11.4f && cyc < 13.5f) { _stopPaPlayed = true; PlayPA(paKoenjiStopClip, 0.88f); }
                if (is2026 && !_melodyPlayed && cyc >= 14.6f && cyc < 17.0f) { _melodyPlayed = true; PlayPA(koenjiMelodyClip, 1.0f); }
                if (is2026 && !_warnPaPlayed && cyc >= 19.2f && cyc < 20.6f) { _warnPaPlayed = true; PlayPA(paDepartureWarnClip, 0.92f); }
                if (is2026 && !_closePlayed && cyc >= 20.8f && cyc < 22.4f) { _closePlayed = true; PlayDoorSfx(doorCloseClip, 0.88f); }

                // Memory #08: Watching the Chuo Rapid with doors open while seated (or standing near Platform 4 yellow line)
                if (is2026 && doorOpenRatio > 0.75f && memoryArchive != null && ((memoryArchive.unlockedMask & CenturyMemoryArchive.BIT_WATCH_RAPID) == 0))
                {
                    VRCPlayerApi lp = Networking.LocalPlayer;
                    bool nearEdge = lp != null && lp.IsValid() && lp.GetPosition().x > 1.85f;
                    if (_isLocalSeated || nearEdge)
                    {
                        memoryArchive.UnlockMemory(CenturyMemoryArchive.BIT_WATCH_RAPID);
                    }
                }
            }
            else if (cyc < 36.8f)
            {
                float u = (cyc - 22.8f) / 14.0f;
                nose = Mathf.Lerp(TRAIN_STOP_Z, 445f, u * u);
                speedNorm = Mathf.Clamp01(u * 1.35f);
            }
            else
            {
                nose = 460f;
                speedNorm = 0f;
            }

            trainRoot.position = new Vector3(5.99f, 0f, nose);
            if (doorsLeft != null) doorsLeft.localPosition = new Vector3(0f, 0f, -0.62f * doorOpenRatio);
            if (doorsRight != null) doorsRight.localPosition = new Vector3(0f, 0f, 0.62f * doorOpenRatio);

            bool active = is2026 && nose < 430f && nose > -200f;
            if (trainRoot.gameObject.activeSelf != active)
                trainRoot.gameObject.SetActive(active);

            VRCPlayerApi local = Networking.LocalPlayer;
            float playerZ = (local != null && local.IsValid()) ? local.GetPosition().z : 10f;

            if (wheelAudioSource != null)
            {
                wheelAudioSource.transform.position = new Vector3(5.99f, 1.0f, Mathf.Clamp(playerZ, nose - 240f, nose));
                float bus = GetTrainVolume();
                wheelAudioSource.volume = active ? (0.62f * Mathf.Clamp01(speedNorm) * rate * bus) : 0f;
                wheelAudioSource.pitch = 0.44f + 0.62f * Mathf.Clamp01(speedNorm) * rate;
            }
            if (doorAudioSource != null)
            {
                doorAudioSource.transform.position = new Vector3(4.5f, 1.2f, Mathf.Clamp(playerZ, -30f, 30f));
            }
        }

        private float GetTrainVolume() { return audioSettings == null ? 0.7f : Mathf.Clamp01(audioSettings.masterVolume) * Mathf.Clamp01(audioSettings.trainVolume); }
        private float GetPaVolume() { return audioSettings == null ? 0.7f : Mathf.Clamp01(audioSettings.masterVolume) * Mathf.Clamp01(audioSettings.announceVolume); }

        public void PlayStationMelodyPreview() { PlayPA(koenjiMelodyClip, 1.0f); }

        private void PlayPA(AudioClip clip, float gain)
        {
            if (paSpeakerSource == null || clip == null) return;
            float v = GetPaVolume() * gain;
            if (v > 0.001f) paSpeakerSource.PlayOneShot(clip, v);
        }

        private void PlayDoorSfx(AudioClip clip, float gain)
        {
            if (doorAudioSource == null || clip == null) return;
            float v = GetTrainVolume() * gain;
            if (v > 0.001f) doorAudioSource.PlayOneShot(clip, v);
        }
    }
}
