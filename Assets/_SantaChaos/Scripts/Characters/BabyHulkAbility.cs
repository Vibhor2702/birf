using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// BABY SMASH — vertical + close-range power.
    ///  Hold Space : charge SUPER JUMP (release to launch; up to ~24m). Landing from high = shockwave.
    ///  LMB : SMASH punch (huge knockback, breaks props).   RMB : thunder clap (cone shockwave).
    ///  Q : tantrum spin (hits everything around).   Sprinting into props wrecks them.
    /// </summary>
    public class BabyHulkAbility : CharacterAbility
    {
        public float MaxJumpHeight = 24f;
        public float ChargeTime = 1f;
        public float TantrumCooldown = 6f;

        bool charging, punchRight;
        float charge, punchCd, clapCd, tantrumCd;

        public override bool AllowDefaultJump => false;
        public override string ControlsHint =>
            "Hold Space: SUPER JUMP (land = shockwave)\nLMB: SMASH   RMB: thunder clap\nQ: tantrum spin   Sprint into stuff to wreck it";
        public override float Meter => charging ? charge : 1f - Mathf.Clamp01(tantrumCd / TantrumCooldown);

        public override void Init(PlayerController p)
        {
            base.Init(p);
            P.CrashSpeed = 7f;
            P.OnLanded += OnLanded;
        }

        public override void HandleInput()
        {
            if (GameInput.JumpDown && P.Grounded) { charging = true; charge = 0f; }

            if (charging && (GameInput.JumpUp || !GameInput.JumpHeld))
            {
                charging = false;
                P.SpeedMultiplier = 1f;
                float h = Mathf.Lerp(P.Def.JumpHeight, MaxJumpHeight, charge * charge);
                P.Jump(h);
                P.Launch(P.MoveInputWorld * charge * 10f);
                if (charge > 0.3f)
                {
                    FX.Ring(P.transform.position + Vector3.up * 0.1f, Palette.HulkGreen, 2.5f);
                    if (Cam) Cam.Shake(0.2f * charge);
                }
                charge = 0f;
            }

            if (GameInput.PrimaryDown && punchCd <= 0f)
            {
                punchCd = 0.45f;
                FaceAim();
                punchRight = !punchRight;
                P.Anim.Punch(punchRight);
                MeleeHit(1.2f, 1.3f, 40f, 18f, 0.4f);
            }

            if (GameInput.SecondaryDown && clapCd <= 0f)
            {
                clapCd = 2f;
                FaceAim();
                P.Anim.Punch(true); P.Anim.Punch(false);
                Vector3 c = P.Center + P.Forward * 2.5f;
                Combat.AreaHit(c, 2.6f, 20f, 24f, Team.Player, gameObject, 0.2f);
                FX.Ring(c, Color.white, 3f, 0.3f);
                if (Cam) Cam.Shake(0.3f);
            }

            if (GameInput.AbilityDown && tantrumCd <= 0f)
            {
                tantrumCd = TantrumCooldown;
                P.Anim.Spin(3f);
                Combat.AreaHit(P.Center, 4f, 35f, 18f, Team.Player, gameObject, 0.6f);
                FX.Ring(P.transform.position + Vector3.up * 0.2f, Palette.HulkGreen, 4f);
                if (Cam) Cam.Shake(0.5f);
            }
        }

        public override void PhysicsStep(float dt)
        {
            punchCd -= dt;
            clapCd -= dt;
            tantrumCd -= dt;

            if (charging)
            {
                charge = Mathf.Min(1f, charge + dt / ChargeTime);
                P.SpeedMultiplier = 0.25f;
                if (P.Visual) P.Visual.localScale = new Vector3(1f + 0.2f * charge, 1f - 0.25f * charge, 1f + 0.2f * charge);
            }
            else if (P.Visual) P.Visual.localScale = Vector3.Lerp(P.Visual.localScale, Vector3.one, 1f - Mathf.Exp(-15f * dt));
        }

        void OnLanded(float fallSpeed)
        {
            if (fallSpeed < 14f) return;
            float r = Mathf.Clamp(fallSpeed * 0.18f, 2.5f, 7f);
            Combat.AreaHit(P.transform.position + Vector3.up * 0.5f, r, fallSpeed * 1.5f, 14f, Team.Player, gameObject, 0.8f);
            FX.Ring(P.transform.position + Vector3.up * 0.1f, Palette.HulkGreen, r);
            if (Cam) Cam.Shake(Mathf.Min(1f, fallSpeed / 30f));
        }

        public override void OnAreaChanged()
        {
            charging = false;
            charge = 0f;
            P.SpeedMultiplier = 1f;
        }
    }
}
