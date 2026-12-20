using System.Collections;
using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// Props that sit still until something hits them hard (car, punch, sprinting Baby Smash),
    /// then become physics objects and fly. Despawn after a while to keep WebGL happy.
    /// </summary>
    public class Destructible : MonoBehaviour
    {
        public float BreakSpeed = 6f;
        public bool Despawn = true;
        public float DespawnAfter = 15f;
        public bool Broken { get; private set; }

        Rigidbody rb;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            if (!rb) rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
        }

        public Destructible SetMass(float mass)
        {
            rb.mass = mass;
            return this;
        }

        public void Knock(Vector3 velocity)
        {
            if (!Broken)
            {
                Broken = true;
                rb.isKinematic = false;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                FX.Pop(transform.position + Vector3.up * 0.5f, Color.white, 1.2f, 0.2f);
                if (Despawn) StartCoroutine(DespawnRoutine());
            }
            rb.AddForce(velocity, ForceMode.VelocityChange);
            rb.AddTorque(Random.insideUnitSphere * velocity.magnitude * 0.5f, ForceMode.VelocityChange);
        }

        void OnCollisionEnter(Collision c)
        {
            if (Broken || c.rigidbody == null || c.rigidbody.isKinematic) return;
            if (c.relativeVelocity.magnitude > BreakSpeed) Knock(-c.relativeVelocity * 0.6f + Vector3.up * 3f);
        }

        IEnumerator DespawnRoutine()
        {
            yield return new WaitForSeconds(DespawnAfter);
            Vector3 s = transform.localScale;
            for (float t = 0; t < 1f; t += Time.deltaTime * 2f)
            {
                transform.localScale = s * (1f - t);
                yield return null;
            }
            Destroy(gameObject);
        }

        // ---- factory helpers ----
        public static Destructible Make(GameObject go, float mass)
        {
            var d = go.AddComponent<Destructible>();
            d.SetMass(mass);
            return d;
        }
    }
}
