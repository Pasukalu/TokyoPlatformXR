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
        public readonly Vector3[] leftPoints = new Vector3[7];  // Wrist, Palm, Thumb, Index, Middle, Ring, Little
        public readonly Vector3[] rightPoints = new Vector3[7];

        bool wasSelect, wasMenu, wasUse, wasDrop, wasWarp, wasBack, wasShutter, turned;
        bool wasLeftRing, wasRightRing, wasLeftLittle, wasMiddlePinch;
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
            if (XRSettings.isDeviceActive && PXR_HandTracking.GetActiveInputDevice() == ActiveInputDevice.HandTrackingActive)
            {
                bool found = false;
                bool anyMiddle = false;
                bool leftRing = false, rightRing = false, leftLittle = false;

                // 1. Read aim states for Right (0) & Left (1) hands
                for (int i = 0; i < 2; i++)
                {
                    HandAimState state = default;
                    var side = i == 0 ? HandType.HandRight : HandType.HandLeft;
                    if (!PXR_HandTracking.GetAimState(side, ref state) || (state.aimStatus & HandAimStatus.AimRayValid) == 0) continue;

                    bool indexPinch = (state.aimStatus & (HandAimStatus.AimIndexPinching | HandAimStatus.AimRayTouched)) != 0;
                    bool middlePinch = (state.aimStatus & HandAimStatus.AimMiddlePinching) != 0;
                    bool ringPinch = (state.aimStatus & HandAimStatus.AimRingPinching) != 0;
                    bool littlePinch = (state.aimStatus & HandAimStatus.AimLittlePinching) != 0;

                    anyMiddle |= middlePinch;
                    if (i == 0) rightRing = ringPinch;
                    else { leftRing = ringPinch; leftLittle = littlePinch; }

                    if (found && !indexPinch) continue;
                    var pose = state.aimRayPose;
                    grip = origin.rotation * pose.Orientation.ToQuat();
                    ray = new Ray(origin.TransformPoint(pose.Position.ToVector3()), grip * Vector3.forward);
                    pick |= indexPinch;
                    pinching |= indexPinch;
                    gaze = false; hand = found = true;
                }

                // 2. Read 3D joint skeletons for hand visuals & Left-Palm Menu Gesture
                if (PXR_HandTracking.GetJointLocations(HandType.HandRight, ref rightJoints) && rightJoints.isActive != 0 && rightJoints.jointLocations != null)
                {
                    rightTracked = true;
                    for (int j = 0; j < 7; j++)
                        rightPoints[j] = origin.TransformPoint(rightJoints.jointLocations[KeyJoints[j]].pose.Position.ToVector3());
                    pinchPoint = (rightPoints[2] + rightPoints[3]) * 0.5f;
                }
                if (PXR_HandTracking.GetJointLocations(HandType.HandLeft, ref leftJoints) && leftJoints.isActive != 0 && leftJoints.jointLocations != null)
                {
                    leftTracked = true;
                    for (int j = 0; j < 7; j++)
                        leftPoints[j] = origin.TransformPoint(leftJoints.jointLocations[KeyJoints[j]].pose.Position.ToVector3());
                    if (!rightTracked) pinchPoint = (leftPoints[2] + leftPoints[3]) * 0.5f;

                    var palmPose = leftJoints.jointLocations[(int)HandJoint.JointPalm].pose;
                    Vector3 palmWPos = origin.TransformPoint(palmPose.Position.ToVector3());
                    Quaternion palmWRot = origin.rotation * palmPose.Orientation.ToQuat();
                    // Check if left palm faces player eyes -> show floating wrist menu pill
                    Vector3 toHead = (head.position - palmWPos).normalized;
                    float facing = Mathf.Max(Vector3.Dot(palmWRot * Vector3.up, toHead), Vector3.Dot(palmWRot * (-Vector3.up), toHead));
                    if (facing > 0.62f && Vector3.Distance(head.position, palmWPos) < 0.72f)
                    {
                        palmMenuVisible = true;
                        palmMenuPos = palmWPos + toHead * 0.085f + Vector3.up * 0.045f;
                        palmMenuRot = Quaternion.LookRotation(-toHead, Vector3.up);
                        // Pinching left little finger or tapping palm pill with right index opens menu
                        if (rightTracked && Vector3.Distance(rightPoints[3], palmMenuPos) < 0.085f)
                            panel = true;
                    }
                }

                // 3. Pure hand-tracking movement, drop & 30-deg turn without controllers!
                bool midEdge = Edge(anyMiddle, ref wasMiddlePinch);
                if (hasHeldItem)
                {
                    if (midEdge) release = true; // Middle-pinch cleanly drops held item
                }
                else if (anyMiddle)
                {
                    // Holding middle pinch walks smoothly forward along head direction!
                    move.y = Mathf.Max(move.y, 0.85f);
                    holdingWalk = true;
                }
                if (Edge(leftRing, ref wasLeftRing)) handTurn -= 30f;
                if (Edge(rightRing, ref wasRightRing)) handTurn += 30f;
                if (Edge(leftLittle, ref wasLeftLittle)) panel = true;
            }
            else
            {
                wasMiddlePinch = wasLeftRing = wasRightRing = wasLeftLittle = false;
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
