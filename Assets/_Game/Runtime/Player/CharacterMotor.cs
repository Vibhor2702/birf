using System;
using UnityEngine;

namespace SantaLost
{
    public enum MotorState { Grounded, Airborne, WallClimb, WallRun, Swinging, Driving, Stunned, Dead }

    /// <summary>
    /// The one movement controller every character uses: a kinematic capsule (Unity's CharacterController does
    /// the sweeps) plus a small state machine. Characters differ only by their AbilitySet numbers and by
    /// PlayerAbility components, which can take over the motor for special states (wall run, swing, drive...).
    ///
    /// Frame order: input -> abilities.Tick -> simulate (default or the owning ability) -> sweep -> abilities.AfterMove.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class CharacterMotor : MonoBehaviour
    {
        public AbilitySet Set { get; private set; }
        public CharacterController Capsule { get; private set; }
        public MotorState State { get; private set; } = MotorState.Airborne;

        /// <summary>World velocity in m/s. Abilities that own the motor write this directly.</summary>
        public Vector3 Velocity;

        // ---- input, written by PlayerRig each frame
        public Vector3 MoveInput { get; set; }      // world space, length 0..1
        public bool SprintInput { get; set; }
        public bool JumpHeldInput { get; set; }
        public bool InputEnabled { get; set; } = true;

        // ---- read-only facts for abilities, camera and animation
        public bool IsGrounded => State == MotorState.Grounded;
        public Vector3 GroundNormal { get; private set; } = Vector3.up;
        public float LastGroundedTime { get; private set; } = -10f;
        public Vector3 Facing { get; private set; } = Vector3.forward;
        public float HorizontalSpeed => new Vector3(Velocity.x, 0f, Velocity.z).magnitude;
        public Vector3 Center => transform.position + Vector3.up * (Set != null ? Set.height * 0.5f : 0.9f);
        public PlayerAbility Owner { get; private set; }
        public int AirJumpsLeft { get; set; }
        public float GravityScale { get; set; } = 1f;
        public float SpeedScale { get; set; } = 1f;

        public event Action<float> Landed;     // downward speed at impact
        public event Action Jumped;

        float jumpBufferedUntil = -10f;
        float stunnedUntil;
        bool jumpedThisAir;
        PlayerAbility[] abilities = Array.Empty<PlayerAbility>();

        public void Init(AbilitySet set)
        {
            Set = set;
            Capsule = GetComponent<CharacterController>();
            Capsule.height = set.height;
            Capsule.radius = set.radius;
            Capsule.center = Vector3.up * set.height * 0.5f;
            Capsule.stepOffset = Mathf.Min(0.45f, set.height * 0.3f);
            Capsule.slopeLimit = 50f;
            Capsule.skinWidth = 0.04f;
            Capsule.minMoveDistance = 0f;
            abilities = GetComponents<PlayerAbility>();
            foreach (var a in abilities) a.Bind(this);
            Facing = transform.forward;
        }

        /// <summary>Queue a jump press; it fires within the jump buffer window if allowed.</summary>
        public void PressJump() => jumpBufferedUntil = Time.time + Set.jumpBuffer;
        public void ConsumeJumpBuffer() => jumpBufferedUntil = -10f;
        public bool JumpBuffered => Time.time <= jumpBufferedUntil;
        public bool CanCoyoteJump => !jumpedThisAir && Time.time - LastGroundedTime <= Set.coyoteTime;

        /// <summary>An ability asks to drive the motor. Lower priority owners are replaced.</summary>
        public bool TryTake(PlayerAbility ability, MotorState state)
        {
            if (State == MotorState.Dead) return false;
            if (Owner != null && Owner != ability)
            {
                if (Owner.Priority > ability.Priority) return false;
                var old = Owner;
                Owner = null;
                old.OnReleased();
            }
            Owner = ability;
            State = state;
            return true;
        }

        public void Release(PlayerAbility ability)
        {
            if (Owner != ability) return;
            Owner = null;
            State = IsTouchingGround() ? MotorState.Grounded : MotorState.Airborne;
            ability.OnReleased();
        }

        public void ReleaseAll()
        {
            if (Owner != null) Release(Owner);
        }

        public void Stun(float seconds)
        {
            if (State == MotorState.Dead) return;
            ReleaseAll();
            State = MotorState.Stunned;
            stunnedUntil = Time.time + seconds;
        }

        public void Kill()
        {
            ReleaseAll();
            State = MotorState.Dead;
        }

        public void Revive()
        {
            State = MotorState.Airborne;
            Velocity = Vector3.zero;
        }

        public void AddImpulse(Vector3 velocityChange)
        {
            Velocity += velocityChange;
            if (velocityChange.y > 0.5f) LeaveGround();
        }

        /// <summary>
        /// Launch straight up to reach this extra height (uses the motor's own gravity). Normal jumps get shorter
        /// if the button is released early; fullHeight jumps (charged jumps, wall-jumps) always reach the height.
        /// </summary>
        public void Jump(float height, bool fullHeight = false)
        {
            Velocity.y = Set.JumpVelocity(height) * Mathf.Sqrt(GravityScale);
            LeaveGround();
            jumpedThisAir = true;
            fullHeightJump = fullHeight;
            Jumped?.Invoke();
        }

        bool fullHeightJump;

        public void LeaveGround()
        {
            if (State == MotorState.Grounded) State = MotorState.Airborne;
            LastGroundedTime = -10f;
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            ReleaseAll();
            Capsule.enabled = false;
            transform.position = position;
            SetFacing(rotation * Vector3.forward, instant: true);
            Capsule.enabled = true;
            Velocity = Vector3.zero;
            State = MotorState.Airborne;
        }

        public void SetFacing(Vector3 direction, bool instant = false)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            direction.Normalize();
            Facing = instant ? direction
                : Vector3.RotateTowards(Facing, direction, Set.turnSpeed * Mathf.Deg2Rad * Time.deltaTime, 0f);
        }

