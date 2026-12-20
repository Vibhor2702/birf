using System.Collections.Generic;
using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// Arcade car: Rigidbody + box collider, driven by the player (Cyber Runner) or by a TrafficDriver.
    /// W/S throttle, A/D steer, Space handbrake. Rams damage anything with Health and smash Destructibles.
    /// Flips itself back over after 2s upside-down.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class VehicleController : MonoBehaviour
    {
        public static readonly List<VehicleController> All = new List<VehicleController>();

        public float MaxSpeed = 32f;
        public float AIMaxSpeed = 11f;
        public float Accel = 26f;
        public float TurnRate = 110f;
        public float Grip = 7f;

        public bool HasDriver { get; private set; }
        public Vector2 AIInput;
        public float Speed => rb ? rb.linearVelocity.magnitude : 0f;

        Rigidbody rb;
        float flipTimer;
        static PhysicsMaterial slick;

        void Awake() { rb = GetComponent<Rigidbody>(); }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public static VehicleController Create(Transform parent, Vector3 pos, Quaternion rot, Color color, string name = "Car")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            var t = go.transform;

            if (slick == null)
                slick = new PhysicsMaterial("CarSlick") { dynamicFriction = 0.05f, staticFriction = 0.05f, frictionCombine = PhysicsMaterialCombine.Minimum };

            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 0.75f, 0);
            box.size = new Vector3(2f, 1.1f, 4.2f);
            box.sharedMaterial = slick;

            Prim.Box(t, "Body", new Vector3(0, 0.7f, 0), new Vector3(2f, 0.7f, 4.2f), color, false);
            Prim.Box(t, "Cabin", new Vector3(0, 1.3f, -0.3f), new Vector3(1.75f, 0.6f, 2.1f), new Color(0.15f, 0.2f, 0.3f), false);
            Prim.Box(t, "Stripe", new Vector3(0, 1.06f, 0.9f), new Vector3(0.4f, 0.02f, 2.2f), Color.white, false);
            foreach (var x in new[] { -0.95f, 0.95f })
                foreach (var z in new[] { -1.35f, 1.35f })
                {
                    var w = Prim.Cylinder(t, "Wheel", new Vector3(x, 0.4f, z), new Vector3(0.8f, 0.15f, 0.8f), Palette.Black);
                    w.transform.localRotation = Quaternion.Euler(0, 0, 90);
                }
            Prim.GlowBox(t, "HeadL", new Vector3(-0.65f, 0.8f, 2.1f), new Vector3(0.4f, 0.2f, 0.05f), new Color(1f, 1f, 0.8f));
            Prim.GlowBox(t, "HeadR", new Vector3(0.65f, 0.8f, 2.1f), new Vector3(0.4f, 0.2f, 0.05f), new Color(1f, 1f, 0.8f));
            Prim.GlowBox(t, "TailL", new Vector3(-0.65f, 0.8f, -2.1f), new Vector3(0.4f, 0.15f, 0.05f), Color.red);
            Prim.GlowBox(t, "TailR", new Vector3(0.65f, 0.8f, -2.1f), new Vector3(0.4f, 0.15f, 0.05f), Color.red);

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 1000f;
            rb.centerOfMass = new Vector3(0, 0.3f, 0);
            rb.linearDamping = 0.1f;
            rb.angularDamping = 3f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            return go.AddComponent<VehicleController>();
        }

        public void SetDriver(bool hasDriver)
        {
            HasDriver = hasDriver;
            Prim.SetLayerRecursive(gameObject, hasDriver ? Layers.Player : Layers.Default);
            var td = GetComponent<TrafficDriver>();
            if (td) td.enabled = !hasDriver;
            AIInput = Vector2.zero;
        }

        public void ResetTo(Vector3 pos, Quaternion rot)
        {
            rb.position = pos;
            rb.rotation = rot;
            transform.SetPositionAndRotation(pos, rot);
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Vector2 input = HasDriver ? GameInput.Move : AIInput;
            bool brake = HasDriver && GameInput.JumpHeld;
            float max = HasDriver ? MaxSpeed : AIMaxSpeed;

            bool grounded = Physics.Raycast(transform.position + transform.up * 0.5f, -transform.up, 0.8f, ~0, QueryTriggerInteraction.Ignore);
            Vector3 v = rb.linearVelocity;
            float fwd = Vector3.Dot(v, transform.forward);

            if (grounded)
            {
                if ((input.y > 0 && fwd < max) || (input.y < 0 && fwd > -max * 0.4f))
                    rb.AddForce(transform.forward * input.y * Accel, ForceMode.Acceleration);

                float steer = input.x * TurnRate * Mathf.Clamp(fwd / 6f, -1f, 1f);
                rb.MoveRotation(rb.rotation * Quaternion.Euler(0, steer * dt, 0));

                Vector3 side = transform.right * Vector3.Dot(v, transform.right);
                rb.AddForce(-side * (brake ? 1.2f : Grip), ForceMode.Acceleration);
                if (brake) rb.AddForce(-transform.forward * fwd * 1.5f, ForceMode.Acceleration);
                if (Mathf.Abs(input.y) < 0.05f) rb.AddForce(-transform.forward * fwd * 0.6f, ForceMode.Acceleration);
            }
            rb.AddForce(Vector3.down * 10f, ForceMode.Acceleration);

            if (Vector3.Dot(transform.up, Vector3.up) < 0.3f)
            {
                flipTimer += dt;
                if (flipTimer > 2f)
                {
                    flipTimer = 0f;
                    Vector3 f = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
                    if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
                    ResetTo(transform.position + Vector3.up * 1.5f, Quaternion.LookRotation(f));
                }
            }
            else flipTimer = 0f;
        }

        void OnCollisionEnter(Collision c)
        {
            float impact = c.relativeVelocity.magnitude;
            if (impact < 5f) return;

            var hp = c.collider.GetComponentInParent<Health>();
            if (hp && !(HasDriver && hp.Team == Team.Player))
            {
                Vector3 dir = c.collider.transform.position - transform.position;
                dir.y = 0;
                dir = dir.normalized;
                hp.TakeDamage(impact * (HasDriver ? 4f : 1.5f), dir * impact * 0.5f + Vector3.up * 4f);
            }

            if (HasDriver && impact > 8f && GameManager.I && GameManager.I.Cam)
                GameManager.I.Cam.Shake(Mathf.Min(0.6f, impact / 40f));
        }
    }
}
