using UnityEngine;
using UnityEngine.XR;
using UnityEngine.InputSystem;
using ByteDance.PICO.XR;
using Device = UnityEngine.XR.InputDevice;
using Controls = UnityEngine.XR.CommonUsages;

namespace Koenji
{
    // V3 统一输入系统：
    // - PICO 手柄（Unity XR 特征）
    // - PICO 完整纯手势（无需手柄即可完成：食指捏合选择/传送/使用、中指捏合持续前行或放下物品、无名指左右 30° 转向、左手掌心朝向眼睛弹出腕部菜单胶囊/小指捏合开关菜单）
    // - 视线停留兜底 + 桌面键鼠试玩（WASD / QE / 鼠标 / Tab / T / F / G / P 拍照 / Esc）
    public sealed class RailInput
    {
        public Ray ray;
        public Quaternion grip;
        public Vector2 move;
        public Vector2 look;       // 桌面第一人称：鼠标右键拖动的原始像素位移（由 StationWalk 消费）
        public float turn;
        public bool select, menu, use, drop, warp, gaze, hand, back, shutter;
        public bool pinching, holdingWalk;

        // 供 HandVisuals 绘制双手指尖、射线与左手掌心菜单胶囊（零每帧 GC 分配）
        public bool leftTracked, rightTracked, palmMenuVisible;
        public Vector3 palmMenuPos, pinchPoint;
        public Quaternion palmMenuRot;
        public Vector3 turnLPos, turnRPos, dropPos;
        public bool wristDropVisible;
        public bool handTrackingActive, handLost;
        public float pinchStrength;
        public bool leftHanded;
        public string InputMode => hand ? "hand" : (!gaze && active.isValid ? "controller" : "gaze");
        public readonly Vector3[] leftPoints = new Vector3[7];  // Wrist, Palm, Thumb, Index, Middle, Ring, Little
        public readonly Vector3[] rightPoints = new Vector3[7];

        bool wasSelect, wasMenu, wasUse, wasDrop, wasWarp, wasBack, wasShutter, turned;
        bool wasLeftRing, wasRightRing, wasLeftLittle, wasRightLittle, wasMiddlePinch;
        bool rightPinchHeld, leftPinchHeld, rightPinchPrev, leftPinchPrev;
        bool rightStablePrev, leftStablePrev, pinchNeedsRelease;
        float rightHoldT, leftHoldT;
        float handSeenAt = -9f, lastHandRaySet = -9f;
        Ray lastHandRay;
        Quaternion lastHandGrip;
        Vector3 lastPinchPoint;
        Device active;

#if UNITY_ANDROID && !UNITY_EDITOR
        HandJointLocations leftJoints = new HandJointLocations { jointLocations = new HandJointLocation[(int)HandJoint.JointMax] };
        HandJointLocations rightJoints = new HandJointLocations { jointLocations = new HandJointLocation[(int)HandJoint.JointMax] };
        static readonly int[] KeyJoints = {
            (int)HandJoint.JointWrist, (int)HandJoint.JointPalm,
            (int)HandJoint.JointThumbTip, (int)HandJoint.JointIndexTip,
            (int)HandJoint.JointMiddleTip, (int)HandJoint.JointRingTip, (int)HandJoint.JointLittleTip
        };
#endif

        static bool Key(Device d, InputFeatureUsage<bool> k) => d.TryGetFeatureValue(k, out bool b) && b;
        static Vector2 Stick(Device d) => d.TryGetFeatureValue(Controls.primary2DAxis, out Vector2 v) ? v : Vector2.zero;
        static bool Edge(bool down, ref bool prev) { bool e = down && !prev; prev = down; return e; }

