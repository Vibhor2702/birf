using System;
using UnityEngine;

namespace SantaLost
{
    public enum CameraMode { Orbit = 0, Shoulder = 1, FarChase = 2, FirstPerson = 3, TopDown = 4, Fixed = 5 }

    [Serializable]
    public struct CameraModeSettings
    {
        public float distance, height, shoulder, fov, minPitch, maxPitch, followLag;
        public bool autoAlign;      // swing in behind the target when the player stops steering the camera
    }

    /// <summary>
    /// One camera for the whole game, six modes, one shared collision step and one shared shake/hit-stop.
    /// Lives on the App object and drives whatever Camera.main is in the current scene.
    /// Collision rule for every mode: sphere-cast from the target's head to the wanted position and stop short
    /// of the first hit; if that leaves the camera inside the character, the character's renderers are hidden.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // statics are reset by hand: no domain reload
    public sealed class CameraService : MonoBehaviour
    {
        public static readonly CameraModeSettings[] Defaults =
        {
            new CameraModeSettings { distance = 5.5f, height = 0f,   shoulder = 0f,   fov = 62f, minPitch = -30f, maxPitch = 70f, followLag = 0.05f },
            new CameraModeSettings { distance = 2.6f, height = 0.15f, shoulder = 0.75f, fov = 58f, minPitch = -50f, maxPitch = 65f, followLag = 0.02f },
            new CameraModeSettings { distance = 9f,  height = 1.5f, shoulder = 0f,   fov = 64f, minPitch = -10f, maxPitch = 60f, followLag = 0.14f, autoAlign = true },
            new CameraModeSettings { distance = 0f,  height = 0f,   shoulder = 0f,   fov = 75f, minPitch = -80f, maxPitch = 80f, followLag = 0f },
            new CameraModeSettings { distance = 17f, height = 0f,   shoulder = 0f,   fov = 40f, minPitch = 58f,  maxPitch = 58f, followLag = 0.08f },
            new CameraModeSettings { distance = 0f,  height = 0f,   shoulder = 0f,   fov = 55f, minPitch = 0f,   maxPitch = 0f,  followLag = 0f },
        };

        public CameraMode Mode { get; private set; } = CameraMode.Orbit;
        public float Yaw { get; private set; }
        public float Pitch { get; private set; } = 12f;
        public Transform Target { get; private set; }
        public Camera Cam { get; private set; }
        public float TargetHeight { get; private set; } = 1.5f;

        /// <summary>Extra distance multiplier and FOV offset, for aiming or driving.</summary>
        public float DistanceScale = 1f;
        public float FovOffset;

        CameraRules rules;
        Renderer[] targetRenderers = Array.Empty<Renderer>();
        bool targetHidden;
        Vector3 smoothedPivot, pivotVelocity;
        float currentDistance, trauma, hitStopUntil, lastLookTime;
        float baseTimeScale = 1f, rush, roll;
        CharacterMotor targetMotor;

        public event Action<CameraMode> ModeChanged;

        public void SetTarget(Transform target, float headHeight, bool snap = true)
        {
            ShowTarget(true);
            Target = target;
            targetMotor = target != null ? target.GetComponent<CharacterMotor>() : null;
            TargetHeight = headHeight;
            targetRenderers = target != null ? target.GetComponentsInChildren<Renderer>() : Array.Empty<Renderer>();
            if (snap) Snap();
        }

        public void SetRules(CameraRules r)
        {
            rules = r;
            SetMode(r != null ? r.defaultMode : CameraMode.Orbit);
        }

        public bool IsAllowed(CameraMode m) => rules == null ? m != CameraMode.Fixed : rules.Allows(m);

        public void SetMode(CameraMode m)
        {
            if (!IsAllowed(m)) m = rules != null ? rules.defaultMode : CameraMode.Orbit;
            if (m == Mode) return;
            Mode = m;
            ShowTarget(true);
            ModeChanged?.Invoke(m);
        }

        public void CycleMode()
        {
            for (int i = 1; i <= 6; i++)
            {
                var next = (CameraMode)(((int)Mode + i) % 6);
                if (IsAllowed(next)) { SetMode(next); return; }
            }
        }

