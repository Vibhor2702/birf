using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// Code animation for placeholder bodies: limb swing scaled by speed, bob, lean into turns and acceleration,
    /// squash on landing, stretch while rising, punch and spin poses. Replace with an Animator for real models;
    /// only PlayerRig and abilities call into this.
    /// </summary>
    public sealed class ProceduralRig : MonoBehaviour
    {
        public Transform Root;      // yaw follows the motor's facing
        public Transform Body;      // bob, lean, squash
        public Transform ArmL, ArmR, LegL, LegR;
        public float SwingAngle = 50f;
        public float StepRate = 9f;
        public Vector3 ArmRest;     // outward rest angle (z) for chunky characters

        CharacterMotor motor;
        float phase, punchL, punchR, spin, squash, lean, side;
        Vector3 lastFacing = Vector3.forward;
        Vector3 bodyBase;

        public void Bind(CharacterMotor m)
        {
            motor = m;
            motor.Landed += OnLanded;
            bodyBase = Body.localPosition;
        }

        void OnDestroy()
        {
            if (motor != null) motor.Landed -= OnLanded;
        }

        void OnLanded(float speed) => squash = Mathf.Clamp01(speed / 18f) * motor.Set.landSquash + 0.05f;
        public void Punch(bool right) { if (right) punchR = 1f; else punchL = 1f; }
        public void Spin(float turns) => spin = 360f * turns;
        public void Squash(float amount) => squash = Mathf.Max(squash, amount);

        void LateUpdate()
        {
            if (motor == null) return;
            float dt = Time.deltaTime;
            Root.rotation = Quaternion.LookRotation(motor.Facing);

            float speed01 = Mathf.Clamp01(motor.HorizontalSpeed / Mathf.Max(1f, motor.Set.sprintSpeed));
            bool grounded = motor.IsGrounded;
            phase += dt * StepRate * Mathf.Lerp(0.5f, 1.8f, speed01);
            float swing = grounded ? Mathf.Sin(phase) * SwingAngle * Mathf.Clamp01(speed01 * 2.5f) : 0f;
            float airArms = grounded ? 0f : (motor.Velocity.y > 0f ? -150f : -100f);
            float airLegs = grounded ? 0f : 25f;

            punchL = Mathf.MoveTowards(punchL, 0f, dt * 6f);
            punchR = Mathf.MoveTowards(punchR, 0f, dt * 6f);
            if (ArmL) ArmL.localRotation = Quaternion.Euler(ArmRest.x + swing + airArms - punchL * 90f, 0f, -ArmRest.z);
            if (ArmR) ArmR.localRotation = Quaternion.Euler(ArmRest.x - swing + airArms - punchR * 90f, 0f, ArmRest.z);
            if (LegL) LegL.localRotation = Quaternion.Euler(-swing - airLegs, 0f, 0f);
            if (LegR) LegR.localRotation = Quaternion.Euler(swing + airLegs * 0.4f, 0f, 0f);

            // lean: forward with acceleration/speed, sideways into turns
            float turn = Vector3.SignedAngle(lastFacing, motor.Facing, Vector3.up) / Mathf.Max(dt, 0.001f);
            lastFacing = motor.Facing;
            lean = Mathf.Lerp(lean, speed01 * motor.Set.leanAmount, 1f - Mathf.Exp(-8f * dt));
            side = Mathf.Lerp(side, Mathf.Clamp(-turn * 0.02f, -1f, 1f) * motor.Set.leanAmount, 1f - Mathf.Exp(-8f * dt));

            // squash on landing, stretch when rising fast
            squash = Mathf.MoveTowards(squash, 0f, dt * 2.5f);
            float stretch = grounded ? 0f : Mathf.Clamp(motor.Velocity.y / 30f, -0.1f, 0.15f);
            float sy = 1f - squash + stretch;
            float sxz = 1f + (squash - stretch) * 0.5f;
            Body.localScale = new Vector3(sxz, sy, sxz);

            float bob = grounded ? Mathf.Abs(Mathf.Sin(phase)) * 0.07f * Mathf.Clamp01(speed01 * 2f) : 0f;
            Body.localPosition = bodyBase + Vector3.up * bob;

            Quaternion pose = Quaternion.Euler(lean, 0f, side);
            if (spin > 0f)
            {
                float step = Mathf.Min(spin, 1440f * dt);
                spin -= step;
                pose *= Quaternion.Euler(0f, 360f - spin, 0f);
            }
            Body.localRotation = pose;
        }
    }
}