        public void Tick(Transform origin, Transform head, bool snap, bool hasHeldItem)
        {
            var left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            var right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            var r = Stick(right);
            move = Stick(left);
            if (move.sqrMagnitude < .0256f) move = default;

            var pick = Key(right, Controls.triggerButton) || Key(left, Controls.triggerButton);
            var panel = Key(left, Controls.menuButton) || Key(left, Controls.primaryButton) || Key(right, Controls.secondaryButton);
            var action = Key(right, Controls.primaryButton);
            var release = Key(left, Controls.gripButton) || Key(right, Controls.gripButton);
            var lift = r.y > .68f && Mathf.Abs(r.x) < .48f;
            var cancel = Key(left, Controls.secondaryButton);
            var snapPhoto = false;

            bool wasHand = hand;
            hand = false; gaze = true; pinching = false; holdingWalk = false;
            leftTracked = false; rightTracked = false; palmMenuVisible = false;
            float handTurn = 0f;

            if (Key(left, Controls.triggerButton) || Key(left, Controls.gripButton) || !Key(right, Controls.isTracked))
                active = left;
            else if (Key(right, Controls.triggerButton) || !active.isValid || !Key(active, Controls.isTracked))
                active = right;

            if (active.TryGetFeatureValue(Controls.devicePosition, out Vector3 p) &&
                active.TryGetFeatureValue(Controls.deviceRotation, out Quaternion q) && Key(active, Controls.isTracked))
            {
                grip = origin.rotation * q;
                ray = new Ray(origin.TransformPoint(p), grip * Vector3.forward);
                gaze = false;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            // V5 hand tracking: official PICO aim/pinch state + hysteresis, tracking-loss grace, wrist menu strip,
            // and index-pinch-only core actions. Ring/middle/little gestures remain optional shortcuts only.
            bool handMode = XRSettings.isDeviceActive && PXR_HandTracking.GetActiveInputDevice() == ActiveInputDevice.HandTrackingActive;
            bool controllerTracked = active.isValid && active.TryGetFeatureValue(Controls.isTracked, out bool ctrk) && ctrk;
            if (handMode || (!controllerTracked && XRSettings.isDeviceActive))
            {
                HandAimState rState = default, lState = default;
                bool rAim = PXR_HandTracking.GetAimState(HandType.HandRight, ref rState);
                bool lAim = PXR_HandTracking.GetAimState(HandType.HandLeft, ref lState);
                if (rAim)
                {
                    rAim = (rState.aimStatus & (HandAimStatus.AimRayValid | HandAimStatus.AimComputed)) != 0;
                    bool flag = (rState.aimStatus & HandAimStatus.AimIndexPinching) != 0;
                    bool down = flag || rState.touchStrengthRay > 0.55f;
                    bool up = !flag && rState.touchStrengthRay < 0.30f;
                    rightPinchHeld = rightPinchPrev ? !up : down;
                }
                if (lAim)
                {
                    lAim = (lState.aimStatus & (HandAimStatus.AimRayValid | HandAimStatus.AimComputed)) != 0;
                    bool flag = (lState.aimStatus & HandAimStatus.AimIndexPinching) != 0;
                    bool down = flag || lState.touchStrengthRay > 0.55f;
                    bool up = !flag && lState.touchStrengthRay < 0.30f;
                    leftPinchHeld = leftPinchPrev ? !up : down;
                }
                bool rJoint = PXR_HandTracking.GetJointLocations(HandType.HandRight, ref rightJoints) && rightJoints.isActive != 0 && rightJoints.jointLocations != null;
                bool lJoint = PXR_HandTracking.GetJointLocations(HandType.HandLeft, ref leftJoints) && leftJoints.isActive != 0 && leftJoints.jointLocations != null;
                // Debounce: a pinch must be held ~2 frames before it can trigger anything; suppresses transient aim noise.
                if (rAim && rightPinchHeld) rightHoldT += Time.unscaledDeltaTime; else if (!rightPinchHeld) rightHoldT = 0f;
                if (lAim && leftPinchHeld) leftHoldT += Time.unscaledDeltaTime; else if (!leftPinchHeld) leftHoldT = 0f;
                bool rightStable = rightPinchHeld && rightHoldT >= .022f;
                bool leftStable = leftPinchHeld && leftHoldT >= .022f;
                rightTracked = rJoint; leftTracked = lJoint;
                if (rightTracked)
                    for (int j = 0; j < 7; j++) rightPoints[j] = origin.TransformPoint(rightJoints.jointLocations[KeyJoints[j]].pose.Position.ToVector3());
                if (leftTracked)
                    for (int j = 0; j < 7; j++) leftPoints[j] = origin.TransformPoint(leftJoints.jointLocations[KeyJoints[j]].pose.Position.ToVector3());

                bool anyValid = rAim || lAim || rightTracked || leftTracked;
                // Recovery guard: after a real tracking loss (or controller->hand handoff), never fire a ghost pinch
                // from a finger that was already held. Wait for a full release first.
                if (!wasHand && (rightPinchHeld || leftPinchHeld)) pinchNeedsRelease = true;
                if (pinchNeedsRelease)
                {
                    if (!rightStable && !leftStable) pinchNeedsRelease = false;
                    else { rightStable = false; leftStable = false; }
                }
                if (anyValid)
                {
                    handSeenAt = Time.unscaledTime; handLost = false; handTrackingActive = true;
                    bool useLeft = lAim && (leftHanded
                        ? (leftStable || !rAim || !rightStable)
                        : (!rAim || (!rightStable && leftStable)));
                    bool useRight = rAim && !useLeft;
                    if (useRight || useLeft)
                    {
                        var st = useRight ? rState : lState;
                        var pose = st.aimRayPose;
                        grip = origin.rotation * pose.Orientation.ToQuat();
                        ray = new Ray(origin.TransformPoint(pose.Position.ToVector3()), grip * Vector3.forward);
                        lastHandRay = ray; lastHandGrip = grip; lastHandRaySet = Time.unscaledTime;
                        pick = useRight ? rightStable : leftStable;
                        pinching = pick;
                        pinchStrength = useRight ? Mathf.Max(rState.touchStrengthRay, rightStable ? 0.7f : 0f) : Mathf.Max(lState.touchStrengthRay, leftStable ? 0.7f : 0f);
                        pinchPoint = useRight && rightTracked ? (rightPoints[2] + rightPoints[3]) * 0.5f
                                   : (!useRight && leftTracked ? (leftPoints[2] + leftPoints[3]) * 0.5f : lastPinchPoint);
                        lastPinchPoint = pinchPoint;
                        gaze = false; hand = true;
                    }
                    else if (Time.unscaledTime - lastHandRaySet < 0.35f)
                    {
                        // Joints only (aim temporarily lost): keep the last stable ray for a short grace window.
                        ray = lastHandRay; grip = lastHandGrip; gaze = false; hand = true;
                        pick = leftStable || rightStable; pinching = pick;
                    }

                    bool anchorLeft = !leftHanded;
                    bool anchorTracked = anchorLeft ? leftTracked : rightTracked;
                    if (anchorTracked)
                    {
                        Vector3 palm = anchorLeft ? leftPoints[1] : rightPoints[1];
                        Vector3 toHead = (head.position - palm).normalized;
                        palmMenuVisible = true;
                        palmMenuPos = palm + toHead * 0.085f + Vector3.up * 0.050f;
                        palmMenuRot = Quaternion.LookRotation(-toHead, Vector3.up);
                        Vector3 rightDir = head.right;
                        turnLPos = palmMenuPos - rightDir * 0.155f - Vector3.up * 0.010f;
                        turnRPos = palmMenuPos + rightDir * 0.155f - Vector3.up * 0.010f;
                        dropPos = palmMenuPos - Vector3.up * 0.118f;
                        wristDropVisible = hasHeldItem;

                        bool trigTracked = anchorLeft ? rightTracked : leftTracked;
                        bool trigEdge = anchorLeft ? (rightStable && !rightStablePrev) : (leftStable && !leftStablePrev);
                        if (trigTracked && trigEdge)
                        {
                            Vector3 tip = anchorLeft ? rightPoints[3] : leftPoints[3];
                            if (Vector3.Distance(tip, palmMenuPos) < 0.108f) panel = true;
                            else if (hasHeldItem && Vector3.Distance(tip, dropPos) < 0.105f) release = true;
                            else if (Vector3.Distance(tip, turnLPos) < 0.105f) handTurn -= 30f;
                            else if (Vector3.Distance(tip, turnRPos) < 0.105f) handTurn += 30f;
                        }
                    }

                    // Optional shortcuts (never required by the tutorial or completion path).
                    bool anyMiddle = (rAim && (rState.aimStatus & HandAimStatus.AimMiddlePinching) != 0) || (lAim && (lState.aimStatus & HandAimStatus.AimMiddlePinching) != 0);
                    bool leftRing = lAim && (lState.aimStatus & HandAimStatus.AimRingPinching) != 0 && !pinchNeedsRelease;
                    bool rightRing = rAim && (rState.aimStatus & HandAimStatus.AimRingPinching) != 0 && !pinchNeedsRelease;
                    bool leftLittle = lAim && (lState.aimStatus & HandAimStatus.AimLittlePinching) != 0 && !pinchNeedsRelease;
                    bool rightLittle = rAim && (rState.aimStatus & HandAimStatus.AimLittlePinching) != 0 && !pinchNeedsRelease;
                    bool midEdge = Edge(anyMiddle, ref wasMiddlePinch);
                    if (hasHeldItem) { if (midEdge) release = true; }
                    else if (anyMiddle) { move.y = Mathf.Max(move.y, 0.85f); holdingWalk = true; }
                    if (Edge(leftRing, ref wasLeftRing)) handTurn -= 30f;
                    if (Edge(rightRing, ref wasRightRing)) handTurn += 30f;
                    if (Edge(leftLittle, ref wasLeftLittle)) panel = true;
                    if (Edge(rightLittle, ref wasRightLittle)) panel = true;
                }
                else
                {
                    // V5 fix: use the pre-Tick wasHand state and last stable ray. Earlier code reset hand=false at the
                    // top of Tick, so this 0.22 s grace branch could never run.
                    bool grace = wasHand && lastHandRaySet > 0f && Time.unscaledTime - lastHandRaySet < 0.22f;
                    if (grace)
                    {
                        ray = lastHandRay; grip = lastHandGrip; gaze = false; hand = true; handTrackingActive = true;
                        pick = (leftStable || rightStable) && !pinchNeedsRelease; pinching = pick;
                    }
                    else
                    {
                        hand = false; handTrackingActive = false;
                        handLost = handSeenAt > 0f && Time.unscaledTime - handSeenAt < 2.0f;
                        if (wasHand || rightStable || leftStable) pinchNeedsRelease = true;
                    }
                    palmMenuVisible = false; wristDropVisible = false;
                }
                rightPinchPrev = rightPinchHeld; leftPinchPrev = leftPinchHeld;
                rightStablePrev = rightStable; leftStablePrev = leftStable;
            }
            else
            {
                wasMiddlePinch = wasLeftRing = wasRightRing = wasLeftLittle = wasRightLittle = false;
                rightPinchHeld = leftPinchHeld = rightPinchPrev = leftPinchPrev = false;
                rightStablePrev = leftStablePrev = false; pinchNeedsRelease = false; rightHoldT = leftHoldT = 0f;
                handSeenAt = -9f; handTrackingActive = false; handLost = false;
            }
#endif

#if UNITY_EDITOR || UNITY_STANDALONE
            var kb = Keyboard.current; var mouse = Mouse.current;
            look = Vector2.zero;
            if (kb != null)
            {
                move += new Vector2(kb.dKey.ReadValue() - kb.aKey.ReadValue(), kb.wKey.ReadValue() - kb.sKey.ReadValue());
                r.x += kb.eKey.ReadValue() - kb.qKey.ReadValue();
                pick |= kb.spaceKey.isPressed;
                panel |= kb.tabKey.isPressed || kb.mKey.isPressed;
                release |= kb.gKey.isPressed;
                action |= kb.fKey.isPressed;
                lift |= kb.tKey.isPressed;
                cancel |= kb.escapeKey.isPressed;
                snapPhoto |= kb.pKey.isPressed;
            }
            if (mouse != null)
            {
                pick |= mouse.leftButton.isPressed;
                if (mouse.rightButton.isPressed && gaze) look += mouse.delta.ReadValue();
            }
#endif
            if (gaze) { grip = head.rotation; ray = new Ray(head.position, head.forward); }
            move = Vector2.ClampMagnitude(move, 1);
            if (Mathf.Abs(r.x) < .34f) turned = false;
            turn = snap ? (Mathf.Abs(r.x) > .71f && !turned ? Mathf.Sign(r.x) * 30 : 0) : (Mathf.Abs(r.x) > .19f ? r.x * 65 * Time.deltaTime : 0);
            if (turn != 0) turned = true;
            turn += handTurn;

            select = Edge(pick, ref wasSelect);
            menu = Edge(panel, ref wasMenu);
            drop = Edge(release, ref wasDrop);
            use = Edge(action, ref wasUse);
            warp = Edge(lift, ref wasWarp);
            back = Edge(cancel, ref wasBack);
            shutter = Edge(snapPhoto, ref wasShutter);
        }

        public void Click()
        {
            if (!gaze && !hand && active.isValid && active.TryGetHapticCapabilities(out var c) && c.supportsImpulse)
                active.SendHapticImpulse(0, .22f, .028f);
        }

        public void StepHaptic(bool tactile)
        {
            if (!gaze && !hand && active.isValid && active.TryGetHapticCapabilities(out var c) && c.supportsImpulse)
                active.SendHapticImpulse(0, tactile ? .11f : .055f, tactile ? .022f : .016f);
        }
    }
}
