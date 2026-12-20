using System;
using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// "Lanky" — tall, noodly, grey, glowing eyes, long arms. Chases the player and slaps.
    /// Rigidbody-based so cars, punches and explosions throw them around.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class EnemyLanky : MonoBehaviour
    {
        public float Speed = 4.5f;
        public float AttackRange = 2.4f;
        public float Damage = 8f;
        public float AttackCooldown = 1.5f;
        public Action<EnemyLanky> OnKilled;

        Rigidbody rb;
        Health hp;
        ProceduralAnimator anim;
        float attackCd, stun;
        bool dead;

        public static EnemyLanky Create(Transform parent, Vector3 pos, float maxHp, float speed)
        {
            var go = new GameObject("Lanky");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var col = go.AddComponent<CapsuleCollider>();
            col.height = 3.2f; col.radius = 0.45f; col.center = Vector3.up * 1.6f;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 70f;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            var hp = go.AddComponent<Health>();
            hp.Team = Team.Enemy;
            hp.SetMax(maxHp);

            var e = go.AddComponent<EnemyLanky>();
            e.Speed = speed;
            // pale + bright so they read against dark arenas
            Color skin = new Color(0.92f, 0.92f, 0.95f);
            e.anim = HumanoidBuilder.Build(go.transform, 3.2f, new Color(0.85f, 0.85f, 0.9f), new Color(0.55f, 0.55f, 0.65f), skin, 0.1f);
            e.anim.LeftArm.localScale = new Vector3(1, 1.7f, 1);
            e.anim.RightArm.localScale = new Vector3(1, 1.7f, 1);
            e.anim.ArmRestEuler = new Vector3(-20f, 0, 8f);
            float headY = 3.2f / 1.8f * 1.45f + 0.2f * 3.2f / 1.8f;
            Prim.GlowBox(e.anim.Body, "EyeGlowL", new Vector3(-0.12f, headY + 0.07f, 0.28f), new Vector3(0.16f, 0.1f, 0.06f), Color.red);
            Prim.GlowBox(e.anim.Body, "EyeGlowR", new Vector3(0.12f, headY + 0.07f, 0.28f), new Vector3(0.16f, 0.1f, 0.06f), Color.red);
            Prim.Box(e.anim.Body, "Grin", new Vector3(0, headY - 0.1f, 0.3f), new Vector3(0.3f, 0.04f, 0.04f), Palette.Black, false);
            return e;
        }

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            hp = GetComponent<Health>();
            hp.OnDamaged += (amount, knock) =>
            {
                rb.AddForce(knock * 0.6f, ForceMode.VelocityChange);
                stun = 0.35f;
            };
            hp.OnDied += Die;
        }

        void FixedUpdate()
        {
            if (dead) return;
            float dt = Time.fixedDeltaTime;
            var p = GameManager.I ? GameManager.I.Player : null;
            if (!p) return;
            attackCd -= dt;
            stun -= dt;
            if (stun > 0f) return;

            Vector3 to = p.transform.position - transform.position;
            to.y = 0;
            float d = to.magnitude;
            Vector3 dir = d > 0.01f ? to / d : transform.forward;

            Vector3 hv = d > AttackRange * 0.7f ? dir * Speed : Vector3.zero;
            rb.linearVelocity = new Vector3(hv.x, rb.linearVelocity.y, hv.z);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, Quaternion.LookRotation(dir), 10f * dt));

            if (d < AttackRange && attackCd <= 0f)
            {
                attackCd = AttackCooldown;
                anim.Punch(UnityEngine.Random.value > 0.5f);
                Combat.HitPlayer(transform.position + dir * 1.2f + Vector3.up * 1.5f, AttackRange, Damage, 7f);
            }
        }

        void Update()
        {
            if (anim && !dead) anim.Tick(rb.linearVelocity.magnitude / 8f, true, Time.deltaTime);
        }

        void Die()
        {
            if (dead) return;
            dead = true;
            rb.constraints = RigidbodyConstraints.None;
            rb.AddForce(Vector3.up * 4f + UnityEngine.Random.insideUnitSphere * 3f, ForceMode.VelocityChange);
            rb.AddTorque(UnityEngine.Random.insideUnitSphere * 6f, ForceMode.VelocityChange);
            FX.Pop(transform.position + Vector3.up * 1.5f, Color.red, 2f);
            OnKilled?.Invoke(this);
            Destroy(gameObject, 2.5f);
        }
    }
}
