using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// LEVEL 4 — BOSS FIGHT: THE GRINCH on his mountain-top. Beat him, grab the final gift.
    /// Boss logic lives in GrinchBoss (3 phases). This class only builds the arena and wires the win.
    /// </summary>
    public class Level4_GrinchBoss : LevelBase
    {
        public float ArenaRadius = 32f;
        GrinchBoss boss;
        bool bossDead;

        public override string Title => "Grinch's Lair";
        public override string Objective => bossDead ? "Grab the last gift!" : "Defeat the Grinch!";
        public override bool AllowVehicles => Character == CharacterType.CyberRunner;

        static float BossHpFor(CharacterType c) => c switch
        {
            CharacterType.LankySpider => 700f,
            CharacterType.CyberRunner => 900f,
            CharacterType.KungFuCat => 650f,
            _ => 800f,
        };

        protected override void ApplyAtmosphere() =>
            RetroLook.SetAtmosphere(new Color(0.08f, 0.05f, 0.15f), new Color(0.12f, 0.2f, 0.12f), 0.015f,
                new Color(0.35f, 0.35f, 0.45f), 0.6f, new Color(0.7f, 0.8f, 1f));

        public override void Build()
        {
            SpawnPoint = new Vector3(0, 1f, -ArenaRadius * 0.7f);
            var geo = BeginStatic();
            Box("Plateau", new Vector3(0, -2f, 0), new Vector3(ArenaRadius * 2.4f, 4f, ArenaRadius * 2.4f), new Color(0.85f, 0.92f, 0.9f));
            for (int i = 0; i < 30; i++)
            {
                float a = i / 30f * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (ArenaRadius + 2f);
                float h = Random.Range(4f, 10f);
                Box("Rock", p + Vector3.up * h * 0.5f, new Vector3(7.5f, h, 4f), new Color(0.3f, 0.32f, 0.35f)).transform.rotation = Quaternion.LookRotation(-p);
                if (i % 3 == 0) Prim.Cone(geo, "Pine", p * 1.25f, 3f, 10f, new Color(0.1f, 0.3f, 0.15f));
            }
            // the crooked house in the background
            var house = Box("GrinchHouse", new Vector3(0, 10f, ArenaRadius + 25f), new Vector3(16f, 20f, 12f), new Color(0.35f, 0.25f, 0.3f), false);
            house.transform.rotation = Quaternion.Euler(0, 0, 8f);
            Box("Chimney", new Vector3(5f, 24f, ArenaRadius + 25f), new Vector3(2.5f, 10f, 2.5f), new Color(0.4f, 0.2f, 0.2f), false).transform.rotation = Quaternion.Euler(0, 0, -15f);
            Prim.GlowBox(geo, "HouseWindow", new Vector3(-3f, 12f, ArenaRadius + 18.9f), new Vector3(3f, 3f, 0.2f), Palette.GiftGold);
            // cover: snow piles
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f + 0.6f;
                Prim.Make(PrimitiveType.Sphere, geo, "SnowPile", new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * ArenaRadius * 0.6f,
                    new Vector3(5f, 3f, 5f), Palette.Get(Palette.Snow), true);
            }
            BuildRoot = null;
            StaticBatchingUtility.Combine(geo.gameObject);

            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                var b = Prim.Empty(transform, "Bound", new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (ArenaRadius + 5f) + Vector3.up * 20f);
                b.AddComponent<BoxCollider>().size = new Vector3(Mathf.Abs(Mathf.Sin(a)) * 90f + 2f, 40f, Mathf.Abs(Mathf.Cos(a)) * 90f + 2f);
            }

            // stolen gift piles (smashable decor)
            for (int i = 0; i < 8; i++)
            {
                var g = Prim.Empty(transform, "StolenGift", new Vector3(Random.Range(-20f, 20f), 0.5f, Random.Range(-20f, 20f)));
                GiftPickup.BuildGiftMesh(g.transform, Vector3.zero, 1f, i);
                g.AddComponent<BoxCollider>().size = Vector3.one;
                Destructible.Make(g, 10f);
            }

            boss = GrinchBoss.Create(transform, this, new Vector3(0, 0, 8f), BossHpFor(Character));
            boss.OnDefeated = OnBossDefeated;
        }

        public override void Begin()
        {
            base.Begin();
            Hud.BigMessage("THE GRINCH\n\"Christmas is CANCELLED, bestie.\"", 3f);
        }

        protected override void Update()
        {
            base.Update();
            if (!finished && !bossDead && Random.value < Time.deltaTime / 18f)
                Pickup.HealthPack(transform, new Vector3(Random.Range(-18f, 18f), 1f, Random.Range(-18f, 18f)), 30f);
        }

        void OnBossDefeated()
        {
            bossDead = true;
            Hud.SetBoss(null, 0f);
            Hud.BigMessage("GRINCH DEFEATED!", 2.5f);
            Hud.SetObjective(Objective);
            SpawnGift(new Vector3(0, 1.5f, 0));
        }

        void OnDestroy()
        {
            if (GameManager.I && GameManager.I.Hud) GameManager.I.Hud.SetBoss(null, 0f);
        }
    }
}
