using System.Collections;
using UnityEngine;

namespace SantaChaos
{
    /// <summary>Ping-pongs between A and B (world space). PlayerController rides it via FrameDelta.</summary>
    public class MovingPlatform : MonoBehaviour
    {
        public Vector3 A, B;
        public float Period = 4f;
        public float PhaseOffset;
        public Vector3 FrameDelta { get; private set; }
        float t;

        void Start() { t = PhaseOffset * Period; }

        void Update()
        {
            t += Time.deltaTime;
            float k = (1f - Mathf.Cos(t / Period * Mathf.PI * 2f)) * 0.5f;
            Vector3 p = Vector3.Lerp(A, B, k);
            FrameDelta = p - transform.position;
            transform.position = p;
        }
    }

    /// <summary>Shakes, then drops when stood on; comes back after a few seconds.</summary>
    public class CollapsingPlatform : MonoBehaviour
    {
        public float Delay = 0.6f;
        public float RespawnAfter = 4f;
        bool triggered;
        Vector3 home;
        Quaternion homeRot;

        void Awake() { home = transform.position; homeRot = transform.rotation; }

        public void Trigger()
        {
            if (!triggered) StartCoroutine(Collapse());
        }

        IEnumerator Collapse()
        {
            triggered = true;
            for (float t = 0; t < Delay; t += Time.deltaTime)
            {
                transform.position = home + Random.insideUnitSphere * 0.06f;
                yield return null;
            }
            var col = GetComponent<Collider>();
            if (col) col.enabled = false;
            for (float t = 0; t < 1.5f; t += Time.deltaTime)
            {
                transform.position += Vector3.down * 12f * Time.deltaTime;
                yield return null;
            }
            var rend = GetComponent<Renderer>();
            if (rend) rend.enabled = false;
            yield return new WaitForSeconds(RespawnAfter);
            transform.SetPositionAndRotation(home, homeRot);
            if (col) col.enabled = true;
            if (rend) rend.enabled = true;
            triggered = false;
        }
    }

    /// <summary>Launches the player upward/forward on contact (jump pads, speed pads).</summary>
    public class LaunchPad : MonoBehaviour
    {
        public Vector3 LaunchVelocity = new Vector3(0, 20, 0);
        float cd;

        void Update()
        {
            cd -= Time.deltaTime;
            var p = GameManager.I ? GameManager.I.Player : null;
            if (!p || cd > 0f) return;
            Vector3 local = transform.InverseTransformPoint(p.transform.position);
            if (Mathf.Abs(local.x) < 0.5f && Mathf.Abs(local.z) < 0.5f && local.y > -0.2f && local.y < 2f)
            {
                cd = 0.5f;
                p.Velocity = LaunchVelocity;
                FX.Ring(transform.position + Vector3.up * 0.3f, Palette.NeonCyan, 2f);
            }
        }
    }
}
