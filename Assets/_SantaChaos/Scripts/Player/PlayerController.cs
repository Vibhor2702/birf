using System;
using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// Shared third-person movement for all 4 characters (walk, sprint, jump, gravity, pushing stuff).
    /// Character-specific moves live in a CharacterAbility component, which can take over movement
    /// by setting ExternalControl = true and writing Velocity itself (web swing, wall climb, car...).
    ///
    /// Per-frame order:  Ability.HandleInput -> DefaultMovement -> Ability.PhysicsStep -> CC.Move -> Ability.AfterMove
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public CharacterDefinition Def { get; private set; }
        public CharacterController CC { get; private set; }
        public Health Health { get; private set; }
        public CharacterAbility Ability { get; private set; }
        public ProceduralAnimator Anim { get; private set; }
        public Transform Visual { get; private set; }

        [Header("Runtime state (read/write from abilities)")]
        public Vector3 Velocity;
        public bool ExternalControl;
        public bool InputLocked;
        public float SpeedMultiplier = 1f;
        public float GravityScale = 1f;
        public bool FaceCamera;          // aim mode: body faces camera direction
        public float CrashSpeed = 9f;     // horizontal speed needed to smash Destructibles by running into them

        public bool Grounded { get; private set; }
        public float LastGroundedTime { get; private set; }
        public Vector3 MoveInputWorld { get; private set; }
        public bool CanAct { get; private set; }
        public event Action<float> OnLanded;   // fall speed at impact

        public float HorizontalSpeed => new Vector3(Velocity.x, 0, Velocity.z).magnitude;
        public Vector3 Center => transform.position + Vector3.up * Def.Height * 0.5f;
        public Vector3 Forward => Visual ? Visual.forward : transform.forward;

        public void Init(CharacterDefinition def, Transform visual, ProceduralAnimator anim, CharacterAbility ability)
        {
            Def = def;
            Visual = visual;
            Anim = anim;
            Ability = ability;

            CC = GetComponent<CharacterController>();
            CC.height = def.Height;
            CC.radius = def.Radius;
            CC.center = Vector3.up * def.Height * 0.5f;
            CC.stepOffset = Mathf.Min(0.45f, def.Height * 0.3f);
            CC.slopeLimit = 50f;
            CC.skinWidth = 0.05f;

            Health = GetComponent<Health>();
            if (!Health) Health = gameObject.AddComponent<Health>();
            Health.Team = Team.Player;
            Health.SetMax(def.MaxHealth);
            Health.InvulnAfterHit = 0.6f;
            Health.OnDamaged += (amount, knock) =>
            {
                Launch(knock);
                if (GameManager.I && GameManager.I.Cam) GameManager.I.Cam.Shake(0.3f);
            };

            ability.Init(this);
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm != null && gm.Paused) return;
            float dt = Time.deltaTime;
            if (dt <= 0f || Def == null) return;

            CanAct = !InputLocked && (gm == null || gm.State == GameState.City || gm.State == GameState.InLevel);
            Vector2 mv = CanAct ? GameInput.Move : Vector2.zero;
            float yaw = (gm != null && gm.Cam != null) ? gm.Cam.Yaw : transform.eulerAngles.y;
            MoveInputWorld = Quaternion.Euler(0, yaw, 0) * new Vector3(mv.x, 0, mv.y);

            if (CanAct) Ability.HandleInput();
            if (!ExternalControl) DefaultMovement(dt);
            Ability.PhysicsStep(dt);

            if (CC.enabled)
            {
                bool wasGrounded = Grounded;
                float vy = Velocity.y;
                var flags = CC.Move(Velocity * dt);
                Grounded = (flags & CollisionFlags.Below) != 0 || CC.isGrounded;
                if ((flags & CollisionFlags.Above) != 0 && Velocity.y > 0) Velocity.y = 0;
                if (Grounded)
                {
                    LastGroundedTime = Time.time;
                    if (!wasGrounded) OnLanded?.Invoke(-vy);
                    if (Velocity.y < 0) Velocity.y = -2f;
                }
                RidePlatforms();
            }

            Ability.AfterMove();
            AnimateVisual(dt);

            if (transform.position.y < -40f)
            {
                if (gm != null && gm.CurrentLevel != null) gm.CurrentLevel.OnPlayerFell();
                else if (gm != null && gm.City != null) Teleport(gm.City.PlayerSpawn, Quaternion.identity);
            }
        }

        void DefaultMovement(float dt)
        {
            float target = (GameInput.Sprint ? Def.SprintSpeed : Def.WalkSpeed) * SpeedMultiplier;
            Vector3 hv = new Vector3(Velocity.x, 0, Velocity.z);
            Vector3 desired = MoveInputWorld * target;
            float accel = Grounded ? 70f : 70f * Def.AirControl;

            if (!Grounded)
            {
                // keep momentum in the air (swing/launch carry-over) but allow steering
                float speed = hv.magnitude;
                if (MoveInputWorld.sqrMagnitude < 0.01f) desired = hv;
                else if (speed > target) desired = MoveInputWorld.normalized * speed;
            }

            hv = Vector3.MoveTowards(hv, desired, accel * dt);
            Velocity.x = hv.x;
            Velocity.z = hv.z;
            Velocity.y -= Def.Gravity * GravityScale * dt;
            Velocity.y = Mathf.Max(Velocity.y, -60f);

            bool coyote = Grounded || Time.time - LastGroundedTime < 0.12f;
            if (CanAct && Ability.AllowDefaultJump && GameInput.JumpDown && coyote) Jump(Def.JumpHeight);
        }

        public void Jump(float height)
        {
            Velocity.y = Mathf.Sqrt(2f * Def.Gravity * GravityScale * height);
            Grounded = false;
            LastGroundedTime = -10f;
        }

        public void Launch(Vector3 v)
        {
            Velocity += v;
            if (v.y > 0.1f) { Grounded = false; LastGroundedTime = -10f; }
        }

        public void Teleport(Vector3 pos, Quaternion facing)
        {
            CC.enabled = false;
            transform.position = pos;
            if (Visual) Visual.rotation = facing;
            Velocity = Vector3.zero;
            CC.enabled = true;
        }

        public void SetVisible(bool visible)
        {
            if (Visual) Visual.gameObject.SetActive(visible);
        }

        void RidePlatforms()
        {
            if (!Grounded) return;
            if (Physics.Raycast(transform.position + Vector3.up * 0.2f, Vector3.down, out var hit, 0.5f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                var mp = hit.collider.GetComponentInParent<MovingPlatform>();
                if (mp) CC.Move(mp.FrameDelta);
                var cp = hit.collider.GetComponentInParent<CollapsingPlatform>();
                if (cp) cp.Trigger();
            }
        }

        void AnimateVisual(float dt)
        {
            if (!Visual) return;
            Vector3 face = Vector3.zero;
            var gm = GameManager.I;
            if (FaceCamera && gm && gm.Cam) face = Quaternion.Euler(0, gm.Cam.Yaw, 0) * Vector3.forward;
            else
            {
                Vector3 hv = new Vector3(Velocity.x, 0, Velocity.z);
                if (hv.sqrMagnitude > 0.5f) face = hv;
            }
            if (face.sqrMagnitude > 0.001f)
                Visual.rotation = Quaternion.Slerp(Visual.rotation, Quaternion.LookRotation(face), 1f - Mathf.Exp(-14f * dt));

            if (Anim) Anim.Tick(HorizontalSpeed / Mathf.Max(1f, Def.SprintSpeed), Grounded, dt);
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.moveDirection.y < -0.7f) return; // standing on it
            float speed = HorizontalSpeed;

            var d = hit.collider.GetComponentInParent<Destructible>();
            if (d && speed >= CrashSpeed)
            {
                d.Knock(hit.moveDirection * speed * 0.8f + Vector3.up * 2f);
                if (GameManager.I && GameManager.I.Cam) GameManager.I.Cam.Shake(0.15f);
                return;
            }

            var rb = hit.rigidbody;
            if (rb && !rb.isKinematic)
                rb.AddForceAtPosition(hit.moveDirection * Mathf.Max(2f, speed) * 0.5f, hit.point, ForceMode.Impulse);
        }
    }
}
