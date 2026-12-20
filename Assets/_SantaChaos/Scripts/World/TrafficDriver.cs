using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// Dumb-but-fine traffic AI: drives a loop of waypoints, brakes for things in front.
    /// Disabled automatically when the player jacks the car.
    /// </summary>
    [RequireComponent(typeof(VehicleController))]
    public class TrafficDriver : MonoBehaviour
    {
        public Vector3[] Loop;
        public float Throttle = 0.6f;

        VehicleController v;
        int index;

        void Awake() { v = GetComponent<VehicleController>(); }

        public void StartNearest()
        {
            float best = float.MaxValue;
            for (int i = 0; i < Loop.Length; i++)
            {
                float d = (Loop[i] - transform.position).sqrMagnitude;
                if (d < best) { best = d; index = (i + 1) % Loop.Length; }
            }
        }

        void Update()
        {
            if (v.HasDriver || Loop == null || Loop.Length < 2) return;

            Vector3 to = Loop[index] - transform.position;
            to.y = 0;
            if (to.magnitude < 6f) index = (index + 1) % Loop.Length;

            float angle = Vector3.SignedAngle(transform.forward, to, Vector3.up);
            float steer = Mathf.Clamp(angle / 35f, -1f, 1f);
            float throttle = Mathf.Abs(angle) > 60f ? Throttle * 0.5f : Throttle;

            Vector3 origin = transform.position + Vector3.up * 0.8f + transform.forward * 2.4f;
            if (Physics.SphereCast(origin, 0.8f, transform.forward, out var hit, 7f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<Health>() || hit.collider.GetComponentInParent<VehicleController>() ||
                    hit.collider.GetComponentInParent<PlayerController>())
                    throttle = 0f;
            }

            v.AIInput = new Vector2(steer, throttle);
        }
    }
}
