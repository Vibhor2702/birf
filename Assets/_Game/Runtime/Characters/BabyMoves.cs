using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// Baby Smash.
    ///  Space    : tap = small hop; hold to charge a SUPER JUMP (up to ~22 m), crouching while it charges.
    ///             The jump is solved from height, like the reference game's charged jump.
    ///  Ctrl/LT  : in the air, GROUND POUND: slam straight down; the landing hits everything around, harder the
    ///             higher you fell, and smashes heavy-only breakables. Any landing above 16 m/s does a small one.
    ///  LMB      : heavy three-hit combo ending in a double-fist slam (PlayerCombat).
    ///  Heavy and slow to turn (AbilitySet). Sprinting into breakables smashes them.
    /// </summary>
    public sealed class BabyMoves : PlayerAbility
    {
        public float minJump = 1.3f;
        public float maxJump = 22f;
        public float chargeTime = 0.9f;
        public float tapThreshold = 0.15f;
        public float poundSpeed = 38f;

        float charge;
        bool charging, pounding, ploughing;
        Vector3 keepSpeed;

        public override int Priority => 20;
        public override string Hint => "hold Space: SUPER JUMP   Ctrl in the air: GROUND POUND   LMB: SMASH combo   hold Shift: build up a CHARGE";
        public override float Meter => charging ? charge : -1f;
        public float Charge => charge;

        protected override void OnBind() => Motor.Landed += OnLanded;

        void OnDestroy()
        {
            if (Motor != null) Motor.Landed -= OnLanded;
        }

        public override void Tick(float dt)
        {
            bool canJump = Motor.IsGrounded || Motor.CanCoyoteJump;
            if (Input.JumpPressed && canJump) { charging = true; charge = 0f; Motor.ConsumeJumpBuffer(); }
            if (charging)
            {
                charge = Mathf.Min(1f, charge + dt / chargeTime);
                Motor.SpeedScale = 0.2f;
                Body()?.Squash(0.3f * charge);
                if (!Input.JumpHeld) Launch();
            }

            if (!Motor.IsGrounded && !pounding && !charging && Input.CrouchHeld && Motor.Owner == null && Motor.TryTake(this, MotorState.Airborne))
            {
                pounding = true;
                Motor.Velocity = Vector3.down * poundSpeed;
                Body()?.Spin(1f);
            }
        }

        public override void AfterMove(float dt)
        {
            if (ploughing) { Motor.Velocity.x = keepSpeed.x; Motor.Velocity.z = keepSpeed.z; }
            ploughing = false;
        }

        ProceduralRig Body() => GetComponentInChildren<ProceduralRig>();

        void Launch()
        {
            charging = false;
            Motor.SpeedScale = 1f;
            float k = charge < tapThreshold ? 0f : charge;
            float height = Mathf.Lerp(minJump + Motor.SprintCharge * 2.5f, maxJump, k * k);   // a running start always helps
            // released by letting go of the button, so it must not be cut short like a normal jump
            Motor.Jump(height, fullHeight: true);
            if (k > 0f)
            {
                Motor.AddImpulse(Motor.MoveInput * k * 14f);
                Effects.Ring(transform.position + Vector3.up * 0.1f, 1.5f + 2.5f * k, new Color(0.4f, 0.9f, 0.3f));
                App.Camera.Shake(0.1f + 0.3f * k);
                App.Audio.PlayAt(Sfx.Smash, transform.position, 0.3f + 0.5f * k);
            }
            charge = 0f;
        }

        public override void Simulate(float dt)
        {
            if (!pounding) { Motor.Release(this); return; }
            Motor.Velocity = Vector3.down * poundSpeed;
            if (!Motor.IsTouchingGround()) return;
            // Releasing here marks the motor grounded, so its Landed event will not fire: do the impact ourselves.
            pounding = false;
            Motor.Velocity = Vector3.zero;
            Motor.Release(this);
            Impact(poundSpeed, fromPound: true);
        }

        void OnLanded(float speed)
        {
            if (pounding || speed < 16f) return;   // big falls without a pound still make a smaller shockwave
            Impact(speed, fromPound: false);
        }

        void Impact(float speed, bool fromPound)
        {
            float power = Mathf.Clamp01(speed / 40f);
            float radius = Mathf.Lerp(2.5f, 6f, power) * (fromPound ? 1f : 0.6f);
            var hit = new DamageInfo { team = Team.Player, source = gameObject, heavy = true };
            var cols = Physics.OverlapSphere(transform.position + Vector3.up * 0.5f, radius, ~0, QueryTriggerInteraction.Ignore);
            foreach (var c in cols)
            {
                if (c.transform.IsChildOf(transform)) continue;
                var hp = c.GetComponentInParent<Health>();
                Vector3 away = c.bounds.center - transform.position;
                away.y = 0f;
                if (hp != null)
                {
                    hit.amount = Mathf.Lerp(20f, 55f, power) * (fromPound ? 1f : 0.6f);
                    hit.knockback = away.normalized * Mathf.Lerp(8f, 16f, power) + Vector3.up * 8f;
                    hit.point = c.bounds.center;
                    hp.Apply(hit);
                }
                else if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic)
                    c.attachedRigidbody.AddForce(away.normalized * 8f + Vector3.up * 6f, ForceMode.VelocityChange);
            }
            Effects.Ring(transform.position + Vector3.up * 0.1f, radius, new Color(0.4f, 0.9f, 0.3f));
            App.Camera.Shake(0.3f + 0.4f * power);
            App.Camera.HitStop(0.06f + 0.05f * power);
            App.Audio.PlayAt(Sfx.Smash, transform.position);
            GroundPoundSwitch.Notify(transform.position, radius);
        }

        public override void OnBump(ControllerColliderHit hit)
        {
            // sprinting into breakables smashes them
            float speed = new Vector3(Motor.Velocity.x, 0f, Motor.Velocity.z).magnitude;
            if (speed < Motor.Set.runSpeed * 0.9f) return;
            var hp = hit.collider.GetComponentInParent<Health>();
            if (hp == null || hp.team == Team.Player) return;
            hp.Apply(new DamageInfo
            {
                amount = Mathf.Lerp(25f, 80f, Motor.SprintCharge), heavy = true, team = Team.Player, source = gameObject, point = hit.point,
                knockback = hit.moveDirection * Mathf.Lerp(8f, 20f, Motor.SprintCharge) + Vector3.up * Mathf.Lerp(3f, 9f, Motor.SprintCharge),
            });
            App.Camera.Shake(0.15f + 0.25f * Motor.SprintCharge);
            keepSpeed = Motor.Velocity;   // plough through: the smashed thing must not stop the charge
            ploughing = hp.IsDead;
        }

        public override void ResetAbility()
        {
            base.ResetAbility();
            charging = pounding = false;
            charge = 0f;
            Motor.SpeedScale = 1f;
        }
    }

    /// <summary>Raises or toggles something when Baby Smash ground-pounds near it (Level 1 puzzles).</summary>
    public sealed class GroundPoundSwitch : MonoBehaviour
    {
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // list cleared by hand: no domain reload
        static class Registry { public static readonly System.Collections.Generic.List<GroundPoundSwitch> All = new System.Collections.Generic.List<GroundPoundSwitch>(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Registry.All.Clear();

        public UnityEngine.Events.UnityEvent onPound = new UnityEngine.Events.UnityEvent();
        public bool Pressed { get; private set; }

        void OnEnable() => Registry.All.Add(this);
        void OnDisable() => Registry.All.Remove(this);

        public static void Notify(Vector3 at, float radius)
        {
            for (int i = Registry.All.Count - 1; i >= 0; i--)
            {
                var s = Registry.All[i];
                if (s.Pressed || Vector3.Distance(at, s.transform.position) > radius) continue;
                s.Pressed = true;
                s.transform.localScale = Vector3.Scale(s.transform.localScale, new Vector3(1f, 0.3f, 1f));
                s.onPound.Invoke();
            }
        }
    }
}
