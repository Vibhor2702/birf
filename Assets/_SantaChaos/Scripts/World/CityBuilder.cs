using System.Collections.Generic;
using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// Procedurally builds the hub city: a 5x5 grid of blocks with roads, buildings (climbable, solid),
    /// smashable street props, pedestrians, traffic, the Santa plaza in the middle and 4 level-portal
    /// districts in the corners. Same seed = same city every run.
    ///
    /// Layout (top view, +Z up):
    ///   [L3 Arena]   .   .   .  [L4 Grinch]
    ///        .       .   .   .       .
    ///        .       .  PLAZA .      .
    ///        .       .   .   .       .
    ///   [L1 Constr]  .   .   .  [L2 Toy Factory]
    /// </summary>
    public class CityBuilder : MonoBehaviour
    {
        public const int Blocks = 5;
        public const float BlockSize = 44f;
        public const float RoadWidth = 14f;
        public const float Cell = BlockSize + RoadWidth;
        public const float Total = Blocks * Cell + RoadWidth;
        public const float Start = -Total * 0.5f;

        public int Seed = 1225;
        public int NpcCount = 30;
        public int TrafficCount = 10;

        public Vector3 PlayerSpawn { get; private set; }

        Transform staticRoot, dynamicRoot, actorRoot;
        int signCount;

        static readonly string[] SignTexts =
        {
            "SKIBIDI MART", "OHIO DMV", "SIGMA SUSHI", "RIZZ RAMEN", "GYATT GYM", "MEWING ACADEMY",
            "FANUM TAX OFFICE", "BOMBARDILO PIZZA", "TUNG TUNG TOOLS", "CHILL GUY CAFE", "AURA FARM",
            "NPC DEPOT", "GRIMACE SHAKES", "DELULU DENTIST", "COPIUM CLINIC", "ONLY IN OHIO"
        };

        public static float RoadCenter(int i) => Start + i * Cell + RoadWidth * 0.5f;
        public static Vector3 BlockCenter(int bx, int bz) =>
            new Vector3(Start + RoadWidth + bx * Cell + BlockSize * 0.5f, 0f, Start + RoadWidth + bz * Cell + BlockSize * 0.5f);

        public static CityBuilder Build()
        {
            var go = new GameObject("City");
            var c = go.AddComponent<CityBuilder>();
            c.Generate();
            return c;
        }

        void Generate()
        {
            Random.InitState(Seed);
            staticRoot = Prim.Empty(transform, "Static").transform;
            dynamicRoot = Prim.Empty(transform, "Props").transform;
            actorRoot = Prim.Empty(transform, "Actors").transform;

            BuildGround();
            for (int bx = 0; bx < Blocks; bx++)
                for (int bz = 0; bz < Blocks; bz++)
                    BuildBlock(bx, bz);
            BuildRamps();
            BuildBounds();

            StaticBatchingUtility.Combine(staticRoot.gameObject);

            Random.InitState(System.Environment.TickCount);
            SpawnNPCs();
            SpawnTraffic();
            gameObject.AddComponent<SnowFall>();
        }

        // ------------------------------------------------------------------ ground & roads

        void BuildGround()
        {
            Prim.Box(staticRoot, "SnowField", new Vector3(0, -0.5f, 0), new Vector3(Total + 300f, 1f, Total + 300f), Palette.Snow);
            Prim.Box(staticRoot, "Asphalt", new Vector3(0, -0.49f, 0), new Vector3(Total, 1f, Total), Palette.Asphalt, false);
            for (int i = 0; i <= Blocks; i++)
            {
                float r = RoadCenter(i);
                Prim.Box(staticRoot, "LaneZ", new Vector3(r, 0.02f, 0), new Vector3(0.3f, 0.02f, Total), Palette.LaneYellow, false);
                Prim.Box(staticRoot, "LaneX", new Vector3(0, 0.02f, r), new Vector3(Total, 0.02f, 0.3f), Palette.LaneYellow, false);
            }
        }

        void BuildRamps()
        {
            Ramp(new Vector3(RoadCenter(2), 0, BlockCenter(0, 1).z), 0f);
            Ramp(new Vector3(RoadCenter(3), 0, BlockCenter(0, 3).z), 180f);
            Ramp(new Vector3(BlockCenter(1, 0).x, 0, RoadCenter(3)), 90f);
            Ramp(new Vector3(BlockCenter(3, 0).x, 0, RoadCenter(2)), -90f);
        }

        void Ramp(Vector3 pos, float yaw)
        {
            var r = Prim.Box(staticRoot, "Ramp", pos + Vector3.up * 1.1f, new Vector3(6f, 0.5f, 10f), Palette.HazardOrange);
            r.transform.rotation = Quaternion.Euler(-14f, yaw, 0);
            r.transform.position = pos + Vector3.up * 1.1f + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 0.5f;
        }

        void BuildBounds()
        {
            float e = Total * 0.5f + 60f;
            foreach (var (p, s) in new[]
            {
                (new Vector3(e, 20, 0), new Vector3(2, 60, e * 2)), (new Vector3(-e, 20, 0), new Vector3(2, 60, e * 2)),
                (new Vector3(0, 20, e), new Vector3(e * 2, 60, 2)), (new Vector3(0, 20, -e), new Vector3(e * 2, 60, 2)),
            })
            {
                var w = Prim.Empty(transform, "Bound", p);
                w.AddComponent<BoxCollider>().size = s;
            }
        }

        // ------------------------------------------------------------------ blocks

        void BuildBlock(int bx, int bz)
        {
            Vector3 c = BlockCenter(bx, bz);
            bool plaza = bx == 2 && bz == 2;
            int portal = PortalIndex(bx, bz);

            Color baseColor = plaza ? Palette.Snow : portal == 0 ? new Color(0.5f, 0.38f, 0.25f) : Palette.Sidewalk;
            Prim.Box(staticRoot, "Block", c + Vector3.up * 0f, new Vector3(BlockSize, 0.24f, BlockSize), baseColor);

            if (plaza) BuildPlaza(c);
            else if (portal >= 0) BuildPortalDistrict(c, portal);
            else
            {
                for (int lx = -1; lx <= 1; lx += 2)
                    for (int lz = -1; lz <= 1; lz += 2)
                    {
                        Vector3 lot = c + new Vector3(lx * 11f, 0, lz * 11f);
                        if (Random.value < 0.18f) BuildPark(lot);
                        else BuildBuilding(lot, lx, lz);
                    }
            }
            BuildStreetProps(c, plaza);
        }

        static int PortalIndex(int bx, int bz)
        {
            if (bx == 0 && bz == 0) return 0;
            if (bx == 4 && bz == 0) return 1;
            if (bx == 0 && bz == 4) return 2;
            if (bx == 4 && bz == 4) return 3;
            return -1;
        }

        void BuildBuilding(Vector3 lot, int lx, int lz)
        {
            float sx = Random.Range(12f, 18f), sz = Random.Range(12f, 18f);
            float h = Random.Range(8f, 42f);
            Color col = Palette.Random(Palette.BuildingColors);
            var b = Prim.Box(staticRoot, "Building", lot + Vector3.up * h * 0.5f, new Vector3(sx, h, sz), col);
            Prim.Box(staticRoot, "RoofTrim", lot + Vector3.up * h, new Vector3(sx + 0.4f, 0.6f, sz + 0.4f), col * 0.7f, false);

            // windows
            Color win = Random.value < 0.7f ? new Color(1f, 0.9f, 0.55f) : Palette.NeonCyan;
            bool bands = Random.value < 0.5f;
            if (bands)
            {
                int n = Mathf.Min(8, Mathf.FloorToInt((h - 3f) / 4f));
                for (int i = 0; i < n; i++)
                {
                    float y = 3.5f + i * 4f;
                    Prim.GlowBox(staticRoot, "WinBand", lot + new Vector3(0, y, 0), new Vector3(sx + 0.1f, 1.2f, sz * 0.8f), win);
                    Prim.GlowBox(staticRoot, "WinBand", lot + new Vector3(0, y, 0), new Vector3(sx * 0.8f, 1.2f, sz + 0.1f), win);
                }
            }
            else
            {
                for (int i = -1; i <= 1; i++)
                {
                    Prim.GlowBox(staticRoot, "WinStripe", lot + new Vector3(i * sx * 0.3f, h * 0.5f + 1f, 0), new Vector3(1.2f, h - 4f, sz + 0.1f), win);
                    Prim.GlowBox(staticRoot, "WinStripe", lot + new Vector3(0, h * 0.5f + 1f, i * sz * 0.3f), new Vector3(sx + 0.1f, h - 4f, 1.2f), win);
                }
            }

            // ground floor: storefront glass you can smash
            float faceZ = lot.z + lz * (sz * 0.5f + 0.2f);
            if (Random.value < 0.6f)
            {
                var glass = Prim.Make(PrimitiveType.Cube, dynamicRoot, "Storefront", new Vector3(lot.x, 1.4f, faceZ),
                    new Vector3(sx * 0.6f, 2.6f, 0.25f), Palette.Glow(new Color(0.5f, 0.85f, 1f), 0.6f));
                Destructible.Make(glass, 40f);
                Prim.Box(staticRoot, "Awning", new Vector3(lot.x, 3.1f, faceZ + lz * 0.8f), new Vector3(sx * 0.7f, 0.15f, 1.8f), Palette.Random(Palette.ClothesColors), false);
            }

            // roof stuff
            float r = Random.value;
            Vector3 roof = lot + Vector3.up * h;
            if (r < 0.3f && h > 14f && signCount < 14) BuildSign(roof, sx, lz);
            else if (r < 0.55f)
            {
                Prim.Cylinder(staticRoot, "WaterTower", roof + new Vector3(2, 2.5f, 2), new Vector3(3f, 1.5f, 3f), Palette.Wood);
                Prim.Box(staticRoot, "TowerLegs", roof + new Vector3(2, 0.6f, 2), new Vector3(2.2f, 1.2f, 2.2f), Palette.Steel, false);
            }
            else if (r < 0.8f)
            {
                Prim.Box(staticRoot, "AC", roof + new Vector3(-2, 0.8f, 1), new Vector3(2.5f, 1.6f, 2f), Palette.Steel);
                Prim.Box(staticRoot, "AC", roof + new Vector3(2, 0.6f, -2), new Vector3(1.8f, 1.2f, 1.8f), Palette.Steel);
            }
            else
            {
                Prim.Cylinder(staticRoot, "Antenna", roof + new Vector3(0, 4, 0), new Vector3(0.2f, 4f, 0.2f), Palette.Steel);
                Prim.GlowBox(staticRoot, "AntennaLight", roof + new Vector3(0, 8.2f, 0), Vector3.one * 0.4f, Color.red);
            }
        }

        void BuildSign(Vector3 roof, float width, int facing)
        {
            signCount++;
            string text = SignTexts[Random.Range(0, SignTexts.Length)];
            Color c = Palette.Random(new[] { Palette.NeonPink, Palette.NeonCyan, Palette.GiftGold, Palette.HazardOrange });
            Vector3 pos = roof + new Vector3(0, 3.2f, 0);
            Prim.Box(staticRoot, "SignPost", roof + new Vector3(0, 1f, 0), new Vector3(0.4f, 2f, 0.4f), Palette.Steel, false);
            var board = Prim.Box(staticRoot, "SignBoard", pos, new Vector3(width * 0.85f, 3f, 0.3f), Palette.Black);
            Prim.GlowBox(staticRoot, "SignEdge", pos + Vector3.up * 1.55f, new Vector3(width * 0.85f, 0.15f, 0.35f), c);
            var lbl = UIFactory.WorldLabel(transform, text, pos + Vector3.forward * (facing * 0.2f), 2.4f, c, billboard: false);
            // world canvases read correctly from their -Z side, so flip signs that face +Z
            lbl.transform.parent.rotation = Quaternion.Euler(0, facing > 0 ? 180f : 0f, 0);
        }

        void BuildPark(Vector3 lot)
        {
            Prim.Box(staticRoot, "Grass", lot + Vector3.up * 0.13f, new Vector3(20f, 0.04f, 20f), Palette.Grass, false);
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = lot + new Vector3(Random.Range(-7f, 7f), 0, Random.Range(-7f, 7f));
                Prim.Cylinder(staticRoot, "Trunk", p + Vector3.up * 1.2f, new Vector3(0.5f, 1.2f, 0.5f), Palette.Wood).AddComponent<BoxCollider>();
                Prim.Cone(staticRoot, "Pine", p + Vector3.up * 2f, 2.2f, 5f, new Color(0.15f, 0.45f, 0.25f));
            }
            Prop("Duck", lot, Random.Range(0, 2) == 0 ? (System.Action<Transform>)RubberDuck : Snowman, 300f);
        }

        // ------------------------------------------------------------------ special blocks

        void BuildPlaza(Vector3 c)
        {
            // giant tree
            Prim.Cylinder(staticRoot, "TreeTrunk", c + Vector3.up * 1.5f, new Vector3(1.2f, 1.5f, 1.2f), Palette.Wood).AddComponent<BoxCollider>();
            Prim.Cone(staticRoot, "XmasTree", c + Vector3.up * 2f, 6f, 16f, new Color(0.1f, 0.5f, 0.2f));
            Prim.GlowBox(staticRoot, "Star", c + Vector3.up * 18.6f, Vector3.one * 1.4f, Palette.GiftGold).transform.rotation = Quaternion.Euler(0, 45, 45);
            for (int i = 0; i < 24; i++)
            {
                float a = i * 2.4f, y = 3f + (i % 12) * 1.1f;
                float rad = Mathf.Lerp(5.5f, 1f, (y - 2f) / 16f);
                Prim.Make(PrimitiveType.Sphere, staticRoot, "Ornament", c + new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad),
                    Vector3.one * 0.6f, Palette.Glow(Palette.Random(Palette.ClothesColors), 2f), false);
            }

            SantaNPC.Create(actorRoot, c + new Vector3(0, 0.12f, -9f));
            PlayerSpawn = c + new Vector3(0, 1f, -16f);

            for (int i = -1; i <= 1; i += 2)
            {
                Prop("Bench", c + new Vector3(i * 8f, 0.12f, -12f), Bench, 60f);
                Prop("Snowman", c + new Vector3(i * 12f, 0.12f, 8f), Snowman, 200f);
            }
            UIFactory.WorldLabel(transform, "SANTA'S PLAZA", c + new Vector3(0, 22f, 0), 4f, Palette.SantaRed);
        }

        void BuildPortalDistrict(Vector3 c, int index)
        {
            Color[] portalColors = { Palette.HazardOrange, new Color(0.6f, 0.2f, 1f), new Color(1f, 0.15f, 0.15f), Palette.GrinchGreen };
            LevelPortal.Create(actorRoot, c + Vector3.up * 0.12f, index, portalColors[index]);

            switch (index)
            {
                case 0: // construction site
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Prim.Box(staticRoot, "CraneMast", c + new Vector3(i * 14f, 17f, 12f), new Vector3(1.5f, 34f, 1.5f), Palette.GiftGold);
                        var jib = Prim.Box(staticRoot, "CraneJib", c + new Vector3(i * 14f, 34f, 4f), new Vector3(1.2f, 1.2f, 22f), Palette.GiftGold);
                        jib.transform.rotation = Quaternion.Euler(0, i * 30f, 0);
                    }
                    for (int i = 0; i < 6; i++) Prop("Cone", c + new Vector3(Random.Range(-15f, 15f), 0.12f, Random.Range(-15f, -6f)), TrafficCone, 5f);
                    Prim.Box(staticRoot, "Scaffold", c + new Vector3(-12f, 6f, -14f), new Vector3(10f, 12f, 4f), Palette.Steel);
                    break;
                case 1: // toy factory
                    Prim.Box(staticRoot, "Factory", c + new Vector3(0, 12f, 12f), new Vector3(36f, 24f, 16f), new Color(0.3f, 0.15f, 0.4f));
                    Prim.GlowBox(staticRoot, "SmileEyeL", c + new Vector3(-5f, 16f, 3.9f), new Vector3(3f, 3f, 0.3f), Palette.GiftGold);
                    Prim.GlowBox(staticRoot, "SmileEyeR", c + new Vector3(5f, 16f, 3.9f), new Vector3(3f, 3f, 0.3f), Palette.GiftGold);
                    Prim.GlowBox(staticRoot, "SmileMouth", c + new Vector3(0, 10f, 3.9f), new Vector3(14f, 1.5f, 0.3f), Palette.GiftGold);
                    for (int i = 0; i < 5; i++)
                        Prop("ToyBlock", c + new Vector3(Random.Range(-15f, 15f), 1.2f, Random.Range(-15f, -4f)), ToyBlock, 30f);
                    break;
                case 2: // arena
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i / 12f * Mathf.PI * 2f;
                        Prim.Box(staticRoot, "Pillar", c + new Vector3(Mathf.Cos(a) * 17f, 6f, Mathf.Sin(a) * 17f), new Vector3(2f, 12f, 2f), new Color(0.6f, 0.58f, 0.55f));
                        if (i % 3 == 0) Prim.Box(staticRoot, "Banner", c + new Vector3(Mathf.Cos(a) * 16f, 8f, Mathf.Sin(a) * 16f), new Vector3(1.5f, 5f, 0.1f), Color.red, false)
                            .transform.rotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)));
                    }
                    break;
                case 3: // grinch lair
                    Prim.Cone(staticRoot, "GrinchMountain", c + new Vector3(0, 0, 14f), 14f, 30f, new Color(0.25f, 0.4f, 0.2f));
                    Prim.Cone(staticRoot, "SnowCap", c + new Vector3(0, 20f, 14f), 5f, 11f, Palette.Snow);
                    Prim.Box(staticRoot, "KeepOutSign", c + new Vector3(8f, 2f, -10f), new Vector3(5f, 2.5f, 0.3f), Palette.Wood);
                    UIFactory.WorldLabel(transform, "KEEP OUT\n- G.", c + new Vector3(8f, 2.2f, -10.3f), 1f, Palette.GrinchGreen, billboard: false);
                    break;
            }
        }

        // ------------------------------------------------------------------ street props

        void BuildStreetProps(Vector3 c, bool plaza)
        {
            float e = BlockSize * 0.5f - 1.5f;
            // lamp posts on corners + mids
            for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++)
                {
                    if (i == 0 && j == 0) continue;
                    if (i != 0 && j != 0 || Random.value < 0.5f)
                        Prop("Lamp", c + new Vector3(i * e, 0.12f, j * e), LampPost, 80f);
                }

            if (plaza) return;
            System.Action<Transform>[] kinds = { Hydrant, TrashCan, Bench, Crate, Barrel, TrafficCone, Mailbox, RubberDuck, Toilet, MoaiHead, CheeseWedge };
            int count = Random.Range(6, 11);
            for (int k = 0; k < count; k++)
            {
                Vector3 p = c + EdgePoint(e);
                var kind = kinds[Random.Range(0, kinds.Length)];
                Prop(kind.Method.Name, p + Vector3.up * 0.12f, kind, 25f);
            }
        }

        static Vector3 EdgePoint(float e)
        {
            float t = Random.Range(-e, e);
            switch (Random.Range(0, 4))
            {
                case 0: return new Vector3(t, 0, e);
                case 1: return new Vector3(t, 0, -e);
                case 2: return new Vector3(e, 0, t);
                default: return new Vector3(-e, 0, t);
            }
        }

        /// <summary>Creates a smashable prop: root with a box collider sized to its visuals.</summary>
        GameObject Prop(string name, Vector3 pos, System.Action<Transform> build, float mass)
        {
            var root = Prim.Empty(dynamicRoot, name, pos);
            root.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360f), 0);
            build(root.transform);
            var bounds = new Bounds(pos, Vector3.zero);
            bool any = false;
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (!any) { bounds = r.bounds; any = true; } else bounds.Encapsulate(r.bounds);
            }
            var col = root.AddComponent<BoxCollider>();
            Quaternion inv = Quaternion.Inverse(root.transform.rotation);
            col.center = inv * (bounds.center - pos);
            Vector3 s = bounds.size;
            col.size = new Vector3(Mathf.Max(0.3f, s.x * 0.8f), Mathf.Max(0.3f, s.y), Mathf.Max(0.3f, s.z * 0.8f));
            Destructible.Make(root, mass);
            return root;
        }

        // prop visuals (each builds under t, origin at the ground)
        static void LampPost(Transform t)
        {
            Prim.Cylinder(t, "Pole", new Vector3(0, 3f, 0), new Vector3(0.25f, 3f, 0.25f), Palette.Black);
            Prim.Make(PrimitiveType.Sphere, t, "Light", new Vector3(0, 6.2f, 0), Vector3.one * 0.7f, Palette.Glow(new Color(1f, 0.9f, 0.6f), 3f), false);
        }
        static void Hydrant(Transform t) { Prim.Cylinder(t, "Hydrant", new Vector3(0, 0.45f, 0), new Vector3(0.45f, 0.45f, 0.45f), Color.red); }
        static void TrashCan(Transform t) { Prim.Cylinder(t, "Can", new Vector3(0, 0.55f, 0), new Vector3(0.7f, 0.55f, 0.7f), new Color(0.2f, 0.45f, 0.25f)); }
        static void Bench(Transform t)
        {
            Prim.Box(t, "Seat", new Vector3(0, 0.5f, 0), new Vector3(2.2f, 0.12f, 0.6f), Palette.Wood, false);
            Prim.Box(t, "Back", new Vector3(0, 0.9f, -0.28f), new Vector3(2.2f, 0.6f, 0.1f), Palette.Wood, false);
            Prim.Box(t, "Legs", new Vector3(0, 0.25f, 0), new Vector3(2f, 0.5f, 0.5f), Palette.Black, false);
        }
        static void Crate(Transform t) { Prim.Box(t, "Crate", new Vector3(0, 0.5f, 0), Vector3.one, Palette.Wood, false); }
        static void Barrel(Transform t) { Prim.Cylinder(t, "Barrel", new Vector3(0, 0.6f, 0), new Vector3(0.8f, 0.6f, 0.8f), Palette.HazardOrange); }
        static void TrafficCone(Transform t) { Prim.Cone(t, "Cone", Vector3.zero, 0.3f, 0.8f, Palette.HazardOrange); }
        static void Mailbox(Transform t) { Prim.Box(t, "Mailbox", new Vector3(0, 0.6f, 0), new Vector3(0.6f, 1.2f, 0.6f), new Color(0.2f, 0.3f, 0.8f), false); }
        static void RubberDuck(Transform t)
        {
            Prim.Sphere(t, "DuckBody", new Vector3(0, 1f, 0), new Vector3(2.2f, 1.6f, 2.8f), Color.yellow);
            Prim.Sphere(t, "DuckHead", new Vector3(0, 2.2f, 0.9f), Vector3.one * 1.3f, Color.yellow);
            Prim.Box(t, "Beak", new Vector3(0, 2.1f, 1.6f), new Vector3(0.6f, 0.2f, 0.5f), Palette.HazardOrange, false);
        }
        static void Snowman(Transform t)
        {
            Prim.Sphere(t, "S1", new Vector3(0, 0.8f, 0), Vector3.one * 1.6f, Palette.Snow);
            Prim.Sphere(t, "S2", new Vector3(0, 2f, 0), Vector3.one * 1.1f, Palette.Snow);
            Prim.Sphere(t, "S3", new Vector3(0, 2.9f, 0), Vector3.one * 0.75f, Palette.Snow);
            Prim.Box(t, "Nose", new Vector3(0, 2.9f, 0.45f), new Vector3(0.1f, 0.1f, 0.4f), Palette.HazardOrange, false);
        }
        static void Toilet(Transform t)
        {
            Prim.Cylinder(t, "Bowl", new Vector3(0, 0.4f, 0), new Vector3(0.6f, 0.4f, 0.75f), Color.white);
            Prim.Box(t, "Tank", new Vector3(0, 0.9f, -0.35f), new Vector3(0.6f, 0.7f, 0.25f), Color.white, false);
            Prim.Sphere(t, "Head", new Vector3(0, 1.0f, 0.05f), Vector3.one * 0.45f, new Color(1f, 0.85f, 0.7f)); // don't ask
        }
        static void MoaiHead(Transform t)
        {
            Prim.Box(t, "Moai", new Vector3(0, 1.5f, 0), new Vector3(1.2f, 3f, 1f), new Color(0.45f, 0.43f, 0.4f), false);
            Prim.Box(t, "Brow", new Vector3(0, 2.3f, 0.5f), new Vector3(1.1f, 0.25f, 0.2f), new Color(0.35f, 0.33f, 0.3f), false);
            Prim.Box(t, "Nose", new Vector3(0, 1.8f, 0.55f), new Vector3(0.3f, 0.8f, 0.25f), new Color(0.35f, 0.33f, 0.3f), false);
        }
        static void CheeseWedge(Transform t)
        {
            var w = Prim.Box(t, "Cheese", new Vector3(0, 0.6f, 0), new Vector3(1.6f, 1.2f, 1.2f), new Color(1f, 0.8f, 0.2f), false);
            w.transform.localRotation = Quaternion.Euler(0, 0, 20);
        }
        static void ToyBlock(Transform t)
        {
            Prim.Box(t, "Block", new Vector3(0, 0, 0), Vector3.one * 2.4f, Palette.Random(Palette.ClothesColors), false);
        }

        // ------------------------------------------------------------------ actors

        void SpawnNPCs()
        {
            for (int i = 0; i < NpcCount; i++)
            {
                Vector3 c = BlockCenter(Random.Range(0, Blocks), Random.Range(0, Blocks));
                var npc = NPCWalker.Create(actorRoot, c + EdgePoint(BlockSize * 0.5f - 3f) + Vector3.up * 0.3f);
                npc.HomeCenter = Vector3.zero;
                npc.HomeRadius = Total * 0.5f;
            }
        }

        void SpawnTraffic()
        {
            for (int i = 0; i < TrafficCount; i++)
            {
                int i0 = Random.Range(0, Blocks), i1 = Random.Range(i0 + 1, Blocks + 1);
                int j0 = Random.Range(0, Blocks), j1 = Random.Range(j0 + 1, Blocks + 1);
                const float lane = 3.5f;
                float x0 = RoadCenter(i0) + lane, x1 = RoadCenter(i1) - lane;
                float z0 = RoadCenter(j0) + lane, z1 = RoadCenter(j1) - lane;
                var loop = new List<Vector3>
                {
                    new Vector3(x0, 0, z0), new Vector3(x0, 0, z1), new Vector3(x1, 0, z1), new Vector3(x1, 0, z0)
                };
                int startCorner = Random.Range(0, 4);
                Vector3 a = loop[startCorner], b = loop[(startCorner + 1) % 4];
                Vector3 pos = Vector3.Lerp(a, b, Random.Range(0.2f, 0.8f)) + Vector3.up * 0.5f;
                var car = VehicleController.Create(actorRoot, pos, Quaternion.LookRotation(b - a), Palette.Random(Palette.BuildingColors), "TrafficCar");
                var td = car.gameObject.AddComponent<TrafficDriver>();
                td.Loop = loop.ToArray();
                td.StartNearest();
            }
        }
    }

    /// <summary>Cheap snowfall that follows the camera.</summary>
    public class SnowFall : MonoBehaviour
    {
        ParticleSystem ps;

        void Start()
        {
            var go = new GameObject("Snow");
            go.transform.SetParent(transform, false);
            ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 5f;
            main.loop = true;
            main.startLifetime = 8f;
            main.startSpeed = 0f;
            main.startSize = 0.18f;
            main.gravityModifier = 0.04f;
            main.maxParticles = 700;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 90f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(70f, 1f, 70f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.4f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Palette.Unlit(Color.white);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (ps && cam) ps.transform.position = cam.transform.position + Vector3.up * 18f;
        }
    }
}
