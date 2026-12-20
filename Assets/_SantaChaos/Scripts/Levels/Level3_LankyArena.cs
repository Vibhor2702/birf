using System.Collections.Generic;
using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// LEVEL 3 — LANKY ARENA. Waves of Lankies pour in from 4 gates. Defeat the target number before
    /// the timer runs out or you lose. Gift #3 drops in the centre when you win.
    /// Tuned per character (see Tuning table) — e.g. Cyber can bring the car and faces more Lankies.
    /// </summary>
    public class Level3_LankyArena : LevelBase
    {
        public float ArenaRadius = 30f;

        struct Tuning { public int Kills; public float EnemyHp, EnemySpeed, Time; public int MaxAlive; }

        static Tuning TuningFor(CharacterType c) => c switch
        {
            CharacterType.LankySpider => new Tuning { Kills = 24, EnemyHp = 50, EnemySpeed = 4.5f, Time = 150, MaxAlive = 8 },
            CharacterType.CyberRunner => new Tuning { Kills = 30, EnemyHp = 60, EnemySpeed = 5f, Time = 150, MaxAlive = 10 },
            CharacterType.KungFuCat => new Tuning { Kills = 26, EnemyHp = 45, EnemySpeed = 5.5f, Time = 140, MaxAlive = 9 },
            _ => new Tuning { Kills = 22, EnemyHp = 80, EnemySpeed = 4.2f, Time = 150, MaxAlive = 8 },
        };

        Tuning tune;
        int kills, spawned;
        float spawnTimer;
        readonly List<EnemyLanky> alive = new List<EnemyLanky>();
        Vector3[] gates;
        bool won;

        public override string Title => "Lanky Arena";
        public override string Objective => won ? "Grab the gift!" : "Defeat the Lankies: " + kills + "/" + tune.Kills;
        public override bool AllowVehicles => true;

        protected override void ApplyAtmosphere() =>
            RetroLook.SetAtmosphere(new Color(0.35f, 0.05f, 0.08f), new Color(0.4f, 0.08f, 0.1f), 0.012f,
                new Color(0.5f, 0.3f, 0.3f), 0.9f, new Color(1f, 0.5f, 0.4f));

        public override void Build()
        {
            tune = TuningFor(Character);
            TimeLimit = tune.Time;
            SpawnPoint = new Vector3(0, 1f, -ArenaRadius * 0.5f);

            var geo = BeginStatic();
            Box("Floor", new Vector3(0, -0.5f, 0), new Vector3(ArenaRadius * 2.6f, 1f, ArenaRadius * 2.6f), new Color(0.45f, 0.38f, 0.3f));
            Prim.Make(PrimitiveType.Cylinder, geo, "Ring", new Vector3(0, 0.01f, 0), new Vector3(ArenaRadius * 2f, 0.01f, ArenaRadius * 2f), Palette.Get(new Color(0.55f, 0.45f, 0.35f)), false);
            int segs = 28;
            gates = new Vector3[4];
            for (int i = 0; i < segs; i++)
            {
                float a = i / (float)segs * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (ArenaRadius + 2f);
                bool gate = i % 7 == 0;
                if (gate) { gates[i / 7] = p * 0.95f; Prim.GlowBox(geo, "Gate", p + Vector3.up * 3f, new Vector3(4f, 6f, 1f), Color.red).transform.rotation = Quaternion.LookRotation(-p); continue; }
                var w = Box("Wall", p + Vector3.up * 4f, new Vector3(7.5f, 8f, 1.5f), new Color(0.55f, 0.52f, 0.5f));
                w.transform.rotation = Quaternion.LookRotation(-p);
                if (i % 2 == 0) Box("Banner", p * 0.97f + Vector3.up * 5f, new Vector3(2f, 4f, 0.1f), i % 4 == 0 ? Color.red : Palette.GiftGold, false)
                    .transform.rotation = Quaternion.LookRotation(-p);
            }
            // invisible lid-less cage so cars / launched players don't leave
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                var b = Prim.Empty(transform, "Bound", new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (ArenaRadius + 4f) + Vector3.up * 20f);
                b.AddComponent<BoxCollider>().size = new Vector3(Mathf.Abs(Mathf.Sin(a)) * 80f + 2f, 40f, Mathf.Abs(Mathf.Cos(a)) * 80f + 2f);
            }
            // cover pillars
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f + 0.3f;
                Box("Pillar", new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * ArenaRadius * 0.55f + Vector3.up * 3f, new Vector3(2.5f, 6f, 2.5f), new Color(0.6f, 0.58f, 0.55f));
            }
            BuildRoot = null;
            StaticBatchingUtility.Combine(geo.gameObject);

            // smashable crates
            for (int i = 0; i < 10; i++)
            {
                var c = Prim.Box(transform, "Crate", new Vector3(Random.Range(-20f, 20f), 0.6f, Random.Range(-20f, 20f)), Vector3.one * 1.2f, Palette.Wood);
                Destructible.Make(c, 20f);
            }
        }

        public override void Begin()
        {
            base.Begin();
            spawnTimer = 3f;
            Hud.SetObjective(Objective);
            if (Character == CharacterType.CyberRunner) Hud.Toast("Cars allowed here. Press F. Go wild.", 3f);
        }

        protected override void Update()
        {
            base.Update();
            if (finished || won) return;

            alive.RemoveAll(e => e == null);
            spawnTimer -= Time.deltaTime;
            // ramp up: start with 3 at a time, +1 for every 3 kills, up to MaxAlive
            int allowed = Mathf.Min(tune.MaxAlive, 3 + kills / 3);
            if (spawnTimer <= 0f && alive.Count < allowed && spawned < tune.Kills + 6)
            {
                spawnTimer = Mathf.Lerp(1.6f, 0.6f, kills / (float)tune.Kills);
                SpawnLanky();
            }

            // candy canes every so often
            if (Random.value < Time.deltaTime / 20f)
                Pickup.HealthPack(transform, new Vector3(Random.Range(-15f, 15f), 1f, Random.Range(-15f, 15f)), 25f);
        }

        void SpawnLanky()
        {
            Vector3 g = gates[Random.Range(0, gates.Length)];
            var e = EnemyLanky.Create(transform, g + Vector3.up * 0.2f, tune.EnemyHp, tune.EnemySpeed * Random.Range(0.85f, 1.15f));
            e.OnKilled = OnLankyKilled;
            alive.Add(e);
            spawned++;
        }

        void OnLankyKilled(EnemyLanky e)
        {
            kills++;
            alive.Remove(e);
            Hud.SetObjective(Objective);
            if (kills >= tune.Kills && !won)
            {
                won = true;
                TimeLimit = 0f;
                Hud.SetTimer(-1f);
                foreach (var a in alive.ToArray()) if (a) a.GetComponent<Health>().TakeDamage(9999f);
                Hud.BigMessage("ARENA CLEARED!", 2f);
                Hud.SetObjective(Objective);
                SpawnGift(new Vector3(0, 1.5f, 0));
            }
        }
    }
}
