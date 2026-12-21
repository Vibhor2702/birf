using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// The web-swing itself, kept apart from input so it can be tuned alone. Built for flow, not realism:
    ///  - the web shortens to a fraction of its length through an overdamped pull, so each swing starts with a yank
    ///  - a steady forward push, plus lift while the anchor is well overhead, keeps swings from dying
    ///  - steering bends the path; hands off holds the heading, even if the anchor is off to one side
    ///  - the web never lets you scrape the street, and walls become part of the move
    ///  - it lets go by itself near the top of the arc
    /// The pull, push, lift and timed release are ideas studied in a reference game (GameDocs/REFERENCE_ANALYSIS.md);
    /// the numbers and code are ours.
    /// </summary>
    [System.Serializable]
    public sealed class LankySwing
    {
        [Header("Web")]
        public float range = 55f;
        [Range(0.4f, 1f)] public float shorten = 0.72f;
        [Tooltip("Pull speed per metre of stretch. Higher = harder yank.")]
        public float pull = 1.75f;
        public float maxPull = 13f;
        [Tooltip("How sharply the web goes taut. Higher = stiffer.")]
        public float tension = 13f;
        [Header("Flow")]
        public float push = 12f;
        public float lift = 8f;
        public float liftAbove = 5f;
        public float cruiseSpeed = 24f;
        public float maxSpeed = 34f;
        public float minAttachSpeed = 13f;
        public float fallGravity = 27f;
        public float riseGravity = 19f;
        public float steerDegrees = 100f;
        [Header("Letting go")]
        public float releaseAngle = 50f;
        public float maxTime = 2.6f;

        public Vector3 Anchor { get; private set; }
        public Vector3 Heading { get; private set; } = Vector3.forward;
        /// <summary>Set by Step when the web should be released; true = near the top, give the boost.</summary>
        public bool WantsRelease { get; private set; }
        public bool ReleaseWithBoost { get; private set; }

        /// <summary>Fastest travelling speed reached on this web; letting go hands most of it back.</summary>
        public float PeakSpeed { get; private set; }

        float rope, targetRope, time;
        readonly Collider[] nearby = new Collider[160];

        // ---------------------------------------------------------------- choosing where the web goes
        /// <summary>
        /// The crosshair wins if it points at something usable. Otherwise score every surface around by how close
        /// it comes to the ideal spot: overhead and ahead, further out the faster we travel.
        /// </summary>
        public bool FindAnchor(CharacterMotor m, Transform cam, Vector3 direction, out Vector3 point)
        {
            Vector3 c = m.Center;
            if (Physics.Raycast(cam.position, cam.forward, out var aim, range + 10f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                Vector3 d = aim.point - c;
                if (d.magnitude > 6f && d.magnitude < range && d.y > d.magnitude * 0.35f && Vector3.Dot(d, direction) > 0f)
                {
                    point = aim.point;
                    return true;
                }
            }

            Vector3 ideal = c + direction * Mathf.Lerp(9f, 18f, m.HorizontalSpeed / 25f) + Vector3.up * 15f;
            int n = Physics.OverlapSphereNonAlloc(c + direction * 14f + Vector3.up * 8f, 38f, nearby, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            point = default;
            for (int i = 0; i < n; i++)
            {
                var b = nearby[i].bounds;
                if (b.max.y < c.y + 4.5f || nearby[i].attachedRigidbody != null) continue;
                Vector3 p = b.ClosestPoint(ideal);
                Vector3 d = p - c;
                float length = d.magnitude;
                if (length < 5f || length > range || d.y < length * 0.35f || Vector3.Dot(d, direction) < 1f) continue;
                float score = Vector3.Distance(p, ideal);
                if (score >= best) continue;
                // the web must be able to reach it in a straight line
                if (Physics.Raycast(c, d / length, out var hit, length + 0.5f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider != nearby[i] && hit.distance < length - 1f) continue;
                    p = hit.point;
                }
                best = score;
                point = p;
            }
            return best < float.MaxValue;
        }

        public void Begin(CharacterMotor m, Vector3 anchor, Vector3 direction)
        {
            Anchor = anchor;
            Heading = direction;
            WantsRelease = false;
            time = 0f;
            PeakSpeed = 0f;
            rope = Vector3.Distance(m.Center, anchor);

            // the lowest point of the arc has to clear the ground
            Vector3 under = new Vector3(anchor.x, m.Center.y + 1f, anchor.z);
            float ground = Physics.Raycast(under, Vector3.down, out var floor, 90f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? floor.point.y : anchor.y - 90f;
            float clear = anchor.y - ground - m.Set.height * 0.5f - 1.6f;
            targetRope = Mathf.Max(4f, Mathf.Min(rope * shorten, clear));

            // never begin a swing at a standstill
            Vector3 v = m.Velocity;
            Vector3 flat = new Vector3(v.x, 0f, v.z);
            float speed = Mathf.Max(minAttachSpeed, flat.magnitude);
            flat = (Vector3.Dot(flat, direction) > 0f ? Vector3.Slerp(flat.normalized, direction, 0.5f) : direction) * speed;
            if (m.IsTouchingGround()) v.y = Mathf.Max(v.y, 9f);
            m.Velocity = new Vector3(flat.x, v.y, flat.z);
        }

        // ---------------------------------------------------------------- one frame of swinging
        public void Step(CharacterMotor m, float dt)
        {
            time += dt;
            Vector3 center = m.Center;
            Vector3 v = m.Velocity;
            Vector3 flat = new Vector3(v.x, 0f, v.z);

            Vector3 stick = m.MoveInput;
            if (stick.sqrMagnitude > 0.05f)
            {
                if (Vector3.Dot(stick.normalized, Heading) < -0.4f) flat = Vector3.MoveTowards(flat, Vector3.zero, 14f * dt);
                else flat = Vector3.RotateTowards(flat, stick.normalized * flat.magnitude, steerDegrees * Mathf.Deg2Rad * stick.magnitude * dt, 0f);
                if (flat.sqrMagnitude > 1f) Heading = flat.normalized;
            }
            v = new Vector3(flat.x, v.y, flat.z);

            // falls feel heavy, rises feel light
            v.y -= (v.y < 0f ? fallGravity : riseGravity) * dt;
            if (v.magnitude < cruiseSpeed) v += Heading * (push * dt);
            if (Anchor.y - center.y > liftAbove) v.y += lift * dt;

            Vector3 radial = center + v * dt - Anchor;
            float distance = radial.magnitude;
            if (distance > 0.01f)
            {
                Vector3 outward = radial / distance;
                float before = v.magnitude;
                float escaping = Vector3.Dot(v, outward);

                // the web never pays out: turn speed lost to it into travel instead of a dead stop
                rope = Mathf.Max(targetRope, Mathf.Min(rope, distance));
                if (distance >= rope - 0.05f && escaping > 0f)
                {
                    // taken up over a few frames, like an elastic web going taut, instead of one hard snap
                    float taken = escaping * (1f - Mathf.Exp(-tension * dt));
                    v -= outward * taken;
                    if (v.sqrMagnitude > 0.5f) v = v.normalized * Mathf.Lerp(v.magnitude, before, 0.96f);
                    escaping -= taken;
                }
                // the yank: ease toward an inward speed that fades as the web reaches its short length
                float stretch = distance - targetRope;
                if (stretch > 0f)
                {
                    float wanted = -Mathf.Min(stretch * pull, maxPull);
                    if (escaping > wanted) v += outward * ((wanted - escaping) * (1f - Mathf.Exp(-9f * dt)));
                }

                // an off-centre anchor would curl the path sideways: hold the heading
                flat = new Vector3(v.x, 0f, v.z);
                if (Vector3.Dot(flat, Heading) > 0f)
                {
                    flat = Vector3.RotateTowards(flat, Heading * flat.magnitude, 150f * Mathf.Deg2Rad * dt, 0f);
                    v = new Vector3(flat.x, v.y, flat.z);
                }
            }

            // never scrape the street: scoop up and shorten the web
            float feet = m.Set.height * 0.5f;
            if (v.y < 3f && Physics.Raycast(center, Vector3.down, out var floor, feet + 1.6f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                v.y = Mathf.Lerp(v.y, 4.5f, 1f - Mathf.Exp(-14f * dt));
                targetRope = Mathf.Max(4f, targetRope - 14f * dt);
            }

            m.Velocity = Vector3.ClampMagnitude(v, maxSpeed);
            PeakSpeed = Mathf.Max(PeakSpeed, new Vector3(m.Velocity.x, 0f, m.Velocity.z).magnitude);
            m.SetFacing(Heading);
            m.BodyUp = Vector3.Slerp(Vector3.up, (Anchor - center).normalized, 0.75f);

            Vector3 hang = center - Anchor;
            bool past = Vector3.Dot(new Vector3(hang.x, 0f, hang.z), Heading) > 0f;
            float steep = Vector3.Angle(Vector3.down, hang);
            bool rising = v.y > 0.5f;
            if (time > 0.25f && past && ((rising && steep > releaseAngle) || (!rising && steep > 35f)))
            {
                WantsRelease = true;
                ReleaseWithBoost = rising || v.y > -3f;
            }
            else if (time > maxTime)
            {
                WantsRelease = true;
                ReleaseWithBoost = v.y > 0f;
            }
        }

        /// <summary>Glance along a wall. Returns false for a head-on hit, which the caller turns into a run up it.</summary>
        public bool Glance(CharacterMotor m, Vector3 travelling, Vector3 normal)
        {
            Vector3 flat = new Vector3(travelling.x, 0f, travelling.z);
            if (flat.sqrMagnitude < 1f || Vector3.Dot(flat.normalized, -normal) > 0.8f) return false;
            Vector3 along = Vector3.ProjectOnPlane(flat, normal).normalized;
            Heading = along;
            Vector3 v = along * flat.magnitude * 0.95f + normal * 1.5f;
            m.Velocity = new Vector3(v.x, travelling.y, v.z);
            return true;
        }
    }
}
