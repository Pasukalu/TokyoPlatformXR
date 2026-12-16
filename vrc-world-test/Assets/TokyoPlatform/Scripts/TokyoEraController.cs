using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon.Common;
using VRC.Udon.Common.Interfaces;

namespace TokyoPlatform.Udon
{
    /// <summary>
    /// V3 修复版多人共享时代与列车时刻表权威状态机：
    /// 1. 彻底统一 14.65s 电影时间轴与 12.15s 场景切换点：STATE_TRANSITIONING 全程覆盖 14.65s，
    ///    所有玩家（含晚加入者）在 elapsed >= 12.15s 准点切换 2026↔2126，14.65s 完整收尾并回归 IDLE。
    /// 2. 彻底消除列车本地 _freezeAccum 多人漂移：通过权威 syncedTrainTimeOffset + 解析闭式积分
    ///    ComputeEclipseFreezeLoss(elapsed)，确保任意时刻、任意帧率、晚加入及柔和舒适玩家看到的列车与车门完全同步。
    /// 3. 新增多人共享「呼叫下班中央线」(RequestCallNextTrain) 与「合影倒计时同步提示」。
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class TokyoEraController : UdonSharpBehaviour
    {
        public const int ERA_2026 = 2026;
        public const int ERA_2126 = 2126;
        public const int STATE_IDLE = 0;
        public const int STATE_TRANSITIONING = 1;

        public const float FULL_CINEMATIC_DURATION = 14.65f;
        public const float ERA_SWAP_OFFSET = 12.15f;
        // Exact analytical integral of (1 - rate(u)) across [0, 14.65]: 0.535 + 11.13 + 0.33 = 11.995s
        public const double EXACT_ECLIPSE_FREEZE_LOSS = 11.995;
        public const double TRAIN_CYCLE_SECONDS = 42.0;

        // 留出一次同步的时间，再从服务器时钟的同一刻开始 3、2、1、快门。
        private const double PHOTO_LEAD_SECONDS = 0.5;
        private const double PHOTO_CUE_WINDOW = 0.2;
        private const int PHOTO_SHUTTER_CUE = 3;

        [Header("Era Scene Roots")]
        public GameObject era2026Root;
        public GameObject era2126Root;

        [Header("Lighting & Atmosphere (Independent per Era)")]
        public Light mainDirectionalLight;
        public Material skybox2026;
        public Material skybox2126;

        [Header("Safety, Seats, Vending, UI & Local Systems")]
        public SpawnRecoveryController spawnRecovery;
        public StationSeatController[] seats2026;
        public StationSeatController[] seats2126;
        public VendingMachineController vendingMachine2026;
        public StationItemRegistry itemRegistry;
        public StationTerminalController terminalController;
        public PersonalMenuController personalMenuController;
        public PerformanceController performanceController;
        public LocalAudioSettings audioSettings;
        public CinematicTimelineStub cinematicController;
        public StationEnvironmentController envController;

        [Header("Timing Config (Seconds)")]
        public float fastTransitionDuration = FULL_CINEMATIC_DURATION;
        public float eraSwapOffsetSeconds = ERA_SWAP_OFFSET;
        public float cooldownSeconds = 18.0f;

        // ---- 手动同步共享权威状态（仅 Owner 修改并调用 RequestSerialization） ----
        [UdonSynced] public int syncedCurrentEra = ERA_2026;
        [UdonSynced] public int syncedTargetEra = ERA_2026;
        [UdonSynced] public int syncedTransitionState = STATE_IDLE;
        [UdonSynced] public int syncedSequenceId = 0;
        [UdonSynced] public double syncedServerTimeBase = 0.0;
        [UdonSynced] public double syncedCooldownUntil = 0.0;
        [UdonSynced] public float syncedTransitionDuration = FULL_CINEMATIC_DURATION;
        [UdonSynced] public double syncedTrainTimeOffset = 0.0;
        [UdonSynced] public int syncedPhotoCountdownSeq = 0;
        [UdonSynced] public double syncedPhotoRequestTime = 0.0;

        // ---- 本地对账与幂等守卫 ----
        private int _appliedEra = -1;
        private int _highestCompletedSeq = -1;
        private int _lastAppliedSeq = -1;
        private int _lastAppliedState = -1;
        private int _lastMidpointSwappedSeq = -1;
        private int _activeOwnerTransitionSeq = -1;
        private int _lastCinematicStartSeq = -1;
        private int _lastCinematicEndSeq = -1;
        private int _lastSafetySeq = -1;
        private int _lastPhotoCountdownSeq = 0;
        private double _localPhotoRequestTime;
        private int _nextPhotoCue = -1;
        private int _serializationRetryCount = 0;

        void Start()
        {
            ApplyEraVisualsAndSafety(syncedCurrentEra, false, -1);
            NotifyUiSystems();
        }

        void Update()
        {
            if (_nextPhotoCue >= 0) TickPhotoCountdown();

            // 统一在 12.15s 准点执行场景切换，同时保持 STATE_TRANSITIONING 至 14.65s 结束，避免时间轴脱节
            if (syncedTransitionState == STATE_TRANSITIONING && syncedSequenceId > _highestCompletedSeq)
            {
                double elapsed = Networking.GetServerTimeInSeconds() - syncedServerTimeBase;
                float swapAt = (syncedTransitionDuration >= 10.0f) ? eraSwapOffsetSeconds : (syncedTransitionDuration * 0.5f);

                if (elapsed >= swapAt && _lastMidpointSwappedSeq != syncedSequenceId)
                {
                    _lastMidpointSwappedSeq = syncedSequenceId;
                    ApplyEraVisualsAndSafety(syncedTargetEra, true, syncedSequenceId);
                    if (audioSettings != null) audioSettings.PlayEraChime();
                    if (cinematicController != null) cinematicController.OnEraMidpointSwapped(syncedTargetEra);
                    NotifyUiSystems();
                }
            }
        }

        /// <summary>
        /// 计算 14.65s 日食期间列车减速停滞的解析闭式积分（秒），全员零漂移完全确定性一致。
        /// </summary>
        public double ComputeEclipseFreezeLoss(double elapsed)
        {
            if (elapsed <= 0.05) return 0.0;
            double loss = 0.0;
            // Phase A: smoothstep(0.05, 1.12) -> span 1.07
            double x1 = (elapsed - 0.05) / 1.07;
            if (x1 > 1.0) x1 = 1.0;
            if (x1 > 0.0) loss += 1.07 * (x1 * x1 * x1 - 0.5 * x1 * x1 * x1 * x1);
            // Phase B: complete halt [1.12, 12.25] -> span 11.13
            if (elapsed > 1.12)
            {
                double b = elapsed - 1.12;
                if (b > 11.13) b = 11.13;
                loss += b;
            }
            // Phase C: resume smoothstep(12.25, 12.91) -> span 0.66
            if (elapsed > 12.25)
            {
                double x2 = (elapsed - 12.25) / 0.66;
                if (x2 > 1.0) x2 = 1.0;
                loss += 0.66 * (x2 - (x2 * x2 * x2 - 0.5 * x2 * x2 * x2 * x2));
            }
            return loss;
        }

        /// <summary>
        /// 返回当前服务器时刻对应的确定性列车总冻结/相位偏移（秒）。
        /// </summary>
        public double GetSyncedTrainTimeOffset(double serverNow)
        {
            double offset = syncedTrainTimeOffset;
            if (syncedTransitionState == STATE_TRANSITIONING && syncedTransitionDuration >= 10.0f)
            {
                double elapsed = serverNow - syncedServerTimeBase;
                if (elapsed > 0.0)
                {
                    if (elapsed > syncedTransitionDuration) elapsed = syncedTransitionDuration;
                    offset += ComputeEclipseFreezeLoss(elapsed);
                }
            }
            return offset;
        }

        // ---- 外部交互入口（统一经 NetworkEventTarget.Owner 转发） ----
        public void RequestToggleEra()
        {
            if (Networking.IsOwner(gameObject))
                OwnerHandleSwitchRequest(syncedCurrentEra == ERA_2026 ? ERA_2126 : ERA_2026);
            else
                SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(NetRequestToggleEra));
        }

