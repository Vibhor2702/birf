using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// Santa, standing in the plaza, waiting for his gifts. Talk to him (E) with all 4 gifts to win.
    /// Collected gifts appear stacked next to him.
    /// </summary>
    public class SantaNPC : MonoBehaviour
    {
        ProceduralAnimator anim;
        Transform giftPile;
        int shownGifts = -1;
        float waveT;

        static readonly string[] Lines =
        {
            "Santa: \"I lost the gifts. Don't ask how. It was a whole thing.\"",
            "Santa: \"The reindeer unionised. I'm on foot now.\"",
            "Santa: \"Find them gifts, chief. No cap.\"",
        };

        public static SantaNPC Create(Transform parent, Vector3 pos)
        {
            var go = Prim.Empty(parent, "Santa", pos);
            var col = go.AddComponent<CapsuleCollider>();
            col.height = 2.4f; col.radius = 0.7f; col.center = Vector3.up * 1.2f;
            var s = go.AddComponent<SantaNPC>();
            s.anim = HumanoidBuilder.Build(go.transform, 2.3f, Palette.SantaRed, Palette.SantaRed, new Color(1f, 0.82f, 0.7f), 0.25f);
            var body = s.anim.Body;
            Prim.Sphere(body, "Belly", new Vector3(0, 1.3f, 0.15f), new Vector3(0.95f, 0.9f, 0.8f), Palette.SantaRed);
            Prim.Box(body, "Belt", new Vector3(0, 1.15f, 0.2f), new Vector3(0.9f, 0.12f, 0.75f), Palette.Black, false);
            Prim.GlowBox(body, "Buckle", new Vector3(0, 1.15f, 0.58f), new Vector3(0.2f, 0.14f, 0.03f), Palette.GiftGold);
            Prim.Sphere(body, "Beard", new Vector3(0, 1.95f, 0.15f), new Vector3(0.5f, 0.45f, 0.3f), Color.white);
            Prim.Cone(body, "Hat", new Vector3(0, 2.2f, 0), 0.25f, 0.6f, Palette.SantaRed);
            Prim.Sphere(body, "Pompom", new Vector3(0, 2.8f, 0), Vector3.one * 0.15f, Color.white);
            s.giftPile = Prim.Empty(go.transform, "GiftPile", new Vector3(1.6f, 0, 0.5f)).transform;
            UIFactory.WorldLabel(go.transform, "SANTA", new Vector3(0, 3.4f, 0), 1.4f, Palette.GiftGold);
            return s;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null) return;

            if (gm.GiftCount != shownGifts)
            {
                shownGifts = gm.GiftCount;
                foreach (Transform c in giftPile) Destroy(c.gameObject);
                for (int i = 0; i < shownGifts; i++) GiftPickup.BuildGiftMesh(giftPile, new Vector3(0, 0.4f + i * 0.75f, 0), 0.7f, i);
            }

            waveT += Time.deltaTime;
            if (anim)
            {
                anim.Tick(0f, true, Time.deltaTime);
                if (anim.RightArm) anim.RightArm.localRotation = Quaternion.Euler(0, 0, 150f + Mathf.Sin(waveT * 6f) * 20f);
            }

            if (gm.Player == null || gm.State != GameState.City) return;
            if (Vector3.Distance(gm.Player.transform.position, transform.position) > 4.5f) return;

            gm.Hud.RequestPrompt(gm.GiftCount >= 4 ? "[E] Give Santa the gifts!" : "[E] Talk to Santa");
            if (GameInput.InteractDown)
            {
                if (gm.GiftCount >= 4) gm.TryDeliverGifts();
                else gm.Hud.Toast(Lines[Random.Range(0, Lines.Length)] + "  (" + gm.GiftCount + "/4 gifts)", 3f);
            }
        }
    }
}