        /// <summary>Put the camera straight behind the target's facing with no lag.</summary>
        public void Snap()
        {
            if (Target == null) return;
            var motor = Target.GetComponent<CharacterMotor>();
            Vector3 f = motor != null ? motor.Facing : Target.forward;
            Yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            Pitch = Mathf.Clamp(12f, Defaults[(int)Mode].minPitch, Defaults[(int)Mode].maxPitch);
            smoothedPivot = Pivot();
            pivotVelocity = Vector3.zero;
            currentDistance = Defaults[(int)Mode].distance;
        }

        /// <summary>Point the camera along a world heading (degrees) and pitch, e.g. for cutscenes and tests.</summary>
        public void SetAngles(float yaw, float pitch)
        {
            var s = Defaults[(int)Mode];
            Yaw = yaw;
            Pitch = Mathf.Clamp(pitch, s.minPitch, s.maxPitch);
        }

        /// <summary>Trauma-based shake: 0..1 added, squared for the actual offset, decays over about a second.</summary>
        public void Shake(float amount) => trauma = Mathf.Clamp01(trauma + amount);

        /// <summary>Freezes game time briefly for impact. Real time keeps running.</summary>
        public void HitStop(float seconds)
        {
            if (Time.timeScale <= 0f) return;
            if (Time.unscaledTime >= hitStopUntil) baseTimeScale = Time.timeScale;
            hitStopUntil = Mathf.Max(hitStopUntil, Time.unscaledTime + seconds);
            Time.timeScale = 0.05f;
        }

        Vector3 Pivot() => Target.position + Vector3.up * TargetHeight;

        void LateUpdate()
        {
            if (hitStopUntil > 0f && Time.unscaledTime >= hitStopUntil)
            {
                hitStopUntil = 0f;
                if (Time.timeScale > 0f) Time.timeScale = baseTimeScale;
            }

            var main = Camera.main;
            if (main != Cam)
            {
                Cam = main;
                SetRules(FindAnyObjectByType<CameraRules>());
            }
            if (Cam == null || Target == null) return;

            float dt = Time.unscaledDeltaTime;
            var s = Defaults[(int)Mode];
            if (rules != null && rules.TryGetOverride(Mode, out var custom)) s = custom;

            ReadLook(s, dt);
            Vector3 pivot = Pivot();
            // the faster we travel, the more the camera trails, pulls back and banks: speed you can feel
            float pace = TargetSpeed();
            rush = Mathf.Lerp(rush, Mathf.InverseLerp(9f, 30f, pace), 1f - Mathf.Exp(-3f * dt));
            smoothedPivot = s.followLag > 0f
                ? Vector3.SmoothDamp(smoothedPivot, pivot, ref pivotVelocity, Mathf.Lerp(s.followLag, Mathf.Max(s.followLag, 0.13f), rush), Mathf.Infinity, dt)
                : pivot;

            Vector3 position;
            Quaternion rotation;
            switch (Mode)
            {
                case CameraMode.FirstPerson:
                    rotation = Quaternion.Euler(Pitch, Yaw, 0f);
                    position = pivot + rotation * Vector3.forward * 0.25f;
                    ShowTarget(false);
                    break;
                case CameraMode.Fixed:
                    var anchor = rules != null ? rules.NearestAnchor(pivot) : null;
                    if (anchor != null)
                    {
                        position = anchor.position;
                        rotation = Quaternion.Slerp(Cam.transform.rotation, Quaternion.LookRotation(pivot - position), 1f - Mathf.Exp(-6f * dt));
                        ShowTarget(true);
                        break;
                    }
                    goto default;
                default:
                    rotation = Quaternion.Euler(Pitch, Yaw, 0f);
                    Vector3 offset = rotation * new Vector3(s.shoulder, s.height, -s.distance * DistanceScale * (1f + 0.35f * rush));
                    position = Collide(smoothedPivot, offset, dt);
                    ShowTarget(Vector3.Distance(position, pivot) > 0.9f);
                    break;
            }

            float bank = targetMotor != null && targetMotor.State == MotorState.Swinging ? Vector3.Dot(targetMotor.BodyUp, rotation * Vector3.right) * -9f : 0f;
            roll = Mathf.Lerp(roll, bank, 1f - Mathf.Exp(-4f * dt));
            if (Mode != CameraMode.FirstPerson) rotation *= Quaternion.Euler(0f, 0f, roll);
            ApplyShake(ref position, ref rotation, dt);
            Cam.transform.SetPositionAndRotation(position, rotation);
            float speed = TargetSpeed();
            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, s.fov + FovOffset + Mathf.Clamp(speed - 9f, 0f, 20f) * 0.5f, 1f - Mathf.Exp(-5f * dt));
            Cam.nearClipPlane = Mode == CameraMode.FirstPerson ? 0.05f : 0.12f;
        }

