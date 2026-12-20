using UnityEngine;

namespace SantaChaos
{
    /// <summary>The lost gift at the end of each level. Touch it = level complete.</summary>
    public class GiftPickup : MonoBehaviour
    {
        public float PickupRadius = 2f;
        public bool Active = true;   // levels can hide/lock it until conditions are met (e.g. boss dead)
        LevelBase level;
        Vector3 basePos;

        static readonly Color[] WrapColors = { Palette.SantaRed, new Color(0.2f, 0.4f, 1f), new Color(0.6f, 0.2f, 1f), Palette.GrinchGreen };

        public static GiftPickup Create(Transform parent, Vector3 pos, LevelBase level)
        {
            var go = Prim.Empty(parent, "Gift", pos);
            BuildGiftMesh(go.transform, Vector3.zero, 1.2f, level ? level.Index : 0);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Palette.GiftGold;
            light.range = 10f;
            light.intensity = 3f;
            var g = go.AddComponent<GiftPickup>();
            g.level = level;
            g.basePos = pos;
            UIFactory.WorldLabel(go.transform, "GIFT", new Vector3(0, 1.8f, 0), 1.2f, Palette.GiftGold);
            return g;
        }

        public static void BuildGiftMesh(Transform parent, Vector3 localPos, float size, int colorIndex)
        {
            var root = Prim.Empty(parent, "GiftMesh", localPos).transform;
            Color wrap = WrapColors[colorIndex % WrapColors.Length];
            Prim.Box(root, "Box", Vector3.zero, Vector3.one * size, wrap, false);
            Prim.GlowBox(root, "RibbonA", Vector3.zero, new Vector3(size * 1.02f, size * 1.02f, size * 0.2f), Palette.GiftGold);
            Prim.GlowBox(root, "RibbonB", Vector3.zero, new Vector3(size * 0.2f, size * 1.02f, size * 1.02f), Palette.GiftGold);
            Prim.GlowBox(root, "Bow", new Vector3(0, size * 0.6f, 0), new Vector3(size * 0.5f, size * 0.2f, size * 0.2f), Palette.GiftGold)
                .transform.localRotation = Quaternion.Euler(0, 45, 0);
        }

        public void SetActive(bool active)
        {
            Active = active;
            gameObject.SetActive(active);
        }

        void Update()
        {
            transform.position = basePos + Vector3.up * Mathf.Sin(Time.time * 2f) * 0.3f;
            transform.Rotate(0, 90f * Time.deltaTime, 0);

            var p = GameManager.I ? GameManager.I.Player : null;
            if (!Active || !p || level == null) return;
            if (Vector3.Distance(p.Center, transform.position) < PickupRadius + p.Def.Radius)
            {
                Active = false;
                FX.Pop(transform.position, Palette.GiftGold, 4f, 0.5f);
                level.Complete();
                gameObject.SetActive(false);
            }
        }
    }
}
