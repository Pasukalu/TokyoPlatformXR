using UnityEngine;
using UnityEngine.XR;
using UnityEngine.InputSystem;
using ByteDance.PICO.XR;
using Device = UnityEngine.XR.InputDevice;
using Controls = UnityEngine.XR.CommonUsages;

namespace Koenji
{
    // A single physical owner supplies a press, ray and release. Head pointing uses camera forward.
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
        public readonly Vector3[] leftPoints = new Vector3[9];  // Wrist, Palm, Thumb, Index, Middle, Ring, Little
        public readonly Vector3[] rightPoints = new Vector3[9];

        bool wasSelect, wasMenu, wasUse, wasDrop, wasWarp, wasBack, wasShutter, turned;
        public bool began, released, pressed, nearValid;
        public int pointer;
        int previousPointer, handOwner;
        bool waitOpen=true, wristConsumed;
        float handSeenAt=-9f;
        readonly HandSignal leftSignal=new HandSignal(),rightSignal=new HandSignal();
        public void Configure(GestureTuning settings) { leftSignal.tuning=rightSignal.tuning=settings; }
        public bool indexActive => leftSignal.Down || rightSignal.Down;
        public Ray LeftRay => leftSignal.Aim;
        public Ray RightRay => rightSignal.Aim;
        public bool LeftReady => leftSignal.Valid;
        public bool RightReady => rightSignal.Valid;
        public bool allowWristShortcuts;
        public int leftMask,rightMask;
        public void Suspend()
        {
            leftSignal.Reset(); rightSignal.Reset(); handOwner=0; waitOpen=true;
            wasSelect=false; previousPointer=-1; wristConsumed=false;
        }
        Device active;

#if UNITY_ANDROID && !UNITY_EDITOR
        HandJointLocations leftJoints = new HandJointLocations { jointLocations = new HandJointLocation[(int)HandJoint.JointMax] };
        HandJointLocations rightJoints = new HandJointLocations { jointLocations = new HandJointLocation[(int)HandJoint.JointMax] };
        void ReadHand(HandType side, ref HandJointLocations joints, Vector3[] points, HandSignal signal,
                      Transform origin, Transform head, out bool skeleton, out bool tips)
        {
            HandAimState state=default;
            bool aim=PXR_HandTracking.GetAimState(side,ref state) && (state.aimStatus & HandAimStatus.AimRayValid)!=0;
            bool jointsOk=PXR_HandTracking.GetJointLocations(side,ref joints) && joints.isActive!=0 &&
                          joints.jointLocations!=null && joints.jointLocations.Length>=(int)HandJoint.JointMax;
            int mask=0;
            skeleton=tips=jointsOk;
            if(jointsOk) for(int i=0;i<KeyJoints.Length;i++) {
                var j=joints.jointLocations[KeyJoints[i]];
                var flags=HandLocationStatus.PositionValid | HandLocationStatus.PositionTracked;
                bool tracked=(j.locationStatus & flags)==flags;
                var value=origin.TransformPoint(j.pose.Position.ToVector3());
                tracked &= (value-head.position).sqrMagnitude<3.24f;
                if(tracked){points[i]=value;mask|=1<<i;}
                else { skeleton=false; if(i==2 || i==3) tips=false; }
            }
            if(side==HandType.HandLeft)leftMask=mask;else rightMask=mask;
            Ray pointing=new Ray(head.position,head.forward);
            if(aim) {
                var pose=state.aimRayPose;
                var at=origin.TransformPoint(pose.Position.ToVector3());
                if((at-head.position).sqrMagnitude<4)
                    pointing=new Ray(at,origin.rotation*pose.Orientation.ToQuat()*Vector3.forward);
                else aim=false;
            }
            float gap=tips?Vector3.Distance(points[2],points[3]):-1;
            bool flag=aim && (state.aimStatus & HandAimStatus.AimIndexPinching)!=0;
            // A lost aim cannot release a captured click onto the head ray.
            if(signal.Valid && aim!=(side==HandType.HandLeft?leftAim:rightAim)) signal.Reset();
            if(side==HandType.HandLeft) leftAim=aim; else rightAim=aim;
            signal.Sample(aim || tips,pointing,aim?state.touchStrengthRay:0,flag,gap,Time.unscaledDeltaTime);
        }
        bool leftAim,rightAim;
        static readonly int[] KeyJoints = {
            (int)HandJoint.JointWrist, (int)HandJoint.JointPalm,
            (int)HandJoint.JointThumbTip, (int)HandJoint.JointIndexTip,
            (int)HandJoint.JointMiddleTip, (int)HandJoint.JointRingTip, (int)HandJoint.JointLittleTip,
            (int)HandJoint.JointIndexProximal,(int)HandJoint.JointLittleProximal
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

            nearValid=wristDropVisible=handTrackingActive=handLost=false; pinchStrength=0; pointer=0;
            hand = false; gaze = true; pinching = false; holdingWalk = false;
            leftMask=rightMask=0;
            leftTracked = false; rightTracked = false; palmMenuVisible = false;
            float handTurn = 0f;

            if (Key(left, Controls.triggerButton) || Key(left, Controls.gripButton) || !Key(right, Controls.isTracked) || leftHanded && !pick && Key(left, Controls.isTracked))
                active = left;
            else if (Key(right, Controls.triggerButton) || !active.isValid || !Key(active, Controls.isTracked))
                active = right;

            if (active.TryGetFeatureValue(Controls.devicePosition, out Vector3 p) &&
                active.TryGetFeatureValue(Controls.deviceRotation, out Quaternion q) && Key(active, Controls.isTracked))
            {
                grip = origin.rotation * q;
                ray = new Ray(origin.TransformPoint(p), grip * Vector3.forward);
                gaze = false; pointer=active==left?3:4;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            bool hands=XRSettings.isDeviceActive && (PXR_HandTracking.GetActiveInputDevice()==ActiveInputDevice.HandTrackingActive || gaze);
            if(hands) {
                ReadHand(HandType.HandLeft,ref leftJoints,leftPoints,leftSignal,origin,head,out leftTracked,out bool lt);
                ReadHand(HandType.HandRight,ref rightJoints,rightPoints,rightSignal,origin,head,out rightTracked,out bool rt);
                // Hold ownership until the fingers have separated. A second hand cannot
                // turn a lost first hand's press into a click.
                if(handOwner==1 && !leftSignal.Valid || handOwner==2 && !rightSignal.Valid) handOwner=0;
                if(handOwner==0) {
                    bool chooseLeft=leftSignal.Valid && (!rightSignal.Valid || (leftSignal.Began!=rightSignal.Began?leftSignal.Began:leftHanded));
                    handOwner=chooseLeft?1:rightSignal.Valid?2:0;
                }
                if(handOwner!=0) {
                    bool l=handOwner==1;
                    var sig=l?leftSignal:rightSignal;
                    var points=l?leftPoints:rightPoints;
                    pointer=handOwner+((l?leftAim:rightAim)?0:10); ray=sig.Aim;
                    grip=Quaternion.LookRotation(ray.direction,Vector3.up);
                    hand=handTrackingActive=true; gaze=false; handSeenAt=Time.unscaledTime;
                    nearValid=l?lt:rt;
                    if(nearValid) pinchPoint=(points[2]+points[3])*.5f;
                    pick=pinching=sig.Down; pinchStrength=pick?1:0;
                    if(!pick) wristConsumed=false;
                    // Optional two-hand shortcuts. Keep well separated from the active fingertip.
                    var support=l?rightPoints:leftPoints;
                    if(allowWristShortcuts && (l?rightTracked:leftTracked) && nearValid && support[1].y>head.position.y-.55f) {
                        Vector3 palm=support[1], toHead=(head.position-palm).normalized;
                        palmMenuVisible=true;
                        palmMenuPos=palm+toHead*.085f+Vector3.up*.05f;
                        palmMenuRot=Quaternion.LookRotation(-toHead,Vector3.up);
                        turnLPos=palmMenuPos-head.right*.155f;
                        turnRPos=palmMenuPos+head.right*.155f;
                        dropPos=palmMenuPos-Vector3.up*.118f;
                        wristDropVisible=hasHeldItem;
                        if(sig.Began) {
                            if(Vector3.Distance(pinchPoint,palmMenuPos)<.070f) panel=wristConsumed=true;
                            else if(hasHeldItem && Vector3.Distance(pinchPoint,dropPos)<.061f) release=wristConsumed=true;
                            else if(Vector3.Distance(pinchPoint,turnLPos)<.074f) { handTurn=-30; wristConsumed=true; }
                            else if(Vector3.Distance(pinchPoint,turnRPos)<.074f) { handTurn=30; wristConsumed=true; }
                        }
                    }
                    if(wristConsumed) pick=false;
                    if(!sig.Down && !sig.Released) handOwner=0;
                    if(sig.Released) handOwner=0;
                }
                else {
                    handLost=Time.unscaledTime-handSeenAt<2f;
                    if(gaze) pick=false;
                }
            }
            else { leftSignal.Reset(); rightSignal.Reset(); handOwner=0; }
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

            if(pointer!=previousPointer) {
                wasSelect=false;
                // HandSignal has already required an open palm before reporting Down.
                waitOpen=!hand; previousPointer=pointer;
            }
            if(!pick) waitOpen=false;
            pressed=pick && !waitOpen;
            released=wasSelect && !pressed && (!hand || (pointer==1 || pointer==11 ? leftSignal.Released:rightSignal.Released));
            began=Edge(pressed, ref wasSelect);
            select=released;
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