        void ReadLook(CameraModeSettings s, float dt)
        {
            Vector2 look = Vector2.zero;
            bool locked = Cursor.lockState == CursorLockMode.Locked || GameInput.UsingGamepad;
            if (App.Input != null && locked && Time.timeScale > 0f) look = App.Input.Look;
            if (look.sqrMagnitude > 0.0001f) lastLookTime = Time.unscaledTime;

            Yaw += look.x;
            Pitch = Mathf.Clamp(Pitch - look.y, s.minPitch, s.maxPitch);

            bool swinging = targetMotor != null && targetMotor.State == MotorState.Swinging;
            bool driving = targetMotor == null;
            if ((s.autoAlign || swinging) && Mode != CameraMode.TopDown && Time.unscaledTime - lastLookTime > (driving ? 0.5f : 0.9f) && TargetSpeed() > 3f)
            {
                Vector3 v = TargetVelocity();
                float want = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
                Yaw = Mathf.LerpAngle(Yaw, want, 1f - Mathf.Exp(-(driving ? 3.5f : 1.6f) * dt));
            }
        }

        /// <summary>Sphere-cast from the pivot toward the wanted spot; snap in at once, ease back out.</summary>
        Vector3 Collide(Vector3 pivot, Vector3 offset, float dt)
        {
            float wanted = offset.magnitude;
            if (wanted < 0.001f) return pivot;
            Vector3 dir = offset / wanted;
            const float radius = 0.3f;

            // first make sure the pivot itself is not inside a ceiling or wall
            Vector3 body = Target.position + Vector3.up * Mathf.Min(1f, TargetHeight * 0.6f);
            if (Physics.SphereCast(body, radius, (pivot - body).normalized, out var up, Vector3.Distance(body, pivot),
                    Layers.WorldMask, QueryTriggerInteraction.Ignore))
                pivot = body + (pivot - body).normalized * Mathf.Max(0f, up.distance - 0.05f);

            float allowed = wanted;
            if (Physics.SphereCast(pivot, radius, dir, out var hit, wanted, Layers.WorldMask, QueryTriggerInteraction.Ignore))
                allowed = Mathf.Max(0.05f, hit.distance - 0.05f);

            currentDistance = allowed < currentDistance ? allowed : Mathf.Lerp(currentDistance, allowed, 1f - Mathf.Exp(-4f * dt));
            return pivot + dir * currentDistance;
        }

        void ApplyShake(ref Vector3 position, ref Quaternion rotation, float dt)
        {
            if (trauma <= 0f) return;
            float scale = App.Save != null ? App.Save.Data.settings.cameraShake : 1f;
            float t = Time.unscaledTime * 25f;
            float k = trauma * trauma * scale;
            rotation *= Quaternion.Euler((Mathf.PerlinNoise(t, 0.1f) - 0.5f) * 6f * k,
                                         (Mathf.PerlinNoise(0.2f, t) - 0.5f) * 6f * k,
                                         (Mathf.PerlinNoise(t, t * 0.3f) - 0.5f) * 8f * k);
            position += rotation * new Vector3(Mathf.PerlinNoise(t, 5f) - 0.5f, Mathf.PerlinNoise(7f, t) - 0.5f, 0f) * 0.35f * k;
            trauma = Mathf.Max(0f, trauma - dt * 1.2f);
        }

        float TargetSpeed() { var v = TargetVelocity(); v.y = 0f; return v.magnitude; }

        Vector3 TargetVelocity()
        {
            if (Target == null) return Vector3.zero;
            var motor = Target.GetComponent<CharacterMotor>();
            if (motor != null) return motor.Velocity;
            var body = Target.GetComponent<Rigidbody>();
            return body != null ? body.linearVelocity : Vector3.zero;
        }

        void ShowTarget(bool show)
        {
            if (show == !targetHidden) return;
            targetHidden = !show;
            foreach (var r in targetRenderers)
                if (r != null) r.forceRenderingOff = !show;
        }
    }
}
