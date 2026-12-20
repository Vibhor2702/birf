using System.Collections.Generic;
using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// Shared attack helpers so every character/enemy hits things the same way:
    /// Health takes damage, loose Rigidbodies get shoved, Destructibles break.
    /// </summary>
    public static class Combat
    {
        static readonly Collider[] buffer = new Collider[64];
        static readonly HashSet<Object> seen = new HashSet<Object>();

        /// <summary>Melee / area hit. Returns how many Health components were damaged.</summary>
        public static int AreaHit(Vector3 center, float radius, float damage, float knockForce, Team attackerTeam,
            GameObject attacker, float upward = 0.3f)
        {
            int n = Physics.OverlapSphereNonAlloc(center, radius, buffer, ~0, QueryTriggerInteraction.Ignore);
            int hits = 0;
            seen.Clear();
            for (int i = 0; i < n; i++)
            {
                var col = buffer[i];
                if (attacker && col.transform.IsChildOf(attacker.transform)) continue;

                Vector3 dir = col.bounds.center - center;
                dir.y = 0;
                dir = (dir.sqrMagnitude < 0.01f ? (attacker ? attacker.transform.forward : Vector3.forward) : dir.normalized);
                Vector3 knock = (dir + Vector3.up * upward) * knockForce;

                var hp = col.GetComponentInParent<Health>();
                if (hp && hp.Team != attackerTeam && seen.Add(hp))
                {
                    if (hp.TakeDamage(damage, knock)) hits++;
                    continue;
                }

                var d = col.GetComponentInParent<Destructible>();
                if (d && seen.Add(d)) { d.Knock(knock * 1.5f); continue; }

                var rb = col.attachedRigidbody;
                if (rb && !rb.isKinematic && seen.Add(rb)) rb.AddForce(knock * 1.5f, ForceMode.Impulse);
            }
            return hits;
        }

        /// <summary>Hitscan shot. Returns true if something was hit.</summary>
        public static bool Shoot(Ray ray, float range, float damage, float knockForce, Team attackerTeam, out RaycastHit hit)
        {
            if (!Physics.Raycast(ray, out hit, range, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return false;
            Vector3 knock = ray.direction * knockForce;
            var hp = hit.collider.GetComponentInParent<Health>();
            if (hp && hp.Team != attackerTeam) hp.TakeDamage(damage, knock);
            else
            {
                var d = hit.collider.GetComponentInParent<Destructible>();
                if (d) d.Knock(knock);
                else if (hit.rigidbody && !hit.rigidbody.isKinematic) hit.rigidbody.AddForceAtPosition(knock, hit.point, ForceMode.Impulse);
            }
            return true;
        }

        /// <summary>Damage the player if within radius (used by enemies, boss, hazards).</summary>
        public static bool HitPlayer(Vector3 center, float radius, float damage, float knockForce)
        {
            var gm = GameManager.I;
            if (gm == null || gm.Player == null) return false;
            Vector3 p = gm.Player.transform.position + Vector3.up * gm.Player.Def.Height * 0.5f;
            if ((p - center).sqrMagnitude > radius * radius) return false;
            Vector3 dir = p - center; dir.y = 0;
            dir = dir.sqrMagnitude < 0.01f ? Vector3.forward : dir.normalized;
            return gm.Player.Health.TakeDamage(damage, (dir + Vector3.up * 0.5f) * knockForce);
        }
    }
}
