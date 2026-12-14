using UnityEngine;
using UnityEngine.XR;
#if UNITY_EDITOR || UNITY_STANDALONE
using UnityEngine.InputSystem;
#endif

namespace Koenji
{
    // walk.ts 的逐行移植：移动惯性、步幅、视角阻尼、身体摆动、呼吸、脚步与踩水反馈。
    // 头显（XR）下只保留脚步与水花（世界空间反馈），绝不触碰摄像机：真实头部追踪优先。
    public sealed partial class StationGame
    {
        public bool walkEnabled = true;
        float wYaw = -.046f, wPitch = -.036f, wHeight = 1.564f, wRoll;
        float wAim = -.046f, wTilt = -.036f, wCycle, wWeight, wCrouch;
        float wTurnFrom = float.NaN, wTiltFrom;
        bool wManual;
        Vector2 wVel;
        readonly Vector4[] steps = new Vector4[6];
        int stepIndex;

        static float Damp(float a, float b, float lambda, float dt) => Mathf.Lerp(a, b, 1f - Mathf.Exp(-lambda * dt));
        static float Tremor(float t, float hit) { float u = t - hit; return u >= 0 ? Mathf.Exp(-4.1f * u) * Mathf.Sin(22 * u) : 0f; }
        static float Smoother(float t, float a, float b) { float x = Mathf.Clamp01((t - a) / (b - a)); return x * x * x * (x * (x * 6 - 15) + 10); }

        bool Desktop => !tracking && !XRSettings.isDeviceActive && walkEnabled;

        // 视空间脚步：步幅随速度变化，4 材质分流（水洼 / 2126 落叶青苔 / 黄色盲道点字砖 / 水磨石水泥）+ 轻微音高变化 + VR 手柄微触觉
        void Footstep(int oldStep, float speed, float x, float z, float cos, float sin)
        {
            float side = oldStep % 2 != 0 ? .111f : -.111f;
            float fx = x + side * cos - .17f * sin, fz = z - side * sin - .17f * cos;
            float wet = future ? S(TokyoFields.WaterMargin(-fx, fz), 0, .21f) : (weather == 1 ? .48f : 0f);
            bool onTactile = !future && Mathf.Abs(fx) > 2.92f;
            if (wet > 0.05f)
            {
                steps[stepIndex++ % 6] = new Vector4(-fx, fz, Time.time, 0);
                Shader.SetGlobalVectorArray("_TPSteps", steps);
            }
            string clip = wet > .35f ? "sfx_footstep_puddle"
                        : onTactile ? "sfx_footstep_tactile"
                        : (future ? "sfx_footstep_leaves" : "sfx_footstep_concrete");
            float vol = (.16f + .13f * Mathf.Clamp01(speed / 1.7f)) * (wet > .35f ? .75f + .55f * wet : (onTactile ? 1.12f : 1f));
            float pitchVar = (oldStep % 2 == 0 ? 0.96f : 1.04f) + Mathf.Sin(fx * 7.3f + fz * 5.1f) * 0.035f;
            Sound(clip, new Vector3(fx, .08f, fz), vol, pitchVar);
            input.StepHaptic(onTactile);
        }

#if UNITY_EDITOR || UNITY_STANDALONE
        void Look(float dx, float dy)
        {
            if (cross >= 0 && (dx != 0 || dy != 0)) wManual = true;
            wAim -= Mathf.Clamp(dx, -350, 350) * .00192f;
            wTilt = Mathf.Clamp(wTilt - Mathf.Clamp(dy, -350, 350) * .00192f, -1.42f, 1.42f);
        }

