using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// KUNG FU MAO — speed + combos.
    ///  Space in air : double jump (with a flip).
    ///  LMB : 3-hit karate combo (jab, jab, spinning kick that hits all around).
    ///  RMB : flying kick dash (damages everything it passes through).
    ///  Q : ZOOMIES — 4s of extreme speed; you crash through props.
    /// </summary>
    public class KungFuCatAbility : CharacterAbility
    {
        public float ZoomiesDuration = 4f;
        public float ZoomiesCooldown = 10f;

        int combo;
        float comboTimer, attackCd, kickCd, kickTime, kickHitTick, zoomies, zoomiesCd;
        bool usedDouble, flyingKick;
        TrailRenderer trail;

        public override string ControlsHint =>
            "Space in air: DOUBLE JUMP\nLMB: karate combo (x3)   RMB: flying kick\nQ: ZOOMIES (super speed)";
        public override float Meter => 1f - Mathf.Clamp01(zoomiesCd / ZoomiesCooldown);

        public override void Init(PlayerController p)
        {
            base.Init(p);
            trail = P.Visual.gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.3f;
            trail.startWidth = 0.6f;
            trail.endWidth = 0f;
            trail.sharedMaterial = Palette.Unlit(Palette.GiftGold);
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.emitting = false;
            P.CrashSpeed = 999f;
        }

        public override void HandleInput()
        {
            if (P.Grounded) usedDouble = false;

            if (GameInput.JumpDown && !P.Grounded && !usedDouble && Time.time - P.LastGroundedTime > 0.12f)
            {
                usedDouble = true;
                P.Velocity.y = 0f;
                P.Jump(P.Def.JumpHeight * 0.9f);
                P.Anim.Spin(1f);
                FX.Pop(P.transform.position, Color.white, 0.8f);
            }

            if (GameInput.PrimaryDown && attackCd <= 0f)
            {
                FaceAim();
                combo = comboTimer > 0f ? (combo + 1) % 3 : 0;
                comboTimer = 0.7f;
                attackCd = 0.18f;
                if (combo < 2)
                {
                    P.Anim.Punch(combo == 0);
                    MeleeHit(0.9f, 0.9f, 14f, 6f);
                    P.Launch(P.Forward * 3f);
                }
                else
                {
                    P.Anim.Spin(1f);
                    int hits = Combat.AreaHit(P.Center, 2f, 30f, 12f, Team.Player, gameObject, 0.5f);
                    FX.Ring(P.transform.position + Vector3.up * 0.3f, Palette.GiftGold, 2f, 0.25f);
                    if (hits > 0 && Cam) Cam.Shake(0.25f);
                }
            }

            if (GameInput.SecondaryDown && kickCd <= 0f)
            {
                FaceAim();
                kickCd = 1.2f;
                flyingKick = true;
                kickTime = 0.35f;
                kickHitTick = 0f;
                P.ExternalControl = true;
                P.Velocity = P.Forward * 26f + Vector3.up * 3f;
            }

            if (GameInput.AbilityDown && zoomiesCd <= 0f)
            {
                zoomies = ZoomiesDuration;
                zoomiesCd = ZoomiesCooldown;
                if (Hud) Hud.Toast("ZOOMIES!!!");
            }
        }

        public override void PhysicsStep(float dt)
        {
            comboTimer -= dt;
            attackCd -= dt;
            kickCd -= dt;
            zoomies -= dt;
            zoomiesCd -= dt;

            bool zoom = zoomies > 0f;
            P.SpeedMultiplier = zoom ? 1.7f : 1f;
            P.CrashSpeed = zoom ? 12f : 999f;

            if (flyingKick)
            {
                kickTime -= dt;
                P.Velocity.y -= P.Def.Gravity * 0.3f * dt;
                kickHitTick -= dt;
                if (kickHitTick <= 0f)
                {
                    kickHitTick = 0.1f;
                    Combat.AreaHit(P.Center + P.Forward * 0.6f, 1.1f, 25f, 14f, Team.Player, gameObject, 0.4f);
                }
                if (kickTime <= 0f)
                {
                    flyingKick = false;
                    P.ExternalControl = false;
                    P.Velocity *= 0.4f;
                }
            }

            if (trail) trail.emitting = zoom || flyingKick;
        }

        public override void OnAreaChanged()
        {
            flyingKick = false;
            P.ExternalControl = false;
            zoomies = 0f;
            if (trail) trail.Clear();
        }
    }
}
