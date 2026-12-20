using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// Base class for each character's unique gameplay (one subclass per character).
    /// Hooks are called by PlayerController every frame in this order:
    ///   HandleInput()  -> read keys, start attacks / modes
    ///   PhysicsStep()  -> modify P.Velocity (or fully drive it if P.ExternalControl)
    ///   AfterMove()    -> post-move checks (landing, wall contact, visuals)
    /// Shared default controls: LMB = primary attack, RMB = secondary, Q = special, F = vehicle (Cyber only).
    /// </summary>
    public abstract class CharacterAbility : MonoBehaviour
    {
        protected PlayerController P;
        protected ThirdPersonCamera Cam => GameManager.I ? GameManager.I.Cam : null;
        protected HUD Hud => GameManager.I ? GameManager.I.Hud : null;

        /// <summary>Shown in the HUD bottom-right.</summary>
        public abstract string ControlsHint { get; }

        /// <summary>If false, PlayerController won't do the normal jump (ability handles Space itself).</summary>
        public virtual bool AllowDefaultJump => true;

        /// <summary>Should the crosshair be shown?</summary>
        public virtual bool UsesCrosshair => false;

        /// <summary>0..1 for the HUD ability meter (cooldown / charge). Return -1 to hide.</summary>
        public virtual float Meter => -1f;

        public virtual void Init(PlayerController p) { P = p; }
        public virtual void HandleInput() { }
        public virtual void PhysicsStep(float dt) { }
        public virtual void AfterMove() { }

        /// <summary>Called when entering/leaving a level: cancel swings, exit cars, reset cooldowns.</summary>
        public virtual void OnAreaChanged() { }

        // ---- helpers shared by all characters ----

        /// <summary>Melee hit in front of the player.</summary>
        protected int MeleeHit(float reach, float radius, float damage, float knock, float upward = 0.3f)
        {
            Vector3 c = P.Center + P.Forward * reach;
            int hits = Combat.AreaHit(c, radius, damage, knock, Team.Player, gameObject, upward);
            FX.Pop(c, hits > 0 ? Color.yellow : Color.white, radius * (hits > 0 ? 1.4f : 0.8f));
            if (hits > 0 && Cam) Cam.Shake(0.15f + 0.05f * hits);
            return hits;
        }

        /// <summary>Turn body to face where the camera looks (for attacks).</summary>
        protected void FaceAim()
        {
            if (!Cam || !P.Visual) return;
            P.Visual.rotation = Quaternion.Euler(0, Cam.Yaw, 0);
        }
    }
}
