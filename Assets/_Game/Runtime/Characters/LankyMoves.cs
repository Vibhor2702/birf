using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// Lanky Web-Slinger.
    ///  RMB hold : web-swing from the point under the crosshair (must be above you). Rope-length constraint, not a
    ///             spring: integrate, then pull the position back onto the rope. Space reels in. Release = boost.
    ///  Into a wall: cling and climb (WASD on the wall, Space leaps off, the top vaults over). NoClimb blocks it.
    ///  Q        : web-zip to the crosshair.   F: web-yank the target nearest the crosshair (pull + stun).
    ///  LMB      : two-hit long-reach punch combo (PlayerCombat).
    /// </summary>
    public sealed class LankyMoves : PlayerAbility
    {
        [Header("Swing")]
        public float webRange = 70f;
        public float steer = 14f;
        public float reelSpeed = 9f;
        public float releaseBoost = 4f;
        public float maxSwingSpeed = 38f;
        [Header("Climb")]
        public float climbSpeed = 5.5f;
        public float clingDelay = 0.12f;
        [Header("Zip / yank")]
        public float zipSpeed = 36f;
        public float zipCooldown = 2f;
        public float yankRange = 22f;
        public float yankCooldown = 1.5f;

        enum Mode { None, Swing, Climb, Zip }
        Mode mode;
        Vector3 anchor, wallNormal, zipTarget;
        float ropeLength, modeTime, pushIntoWall, nextZip, nextYank;
        LineRenderer web;

        public override int Priority => 20;
        public override string Hint => "RMB hold: SWING (Space reels in)   walk into a wall: CLIMB   Q: WEB-ZIP   F: WEB-YANK";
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
            if (Input.SpecialPressed) TryAttach();
            if (Input.SpecialReleased && mode == Mode.Swing) Release(boost: true);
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
                    if (pushIntoWall >= clingDelay && Motor.TryTake(this, MotorState.WallClimb))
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

        /// <summary>Crosshair ray first; if it misses, the best point above and ahead (generous aim assist).</summary>
        bool FindAnchor(out Vector3 point)
        {
            var cam = App.Camera.Cam.transform;
            if (Physics.Raycast(cam.position, cam.forward, out var hit, webRange, Layers.WorldMask, QueryTriggerInteraction.Ignore)
                && hit.point.y > Motor.Center.y + 1f)
            {
                point = hit.point;
                return true;
            }
            Vector3 flat = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            for (int i = 0; i < 4; i++)
            {
                Vector3 dir = Vector3.Slerp(flat, Vector3.up, 0.35f + i * 0.12f).normalized;
                if (Physics.Raycast(Motor.Center, dir, out hit, webRange, Layers.WorldMask, QueryTriggerInteraction.Ignore)
                    && hit.point.y > Motor.Center.y + 1f)
                {
                    point = hit.point;
                    return true;
                }
            }
            point = default;
            return false;
        }

        void TryAttach()
        {
            if (!FindAnchor(out var p) || !Motor.TryTake(this, MotorState.Swinging)) return;
            mode = Mode.Swing;
            anchor = p;
            ropeLength = Vector3.Distance(Motor.Center, anchor) * 0.92f;
            if (Motor.IsGrounded) Motor.Velocity.y = Mathf.Max(Motor.Velocity.y, 6f);
            App.Audio.Play(Sfx.Web);
        }

        void Release(bool boost)
        {
            var v = Motor.Velocity;
            Stop();
            if (!boost) return;
            Vector3 flat = new Vector3(v.x, 0f, v.z);
            Motor.Velocity = v + flat.normalized * releaseBoost + Vector3.up * releaseBoost;
            Motor.LeaveGround();
        }

        void TryZip()
        {
            var cam = App.Camera.Cam.transform;
            if (!Physics.Raycast(cam.position, cam.forward, out var hit, webRange, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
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
                case Mode.Swing: Swing(dt); break;
                case Mode.Zip: Zip(); break;
                case Mode.Climb: Climb(); break;
                default: Stop(); break;
            }
        }

        void Swing(float dt)
        {
            if (Input.JumpHeld) ropeLength = Mathf.Max(2f, ropeLength - reelSpeed * dt);
            Vector3 v = Motor.Velocity;
            v.y -= Motor.Set.Gravity * dt;
            v += Motor.MoveInput * steer * dt;
            Vector3 pos = Motor.Center;
            Vector3 next = pos + v * dt;
            Vector3 fromAnchor = next - anchor;
            if (fromAnchor.magnitude > ropeLength)
            {
                next = anchor + fromAnchor.normalized * ropeLength;
                v = (next - pos) / dt;
            }
            Motor.Velocity = Vector3.ClampMagnitude(v, maxSwingSpeed);
            Motor.SetFacing(new Vector3(v.x, 0f, v.z));
            if (Motor.IsTouchingGround() && v.y < 0f && Motor.Center.y < anchor.y - ropeLength + 0.3f) Release(boost: false);
        }

        void Zip()
        {
            Vector3 to = zipTarget - transform.position;
            if (to.magnitude < 1f || modeTime > 1.6f)
            {
                Stop();
                Motor.Velocity = Vector3.up * 5f + to.normalized * 4f;
                Motor.LeaveGround();
                return;
            }
            Motor.Velocity = to.normalized * zipSpeed;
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
            bool show = mode == Mode.Swing || mode == Mode.Zip;
            web.enabled = show;
            if (show)
            {
                web.SetPosition(0, Motor.Center + Vector3.up * Motor.Set.height * 0.3f);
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
