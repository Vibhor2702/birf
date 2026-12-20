using UnityEngine;

namespace SantaChaos
{
    /// <summary>Lobbed/thrown enemy projectile (coal, present bombs). Explodes on contact.</summary>
    public class Projectile : MonoBehaviour
    {
        Vector3 vel;
        float gravity, damage, blast, life = 6f;
        Color color;

        public static Projectile Launch(Transform parent, Vector3 from, Vector3 velocity, float gravity, float damage, float blastRadius, Color c, float size = 0.6f)
        {
            var go = Prim.Make(PrimitiveType.Sphere, parent, "Projectile", from, Vector3.one * size, Palette.Glow(c, 1.5f), false);
            var p = go.AddComponent<Projectile>();
            p.vel = velocity;
            p.gravity = gravity;
            p.damage = damage;
            p.blast = blastRadius;
            p.color = c;
            return p;
        }

        /// <summary>Velocity that lands at 'to' after 'time' seconds.</summary>
        public static Vector3 BallisticVelocity(Vector3 from, Vector3 to, float time, float gravity)
        {
            Vector3 v = (to - from) / time;
            v.y += 0.5f * gravity * time;
            return v;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;
            vel.y -= gravity * dt;
            Vector3 next = transform.position + vel * dt;
            if (Physics.Linecast(transform.position, next, out var hit, Layers.WorldMask, QueryTriggerInteraction.Ignore) &&
                !hit.collider.GetComponentInParent<GrinchBoss>())
            {
                Explode(hit.point);
                return;
            }
            transform.position = next;

            var p = GameManager.I ? GameManager.I.Player : null;
            if (p && Vector3.Distance(p.Center, next) < 1.2f) { Explode(next); return; }
            if (life <= 0f) Destroy(gameObject);
        }

        void Explode(Vector3 at)
        {
            Combat.HitPlayer(at, blast, damage, 10f);
            Combat.AreaHit(at, blast, 0f, 8f, Team.Enemy, gameObject);
            FX.Pop(at, color, blast * 1.5f, 0.3f);
            Destroy(gameObject);
        }
    }

    /// <summary>Expanding ground ring. Jump over it! Hurts the player if grounded when the edge passes.</summary>
    public class ShockwaveRing : MonoBehaviour
    {
        float radius, maxRadius, speed, damage;
        bool hitDone;
        Transform visual;

        public static ShockwaveRing Spawn(Transform parent, Vector3 center, float maxRadius, float speed, float damage, Color c)
        {
            var go = Prim.Empty(parent, "Shockwave", center);
            var s = go.AddComponent<ShockwaveRing>();
            s.maxRadius = maxRadius;
            s.speed = speed;
            s.damage = damage;
            s.visual = Prim.Make(PrimitiveType.Cylinder, go.transform, "RingVis", Vector3.up * 0.3f, new Vector3(1, 0.3f, 1), Palette.Glow(c, 2f), false).transform;
            return s;
        }

        void Update()
        {
            radius += speed * Time.deltaTime;
            visual.localScale = new Vector3(radius * 2f, 0.3f, radius * 2f);
            if (!hitDone)
            {
                var p = GameManager.I ? GameManager.I.Player : null;
                if (p)
                {
                    Vector3 d = p.transform.position - transform.position;
                    float flat = new Vector2(d.x, d.z).magnitude;
                    if (Mathf.Abs(flat - radius) < 0.9f && d.y < 1.2f)
                    {
                        hitDone = p.Health.TakeDamage(damage, new Vector3(d.x, 0, d.z).normalized * 8f + Vector3.up * 8f);
                    }
                }
            }
            if (radius >= maxRadius) Destroy(gameObject);
        }
    }
}
