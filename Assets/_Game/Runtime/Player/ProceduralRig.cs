using System;
using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// Code animation for the placeholder bodies. Every state sets target angles and the limbs ease toward them,
    /// so nothing snaps. The run cycle advances with distance covered, not time, so feet don't skate. The torso
    /// leans with real acceleration. Swings and wall-runs tilt the whole body around its middle (motor.BodyUp).
    /// Replace with an Animator for real models; only PlayerRig and abilities call into this.
    /// </summary>
    public sealed class ProceduralRig : MonoBehaviour
    {
        public Transform Root;      // follows facing and BodyUp
        public Transform Body;      // bob, lean, squash
        public Transform ArmL, ArmR, LegL, LegR;
        public float SwingAngle = 50f;
        public float StepRate = 9f;   // kept for idle motion speed
        public Vector3 ArmRest;       // outward rest angle (z) for chunky characters

        /// <summary>Fires on each footfall with 0..1 speed.</summary>
        public event Action<float> Step;

        struct Pose { public float armLx, armLz, armRx, armRz, legL, legR, pitch, roll, ease; }

        CharacterMotor motor;
        Pose now;
        float phase, punchL, punchR, spin, squash, squashVelocity, time;
        int lastStep;
        Vector3 bodyBase, lastVelocity, accel;
        Quaternion rootRotation = Quaternion.identity;

        public void Bind(CharacterMotor m)
        {
            motor = m;
            motor.Landed += OnLanded;
            motor.Jumped += OnJumped;
            bodyBase = Body.localPosition;
            rootRotation = Quaternion.LookRotation(m.Facing);
        }

        void OnDestroy()
        {
            if (motor == null) return;
            motor.Landed -= OnLanded;
            motor.Jumped -= OnJumped;
        }

        void OnLanded(float speed) => squashVelocity -= Mathf.Clamp01(speed / 18f) * motor.Set.landSquash * 22f + 0.6f;
        void OnJumped() => squashVelocity += 3.2f;
        public void Punch(bool right) { if (right) punchR = 1f; else punchL = 1f; }
        public void Spin(float turns) => spin = 360f * turns;
        /// <summary>Hold a crouch (charging a jump): 0..1.</summary>
        public void Squash(float amount) => squash = Mathf.Lerp(squash, -amount, 0.35f);

        void LateUpdate()
        {
            if (motor == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            time += dt;
            float speed = motor.HorizontalSpeed;
            Quaternion yaw = Quaternion.LookRotation(motor.Facing);

            accel = Vector3.Lerp(accel, Vector3.ClampMagnitude((motor.Velocity - lastVelocity) / dt, 60f), 1f - Mathf.Exp(-9f * dt));
            lastVelocity = motor.Velocity;
            Vector3 local = Quaternion.Inverse(yaw) * accel;

            var p = Target(speed, local, dt);
            float k = 1f - Mathf.Exp(-p.ease * dt);
            now.armLx = Mathf.Lerp(now.armLx, p.armLx, k); now.armLz = Mathf.Lerp(now.armLz, p.armLz, k);
            now.armRx = Mathf.Lerp(now.armRx, p.armRx, k); now.armRz = Mathf.Lerp(now.armRz, p.armRz, k);
            now.legL = Mathf.Lerp(now.legL, p.legL, k); now.legR = Mathf.Lerp(now.legR, p.legR, k);
            now.pitch = Mathf.Lerp(now.pitch, p.pitch, 1f - Mathf.Exp(-9f * dt)); now.roll = Mathf.Lerp(now.roll, p.roll, 1f - Mathf.Exp(-9f * dt));

            // punches: fast out, slow back
            punchL = Mathf.MoveTowards(punchL, 0f, dt * 4.5f);
            punchR = Mathf.MoveTowards(punchR, 0f, dt * 4.5f);
            float hitL = Mathf.Sin(Mathf.Clamp01(punchL) * Mathf.PI * 0.5f), hitR = Mathf.Sin(Mathf.Clamp01(punchR) * Mathf.PI * 0.5f);
            if (ArmL) ArmL.localRotation = Quaternion.Euler(Mathf.Lerp(now.armLx, -92f, hitL), 0f, -now.armLz * (1f - hitL));
            if (ArmR) ArmR.localRotation = Quaternion.Euler(Mathf.Lerp(now.armRx, -92f, hitR), 0f, now.armRz * (1f - hitR));
            if (LegL) LegL.localRotation = Quaternion.Euler(now.legL, 0f, 0f);
            if (LegR) LegR.localRotation = Quaternion.Euler(now.legR, 0f, 0f);

            // squash and stretch is a little spring, so landings bounce back instead of fading out
            float stretch = motor.IsGrounded ? 0f : Mathf.Clamp(motor.Velocity.y / 90f, -0.06f, 0.12f);
            squashVelocity += ((stretch - squash) * 260f - squashVelocity * 20f) * Mathf.Min(dt, 0.033f);
            squash = Mathf.Clamp(squash + squashVelocity * Mathf.Min(dt, 0.033f), -0.4f, 0.3f);
            Body.localScale = new Vector3(1f - squash * 0.5f, 1f + squash, 1f - squash * 0.5f);

            float bounce = motor.IsGrounded ? Mathf.Abs(Mathf.Sin(phase)) * 0.045f * motor.Set.height * Mathf.Clamp01(speed / motor.Set.runSpeed) : 0f;
            Body.localPosition = bodyBase + Vector3.up * bounce;
            Quaternion pose = Quaternion.Euler(now.pitch, (hitR - hitL) * -28f, now.roll);
            if (spin > 0f)
            {
                spin = Mathf.Max(0f, spin - 1300f * dt);
                pose *= Quaternion.Euler(0f, 360f - spin, 0f);
            }
            Body.localRotation = pose;

            // tilt around the middle of the body, not the feet, so the capsule stays inside the character
            Vector3 up = motor.BodyUp.sqrMagnitude > 0.01f ? motor.BodyUp.normalized : Vector3.up;
            Vector3 ahead = Vector3.ProjectOnPlane(motor.Facing, up);
            if (ahead.sqrMagnitude > 0.001f)
                rootRotation = Quaternion.Slerp(rootRotation, Quaternion.LookRotation(ahead, up), 1f - Mathf.Exp(-(motor.IsGrounded ? 20f : 11f) * dt));
            float half = motor.Set.height * 0.5f;
            Root.SetPositionAndRotation(motor.Center - rootRotation * Vector3.up * half, rootRotation);
        }

        Pose Target(float speed, Vector3 local, float dt)
        {
            float lean = motor.Set.leanAmount;
            var p = new Pose { ease = 16f, armLz = ArmRest.z + 5f, armRz = ArmRest.z + 5f };
            p.pitch = Mathf.Clamp(local.z * 0.35f, -lean, lean) + lean * 0.7f * Mathf.Clamp01(speed / motor.Set.sprintSpeed);
            p.roll = Mathf.Clamp(-local.x * 0.45f, -lean * 1.6f, lean * 1.6f);

            switch (motor.State)
            {
                case MotorState.Swinging:
                    // one arm up the web, the other trailing; legs tuck on the way down and kick through on the rise
                    float rise = Mathf.Clamp(motor.Velocity.y / 14f, -1f, 1f);
                    p.armRx = -176f; p.armRz = 4f; p.armLx = 35f - rise * 60f; p.armLz = 28f;
                    p.legL = Mathf.Lerp(38f, -62f, rise * 0.5f + 0.5f); p.legR = p.legL + 24f;
                    p.pitch = -rise * 14f; p.roll *= 0.4f; p.ease = 9f;
                    return p;

                case MotorState.WallClimb:
                    phase += motor.Velocity.magnitude / (motor.Set.height * 0.55f) * Mathf.PI * dt;
                    float reach = Mathf.Sin(phase) * 38f;
                    p.armLx = -140f + reach; p.armRx = -140f - reach; p.armLz = p.armRz = 14f;
                    p.legL = -38f - reach; p.legR = -38f + reach; p.pitch = p.roll = 0f;
                    return p;

                case MotorState.Airborne:
                    bool up = motor.Velocity.y > 0f;
                    float flail = Mathf.Sin(time * 13f) * Mathf.InverseLerp(-12f, -26f, motor.Velocity.y) * 32f;
                    p.armLx = (up ? -70f : -105f) + flail; p.armRx = (up ? 30f : -105f) - flail;
                    p.armLz = p.armRz = up ? 22f : 55f;
                    p.legL = up ? -58f : -18f + flail * 0.5f; p.legR = up ? 28f : 14f - flail * 0.5f;
                    p.pitch = Mathf.Clamp(-motor.Velocity.y * 0.5f, -8f, 14f) + lean * 0.5f * Mathf.Clamp01(speed / motor.Set.sprintSpeed);
                    p.ease = 11f;
                    return p;

                case MotorState.Stunned:
                case MotorState.Dead:
                    p.armLx = p.armRx = 20f; p.armLz = p.armRz = 60f; p.pitch = -28f; p.ease = 14f;
                    return p;
            }

            if (motor.Skidding)
            {
                p.armLx = p.armRx = -60f; p.armLz = p.armRz = 45f; p.legL = -42f; p.legR = 12f; p.pitch = -20f; p.ease = 14f;
                return p;
            }
            if (speed < 0.4f)
            {
                float breathe = Mathf.Sin(time * 2.2f);
                p.armLx = p.armRx = breathe * 3f; p.armLz += 2f + breathe * 2f; p.armRz += 2f + breathe * 2f;
                p.pitch = breathe * 1.2f; p.ease = 9f;
                return p;
            }

            // run cycle: longer strides at higher speed, advanced by distance so feet match the ground
            float stepLength = motor.Set.height * (0.5f + 0.085f * speed);
            phase += speed / stepLength * Mathf.PI * dt;
            int step = Mathf.FloorToInt(phase / Mathf.PI);
            if (step != lastStep) { lastStep = step; Step?.Invoke(Mathf.Clamp01(speed / motor.Set.sprintSpeed)); }
            float effort = Mathf.Clamp01(speed / motor.Set.runSpeed);
            float s = Mathf.Sin(phase);
            float amplitude = SwingAngle * Mathf.Lerp(0.45f, 1.15f, effort);
            p.legL = -s * amplitude; p.legR = s * amplitude;
            p.armLx = s * amplitude * 0.9f; p.armRx = -s * amplitude * 0.9f;
            p.ease = 30f;
            return p;
        }
    }
}
