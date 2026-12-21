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
            body.centerOfMass = new Vector3(0f, 0.25f, 0f);
            body.linearDamping = 0.05f;
            body.angularDamping = 2.5f;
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

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (PlayerDriving && App.Input != null)
            {
                Steer = App.Input.Steer;
                Throttle = App.Input.Throttle;
                Handbrake = App.Input.HandbrakeHeld;
            }

            int grounded = 0;
            for (int i = 0; i < wheels.Length; i++)
            {
                Vector3 origin = transform.TransformPoint(wheels[i] + Vector3.up * 0.6f);
                if (Physics.Raycast(origin, -transform.up, 0.6f + handling.rideHeight + 0.2f, ~(1 << Layers.Triggers), QueryTriggerInteraction.Ignore))
                    grounded++;
            }

            Vector3 v = body.linearVelocity;
            float fwd = Vector3.Dot(v, transform.forward);
            float top = PlayerDriving ? handling.topSpeed : handling.aiTopSpeed;
            if (grounded >= 2)
            {
                if (Throttle > 0.01f && fwd < top) body.AddForce(transform.forward * Throttle * handling.acceleration, ForceMode.Acceleration);
                else if (Throttle < -0.01f)
                {
                    if (fwd > 0.5f) body.AddForce(-transform.forward * handling.brake * -Throttle, ForceMode.Acceleration);
                    else if (fwd > -handling.reverseSpeed) body.AddForce(transform.forward * Throttle * handling.acceleration * 0.6f, ForceMode.Acceleration);
                }
                else body.AddForce(-transform.forward * fwd * 0.4f, ForceMode.Acceleration);   // rolling resistance

                // steering scales with speed so a parked car cannot spin on the spot; reverses when backing up
                float steerFactor = Mathf.Clamp(fwd / 8f, -1f, 1f);
                body.MoveRotation(body.rotation * Quaternion.Euler(0f, Steer * handling.turnRate * steerFactor * dt, 0f));

                float grip = Handbrake ? handling.handbrakeGrip : handling.grip;
                Vector3 side = transform.right * Vector3.Dot(v, transform.right);
                body.AddForce(-side * grip, ForceMode.Acceleration);
                if (Handbrake) body.AddForce(-transform.forward * fwd * 0.6f, ForceMode.Acceleration);
            }
            body.AddForce(-transform.up * handling.downforce, ForceMode.Acceleration);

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
            box.center = new Vector3(0f, 0.85f, 0f);
            box.size = new Vector3(2f, 1.1f, 4.2f);
            box.sharedMaterial = Slick;

            Shapes.Box(t, "Body", new Vector3(0f, 0.8f, 0f), new Vector3(2f, 0.7f, 4.2f), paint, false);
            Shapes.Box(t, "Cabin", new Vector3(0f, 1.4f, -0.3f), new Vector3(1.75f, 0.6f, 2.1f), new Color(0.15f, 0.2f, 0.3f), false);
            foreach (var w in wheels)
                Shapes.Tube(t, "Wheel", w + Vector3.up * 0.4f, new Vector3(0.8f, 0.14f, 0.8f), new Color(0.08f, 0.08f, 0.08f)).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Shapes.GlowBox(t, "HeadL", new Vector3(-0.65f, 0.9f, 2.1f), new Vector3(0.4f, 0.2f, 0.05f), new Color(1f, 1f, 0.8f));
            Shapes.GlowBox(t, "HeadR", new Vector3(0.65f, 0.9f, 2.1f), new Vector3(0.4f, 0.2f, 0.05f), new Color(1f, 1f, 0.8f));
            Shapes.GlowBox(t, "Tail", new Vector3(0f, 0.9f, -2.1f), new Vector3(1.6f, 0.12f, 0.05f), Color.red);
            go.AddComponent<Rigidbody>();
            var v = go.AddComponent<Vehicle>();
            v.handling = Resources.Load<CarHandling>("Cars/Default");
            if (v.handling == null) v.handling = CarHandling.Default();
            v.Awake();
            return v;
        }

        static PhysicsMaterial slick;
        static PhysicsMaterial Slick => slick != null ? slick
            : (slick = new PhysicsMaterial("CarBody") { dynamicFriction = 0.05f, staticFriction = 0.05f, frictionCombine = PhysicsMaterialCombine.Minimum });
    }
}
