using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// Kung-Fu Cat traversal: wall-run (sprint along a wall while airborne), wall-jump (jump off any wall in the
    /// air, alternating walls lets you climb a shaft), and a dash on Q that works on the ground and once in the air.
    /// The flying kick and karate combos arrive with the combat timeline in Phase 2.
    /// </summary>
    public sealed class CatMoves : PlayerAbility
    {
        [Header("Wall run")]
        public float wallRunMinSpeed = 6f;
        public float wallRunMaxTime = 1.3f;
        public float wallRunGravity = 0.18f;   // fraction of normal gravity (tuned 2026-12-21: 0.22 sagged)
        public float wallRunLift = 6f;         // minimum upward speed when the run starts (was 3.5: only 0.9 m high)
        [Header("Wall jump")]
        public float wallJumpAway = 8.5f;
        public float wallJumpHeight = 1.7f;
        public float wallJumpCooldown = 0.18f;
        [Header("Dash")]
        public float dashSpeed = 24f;
        public float dashTime = 0.16f;
        public float dashCooldown = 0.55f;

        enum Mode { None, WallRun, Dash }
        Mode mode;
        Vector3 wallNormal, runDir, dashDir, lastWallJumpNormal;
        float modeTime, nextWallJump, nextDash;
        bool airDashUsed;
        bool wallRunUsed;   // one wall-run per airtime; landing or a wall-jump earns another

        AttackRunner runner;

        public override int Priority => 20;
        public override string Hint => "Shift+jump along a wall: WALL-RUN   Space on a wall: WALL-JUMP   Q: DASH   LMB: COMBO   RMB: FLYING KICK";

        protected override void OnBind() => runner = GetComponent<AttackRunner>();
        public override float Meter => Mathf.Clamp01(1f - (nextDash - Time.time) / dashCooldown);

        public override void Tick(float dt)
        {
            if (Motor.IsGrounded) { airDashUsed = false; wallRunUsed = false; lastWallJumpNormal = Vector3.zero; }

            if (Input.AbilityPressed && Time.time >= nextDash && (Motor.IsGrounded || !airDashUsed)) StartDash();

            // flying kick: a lunging, briefly invulnerable kick toward the crosshair (combat timeline)
            if (Input.SpecialPressed && Motor.Owner == null && runner != null && !runner.Busy)
            {
                Vector3 f = App.Camera.Cam.transform.forward;
                f.y = 0f;
                Motor.SetFacing(f, instant: true);
                if (runner.TryStart(AttackLibrary.Get("cat_flykick")) && !Motor.IsGrounded) Motor.Velocity.y = Mathf.Max(Motor.Velocity.y, 2f);
            }

            if (!Motor.IsGrounded && !Motor.CanCoyoteJump && Input.JumpPressed && mode != Mode.Dash && Time.time >= nextWallJump)
            {
                Vector3 n = mode == Mode.WallRun ? wallNormal : FindWall(out _);
                if (n != Vector3.zero && Vector3.Dot(n, lastWallJumpNormal) < 0.7f) { WallJump(n); return; }
            }

            if (mode == Mode.None && !wallRunUsed && !Motor.IsGrounded && Motor.Owner == null && (Input.SprintHeld || Motor.HorizontalSpeed > 9f) && Motor.HorizontalSpeed >= wallRunMinSpeed)
            {
                Vector3 n = FindWall(out bool side);
                if (n != Vector3.zero && side) StartWallRun(n);
            }
        }

        // ---------------------------------------------------------------- dash
        void StartDash()
        {
            Vector3 dir = Motor.MoveInput.sqrMagnitude > 0.01f ? Motor.MoveInput.normalized : Motor.Facing;
            if (!Motor.TryTake(this, Motor.IsGrounded ? MotorState.Grounded : MotorState.Airborne)) return;
            if (!Motor.IsGrounded) airDashUsed = true;
            mode = Mode.Dash;
            modeTime = 0f;
            dashDir = dir;
            nextDash = Time.time + dashCooldown;
            Motor.SetFacing(dir, instant: true);
            App.Audio.Play(Sfx.Dash);
            App.Camera.Shake(0.15f);
        }

        // ---------------------------------------------------------------- wall run
        /// <summary>Probe left, right and forward for a near-vertical wall. side = the wall is beside us.</summary>
        Vector3 FindWall(out bool side)
        {
            side = false;
            float reach = Motor.Set.radius + 0.55f;
            Vector3 c = Motor.Center;
            Vector3 f = Motor.Facing;
            Vector3 r = Vector3.Cross(Vector3.up, f);
            Vector3[] dirs = { r, -r, f, (f + r).normalized, (f - r).normalized };
            for (int i = 0; i < dirs.Length; i++)
            {
                if (Physics.Raycast(c, dirs[i], out var hit, reach, Layers.WorldMask, QueryTriggerInteraction.Ignore)
                    && Mathf.Abs(hit.normal.y) < 0.25f)
                {
                    side = Mathf.Abs(Vector3.Dot(hit.normal, f)) < 0.6f;
                    return hit.normal;
                }
            }
            return Vector3.zero;
        }

        void StartWallRun(Vector3 normal)
        {
            if (!Motor.TryTake(this, MotorState.WallRun)) return;
            mode = Mode.WallRun;
            modeTime = 0f;
            wallNormal = normal;
            Vector3 along = Vector3.ProjectOnPlane(Motor.Velocity, normal);
            along.y = 0f;
            runDir = along.sqrMagnitude > 0.01f ? along.normalized : Vector3.Cross(normal, Vector3.up);
            // fixed lift: keeping the jump's speed too made the arc ~8 m and ran her over the top of walls
            Motor.Velocity = runDir * Mathf.Max(Motor.HorizontalSpeed, Motor.Set.runSpeed) + Vector3.up * wallRunLift;
            wallRunUsed = true;
            airDashUsed = false;
        }

        void WallJump(Vector3 normal)
        {
            if (Owns) Motor.Release(this);
            mode = Mode.None;
            wallRunUsed = false;
            Motor.ConsumeJumpBuffer();
            lastWallJumpNormal = normal;
            nextWallJump = Time.time + wallJumpCooldown;
            Vector3 carry = Vector3.ProjectOnPlane(new Vector3(Motor.Velocity.x, 0f, Motor.Velocity.z), normal) * 0.6f;
            Motor.Velocity = normal * wallJumpAway + carry;
            Motor.Jump(wallJumpHeight, fullHeight: true);
            Motor.SetFacing(Motor.Velocity, instant: true);
            App.Audio.Play(Sfx.Jump, 0.9f);
        }

        // ---------------------------------------------------------------- simulate while owning the motor
        public override void Simulate(float dt)
        {
            modeTime += dt;
            if (mode == Mode.Dash)
            {
                Motor.Velocity = dashDir * dashSpeed;
                if (modeTime >= dashTime)
                {
                    Motor.Velocity = dashDir * Motor.Set.sprintSpeed;
                    mode = Mode.None;
                    Motor.Release(this);
                }
                return;
            }

            if (mode == Mode.WallRun)
            {
                // keep pressing into the wall and follow it as it bends
                bool still = Physics.Raycast(Motor.Center, -wallNormal, out var hit, Motor.Set.radius + 0.7f,
                                 Layers.WorldMask, QueryTriggerInteraction.Ignore) && Mathf.Abs(hit.normal.y) < 0.25f;
                if (!still || modeTime > wallRunMaxTime || Motor.MoveInput.sqrMagnitude < 0.05f || Motor.IsTouchingGround())
                {
                    mode = Mode.None;
                    Motor.Release(this);
                    return;
                }
                wallNormal = hit.normal;
                runDir = Vector3.ProjectOnPlane(runDir, wallNormal);
                runDir.y = 0f;
                runDir.Normalize();
                float speed = Mathf.Max(new Vector3(Motor.Velocity.x, 0f, Motor.Velocity.z).magnitude, Motor.Set.runSpeed);
                float vy = Motor.Velocity.y - Motor.Set.Gravity * wallRunGravity * dt;
                Motor.Velocity = runDir * speed - wallNormal * 1.5f + Vector3.up * vy;
                Motor.SetFacing(runDir);
                Motor.BodyUp = Vector3.Slerp(Vector3.up, wallNormal, 0.35f);
            }
        }

        public override void OnReleased()
        {
            mode = Mode.None;
            Motor.BodyUp = Vector3.up;
        }

        public override void ResetAbility()
        {
            base.ResetAbility();
            mode = Mode.None;
            airDashUsed = false;
            wallRunUsed = false;
        }
    }
}
