using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// LANKY SPIDER-GUY — traversal king.
    ///  RMB (hold)  : shoot web at crosshair and swing (pendulum physics). Space while swinging = reel in.
    ///  Release RMB : let go with a momentum boost.
    ///  Walk into a wall : wall-climb. Space while climbing = leap off the wall.
    ///  LMB : web punch.   Q : web-zip straight to the aim point (cooldown).
    /// </summary>
    public class LankySpiderAbility : CharacterAbility
    {
        public float WebRange = 75f;
        public float ReelSpeed = 10f;
        public float SwingSteer = 16f;
        public float ClimbSpeed = 6f;
        public float ZipSpeed = 40f;
        public float ZipCooldown = 3f;

        bool swinging, climbing, zipping;
        Vector3 anchor, wallNormal, zipTarget;
        float ropeLen, zipTimer, zipCd, attackCd;
        bool punchRight;
        LineRenderer web;

        public override string ControlsHint =>
            "RMB hold: WEB-SWING (Space = reel in)\nWalk into wall: CLIMB (Space = leap off)\nLMB: web punch   Q: web-zip";
        public override bool UsesCrosshair => true;
        public override float Meter => 1f - Mathf.Clamp01(zipCd / ZipCooldown);

        public override void Init(PlayerController p)
        {
            base.Init(p);
            var go = new GameObject("WebLine");
            go.transform.SetParent(transform, false);
            web = go.AddComponent<LineRenderer>();
            web.positionCount = 2;
            web.startWidth = 0.06f;
            web.endWidth = 0.03f;
            web.sharedMaterial = Palette.Unlit(Color.white);
            web.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            web.enabled = false;
        }

        public override void HandleInput()
        {
            if (GameInput.SecondaryDown) TryAttach();
            if (GameInput.SecondaryUp && swinging) Release(true);

            if (GameInput.PrimaryDown && attackCd <= 0f)
            {
                attackCd = 0.35f;
                FaceAim();
                punchRight = !punchRight;
                P.Anim.Punch(punchRight);
                MeleeHit(1.3f, 1.1f, 22f, 8f);
            }

            if (GameInput.AbilityDown && zipCd <= 0f) TryZip();

            if (climbing && GameInput.JumpDown)
            {
                StopClimb();
                P.Velocity = wallNormal * 9f + Vector3.up * 10f;
            }
        }

        void TryAttach()
        {
            if (!Cam) return;
            Ray ray = Cam.AimRay;
            bool hit = Physics.Raycast(ray, out var h, WebRange, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            if (!hit)
            {
                // generous auto-aim: try a bit higher than the crosshair
                Vector3 up = Quaternion.AngleAxis(-25f, Cam.transform.right) * ray.direction;
                hit = Physics.Raycast(P.Center, up, out h, WebRange, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            }
            if (!hit || h.point.y < P.transform.position.y - 1f) return;

            anchor = h.point;
            ropeLen = Vector3.Distance(P.Center, anchor) * 0.92f;
            swinging = true;
            zipping = false;
            StopClimb();
            P.ExternalControl = true;
            if (P.Grounded) P.Velocity.y = Mathf.Max(P.Velocity.y, 7f);
        }

        void Release(bool boost)
        {
            swinging = false;
            P.ExternalControl = false;
            if (boost)
            {
                Vector3 hv = new Vector3(P.Velocity.x, 0, P.Velocity.z);
                P.Velocity += hv.normalized * 3f + Vector3.up * 5f;
            }
        }

        void TryZip()
        {
            if (!Cam) return;
            if (!Physics.Raycast(Cam.AimRay, out var h, WebRange, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
            zipTarget = h.point + h.normal * 1.2f;
            zipping = true;
            zipTimer = 0f;
            zipCd = ZipCooldown;
            if (swinging) swinging = false;
            StopClimb();
            P.ExternalControl = true;
            anchor = h.point;
        }

        void StopClimb()
        {
            if (!climbing) return;
            climbing = false;
            P.ExternalControl = swinging || zipping;
        }

        public override void PhysicsStep(float dt)
        {
            attackCd -= dt;
            zipCd -= dt;

            if (swinging) { Swing(dt); return; }
            if (zipping) { Zip(dt); return; }
            Climb(dt);
        }

        void Swing(float dt)
        {
            Vector3 v = P.Velocity;
            v.y -= P.Def.Gravity * dt;
            v += P.MoveInputWorld * SwingSteer * dt;
            if (GameInput.JumpHeld) ropeLen = Mathf.Max(2f, ropeLen - ReelSpeed * dt);
            v *= 1f - 0.05f * dt;

            Vector3 pos = P.Center;
            Vector3 next = pos + v * dt;
            Vector3 d = next - anchor;
            if (d.magnitude > ropeLen)
            {
                next = anchor + d.normalized * ropeLen;
                v = (next - pos) / dt;
            }
            P.Velocity = Vector3.ClampMagnitude(v, 45f);
        }

        void Zip(float dt)
        {
            zipTimer += dt;
            Vector3 to = zipTarget - P.Center;
            if (to.magnitude < 1.5f || zipTimer > 1.5f)
            {
                zipping = false;
                P.ExternalControl = false;
                P.Velocity = to.normalized * 6f + Vector3.up * 7f;
                return;
            }
            P.Velocity = to.normalized * ZipSpeed;
        }

        void Climb(float dt)
        {
            Vector3 probeDir = climbing ? -wallNormal : P.MoveInputWorld;
            if (probeDir.sqrMagnitude < 0.01f) { StopClimb(); return; }

            bool wall = Physics.Raycast(P.Center, probeDir.normalized, out var h, P.Def.Radius + 0.6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)
                        && Mathf.Abs(h.normal.y) < 0.3f;

            if (!climbing)
            {
                if (wall && Vector3.Dot(P.MoveInputWorld, -h.normal) > 0.6f && P.CanAct)
                {
                    climbing = true;
                    wallNormal = h.normal;
                    P.ExternalControl = true;
                }
                return;
            }

            if (!wall)
            {
                // reached the top: vault over the edge
                StopClimb();
                P.Velocity = Vector3.up * 7f - wallNormal * 5f;
                return;
            }

            wallNormal = h.normal;
            Vector3 right = Vector3.Cross(Vector3.up, wallNormal).normalized;
            Vector2 mv = GameInput.Move;
            // forward input = climb up, back = climb down, sideways = shimmy
            P.Velocity = Vector3.up * mv.y * ClimbSpeed * (GameInput.Sprint ? 1.6f : 1f)
                         - right * mv.x * ClimbSpeed * 0.8f
                         - wallNormal * 2f;
            if (P.Grounded && mv.y < -0.3f) StopClimb();
        }

        public override void AfterMove()
        {
            bool show = swinging || zipping;
            web.enabled = show;
            if (show)
            {
                web.SetPosition(0, P.Center + Vector3.up * P.Def.Height * 0.3f);
                web.SetPosition(1, anchor);
            }
            if (climbing && P.Visual) P.Visual.rotation = Quaternion.LookRotation(-wallNormal);
        }

        public override void OnAreaChanged()
        {
            swinging = zipping = climbing = false;
            P.ExternalControl = false;
            if (web) web.enabled = false;
        }
    }
}
