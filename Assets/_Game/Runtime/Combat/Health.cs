using System;
using UnityEngine;

namespace SantaLost
{
    public enum Team { Player, Enemy, Neutral }

    /// <summary>Everything a hit carries. One struct for melee, bullets, cars, explosions and shockwaves.</summary>
    public struct DamageInfo
    {
        public float amount;
        public Vector3 knockback;     // velocity change for the victim
        public Vector3 point;
        public GameObject source;
        public Team team;
        public bool heavy;            // smashes things that ignore light hits (Baby Smash, cars, explosions)
        public float stunSeconds;
    }

    /// <summary>
    /// Hit points for anything that can be hurt: player, enemies, pedestrians, the boss, breakables, targets.
    /// Convention: the Health component sits on the object's root, next to its colliders' Rigidbody (if any);
    /// hitboxes find it with GetComponentInParent. Teams never damage themselves.
    /// </summary>
    public sealed class Health : MonoBehaviour
    {
        public Team team = Team.Neutral;
        public float max = 100f;
        [Tooltip("Hits below this are ignored (e.g. 25 for walls only Baby Smash or a car can break).")]
        public float minimumHit;
        public bool heavyOnly;
        public float invulnerableAfterHit;

        public float Current { get; private set; }
        public bool IsDead { get; private set; }
        public bool Invulnerable { get; set; }
        public float Fraction => max <= 0f ? 0f : Current / max;

        public event Action<DamageInfo> Damaged;
        public event Action<DamageInfo> Died;

        float invulnerableUntil;

        void Awake() => Current = max;

        public void SetMax(float value, bool refill = true)
        {
            max = value;
            if (refill) Revive();
        }

        public void Revive()
        {
            Current = max;
            IsDead = false;
        }

        public void Heal(float amount)
        {
            if (!IsDead) Current = Mathf.Min(max, Current + amount);
        }

        /// <summary>Returns true if the hit landed.</summary>
        public bool Apply(DamageInfo hit)
        {
            if (IsDead || Invulnerable || Time.time < invulnerableUntil) return false;
            if (hit.team == team && team != Team.Neutral) return false;
            if (hit.amount < minimumHit || (heavyOnly && !hit.heavy)) return false;

            if (team == Team.Player)
            {
                if (DebugMenu.GodMode) return false;
                if (App.Difficulty != null) hit.amount *= App.Difficulty.Profile.damageTaken;
            }

            Current = Mathf.Max(0f, Current - hit.amount);
            invulnerableUntil = Time.time + invulnerableAfterHit;
            Damaged?.Invoke(hit);
            if (Current <= 0f)
            {
                IsDead = true;
                Died?.Invoke(hit);
            }
            return true;
        }
    }
}
