using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// Code-driven "animation" for primitive characters: limb swing while walking, bob, punch pose.
    /// Swap for an Animator once you have real rigged models; only PlayerController/abilities call this.
    /// Limbs are pivots (empty transforms at the shoulder/hip) so rotating them swings the mesh.
    /// </summary>
    public class ProceduralAnimator : MonoBehaviour
    {
        public Transform Body;          // bobbing root
        public Transform LeftArm, RightArm, LeftLeg, RightLeg;
        public float SwingAngle = 45f;
        public float StepRate = 9f;
        public Vector3 ArmRestEuler = Vector3.zero;   // e.g. hulk arms hang outward

        float phase;
        float punchL, punchR;
        float spin;
        Vector3 bodyBase;

        void Awake()
        {
            if (Body) bodyBase = Body.localPosition;
        }

        public void Punch(bool right) { if (right) punchR = 1f; else punchL = 1f; }
        public void Spin(float turns = 1f) { spin = 360f * turns; }

        public void Tick(float speed01, bool grounded, float dt)
        {
            phase += dt * StepRate * Mathf.Lerp(0.6f, 1.6f, speed01);
            float s = Mathf.Sin(phase) * SwingAngle * Mathf.Clamp01(speed01 * 2f);
            if (!grounded) s = 0f;

            punchL = Mathf.MoveTowards(punchL, 0f, dt * 5f);
            punchR = Mathf.MoveTowards(punchR, 0f, dt * 5f);

            float airArms = grounded ? 0f : -60f;
            if (LeftArm) LeftArm.localRotation = Quaternion.Euler(ArmRestEuler.x + s + airArms - punchL * 90f, ArmRestEuler.y, -ArmRestEuler.z);
            if (RightArm) RightArm.localRotation = Quaternion.Euler(ArmRestEuler.x - s + airArms - punchR * 90f, -ArmRestEuler.y, ArmRestEuler.z);
            if (LeftLeg) LeftLeg.localRotation = Quaternion.Euler(grounded ? -s : -30f, 0, 0);
            if (RightLeg) RightLeg.localRotation = Quaternion.Euler(grounded ? s : 20f, 0, 0);

            if (Body)
            {
                float bob = grounded ? Mathf.Abs(Mathf.Sin(phase)) * 0.08f * Mathf.Clamp01(speed01 * 2f) : 0f;
                Body.localPosition = bodyBase + Vector3.up * bob;
                if (spin > 0f)
                {
                    float step = Mathf.Min(spin, 1440f * dt);
                    spin -= step;
                    Body.Rotate(0, step, 0, Space.Self);
                }
                else Body.localRotation = Quaternion.Slerp(Body.localRotation, Quaternion.identity, 1f - Mathf.Exp(-12f * dt));
            }
        }
    }
}
