using System.Collections.Generic;
using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// Arcade car shared by the player and traffic. Rigidbody box with four ground rays (no wheel colliders):
    /// throttle along the nose, steering that scales with speed, sideways grip that a handbrake loosens (drift),
    /// extra downforce. Rams damage Health (heavy hits, so they break walls) with camera shake. Self-rights.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // statics are reset by hand: no domain reload
    public sealed class Vehicle : MonoBehaviour
    {
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // list cleared by hand: no domain reload
        static class Registry { public static readonly List<Vehicle> All = new List<Vehicle>(); }
        public static List<Vehicle> All => Registry.All;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Registry.All.Clear();

        public CarHandling handling;
        public bool PlayerDriving { get; private set; }
        public float Steer, Throttle;   // AI writes these when no player drives
        public bool Handbrake;
        public float Speed => body.linearVelocity.magnitude;
        public float ForwardSpeed => Vector3.Dot(body.linearVelocity, transform.forward);
        public Rigidbody Body => body;

        Rigidbody body;
        float upsideDown;
        static readonly Vector3[] wheels = { new Vector3(-0.9f, 0f, 1.35f), new Vector3(0.9f, 0f, 1.35f), new Vector3(-0.9f, 0f, -1.35f), new Vector3(0.9f, 0f, -1.35f) };

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            if (handling == null) handling = CarHandling.Default();
            body.mass = handling.mass;
            body.centerOfMass = new Vector3(0f, 0.45f, 0f);
            body.linearDamping = 0.05f;
            body.angularDamping = 1.2f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void SetPlayerDriving(bool driving)
        {
            PlayerDriving = driving;
            Layers.SetRecursive(gameObject, driving ? Layers.Player : Layers.Default);
            Steer = Throttle = 0f;
            Handbrake = false;
        }

        public void Place(Vector3 position, Quaternion rotation)
        {
            body.position = position;
            body.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        // Suspension: wheel contact sits at local y = 0, the body rides clear above it on four springs.
        const float RayTop = 0.9f;              // ray start above the contact point
        const float ExtraGravity = 10f;         // snappier falls than plain gravity

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            float steerInput = Steer;
            if (PlayerDriving && App.Input != null)
            {
                steerInput = App.Input.Steer;
                Throttle = App.Input.Throttle;
                Handbrake = App.Input.HandbrakeHeld;
                // ease the wheel over instead of snapping full lock from a key press; centre faster than it turns
                float rate = Mathf.Abs(steerInput) < 0.05f ? 7f : 4.5f;
                Steer = Mathf.MoveTowards(Steer, steerInput, rate * dt);
            }

            // springs and dampers push the body up at each wheel, so small bumps never touch the bodywork
            float gravity = -Physics.gravity.y + ExtraGravity;
            float k = handling.springHz * 2f * Mathf.PI;
            k = k * k / 4f;                                                      // per wheel, per unit mass
            float damp = 2f * handling.springDamping * handling.springHz * 2f * Mathf.PI / 4f;
            float natural = RayTop + gravity / (4f * k);                         // so it settles with wheels at y = 0
            int grounded = 0;
            Vector3 groundNormal = Vector3.zero;
            for (int i = 0; i < wheels.Length; i++)
            {
                Vector3 origin = transform.TransformPoint(wheels[i] + Vector3.up * RayTop);
                bool touch = Physics.Raycast(origin, -transform.up, out var hit, natural + 0.15f, ~((1 << Layers.Triggers) | (1 << Layers.Player)), QueryTriggerInteraction.Ignore)
                             && hit.rigidbody != body;
                float drop = touch ? hit.distance - RayTop : 0.15f;
                if (touch)
                {
                    grounded++;
                    groundNormal += hit.normal;
                    float compression = natural - hit.distance;
                    if (compression > 0f)
                    {
                        float speed = Vector3.Dot(body.GetPointVelocity(origin), transform.up);
                        float push = Mathf.Max(0f, k * compression - damp * speed);
                        body.AddForceAtPosition(transform.up * push * body.mass, origin, ForceMode.Force);
                    }
                }
                wheelDrop[i] = Mathf.Lerp(wheelDrop[i], drop, 1f - Mathf.Exp(-25f * dt));
            }
            Grounded = grounded >= 2;
            body.AddForce(Vector3.down * ExtraGravity, ForceMode.Acceleration);

            Vector3 v = body.linearVelocity;
            float fwd = Vector3.Dot(v, transform.forward);
            float top = PlayerDriving ? handling.topSpeed : handling.aiTopSpeed;
            Vector3 omega = body.angularVelocity;
            if (Grounded)
            {
                Vector3 normal = (groundNormal / grounded).normalized;
                Vector3 nose = Vector3.ProjectOnPlane(transform.forward, normal).normalized;

                // strong pull off the line that tapers toward top speed
                float drive = 0f;
                if (Throttle > 0.01f) drive = Throttle * handling.acceleration * Mathf.Clamp01(1.15f - Mathf.Max(0f, fwd) / top);
                else if (Throttle < -0.01f)
                    drive = fwd > 0.5f ? Throttle * handling.brake : fwd > -handling.reverseSpeed ? Throttle * handling.acceleration * 0.6f : 0f;
                else drive = -fwd * 0.5f;
                if (Handbrake) drive -= fwd * 0.7f;
                body.AddForce(nose * drive, ForceMode.Acceleration);

                // turn by yaw rate: responsive at low speed, calmer near top speed, sharper on the handbrake
                float ratio = Mathf.Clamp01(Mathf.Abs(fwd) / handling.topSpeed);
                float authority = Mathf.Clamp(fwd / 5f, -1f, 1f) * Mathf.Lerp(1f, 0.5f, ratio) * (Handbrake ? 1.35f : 1f);
                float wanted = Steer * handling.turnRate * Mathf.Deg2Rad * authority;
                float yaw = Vector3.Dot(omega, normal);
                body.angularVelocity = omega + normal * (wanted - yaw) * Mathf.Min(1f, handling.steerResponse * dt);

                // tyres: bleed sideways slide and hand part of it back as forward speed, so corners keep momentum
                Vector3 right = Vector3.Cross(normal, nose);
                float slide = Vector3.Dot(v, right);
                float bite = Mathf.Min(1f, (Handbrake ? handling.handbrakeGrip : handling.grip) * dt);
                Vector3 change = -right * slide * bite;
                if (Throttle > 0.1f && fwd < top) change += nose * Mathf.Abs(slide) * bite * 0.6f;
                body.AddForce(change, ForceMode.VelocityChange);
                Sliding = Mathf.Abs(slide) > 4f;
            }
            else
            {
                Sliding = false;
                // in the air: level out gently so jumps land on the wheels
                Vector3 fix = Vector3.Cross(transform.up, Vector3.up);
                body.AddTorque(fix * 6f - new Vector3(omega.x, 0f, omega.z) * 1.5f, ForceMode.Acceleration);
            }

            if (Vector3.Dot(transform.up, Vector3.up) < 0.2f)
            {
                upsideDown += dt;
                if (upsideDown > 1.5f)
                {
                    upsideDown = 0f;
                    Vector3 f = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
                    Place(transform.position + Vector3.up * 1.5f, Quaternion.LookRotation(f.sqrMagnitude > 0.01f ? f : Vector3.forward));
                }
            }
            else upsideDown = 0f;
        }

        public bool Grounded { get; private set; }
        public bool Sliding { get; private set; }

        // ---------------------------------------------------------------- looks: body roll, wheels that steer, spin and hop
        readonly float[] wheelDrop = new float[4];
        readonly Transform[] wheelVisual = new Transform[4];
        Transform shell;
        Vector3 lastVelocity, sway;
        float spin;

        void LateUpdate()
        {
            if (shell == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 local = transform.InverseTransformDirection((body.linearVelocity - lastVelocity) / dt);
            lastVelocity = body.linearVelocity;
            sway = Vector3.Lerp(sway, Vector3.ClampMagnitude(local, 40f), 1f - Mathf.Exp(-6f * dt));
            shell.localRotation = Quaternion.Euler(-sway.z * 0.16f, 0f, sway.x * 0.2f);
            spin = Mathf.Repeat(spin + ForwardSpeed / 0.4f * Mathf.Rad2Deg * dt, 360f);
            for (int i = 0; i < 4; i++)
            {
                if (wheelVisual[i] == null) continue;
                wheelVisual[i].localPosition = wheels[i] + Vector3.up * (0.4f - Mathf.Clamp(wheelDrop[i], -0.2f, 0.2f));
                wheelVisual[i].localRotation = Quaternion.Euler(0f, i < 2 ? Steer * 28f : 0f, 0f) * Quaternion.Euler(spin, 0f, 0f);
            }
        }

        void OnCollisionEnter(Collision c)
        {
            float impact = c.relativeVelocity.magnitude;
            if (impact < 5f) return;
            var hp = c.collider.GetComponentInParent<Health>();
            if (hp != null && !(PlayerDriving && hp.team == Team.Player))
            {
                Vector3 away = c.collider.bounds.center - transform.position;
                away.y = 0f;
                hp.Apply(new DamageInfo
                {
                    amount = impact * (PlayerDriving ? 3.5f : 1.2f),
                    knockback = away.normalized * impact * 0.6f + Vector3.up * 5f,
                    point = c.GetContact(0).point,
                    source = gameObject,
                    team = PlayerDriving ? Team.Player : Team.Neutral,
                    heavy = impact > 9f,
                });
            }
            if (PlayerDriving)
            {
                App.Camera.Shake(Mathf.Clamp01(impact / 35f));
                App.Audio.PlayAt(impact > 12f ? Sfx.Smash : Sfx.Land, c.GetContact(0).point, Mathf.Clamp01(impact / 20f));
            }
        }

        // ---------------------------------------------------------------- placeholder model
        public static Vehicle Create(Vector3 position, Quaternion rotation, Color paint, string name = "Car", Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            var t = go.transform;
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 1.08f, 0f);   // bottom at 0.63 m: only the wheel rays touch the road
            box.size = new Vector3(1.9f, 0.9f, 4.1f);
            box.sharedMaterial = Slick;

            var s = Shapes.Empty(t, "Shell");
            Shapes.Box(s, "Body", new Vector3(0f, 0.8f, 0f), new Vector3(2f, 0.7f, 4.2f), paint, false);
            Shapes.Box(s, "Cabin", new Vector3(0f, 1.4f, -0.3f), new Vector3(1.75f, 0.6f, 2.1f), new Color(0.15f, 0.2f, 0.3f), false);
            Shapes.GlowBox(s, "HeadL", new Vector3(-0.65f, 0.9f, 2.1f), new Vector3(0.4f, 0.2f, 0.05f), new Color(1f, 1f, 0.8f));
            Shapes.GlowBox(s, "HeadR", new Vector3(0.65f, 0.9f, 2.1f), new Vector3(0.4f, 0.2f, 0.05f), new Color(1f, 1f, 0.8f));
            Shapes.GlowBox(s, "Tail", new Vector3(0f, 0.9f, -2.1f), new Vector3(1.6f, 0.12f, 0.05f), Color.red);
            go.AddComponent<Rigidbody>();
            var v = go.AddComponent<Vehicle>();
            v.handling = Resources.Load<CarHandling>("Cars/Default");
            if (v.handling == null) v.handling = CarHandling.Default();
            v.Awake();
            v.shell = s;
            for (int i = 0; i < 4; i++)
            {
                v.wheelVisual[i] = Shapes.Empty(t, "Wheel", wheels[i] + Vector3.up * 0.4f);
                Shapes.Tube(v.wheelVisual[i], "Tyre", Vector3.zero, new Vector3(0.8f, 0.14f, 0.8f), new Color(0.08f, 0.08f, 0.08f)).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                Shapes.Box(v.wheelVisual[i], "Hub", Vector3.zero, new Vector3(0.3f, 0.5f, 0.12f), new Color(0.75f, 0.75f, 0.8f), false);
            }
            return v;
        }

        static PhysicsMaterial slick;
        static PhysicsMaterial Slick => slick != null ? slick
            : (slick = new PhysicsMaterial("CarBody") { dynamicFriction = 0.05f, staticFriction = 0.05f, frictionCombine = PhysicsMaterialCombine.Minimum });
    }
}