        public void RequestSwitchTo2026()
        {
            if (Networking.IsOwner(gameObject)) OwnerHandleSwitchRequest(ERA_2026);
            else SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(NetRequestSwitchTo2026));
        }

        public void RequestSwitchTo2126()
        {
            if (Networking.IsOwner(gameObject)) OwnerHandleSwitchRequest(ERA_2126);
            else SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(NetRequestSwitchTo2126));
        }

        public void RequestCallNextTrain()
        {
            if (Networking.IsOwner(gameObject)) OwnerCallNextTrain();
            else SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(NetRequestCallNextTrain));
        }

        public void RequestGroupPhotoCountdown()
        {
            if (Networking.IsOwner(gameObject)) OwnerTriggerPhotoCountdown();
            else if (_nextPhotoCue < 0) SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(NetRequestGroupPhotoCountdown));
        }

        public void NetRequestToggleEra() { if (Networking.IsOwner(gameObject)) OwnerHandleSwitchRequest(syncedCurrentEra == ERA_2026 ? ERA_2126 : ERA_2026); }
        public void NetRequestSwitchTo2026() { if (Networking.IsOwner(gameObject)) OwnerHandleSwitchRequest(ERA_2026); }
        public void NetRequestSwitchTo2126() { if (Networking.IsOwner(gameObject)) OwnerHandleSwitchRequest(ERA_2126); }
        public void NetRequestCallNextTrain() { if (Networking.IsOwner(gameObject)) OwnerCallNextTrain(); }
        public void NetRequestGroupPhotoCountdown() { if (Networking.IsOwner(gameObject)) OwnerTriggerPhotoCountdown(); }

        private void OwnerCallNextTrain()
        {
            if (syncedTransitionState == STATE_TRANSITIONING) return;
            if (syncedCurrentEra != ERA_2026) return;
            // Align synced timetable so all players immediately see Chuo Rapid enter from Z=-190 (cyc=0.4s)
            syncedTrainTimeOffset = Networking.GetServerTimeInSeconds() - 0.4;
            RequestSerialization();
        }

        private void OwnerTriggerPhotoCountdown()
        {
            double now = Networking.GetServerTimeInSeconds();
            double age = Networking.CalculateServerDeltaTime(now, syncedPhotoRequestTime);
            // 同一轮只受理一次，包括其他玩家同时点击或倒计时中途换 Owner。
            if (syncedPhotoCountdownSeq > 0 && age >= -PHOTO_LEAD_SECONDS &&
                age < PHOTO_LEAD_SECONDS + PHOTO_SHUTTER_CUE + PHOTO_CUE_WINDOW) return;

            syncedPhotoRequestTime = now;
            syncedPhotoCountdownSeq++;
            RequestSerialization();
            CheckPhotoCountdownLocal();
        }

        private void OwnerHandleSwitchRequest(int targetEra)
        {
            if (targetEra != ERA_2026 && targetEra != ERA_2126) return;

            double now = Networking.GetServerTimeInSeconds();
            if (syncedTransitionState == STATE_TRANSITIONING)
            {
                if (now >= syncedServerTimeBase + syncedTransitionDuration + 0.5)
                {
                    syncedCurrentEra = syncedTargetEra;
                    syncedTransitionState = STATE_IDLE;
                }
                else return;
            }

            if (targetEra == syncedCurrentEra) return;
            if (now < syncedCooldownUntil) return;

            syncedSequenceId++;
            syncedTargetEra = targetEra;
            syncedTransitionState = STATE_TRANSITIONING;
            syncedServerTimeBase = now;
            syncedTransitionDuration = FULL_CINEMATIC_DURATION;
            syncedCooldownUntil = now + cooldownSeconds;

            _activeOwnerTransitionSeq = syncedSequenceId;
            _serializationRetryCount = 0;
            RequestSerialization();
            ReconcileLocalFromSyncedState();

            SendCustomEventDelayedSeconds(nameof(_CompleteTransitionOnOwner), syncedTransitionDuration);
        }

        public void _CompleteTransitionOnOwner()
        {
            if (!Networking.IsOwner(gameObject)) return;
            if (syncedTransitionState != STATE_TRANSITIONING) return;
            if (_activeOwnerTransitionSeq != syncedSequenceId) return;

            double now = Networking.GetServerTimeInSeconds();
            double elapsed = now - syncedServerTimeBase;
            if (elapsed + 0.05 < syncedTransitionDuration)
            {
                float remain = (float)(syncedTransitionDuration - elapsed);
                SendCustomEventDelayedSeconds(nameof(_CompleteTransitionOnOwner), Mathf.Max(0.1f, remain));
                return;
            }

            if (syncedTransitionDuration >= 10.0f)
            {
                syncedTrainTimeOffset += EXACT_ECLIPSE_FREEZE_LOSS;
            }
            syncedCurrentEra = syncedTargetEra;
            syncedTransitionState = STATE_IDLE;
            _serializationRetryCount = 0;
            RequestSerialization();
            ReconcileLocalFromSyncedState();
        }

        public override void OnPostSerialization(SerializationResult result)
        {
            if (!result.success && Networking.IsOwner(gameObject) && _serializationRetryCount < 3)
            {
                _serializationRetryCount++;
                SendCustomEventDelayedSeconds(nameof(_RetrySerializationOnOwner), 0.5f * _serializationRetryCount);
            }
            else if (result.success) _serializationRetryCount = 0;
        }

        public void _RetrySerializationOnOwner() { if (Networking.IsOwner(gameObject)) RequestSerialization(); }

        public override void OnDeserialization()
        {
            ReconcileLocalFromSyncedState();
            CheckPhotoCountdownLocal();
        }

        private void CheckPhotoCountdownLocal()
        {
            if (syncedPhotoCountdownSeq <= _lastPhotoCountdownSeq) return;
            _lastPhotoCountdownSeq = syncedPhotoCountdownSeq;
            _localPhotoRequestTime = syncedPhotoRequestTime;
            double age = Networking.CalculateServerDeltaTime(Networking.GetServerTimeInSeconds(), _localPhotoRequestTime);
            // 晚加入会收到最后一次序号。快门已过则整轮静音，不补播。
            _nextPhotoCue = age >= -PHOTO_LEAD_SECONDS && age < PHOTO_LEAD_SECONDS + PHOTO_SHUTTER_CUE ? 0 : -1;
        }

        private void TickPhotoCountdown()
        {
            double elapsed = Networking.CalculateServerDeltaTime(Networking.GetServerTimeInSeconds(), _localPhotoRequestTime)
                             - PHOTO_LEAD_SECONDS;
            if (elapsed < _nextPhotoCue) return;

            // 低帧率、挂起恢复和迟到的同步包都只播当前节拍，绝不连播错过的音效。
            int cue = _nextPhotoCue;
            while (cue < PHOTO_SHUTTER_CUE && elapsed >= cue + 1) cue++;
            _nextPhotoCue = cue == PHOTO_SHUTTER_CUE ? -1 : cue + 1;
            if (elapsed - cue < PHOTO_CUE_WINDOW && personalMenuController != null)
                personalMenuController.PlayGroupPhotoCue(cue == PHOTO_SHUTTER_CUE);
        }

        public override void OnOwnershipTransferred(VRCPlayerApi player)
        {
            bool isOwner = Networking.IsOwner(gameObject);
            // 迟到的旧快照不能让新 Owner 回退到上一轮，或重复使用刚刚接收的序号。
            if (isOwner && syncedPhotoCountdownSeq < _lastPhotoCountdownSeq)
            {
                syncedPhotoCountdownSeq = _lastPhotoCountdownSeq;
                syncedPhotoRequestTime = _localPhotoRequestTime;
                RequestSerialization();
            }

            if (isOwner && syncedTransitionState == STATE_TRANSITIONING)
            {
                _activeOwnerTransitionSeq = syncedSequenceId;
                double now = Networking.GetServerTimeInSeconds();
                double elapsed = now - syncedServerTimeBase;
                if (elapsed >= syncedTransitionDuration) _CompleteTransitionOnOwner();
                else SendCustomEventDelayedSeconds(nameof(_CompleteTransitionOnOwner), Mathf.Max(0.1f, (float)(syncedTransitionDuration - elapsed)));
            }
            NotifyUiSystems();
        }

        public override void OnPlayerLeft(VRCPlayerApi player) { NotifyUiSystems(); }

        private void ReconcileLocalFromSyncedState()
        {
            if (syncedSequenceId < _lastAppliedSeq) return;
            if (syncedSequenceId <= _highestCompletedSeq && syncedTransitionState == STATE_TRANSITIONING) return;
            if (syncedSequenceId == _lastAppliedSeq && syncedTransitionState == _lastAppliedState && syncedCurrentEra == _appliedEra) return;

            double now = Networking.GetServerTimeInSeconds();

            if (syncedTransitionState == STATE_TRANSITIONING)
            {
                if (cinematicController != null && _lastCinematicStartSeq != syncedSequenceId)
                {
                    _lastCinematicStartSeq = syncedSequenceId;
                    cinematicController.OnEraTransitionStarted(syncedCurrentEra, syncedTargetEra, syncedServerTimeBase, syncedTransitionDuration);
                }
                if (audioSettings != null && _lastAppliedSeq != syncedSequenceId)
                {
                    audioSettings.PlayEraChime();
                }

                double elapsed = now - syncedServerTimeBase;
                if (elapsed >= syncedTransitionDuration)
                {
                    CommitEraCompletion(syncedTargetEra, syncedSequenceId);
                }
                else
                {
                    float remain = (float)(syncedTransitionDuration - elapsed);
                    SendCustomEventDelayedSeconds(nameof(_ClientCheckTransitionFallback), Mathf.Max(0.15f, remain + 0.1f));
                }
            }
            else
            {
                CommitEraCompletion(syncedCurrentEra, syncedSequenceId);
            }

            _lastAppliedSeq = syncedSequenceId;
            _lastAppliedState = syncedTransitionState;
            NotifyUiSystems();
        }

        private void CommitEraCompletion(int finalEra, int seqId)
        {
            if (seqId > _highestCompletedSeq) _highestCompletedSeq = seqId;
            bool shouldRunSafety = (_appliedEra != -1) && (_lastSafetySeq != seqId);
            ApplyEraVisualsAndSafety(finalEra, shouldRunSafety, seqId);

            if (cinematicController != null && seqId > 0 && _lastCinematicEndSeq != seqId)
            {
                _lastCinematicEndSeq = seqId;
                cinematicController.OnEraTransitionCompleted(finalEra);
            }
        }

        public void _ClientCheckTransitionFallback()
        {
            if (syncedTransitionState == STATE_TRANSITIONING && syncedSequenceId > _highestCompletedSeq)
            {
                double now = Networking.GetServerTimeInSeconds();
                if (now >= syncedServerTimeBase + syncedTransitionDuration)
                {
                    CommitEraCompletion(syncedTargetEra, syncedSequenceId);
                    NotifyUiSystems();
                }
            }
        }

        private void ApplyEraVisualsAndSafety(int targetEra, bool runSafetyChecks, int seqId)
        {
            if (targetEra != ERA_2026 && targetEra != ERA_2126) targetEra = ERA_2026;
            bool is2026 = (targetEra == ERA_2026);
            bool eraChanged = (_appliedEra != targetEra);

            if (runSafetyChecks && eraChanged)
            {
                StationSeatController[] outgoingSeats = is2026 ? seats2126 : seats2026;
                if (outgoingSeats != null)
                {
                    for (int i = 0; i < outgoingSeats.Length; i++)
                        if (outgoingSeats[i] != null) outgoingSeats[i].ForceSafeExitLocalPlayer();
                }
                int leavingEra = is2026 ? ERA_2126 : ERA_2026;
                if (itemRegistry != null) itemRegistry.OnLeavingEra(leavingEra);
                else if (!is2026 && vendingMachine2026 != null) vendingMachine2026.OnEraLeaving2026();
            }

            if (era2026Root != null) era2026Root.SetActive(is2026);
            if (era2126Root != null) era2126Root.SetActive(!is2026);
            _appliedEra = targetEra;

            if (envController != null) envController.RefreshAtmosphere();
            if (performanceController != null) performanceController.ReapplyLocalQualityAfterEraSwitch();

            if (runSafetyChecks && seqId != _lastSafetySeq && spawnRecovery != null)
            {
                _lastSafetySeq = seqId;
                spawnRecovery.EnsureLocalPlayerSafeAfterEraSwitch(targetEra);
            }
        }

        public void SetAllSeatsLocalInteractionEnabled(bool enabled)
        {
            if (seats2026 != null) for (int i = 0; i < seats2026.Length; i++) if (seats2026[i] != null) seats2026[i].SetLocalSeatInteractionEnabled(enabled);
            if (seats2126 != null) for (int i = 0; i < seats2126.Length; i++) if (seats2126[i] != null) seats2126[i].SetLocalSeatInteractionEnabled(enabled);
        }

        public float GetRemainingCooldownSeconds()
        {
            double remain = syncedCooldownUntil - Networking.GetServerTimeInSeconds();
            return remain > 0.0 ? (float)remain : 0f;
        }

        public int GetDisplayedEra() { return _appliedEra > 0 ? _appliedEra : syncedCurrentEra; }

        private void NotifyUiSystems()
        {
            if (terminalController != null) terminalController.RefreshDisplay();
            if (personalMenuController != null) personalMenuController.RefreshCurrentPage();
        }
    }
}
