using System;
using System.Collections;
using UnityEngine;

namespace SantaChaos
{
    public enum Team { Player, Enemy, Neutral }

    /// <summary>
    /// Generic hit points for anything that can be hurt: player, enemies, NPCs, boss, targets.
    /// Knockback is passed through the event so each owner reacts its own way.
    /// </summary>
    public class Health : MonoBehaviour
    {
        public Team Team = Team.Neutral;
        public float Max = 100f;
        public float Current { get; private set; }
        public bool Invulnerable;
        public float InvulnAfterHit = 0f;   // i-frames (player uses ~0.5s)
        public bool IsDead { get; private set; }
        public float Fraction => Max <= 0 ? 0 : Current / Max;

        public event Action<float, Vector3> OnDamaged;   // amount, knockback
        public event Action OnDied;

        float invulnUntil;
        Renderer[] flashRenderers;

        void Awake()
        {
            Current = Max;
        }

        public void SetMax(float max)
        {
            Max = max;
            Current = max;
            IsDead = false;
        }

        public void ResetFull()
        {
            Current = Max;
            IsDead = false;
        }

        public void Heal(float amount) => Current = Mathf.Min(Max, Current + amount);

        public bool TakeDamage(float amount, Vector3 knockback = default)
        {
            if (IsDead || Invulnerable || Time.time < invulnUntil || amount <= 0f) return false;
            Current -= amount;
            invulnUntil = Time.time + InvulnAfterHit;
            OnDamaged?.Invoke(amount, knockback);
            if (!flashing && isActiveAndEnabled) StartCoroutine(Flash());
            if (Current <= 0f)
            {
                Current = 0f;
                IsDead = true;
                OnDied?.Invoke();
            }
            return true;
        }

        bool flashing;

        IEnumerator Flash()
        {
            flashing = true;
            if (flashRenderers == null) flashRenderers = GetComponentsInChildren<Renderer>();
            var red = Palette.Glow(Color.red, 1.5f);
            var originals = new Material[flashRenderers.Length];
            for (int i = 0; i < flashRenderers.Length; i++)
            {
                if (!flashRenderers[i]) continue;
                originals[i] = flashRenderers[i].sharedMaterial;
                if (!(flashRenderers[i] is LineRenderer) && !(flashRenderers[i] is TrailRenderer))
                    flashRenderers[i].sharedMaterial = red;
            }
            yield return new WaitForSeconds(0.08f);
            for (int i = 0; i < flashRenderers.Length; i++)
                if (flashRenderers[i] && originals[i]) flashRenderers[i].sharedMaterial = originals[i];
            flashing = false;
        }

        /// <summary>Call if child renderers change (e.g. after building visuals late).</summary>
        public void RefreshRenderers() => flashRenderers = null;
    }
}
