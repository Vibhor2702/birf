using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// GTA-style over-the-shoulder orbit camera with wall collision, zoom override (aiming / driving)
    /// and screen shake. Click the game window to capture the mouse (needed for WebGL).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ThirdPersonCamera : MonoBehaviour
    {
        public Transform Target;
        public float Distance = 6f;
        public float Height = 1.7f;
        public float Shoulder = 0.6f;
        public float MinPitch = -35f, MaxPitch = 75f;
        public float Pitch = 15f;

        /// <summary>When > 0 overrides Distance (aim zoom, vehicle cam).</summary>
        public float DistanceOverride = -1f;

        public float Yaw { get; private set; }
        public Camera Cam { get; private set; }

        float curDist;
        float shake;
        float baseFov;

        void Awake()
        {
            Cam = GetComponent<Camera>();
            baseFov = Cam.fieldOfView;
        }

        public void SetTarget(Transform t, float targetHeight)
        {
            Target = t;
            Height = targetHeight * 0.85f;
            Distance = 3.5f + targetHeight * 1.3f;
        }

        public void SnapBehind()
        {
            if (!Target) return;
            var pc = Target.GetComponent<PlayerController>();
            Yaw = pc && pc.Visual ? pc.Visual.eulerAngles.y : Target.eulerAngles.y;
            Pitch = 15f;
            curDist = Distance;
            LateUpdate();
        }

        public void Shake(float amount) => shake = Mathf.Max(shake, amount);

        /// <summary>Ray from screen centre, starting in front of the camera (for guns / web aiming).</summary>
        public Ray AimRay => new Ray(transform.position + transform.forward * 0.5f, transform.forward);

        void LateUpdate()
        {
            if (!Target) return;
            var gm = GameManager.I;
            bool active = gm != null && !gm.Paused && (gm.State == GameState.City || gm.State == GameState.InLevel);
            float dt = Time.unscaledDeltaTime;

            if (active)
            {
                if (Cursor.lockState != CursorLockMode.Locked && GameInput.AnyClick) GameManager.SetCursorLocked(true);
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    Vector2 look = GameInput.Look;
                    Yaw += look.x;
                    Pitch = Mathf.Clamp(Pitch - look.y, MinPitch, MaxPitch);
                }
            }

            float dist = DistanceOverride > 0 ? DistanceOverride : Distance;
            Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0);
            Vector3 pivot = Target.position + Vector3.up * Height;
            Vector3 offset = rot * new Vector3(Shoulder, 0, -dist);
            float wanted = offset.magnitude;
            Vector3 dir = offset / Mathf.Max(0.001f, wanted);

            if (Physics.SphereCast(pivot, 0.25f, dir, out var hit, wanted, Layers.WorldMask, QueryTriggerInteraction.Ignore))
                wanted = Mathf.Max(0.4f, hit.distance - 0.1f);

            curDist = wanted < curDist ? wanted : Mathf.Lerp(curDist, wanted, 1f - Mathf.Exp(-6f * dt));
            Vector3 pos = pivot + dir * curDist;

            if (shake > 0f)
            {
                pos += Random.insideUnitSphere * shake * 0.4f;
                shake = Mathf.MoveTowards(shake, 0f, dt * 1.5f);
            }

            transform.SetPositionAndRotation(pos, rot);

            // speed FOV kick
            float speed = 0f;
            var pc = Target.GetComponent<PlayerController>();
            if (pc) speed = pc.HorizontalSpeed;
            else if (Target.TryGetComponent<Rigidbody>(out var rb)) speed = rb.linearVelocity.magnitude;
            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, baseFov + Mathf.Clamp(speed - 8f, 0f, 20f) * 0.6f, 1f - Mathf.Exp(-4f * dt));
        }
    }
}