        // 桌面第一人称（键盘鼠标）。无输入时相机保持原位，便于自动化截图与定位。
        void WalkDesktop(float dt)
        {
            var kb = Keyboard.current;
            float time = cross;
            if (time < 0) { wManual = false; wTurnFrom = float.NaN; }
            float arrowTurn = 0, arrowTilt = 0, shift = 0, crouch = 0;
            if (kb != null)
            {
                arrowTurn = (kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.leftArrowKey.isPressed ? 1f : 0f);
                arrowTilt = (kb.downArrowKey.isPressed ? 1f : 0f) - (kb.upArrowKey.isPressed ? 1f : 0f);
                shift = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed ? 1f : 0f;
                crouch = kb.cKey.isPressed ? 1f : 0f;
            }
            Look(857 * dt * arrowTurn, 631 * dt * arrowTilt);
            if (input.look.sqrMagnitude > 0) Look(input.look.x, input.look.y);
            float strafe = input.move.x, forward = input.move.y;
            if (input.turn != 0) { wAim += input.turn * Mathf.Deg2Rad; wManual = true; }
            // 静止的观众会在穿越开头自动抬眼望向日食；任何视角或行走输入立即接管
            if (!wManual && !quick && time > .4f && time < 4.5f)
            {
                if (strafe != 0 || forward != 0) wManual = true;
                if (!wManual)
                {
                    if (float.IsNaN(wTurnFrom)) { wTurnFrom = wAim; wTiltFrom = wTilt; }
                    float u = Smoother(time, .67f, 4.18f);
                    float arc = .396f - wTurnFrom;      // 轨道与太阳镜像 X
                    wAim = wTurnFrom + Mathf.Atan2(Mathf.Sin(arc), Mathf.Cos(arc)) * u;
                    wTilt = Mathf.Lerp(wTiltFrom, .117f, u);
                }
            }
            wYaw = Damp(wYaw, wAim, 26, dt);
            wPitch = Damp(wPitch, wTilt, 25, dt);
            wCrouch = Damp(wCrouch, crouch, 10, dt);
            float pace = (shift > 0 ? 3.12f : 1.69f) * (1 - wCrouch * .58f);
            float sin = Mathf.Sin(wYaw), cos = Mathf.Cos(wYaw);
            var target = new Vector2(strafe * cos - forward * sin, -forward * cos - strafe * sin);
            if (target.sqrMagnitude > 0) target = target.normalized * pace;
            wVel = Vector2.Lerp(wVel, target, 1f - Mathf.Exp(-dt * (target.sqrMagnitude > 0 ? 10 : 14)));

            var foot = new Vector2(rig.position.x, rig.position.z);
            var before = foot;
            var d = new Vector3(wVel.x, 0, wVel.y) * dt;
            if (!chair && !Crossing && !MenuOpen && d.sqrMagnitude > 1e-10f)
            {
                var p = new Vector3(foot.x, 0, foot.y);
                for (int i = 0; i < 2 && d.sqrMagnitude > 1e-10f; i++)
                {
                    var len = d.magnitude;
                    if (Physics.CapsuleCast(p + Vector3.up * .25f, p + Vector3.up * 1.57f, Radius, d / len, out var hit, len + .008f, Solid, QueryTriggerInteraction.Ignore))
                    {
                        Vector3 part = d.normalized * Mathf.Clamp(hit.distance - .008f, 0, len);
                        p += part; d = Vector3.ProjectOnPlane(d - part, Flat(hit.normal));
                    }
                    else { p += d; break; }
                }
                if (Clear(p)) { foot = new Vector2(p.x, p.z); lastFoot = p; }
                else if (Mathf.Abs(p.x) > 3.39f || Mathf.Abs(p.z) > 53.32f) { foot = new Vector2(lastFoot.x, lastFoot.z); }
            }
            float traveled = Vector2.Distance(before, foot);
            float speed = traveled / Mathf.Max(.0001f, dt);
            float stride = .632f + .086f * speed;
            int oldStep = Mathf.FloorToInt(wCycle / Mathf.PI);
            wCycle += traveled * Mathf.PI / stride;
            if (Mathf.FloorToInt(wCycle / Mathf.PI) != oldStep) Footstep(oldStep, speed, foot.x, foot.y, cos, sin);

            wWeight = Damp(wWeight, Mathf.Clamp(speed / 1.67f, 0, 1.39f), 12, dt);
            float t = Time.time;
            float shift2 = Mathf.Sin(wCycle), bob = -Mathf.Cos(wCycle * 2);
            float sway = wWeight * .04f * shift2 + .002f * Mathf.Sin(t * 1.4f);
            float breath = .0039f * Mathf.Sin(t * 1.74f);
            float y = 1.563f - .603f * wCrouch + wWeight * (bob * .026f + Mathf.Sin(wCycle * 4) * .004f) + breath;
            wHeight = Damp(wHeight, y, 39, dt);
            wRoll = Damp(wRoll, Mathf.Clamp((wYaw - wAim) * .087f, -.048f, .048f) - .013f * strafe - .014f * wWeight * shift2, 12, dt);
            float rx = wPitch + wWeight * (bob * .005f + .0037f * Mathf.Sin(wCycle * 4)) + breath * .41f;
            float ry = wYaw + .007f * shift2 * wWeight + .0014f * Mathf.Sin(t * 1.22f);
            float rz = wRoll + .0018f * Mathf.Cos(t * .84f);
            if (time >= 0)
            {
                // 穿越震颤（仅桌面镜头；头显不震动摄像机）
                float kick = .51f * Tremor(time, .68f) + Tremor(time, 2.05f) + 1.26f * Tremor(time, Collapse);
                float diskSize = Shader.GetGlobalVector("_TPEvent").y;
                rx += .032f * kick + .0026f * diskSize * Mathf.Sin(1.9f * time);
                ry += .009f * kick * Mathf.Cos(63 * time);
                rz += .019f * kick + .014f * diskSize * Mathf.Cos(.79f * time);
                wHeight += .058f * kick;
            }
            rig.position = new Vector3(foot.x, 0, foot.y);
            origin.localPosition = Vector3.zero;
            Head.localPosition = new Vector3(cos * sway, wHeight, -sin * sway);
            Head.localRotation = Quaternion.Euler(rx * Mathf.Rad2Deg, ry * Mathf.Rad2Deg, rz * Mathf.Rad2Deg);
        }
#endif

        // 头显 / 通用：按步幅触发脚步（不改变视角）
        void WalkStride(float traveled, Vector3 from, Vector3 to)
        {
            float speed = traveled / Mathf.Max(.0001f, Time.deltaTime);
            float stride = .632f + .086f * speed;
            int oldStep = Mathf.FloorToInt(wCycle / Mathf.PI);
            wCycle += traveled * Mathf.PI / stride;
            if (Mathf.FloorToInt(wCycle / Mathf.PI) == oldStep) return;
            var f = Flat(Head.forward);
            Footstep(oldStep, speed, to.x, to.z, -f.z, -f.x);
        }
    }
}
