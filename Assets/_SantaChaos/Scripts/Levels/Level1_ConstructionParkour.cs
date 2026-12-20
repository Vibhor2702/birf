using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// LEVEL 1 — CONSTRUCTION SITE PARKOUR. Reach gift #1 at the top/end of the site.
    /// The course is different per character so each plays to its strengths:
    ///   Spider : swing between overhead crane beams over a pit, then climb a tower.
    ///   Cyber  : car-jump ramps over gaps, shoot targets to drop drawbridges.
    ///   Cat    : long, fast obstacle run — narrow beams, double-jump gaps, moving & collapsing planks, speed pads.
    ///   Hulk   : vertical climb — huge ledges that need charged super-jumps, crate barricades to smash.
    /// Fall in the pit = back to last checkpoint.
    /// </summary>
    public class Level1_ConstructionParkour : LevelBase
    {
        public override string Title => "Construction Site";
        public override string Objective => Character switch
        {
            CharacterType.LankySpider => "Swing across the site (hold RMB on the beams) and climb to the gift",
            CharacterType.CyberRunner => "Drive (F) and jump the gaps. Shoot the targets to drop the bridges",
            CharacterType.KungFuCat => "Speed-run the beams. Double jump the gaps!",
            _ => "Super-jump (hold Space) up the tower. Smash the barricades",
        };
        public override bool AllowVehicles => Character == CharacterType.CyberRunner;

        static readonly Color Beam = Palette.Steel;
        static readonly Color Plank = Palette.Wood;
        static readonly Color Hazard = Palette.HazardOrange;

        protected override void ApplyAtmosphere() =>
            RetroLook.SetAtmosphere(new Color(1f, 0.6f, 0.45f), new Color(1f, 0.7f, 0.55f), 0.008f,
                new Color(0.6f, 0.5f, 0.5f), 1f, new Color(1f, 0.75f, 0.55f));

        public override void Build()
        {
            KillY = -20f;
            SpawnPoint = new Vector3(0, 1.2f, 0);
            Box("StartPad", new Vector3(0, -0.5f, 0), new Vector3(14, 1, 14), Hazard);
            BuildBackdrop();

            switch (Character)
            {
                case CharacterType.LankySpider: BuildSpiderCourse(); break;
                case CharacterType.CyberRunner: BuildCyberCourse(); break;
                case CharacterType.KungFuCat: BuildCatCourse(); break;
                default: BuildHulkCourse(); break;
            }
        }

        // Half-built skyscraper skeletons around the course (decoration + swing anchors).
        void BuildBackdrop()
        {
            Box("PitFloor", new Vector3(0, -30, 120), new Vector3(400, 1, 400), new Color(0.3f, 0.25f, 0.2f));
            for (int i = 0; i < 8; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                Vector3 b = new Vector3(side * Random.Range(35f, 60f), -30f, i * 30f);
                float h = Random.Range(40f, 80f);
                for (int c = 0; c < 4; c++)
                {
                    Vector3 off = new Vector3((c % 2) * 10f - 5f, 0, (c / 2) * 10f - 5f);
                    Box("SkelCol", b + off + Vector3.up * h * 0.5f, new Vector3(0.8f, h, 0.8f), Beam);
                }
                for (float y = 10; y < h; y += 10)
                    Box("SkelFloor", b + Vector3.up * y, new Vector3(11f, 0.5f, 11f), Plank);
            }
        }

        // ------------------------------------------------------------------ SPIDER
        void BuildSpiderCourse()
        {
            float beamY = 26f;
            // overhead crane beams to swing from, over a pit
            for (int i = 0; i < 9; i++)
            {
                float z = 18f + i * 16f;
                float x = Mathf.Sin(i * 1.3f) * 8f;
                Box("SwingBeam", new Vector3(x, beamY + (i % 3) * 3f, z), new Vector3(16f, 1f, 1f), Hazard);
                Box("BeamPost", new Vector3(x - 8f, beamY * 0.5f - 15f, z), new Vector3(1f, beamY + 30f, 1f), Beam);
            }
            // rest platforms
            Plat(new Vector3(4, 8, 60), new Vector3(6, 1, 6), true);
            Plat(new Vector3(-6, 12, 112), new Vector3(6, 1, 6), true);
            // end tower: climb to the top
            Box("EndTower", new Vector3(0, 10f, 175f), new Vector3(12f, 60f, 12f), Beam);
            Plat(new Vector3(0, 40.5f, 175f), new Vector3(12, 1, 12), true);
            SpawnGift(new Vector3(0, 42.5f, 175f));
            Hud.Toast("TIP: aim at the orange beams and HOLD right mouse to swing");
        }

        // ------------------------------------------------------------------ CYBER
        void BuildCyberCourse()
        {
            float w = 12f;
            Box("Road1", new Vector3(0, -0.5f, 30), new Vector3(w, 1, 50), Palette.Asphalt);
            Ramp(new Vector3(0, 0, 58), 4f);
            // gap 1
            Box("Road2", new Vector3(0, 3.5f, 100), new Vector3(w, 1, 50), Palette.Asphalt);
            AddCheckpoint(new Vector3(0, 4.1f, 80));
            // drawbridge 1 (shoot target)
            Drawbridge(new Vector3(0, 3.5f, 125f), w, new Vector3(9f, 7f, 118f));
            Box("Road3", new Vector3(0, 3.5f, 165), new Vector3(w, 1, 60), Palette.Asphalt);
            AddCheckpoint(new Vector3(0, 4.1f, 145));
            Ramp(new Vector3(0, 4f, 197), 4f);
            // gap 2 (bigger)
            Box("Road4", new Vector3(0, 6.5f, 240), new Vector3(w, 1, 40), Palette.Asphalt);
            AddCheckpoint(new Vector3(0, 7.1f, 230));
            Drawbridge(new Vector3(0, 6.5f, 270f), w, new Vector3(-9f, 10f, 262f));
            Box("Road5", new Vector3(0, 6.5f, 300), new Vector3(w, 1, 40), Palette.Asphalt);
            // on-foot finale: scaffold stairs
            for (int i = 0; i < 10; i++)
                Plat(new Vector3((i % 2 == 0 ? -2 : 2), 8f + i * 1.1f, 322f + i * 3f), new Vector3(5, 0.6f, 3), false);
            Plat(new Vector3(0, 18.5f, 356f), new Vector3(8, 1, 8), true);
            SpawnGift(new Vector3(0, 21f, 356f));
            Hud.Toast("TIP: press F to summon your car. Shoot the glowing targets.");
        }

        void Ramp(Vector3 basePos, float rise)
        {
            var r = Box("Ramp", basePos + new Vector3(0, rise * 0.5f, 0), new Vector3(10f, 0.6f, 16f), Hazard);
            r.transform.rotation = Quaternion.Euler(-Mathf.Atan2(rise, 16f) * Mathf.Rad2Deg, 0, 0);
        }

        void Drawbridge(Vector3 pos, float width, Vector3 targetPos)
        {
            var pivot = Prim.Empty(transform, "BridgePivot", pos - new Vector3(0, 0, 10f));
            var deck = Prim.Box(pivot.transform, "BridgeDeck", new Vector3(0, 0, 10f), new Vector3(width, 1f, 20f), Palette.Wood);
            Prim.Box(pivot.transform, "BridgeStripe", new Vector3(0, 0.51f, 10f), new Vector3(width, 0.05f, 1f), Hazard, false);
            pivot.transform.rotation = Quaternion.Euler(-80f, 0, 0); // raised

            var target = ShootTarget.Create(transform, targetPos);
            target.OnShot = () =>
            {
                pivot.AddComponent<RotateTo>().Target = Quaternion.identity;
                Hud.Toast("Bridge down!");
            };
            Box("TargetPole", new Vector3(targetPos.x, targetPos.y * 0.5f - 2f, targetPos.z), new Vector3(0.4f, targetPos.y + 4f, 0.4f), Beam);
            deck.name = "BridgeDeck";
        }

        // ------------------------------------------------------------------ CAT
        void BuildCatCourse()
        {
            float z = 10f, y = 0f, x = 0f;
            for (int i = 0; i < 26; i++)
            {
                int kind = i % 6;
                float len = Random.Range(8f, 14f);
                Vector3 p = new Vector3(x, y, z + len * 0.5f);
                switch (kind)
                {
                    case 0: // narrow beam
                        Box("Beam", p, new Vector3(0.9f, 0.6f, len), Beam);
                        break;
                    case 1: // moving plank
                        len = 4f;
                        p = new Vector3(x, y, z + 2f);
                        var mp = Box("MovingPlank", p, new Vector3(3f, 0.6f, 4f), Plank);
                        var m = mp.AddComponent<MovingPlatform>();
                        m.A = p + Vector3.left * 5f; m.B = p + Vector3.right * 5f; m.Period = 3f;
                        break;
                    case 2: // collapsing planks
                        for (int k = 0; k < 3; k++)
                            Box("Collapse", new Vector3(x, y, z + 2f + k * 3.5f), new Vector3(2.5f, 0.4f, 2.5f), Hazard).AddComponent<CollapsingPlatform>();
                        len = 12f;
                        break;
                    case 3: // speed pad strip
                        Box("Runway", p, new Vector3(3f, 0.6f, len), Palette.Asphalt);
                        var pad = Prim.GlowBox(transform, "SpeedPad", new Vector3(x, y + 0.35f, z + len - 1.5f), new Vector3(2.5f, 0.1f, 2f), Palette.NeonCyan);
                        pad.AddComponent<LaunchPad>().LaunchVelocity = new Vector3(0, 11f, 26f);
                        len += 10f; // launched far
                        break;
                    case 4: // checkpoint platform
                        Plat(p, new Vector3(5f, 0.6f, len * 0.6f), true);
                        break;
                    default: // stepping posts
                        for (int k = 0; k < 4; k++)
                            Box("Post", new Vector3(x + (k % 2 == 0 ? -1.5f : 1.5f), y + k * 0.8f - 1f, z + 1.5f + k * 3f), new Vector3(1.4f, 2f, 1.4f), Beam);
                        y += 2.4f;
                        len = 12f;
                        break;
                }
                z += len + Random.Range(4f, 7f);       // gap: needs a jump / double jump
                x += Random.Range(-4f, 4f);
                y += Random.Range(-0.5f, 1.5f);
            }
            Plat(new Vector3(x, y, z + 4f), new Vector3(8, 1, 8), true);
            SpawnGift(new Vector3(x, y + 2f, z + 4f));
            Hud.Toast("TIP: Space in mid-air = double jump. Q = ZOOMIES.");
        }

        // ------------------------------------------------------------------ HULK
        void BuildHulkCourse()
        {
            Vector3 p = new Vector3(0, 0, 14f);
            float angle = 0f;
            for (int i = 0; i < 9; i++)
            {
                angle += 55f;
                float rise = (i % 3 == 2) ? 18f : 10f;
                p += Quaternion.Euler(0, angle, 0) * Vector3.forward * 9f + Vector3.up * rise;
                Plat(p, new Vector3(8f, 1f, 8f), i % 2 == 1);
                Box("Column", new Vector3(p.x, (p.y - 30f) * 0.5f - 0.5f, p.z), new Vector3(1.2f, p.y + 30f, 1.2f), Beam);
                if (i % 3 == 1) Barricade(p + Vector3.up * 0.5f);
            }
            Plat(p + Vector3.up * 16f + Vector3.forward * 8f, new Vector3(10, 1, 10), true);
            SpawnGift(p + Vector3.up * 18f + Vector3.forward * 8f);
            Hud.Toast("TIP: HOLD Space to charge a super jump. Punch the crates.");
        }

        void Barricade(Vector3 at)
        {
            for (int x = -1; x <= 1; x++)
                for (int y = 0; y < 2; y++)
                {
                    var c = Prim.Box(transform, "BarricadeCrate", at + new Vector3(x * 1.6f, 0.8f + y * 1.6f, 2.5f), Vector3.one * 1.5f, Palette.Wood);
                    Destructible.Make(c, 30f).DespawnAfter = 6f;
                }
        }

        // ------------------------------------------------------------------ helpers
        GameObject Plat(Vector3 pos, Vector3 size, bool checkpoint)
        {
            var g = Box("Platform", pos, size, Plank);
            Prim.Box(transform, "Edge", pos + Vector3.up * (size.y * 0.5f + 0.02f), new Vector3(size.x, 0.04f, 0.3f), Hazard, false);
            if (checkpoint) AddCheckpoint(pos + Vector3.up * (size.y * 0.5f + 0.05f), Mathf.Min(size.x, size.z) * 0.4f);
            return g;
        }
    }

    /// <summary>A target that triggers something once it takes any damage (shoot / punch it).</summary>
    public class ShootTarget : MonoBehaviour
    {
        public System.Action OnShot;
        bool done;

        public static ShootTarget Create(Transform parent, Vector3 pos)
        {
            var go = Prim.Make(PrimitiveType.Sphere, parent, "ShootTarget", pos, Vector3.one * 1.8f, Palette.Glow(Color.red, 2f), true);
            var hp = go.AddComponent<Health>();
            hp.Team = Team.Enemy;
            hp.SetMax(1f);
            var t = go.AddComponent<ShootTarget>();
            hp.OnDied += t.Hit;
            return t;
        }

        void Hit()
        {
            if (done) return;
            done = true;
            GetComponent<Renderer>().sharedMaterial = Palette.Glow(Color.green, 2f);
            FX.Pop(transform.position, Color.green, 3f);
            OnShot?.Invoke();
        }
    }

    /// <summary>Smoothly rotates to a target rotation then removes itself.</summary>
    public class RotateTo : MonoBehaviour
    {
        public Quaternion Target;
        public float Speed = 60f;

        void Update()
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Target, Speed * Time.deltaTime);
            if (Quaternion.Angle(transform.rotation, Target) < 0.1f) Destroy(this);
        }
    }
}
