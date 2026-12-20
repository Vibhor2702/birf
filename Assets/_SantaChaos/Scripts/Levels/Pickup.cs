using System;
using UnityEngine;

namespace SantaChaos
{
    /// <summary>Generic floating collectible (batteries, candy-cane health, keys...). Calls OnCollect once.</summary>
    public class Pickup : MonoBehaviour
    {
        public float Radius = 1.6f;
        public Action OnCollect;
        Vector3 basePos;

        public static Pickup Create(Transform parent, Vector3 pos, Color color, Action onCollect, string label = null)
        {
            var go = Prim.Empty(parent, "Pickup", pos);
            Prim.Make(PrimitiveType.Cylinder, go.transform, "Core", Vector3.zero, new Vector3(0.5f, 0.5f, 0.5f), Palette.Glow(color, 2.5f), false);
            Prim.Box(go.transform, "Cap", Vector3.up * 0.55f, new Vector3(0.3f, 0.15f, 0.3f), Palette.Steel, false);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = 6f;
            light.intensity = 2f;
            if (label != null) UIFactory.WorldLabel(go.transform, label, Vector3.up * 1.4f, 0.8f, color);
            var p = go.AddComponent<Pickup>();
            p.OnCollect = onCollect;
            p.basePos = pos;
            return p;
        }

        /// <summary>Candy cane = heal.</summary>
        public static Pickup HealthPack(Transform parent, Vector3 pos, float amount)
        {
            var p = Create(parent, pos, Palette.SantaRed, () =>
            {
                var pl = GameManager.I.Player;
                pl.Health.Heal(amount);
                GameManager.I.Hud.Toast("+" + amount + " HP (candy cane)");
            });
            return p;
        }

        void Update()
        {
            transform.position = basePos + Vector3.up * Mathf.Sin(Time.time * 3f) * 0.2f;
            transform.Rotate(0, 120f * Time.deltaTime, 0);
            var pl = GameManager.I ? GameManager.I.Player : null;
            if (pl && Vector3.Distance(pl.Center, transform.position) < Radius + pl.Def.Radius)
            {
                FX.Pop(transform.position, Color.white, 2f);
                OnCollect?.Invoke();
                Destroy(gameObject);
            }
        }
    }
}
