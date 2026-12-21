using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// Lanky Web-Slinger.
    ///  RMB hold : web-swing (see LankySwing). Finds a good anchor ahead by itself; keep holding to chain
    ///             swings. Space leaps off the web.
    ///  Into a wall: cling and climb (WASD on the wall, Space leaps off, the top vaults over). NoClimb blocks it.
    ///  Q        : web-zip to the crosshair.   F: web-yank the target nearest the crosshair (pull + stun).
    ///  LMB      : two-hit long-reach punch combo (PlayerCombat).
    /// </summary>
    public sealed class LankyMoves : PlayerAbility
    {
        [Header("Swing")]
        public LankySwing swing = new LankySwing();
        public float releaseBoost = 3f;
        [Header("Climb")]
        public float climbSpeed = 5.5f;
        public float clingDelay = 0.06f;
        [Header("Zip / yank")]
        public float zipSpeed = 36f;
        public float zipCooldown = 2f;
        public float yankRange = 22f;
        public float yankCooldown = 1.5f;

        enum Mode { None, Swing, Climb, Zip }
        Mode mode;
        Vector3 anchor, wallNormal, zipTarget;
        float modeTime, pushIntoWall, nextZip, nextYank, nextAuto, floatUntil;
        Vector3 travelling, bumpNormal;
        bool bumped;
        LineRenderer web;

        public override int Priority => 20;
        public override string Hint => "RMB hold: SWING, keep holding to chain (Space leaps off)   walk into a wall: CLIMB   Q: WEB-ZIP   F: WEB-YANK";
        public override float Meter => Mathf.Clamp01(1f - (nextZip - Time.time) / zipCooldown);

        protected override void OnBind()
        {
            web = new GameObject("Web").AddComponent<LineRenderer>();
            web.transform.SetParent(transform, false);
            web.positionCount = 2;
            web.startWidth = 0.05f;
            web.endWidth = 0.03f;
            web.sharedMaterial = Shapes.Unlit(Color.white);
            web.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            web.enabled = false;
        }

        // ---------------------------------------------------------------- input
        public override void Tick(float dt)
        {
            if (Motor.IsGrounded) floatUntil = 0f;
            Motor.GravityScale = Time.time < floatUntil ? 0.6f : 1f;
            if (Input.SpecialPressed && mode != Mode.Swing) TryAttach();
            else if (Input.SpecialHeld && mode == Mode.None && Motor.Owner == null && !Motor.IsGrounded && Time.time > nextAuto && Motor.Velocity.y < 1f)
                TryAttach(quiet: true);   // keep holding to chain swing after swing
            if (Input.SpecialReleased && mode == Mode.Swing) Release(boost: true);
            if (mode == Mode.Swing && Input.JumpPressed)
            {
                Motor.ConsumeJumpBuffer();
                Release(boost: true);
                Motor.Velocity.y = Mathf.Max(Motor.Velocity.y, 13f);   // leap off the web
                nextAuto = Time.time + 0.6f;
            }
            if (Input.AbilityPressed && Time.time >= nextZip) TryZip();
            if (Input.VehiclePressed && Time.time >= nextYank) TryYank();

            if (mode == Mode.Climb && Input.JumpPressed)
            {
                Motor.ConsumeJumpBuffer();
                Stop();
                Motor.Velocity = wallNormal * 7f;
                Motor.Jump(2f, fullHeight: true);
            }

            // cling: pushing into a vertical wall for a moment starts the climb
            if (mode == Mode.None && Motor.Owner == null && Motor.MoveInput.sqrMagnitude > 0.5f)
            {
                if (WallAhead(Motor.MoveInput.normalized, out var n) && Vector3.Dot(Motor.MoveInput.normalized, -n) > 0.7f)
                {
                    pushIntoWall += dt;
                    if (pushIntoWall >= (Motor.IsGrounded ? 0.3f : clingDelay) && Motor.TryTake(this, MotorState.WallClimb))
                    {
                        mode = Mode.Climb;
                        wallNormal = n;
                        Motor.Velocity = Vector3.zero;
                    }
                }
                else pushIntoWall = 0f;
            }
            else pushIntoWall = 0f;
        }

        bool WallAhead(Vector3 dir, out Vector3 normal)
        {
            normal = Vector3.zero;
            if (!Physics.Raycast(Motor.Center, dir, out var hit, Motor.Set.radius + 0.45f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return false;
            if (Mathf.Abs(hit.normal.y) > 0.3f || hit.collider.GetComponentInParent<NoClimb>() != null) return false;
            normal = hit.normal;
            return true;
        }

        void TryAttach(bool quiet = false)
        {
            // where you are going, pulled toward where you look and steer
            Vector3 look = App.Camera.Cam.transform.forward;
            look.y = 0f;
            Vector3 flat = new Vector3(Motor.Velocity.x, 0f, Motor.Velocity.z);
            Vector3 direction = (look.normalized + Motor.MoveInput * 0.8f + flat * 0.03f).normalized;
            if (!swing.FindAnchor(Motor, App.Camera.Cam.transform, direction, out var p) || !Motor.TryTake(this, MotorState.Swinging)) return;
            mode = Mode.Swing;
            modeTime = 0f;
            anchor = p;
            swing.Begin(Motor, p, direction);
            App.Audio.Play(Sfx.Web, quiet ? 0.7f : 1f);
        }

        void Release(bool boost)
        {
            Vector3 v = Motor.Velocity;
            Stop();
            nextAuto = Time.time + 0.22f;
            if (!boost) return;
            float speed = Mathf.Max(new Vector3(v.x, 0f, v.z).magnitude, swing.PeakSpeed * 0.85f) + releaseBoost;
            Motor.Velocity = swing.Heading * Mathf.Min(speed, swing.maxSpeed);
            Motor.Velocity.y = v.y < -3f ? v.y * 0.5f : Mathf.Clamp(v.y, 6.5f, 14f);   // flat, fast exits: too high and there is nothing left to swing from
            Motor.LeaveGround();
            floatUntil = Time.time + 0.4f;   // hang for a beat before dropping into the next swing
        }

        void TryZip()
        {
            var cam = App.Camera.Cam.transform;
            if (!Physics.Raycast(cam.position, cam.forward, out var hit, swing.range, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
            if (!Motor.TryTake(this, MotorState.Swinging)) return;
            mode = Mode.Zip;
            modeTime = 0f;
            anchor = hit.point;
            zipTarget = hit.point + hit.normal * (Motor.Set.radius + 0.6f) - Vector3.up * Motor.Set.height * 0.5f;
            nextZip = Time.time + zipCooldown;
            App.Audio.Play(Sfx.Web, 1f, 0.02f);
        }

        void TryYank()
        {
            var cam = App.Camera.Cam.transform;
            Health best = null;
            float bestScore = float.MinValue;
            foreach (var hp in FindObjectsByType<Health>())
            {
                if (hp.team == Team.Player || hp.IsDead) continue;
                var col = hp.GetComponentInChildren<Collider>();
                Vector3 center = col != null ? col.bounds.center : hp.transform.position + Vector3.up;
                float reach = Vector3.Distance(Motor.Center, center);
                if (reach > yankRange) continue;
                float aim = Vector3.Dot((center - cam.position).normalized, cam.forward);
                if (aim < 0.85f) continue;   // within ~30 degrees of the crosshair
                // must be visible: never yank something hidden behind the thing you are aiming at
                if (Physics.Linecast(Motor.Center, center, out var block, Layers.WorldMask, QueryTriggerInteraction.Ignore)
                    && block.collider.GetComponentInParent<Health>() != hp) continue;
                // enemies first, then whatever is nearest the crosshair, with nearer targets breaking ties
                float score = aim + (hp.team == Team.Enemy ? 1f : 0f) - reach / yankRange * 0.1f;
                if (score > bestScore) { bestScore = score; best = hp; }
            }
            if (best == null) return;
            nextYank = Time.time + yankCooldown;
            Vector3 pull = (transform.position - best.transform.position);
            pull.y = 0f;
            best.Apply(new DamageInfo
            {
                amount = 4f, team = Team.Player, source = gameObject, stunSeconds = 1.5f,
                knockback = pull.normalized * Mathf.Min(14f, pull.magnitude * 1.4f) + Vector3.up * 4f,
                point = best.transform.position + Vector3.up,
            });
            Effects.Tracer(Motor.Center + Vector3.up * 0.6f, best.transform.position + Vector3.up, Color.white);
            App.Audio.Play(Sfx.Web);
        }

        void Stop()
        {
            mode = Mode.None;
            if (Owns) Motor.Release(this);
        }

        // ---------------------------------------------------------------- physics while owning the motor
        public override void Simulate(float dt)
        {
            modeTime += dt;
            switch (mode)
            {
                case Mode.Swing: DoSwing(dt); break;
                case Mode.Zip: Zip(); break;
                case Mode.Climb: Climb(); break;
                default: Stop(); break;
            }
        }

        void DoSwing(float dt)
        {
            swing.Step(Motor, dt);
            travelling = Motor.Velocity;
            if (swing.WantsRelease) Release(swing.ReleaseWithBoost);
        }

        /// <summary>A wall in the way becomes part of the move: glance along it, or run up it if hit head-on.</summary>
        public override void OnBump(ControllerColliderHit hit)
        {
            if (mode != Mode.Swing || Mathf.Abs(hit.normal.y) > 0.3f || Vector3.Dot(travelling, hit.normal) > -2f) return;
            bumped = true;
            bumpNormal = hit.normal;
        }

        void ResolveBump()
        {
            if (swing.Glance(Motor, travelling, bumpNormal)) return;
            float speed = new Vector3(travelling.x, 0f, travelling.z).magnitude;
            Vector3 into = bumpNormal;
            Stop();
            Motor.Velocity = Vector3.up * Mathf.Clamp(speed * 0.75f, 8f, 17f) - into * 1.5f;
            Motor.LeaveGround();
            nextAuto = Time.time + 0.5f;
            App.Audio.PlayAt(Sfx.Land, transform.position, 0.5f);
        }

        void Zip()
        {
            Vector3 to = zipTarget - transform.position;
            if (to.magnitude < 1f || modeTime > 1.6f)
            {
                Stop();
                Motor.Velocity = Vector3.up * 8f + Motor.Facing * 6f;
                Motor.LeaveGround();
                return;
            }
            Motor.Velocity = to.normalized * Mathf.Lerp(12f, zipSpeed, modeTime / 0.18f);
            Motor.SetFacing(to);
        }

        void Climb()
        {
            bool wall = Physics.Raycast(Motor.Center, -wallNormal, out var hit, Motor.Set.radius + 0.7f, Layers.WorldMask, QueryTriggerInteraction.Ignore)
                        && Mathf.Abs(hit.normal.y) < 0.3f;
            if (!wall)
            {
                // ran out of wall: vault over the top
                Stop();
                Motor.Velocity = Vector3.up * 6f - wallNormal * 4f;
                Motor.LeaveGround();
                return;
            }
            wallNormal = hit.normal;
            Vector2 stick = Input.Move;
            Vector3 side = Vector3.Cross(Vector3.up, wallNormal).normalized;
            Motor.Velocity = Vector3.up * stick.y * climbSpeed * (Input.SprintHeld ? 1.5f : 1f) - side * stick.x * climbSpeed * 0.8f - wallNormal * 1.5f;
            Motor.SetFacing(-wallNormal, instant: true);
            if (stick.y < -0.3f && Motor.IsTouchingGround()) Stop();
        }

        public override void AfterMove(float dt)
        {
            if (bumped && mode == Mode.Swing) ResolveBump();
            bumped = false;
            if (mode != Mode.Swing) Motor.BodyUp = Vector3.up;
            bool show = mode == Mode.Swing || mode == Mode.Zip;
            web.enabled = show;
            if (show)
            {
                web.SetPosition(0, Motor.Center + Motor.BodyUp * Motor.Set.height * 0.62f);
                web.SetPosition(1, anchor);
            }
        }

        public override void OnReleased() => mode = Mode.None;

        public override void ResetAbility()
        {
            base.ResetAbility();
            mode = Mode.None;
            if (web != null) web.enabled = false;
        }
    }

    /// <summary>Put on walls that must not be climbed (level boundaries, puzzle walls).</summary>
    public sealed class NoClimb : MonoBehaviour { }
}
