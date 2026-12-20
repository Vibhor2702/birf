using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// A glowing portal in the city with a tall sky beam (navigation landmark). Press E nearby to
    /// enter its level. Locked until the previous gift is found; greyed out once its gift is collected.
    /// </summary>
    public class LevelPortal : MonoBehaviour
    {
        public int LevelIndex;
        public float Radius = 4.5f;

        Renderer beam;
        UnityEngine.UI.Text label;
        Color color;

        public static LevelPortal Create(Transform parent, Vector3 pos, int index, Color color)
        {
            var go = Prim.Empty(parent, "Portal_L" + (index + 1), pos);
            var t = go.transform;
            Prim.Cylinder(t, "Pad", new Vector3(0, 0.15f, 0), new Vector3(7f, 0.15f, 7f), Palette.Steel).AddComponent<BoxCollider>();
            Prim.Make(PrimitiveType.Cylinder, t, "PadGlow", new Vector3(0, 0.31f, 0), new Vector3(5.5f, 0.02f, 5.5f), Palette.Glow(color, 1.5f), false);

            var ring = Prim.Empty(t, "Ring", new Vector3(0, 3.5f, 0));
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                var seg = Prim.GlowBox(ring.transform, "seg", new Vector3(Mathf.Cos(a) * 2.6f, Mathf.Sin(a) * 2.6f, 0), new Vector3(0.5f, 0.5f, 0.5f), color);
                seg.transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg);
            }
            ring.AddComponent<Spinner>().Speed = new Vector3(0, 60, 0);

            var p = go.AddComponent<LevelPortal>();
            p.LevelIndex = index;
            p.color = color;
            p.beam = Prim.Make(PrimitiveType.Cylinder, t, "SkyBeam", new Vector3(0, 60f, 0), new Vector3(1.2f, 60f, 1.2f), Palette.Unlit(color), false).GetComponent<Renderer>();
            p.label = UIFactory.WorldLabel(t, "LEVEL " + (index + 1) + "\n" + GameManager.LevelNames[index].ToUpper(), new Vector3(0, 8f, 0), 2.2f, Color.white);
            return p;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || gm.Player == null || gm.State != GameState.City) return;

            bool unlocked = gm.IsLevelUnlocked(LevelIndex);
            bool done = gm.Gifts[LevelIndex];
            beam.sharedMaterial = Palette.Unlit(done ? new Color(0.3f, 0.3f, 0.3f) : unlocked ? color : new Color(0.5f, 0.1f, 0.1f));
            beam.enabled = !done;

            float d = Vector3.Distance(gm.Player.transform.position, transform.position);
            if (d > Radius) return;

            if (!unlocked) gm.Hud.RequestPrompt("LOCKED - find gift #" + LevelIndex + " first");
            else
            {
                gm.Hud.RequestPrompt((done ? "[E] Replay " : "[E] Enter ") + GameManager.LevelNames[LevelIndex]);
                if (GameInput.InteractDown) gm.EnterLevel(LevelIndex);
            }
        }
    }
}
