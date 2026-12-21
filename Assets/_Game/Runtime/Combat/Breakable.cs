using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// A pre-made breakable (lamp, bin, glass, crate, weak wall). When its Health runs out it hides, drops pooled
    /// debris in its own colour and can respawn. Whole buildings never break; only these props do.
    /// Set Health.heavyOnly for walls that only Baby Smash, the car or explosions can break.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class Breakable : MonoBehaviour
    {
        public Color debrisColor = new Color(0.6f, 0.45f, 0.3f);
        public int debrisCount = 6;
        public float respawnAfter = 0f;   // 0 = stays broken

        Health health;
        Renderer[] renderers;
        Collider[] colliders;

        void Awake()
        {
            health = GetComponent<Health>();
            health.team = Team.Neutral;
            renderers = GetComponentsInChildren<Renderer>();
            colliders = GetComponentsInChildren<Collider>();
            health.Died += Break;
        }

        void Break(DamageInfo hit)
        {
            var b = colliders.Length > 0 ? colliders[0].bounds : new Bounds(transform.position, Vector3.one);
            SetVisible(false);
            Vector3 push = hit.knockback * 0.6f;
            Effects.Debris(b.center, b.size, debrisColor, debrisCount, push);
            App.Audio.PlayAt(Sfx.Smash, b.center);
            App.Camera.Shake(Mathf.Clamp(b.size.magnitude * 0.06f, 0.1f, 0.4f));
            if (respawnAfter > 0f) Invoke(nameof(Restore), respawnAfter);
        }

        void Restore()
        {
            health.Revive();
            SetVisible(true);
        }

        void SetVisible(bool on)
        {
            foreach (var r in renderers) r.enabled = on;
            foreach (var c in colliders) c.enabled = on;
        }
    }

    /// <summary>Practice target: takes hits, wobbles, shows the last hit, and heals itself.</summary>
    [RequireComponent(typeof(Health))]
    public sealed class TrainingDummy : MonoBehaviour
    {
        public float LastHit { get; private set; }
        public int Hits { get; private set; }
        Health health;
        float wobble;
        Quaternion rest;

        void Awake()
        {
            health = GetComponent<Health>();
            health.team = Team.Enemy;
            health.Damaged += h => { LastHit = h.amount; Hits++; wobble = Mathf.Min(1f, 0.3f + h.amount / 30f); };
            health.Died += _ => Invoke(nameof(Heal), 1f);
            rest = transform.rotation;
        }

        void Heal() => health.Revive();

        void Update()
        {
            wobble = Mathf.MoveTowards(wobble, 0f, Time.deltaTime * 1.5f);
            transform.rotation = rest * Quaternion.Euler(Mathf.Sin(Time.time * 25f) * 25f * wobble, 0f, 0f);
        }
    }
}