        void Update()
        {
            if (Set == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (State == MotorState.Stunned && Time.time >= stunnedUntil) State = MotorState.Airborne;
            bool control = InputEnabled && State != MotorState.Stunned && State != MotorState.Dead;
            if (!control) MoveInput = Vector3.zero;

            for (int i = 0; i < abilities.Length; i++)
                if (abilities[i].enabled && control) abilities[i].Tick(dt);

            if (Owner != null) Owner.Simulate(dt);
            else SimulateDefault(dt, control);

            Sweep(dt);

            for (int i = 0; i < abilities.Length; i++)
                if (abilities[i].enabled) abilities[i].AfterMove(dt);
        }

        /// <summary>
        /// Ground feel: quick off the mark, tapering toward top speed; turning bends the path instead of
        /// braking; a hard reversal at speed skids first. (Ideas from the movement research in GameDocs.)
        /// </summary>
        Vector3 GroundMove(Vector3 flat, float speed, Vector3 input, float push, float top, float dt)
        {
            if (push < 0.05f)
            {
                Skidding = false;
                return Vector3.MoveTowards(flat, Vector3.zero, Set.deceleration * dt);
            }
            Vector3 want = input / push;
            float angle = speed > 0.5f ? Vector3.Angle(flat, want) : 0f;
            if (Skidding && (speed < 2f || angle < 60f)) Skidding = false;
            else if (!Skidding && angle > 125f && speed > Set.runSpeed * 0.75f) Skidding = true;
            if (Skidding) return Vector3.MoveTowards(flat, Vector3.zero, Set.deceleration * 1.3f * dt);

            if (speed > 0.5f && angle < 125f)
            {
                float agility = Mathf.Lerp(1f, 0.5f, Mathf.Clamp01(speed / Mathf.Max(1f, Set.sprintSpeed)));
                flat = Vector3.RotateTowards(flat, want * speed, Set.turnSpeed * agility * Mathf.Deg2Rad * dt, 0f);
            }
            else flat = Vector3.MoveTowards(flat, want * speed, Set.acceleration * 1.5f * dt);

            float along = flat.magnitude;
            float rate = along < top ? Set.acceleration * Mathf.Lerp(1.5f, 0.4f, Mathf.Clamp01(along / Mathf.Max(0.1f, top))) : Set.deceleration * 0.5f;
            float next = Mathf.MoveTowards(along, top, rate * dt);
            return along > 0.01f ? flat * (next / along) : want * next;
        }

        /// <summary>0..1: how far the sprint has built up. Baby Smash turns this into damage.</summary>
        public float SprintCharge { get; private set; }
        /// <summary>True while braking hard out of a reversal (dust, lean back).</summary>
        public bool Skidding { get; private set; }
        /// <summary>Which way the body's head points; swings and wall-runs tilt it. Purely visual.</summary>
        public Vector3 BodyUp { get; set; } = Vector3.up;

        void SimulateDefault(float dt, bool control)
        {
            Vector3 input = Vector3.ClampMagnitude(MoveInput, 1f);
            float push = input.magnitude;
            Vector3 flat = new Vector3(Velocity.x, 0f, Velocity.z);
            float speed = flat.magnitude;

            bool sprinting = SprintInput && push > 0.5f;
            if (IsGrounded)
                SprintCharge = Mathf.MoveTowards(SprintCharge, sprinting ? 1f : 0f, dt / (sprinting ? Mathf.Max(0.05f, Set.sprintBuildTime) : 0.35f));
            float top = sprinting ? Mathf.Lerp(Set.runSpeed, Set.sprintSpeed, SprintCharge * (2f - SprintCharge))
                : Mathf.Lerp(Set.walkSpeed, Set.runSpeed, Mathf.InverseLerp(0.3f, 0.9f, push));
            top *= SpeedScale * push;

            if (IsGrounded) flat = GroundMove(flat, speed, input, push, top, dt);
            else
            {
                Skidding = false;
                if (push > 0.05f)
                {
                    // steer by bending the path, so a fast launch or swing exit keeps its speed
                    float rate = Set.acceleration * Set.airControl;
                    if (speed > top)
                    {
                        float bend = Set.airControl * 200f * Mathf.Deg2Rad * dt;
                        bool against = Vector3.Dot(flat, input) < -0.5f * speed * push;
                        flat = against ? Vector3.MoveTowards(flat, Vector3.zero, rate * 0.6f * dt) : Vector3.RotateTowards(flat, input.normalized * speed, bend, 0f);
                    }
                    else flat = Vector3.MoveTowards(flat, input.normalized * top, rate * dt);
                }
            }
            Velocity.x = flat.x;
            Velocity.z = flat.z;
            if (push > 0.1f) SetFacing(input);

            // jump: buffered press + ground or coyote time, then air jumps
            if (control && JumpBuffered)
            {
                if (Set.customGroundJump && (IsGrounded || CanCoyoteJump))
                {
                    // the ability reads the jump button itself
                }
                else if (IsGrounded || CanCoyoteJump)
                {
                    ConsumeJumpBuffer();
                    AirJumpsLeft = Set.extraAirJumps;
                    Jump(Set.jumpHeight);
                }
                else if (AirJumpsLeft > 0)
                {
                    ConsumeJumpBuffer();
                    AirJumpsLeft--;
                    Velocity.y = 0f;
                    Jump(Set.jumpHeight * 0.85f);
                }
            }

            // gravity: heavier when falling, and when jump is released early (variable jump height)
            if (!IsGrounded)
            {
                if (Velocity.y < 0f) fullHeightJump = false;
                float scale = Velocity.y < 0f ? Set.fallGravityScale
                    : (JumpHeldInput || fullHeightJump ? 1f : Set.lowJumpGravityScale);
                Velocity.y -= Set.Gravity * scale * GravityScale * dt;
                Velocity.y = Mathf.Max(Velocity.y, -Set.maxFallSpeed);
            }
            else if (Velocity.y < 0f) Velocity.y = -2f; // keeps the capsule pressed onto slopes and steps
        }

        void Sweep(float dt)
        {
            if (!Capsule.enabled) return;
            float fallSpeed = -Velocity.y;
            bool wasGrounded = IsGrounded;

            var flags = Capsule.Move(Velocity * dt);
            if ((flags & CollisionFlags.Above) != 0 && Velocity.y > 0f) Velocity.y = 0f;
            if ((flags & CollisionFlags.Sides) != 0)
            {
                // blocked by a wall: keep only the speed that actually moved us (slide along it, don't store it)
                Vector3 moved = Capsule.velocity;
                Velocity.x = moved.x;
                Velocity.z = moved.z;
            }

            bool ground = (flags & CollisionFlags.Below) != 0 || (Velocity.y <= 0f && IsTouchingGround());
            if (Owner != null) { if (ground) MarkGrounded(); return; }

            if (ground && Velocity.y <= 0.01f)
            {
                MarkGrounded();
                if (!wasGrounded)
                {
                    State = MotorState.Grounded;
                    Landed?.Invoke(fallSpeed);
                }
                State = MotorState.Grounded;
            }
            else if (State == MotorState.Grounded)
            {
                // walked off an edge: stay airborne, coyote time still allows a jump
                State = MotorState.Airborne;
            }
        }

        void MarkGrounded()
        {
            LastGroundedTime = Time.time;
            jumpedThisAir = false;
            AirJumpsLeft = Set.extraAirJumps;
        }

        /// <summary>Short sphere probe under the feet, also records the ground normal.</summary>
        public bool IsTouchingGround()
        {
            float r = Set.radius * 0.9f;
            Vector3 origin = transform.position + Vector3.up * (r + 0.05f);
            if (Physics.SphereCast(origin, r, Vector3.down, out var hit, 0.15f, Layers.WorldMask, QueryTriggerInteraction.Ignore)
                && Vector3.Angle(hit.normal, Vector3.up) <= Capsule.slopeLimit + 1f)
            {
                GroundNormal = hit.normal;
                return true;
            }
            GroundNormal = Vector3.up;
            return false;
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            for (int i = 0; i < abilities.Length; i++) abilities[i].OnBump(hit);
        }
    }
}
