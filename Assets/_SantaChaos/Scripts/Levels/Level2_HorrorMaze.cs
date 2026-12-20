using System.Collections.Generic;
using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// LEVEL 2 — TOY FACTORY HORROR MAZE (abandoned-toy-factory horror vibe).
    /// Dark procedural maze with a ceiling (no swinging/super-jumping over walls). You have a flashlight.
    /// Find 3 batteries to power the exit door, then grab gift #2.
    /// "Grinny Longarms" stalks the maze: patrols, chases on sight, can be stunned by attacks but not killed.
    /// Getting caught = big damage + back to last battery checkpoint. 3 catches and you're done.
    /// </summary>
    public class Level2_HorrorMaze : LevelBase
    {
        public int Width = 13, Height = 13;
        public float CellSize = 6f;
        public float WallHeight = 7f;   // tall enough that the 3rd-person camera isn't squashed into the player
        public int BatteriesNeeded = 3;

        public override string Title => "Toy Factory Maze";
        public override string Objective => "Find the batteries (" + batteries + "/" + BatteriesNeeded + ") to open the exit. Don't get caught.";

        // wallE[x,z]: wall between (x,z) and (x+1,z).  wallN[x,z]: wall between (x,z) and (x,z+1).
        bool[,] wallE, wallN;
        int batteries;
        GameObject exitDoor;
        Light flashlight;
        MazeStalker stalker;

        static readonly Color WallA = new Color(0.25f, 0.18f, 0.3f);
        static readonly Color WallB = new Color(0.18f, 0.25f, 0.3f);

        protected override void ApplyAtmosphere() =>
            RetroLook.SetAtmosphere(Color.black, new Color(0.02f, 0.02f, 0.03f), 0.035f, new Color(0.16f, 0.13f, 0.2f), 0f, Color.white);

        public Vector3 CellCenter(int x, int z) => new Vector3(x * CellSize, 0, z * CellSize);
        public Vector2Int WorldToCell(Vector3 p) =>
            new Vector2Int(Mathf.Clamp(Mathf.RoundToInt(p.x / CellSize), 0, Width - 1), Mathf.Clamp(Mathf.RoundToInt(p.z / CellSize), 0, Height - 1));

        public override void Build()
        {
            GenerateMaze();
            var geo = BeginStatic();
            BuildGeometry();
            BuildRoot = null;
            SpawnPoint = CellCenter(0, 0) + Vector3.up * 1f;

            // batteries in the 3 farthest dead-ends from the start
            var dist = Distances(new Vector2Int(0, 0));
            var deadEnds = new List<Vector2Int>();
            for (int x = 0; x < Width; x++)
                for (int z = 0; z < Height; z++)
                    if (OpenNeighbours(x, z).Count == 1 && !(x == Width - 1 && z == Height - 1) && !(x == 0 && z == 0))
                        deadEnds.Add(new Vector2Int(x, z));
            deadEnds.Sort((a, b) => dist[b.x, b.y].CompareTo(dist[a.x, a.y]));
            int placed = 0;
            var used = new List<Vector2Int>();
            foreach (var c in deadEnds)
            {
                if (placed >= BatteriesNeeded) break;
                bool tooClose = false;
                foreach (var u in used) if (Mathf.Abs(u.x - c.x) + Mathf.Abs(u.y - c.y) < 5) tooClose = true;
                if (tooClose) continue;
                used.Add(c);
                placed++;
                Vector3 pos = CellCenter(c.x, c.y) + Vector3.up * 1f;
                Pickup.Create(transform, pos, new Color(0.3f, 1f, 0.4f), () => OnBattery(pos), "BATTERY");
            }
            BatteriesNeeded = placed;

            // a couple of candy canes
            for (int i = 0; i < 3; i++)
                Pickup.HealthPack(transform, CellCenter(Random.Range(2, Width), Random.Range(2, Height)) + Vector3.up, 30f);

            // gift room beyond the exit
            Vector3 exit = CellCenter(Width - 1, Height - 1);
            Vector3 room = exit + Vector3.right * CellSize * 1.5f;
            Box("GiftRoomFloor", room + Vector3.down * 0.5f, new Vector3(CellSize * 2f, 1f, CellSize * 2f), new Color(0.3f, 0.1f, 0.1f));
            Box("GiftRoomCeil", room + Vector3.up * (WallHeight + 0.5f), new Vector3(CellSize * 2f, 1f, CellSize * 2f), WallA);
            Box("GiftRoomBack", room + new Vector3(CellSize, WallHeight * 0.5f, 0), new Vector3(0.5f, WallHeight, CellSize * 2f), WallA);
            Box("GiftRoomL", room + new Vector3(0, WallHeight * 0.5f, CellSize), new Vector3(CellSize * 2f, WallHeight, 0.5f), WallA);
            Box("GiftRoomR", room + new Vector3(0, WallHeight * 0.5f, -CellSize), new Vector3(CellSize * 2f, WallHeight, 0.5f), WallA);
            exitDoor = Box("ExitDoor", exit + new Vector3(CellSize * 0.5f, WallHeight * 0.5f, 0), new Vector3(0.6f, WallHeight, CellSize), Color.red);
            Prim.GlowBox(exitDoor.transform, "DoorLight", new Vector3(-0.6f, 0.3f, 0), new Vector3(0.2f, 0.1f, 0.5f), Color.red);
            SpawnGift(room + Vector3.up * 1.2f);

            // flashlight follows the camera
            flashlight = new GameObject("Flashlight").AddComponent<Light>();
            flashlight.transform.SetParent(transform, false);
            flashlight.type = LightType.Spot;
            flashlight.range = 28f;
            flashlight.spotAngle = 65f;
            flashlight.intensity = Character == CharacterType.CyberRunner ? 45f : 30f; // cyber gets the good torch
            flashlight.color = new Color(1f, 0.95f, 0.8f);
            flashlight.shadows = LightShadows.Hard;

            // stalker starts in the middle-ish, far from player
            var sc = new Vector2Int(Width / 2 + 2, Height / 2 + 2);
            stalker = MazeStalker.Create(transform, this, CellCenter(sc.x, sc.y));
            float playerSprint = CharacterRoster.Get(Character).SprintSpeed;
            stalker.ChaseSpeed = playerSprint * 0.78f;
            stalker.PatrolSpeed = playerSprint * 0.35f;

            StaticBatchingUtility.Combine(geo.gameObject);
        }

        public override void Begin()
        {
            base.Begin();
            Hud.Toast("It's dark. Something is in here with you.", 3f);
        }

        void OnBattery(Vector3 pos)
        {
            batteries++;
            SetCheckpoint(pos);
            Hud.SetObjective(Objective);
            if (batteries >= BatteriesNeeded)
            {
                Hud.BigMessage("POWER RESTORED\nThe exit is open (far corner)", 2.5f);
                Destroy(exitDoor);
                stalker.Enrage();
            }
            else Hud.Toast("Battery " + batteries + "/" + BatteriesNeeded);
        }

        public void PlayerCaught()
        {
            if (finished) return;
            var p = Player;
            p.Health.TakeDamage(Mathf.Ceil(p.Health.Max * 0.34f));
            if (p.Health.IsDead) return;   // GameManager handles the fail
            Hud.BigMessage("CAUGHT!", 1.2f);
            p.Ability.OnAreaChanged();
            p.Teleport(Checkpoint + Vector3.up * 0.5f, Quaternion.identity);
            if (GM.Cam) GM.Cam.Shake(0.8f);
        }

        protected override void Update()
        {
            base.Update();
            var cam = GM ? GM.Cam : null;
            // torch sits at the player's head (not the camera) so it lights the maze, not the player's back
            var p = Player;
            if (flashlight && cam && p)
                flashlight.transform.SetPositionAndRotation(p.Center + Vector3.up * p.Def.Height * 0.3f + cam.transform.forward * 0.6f, cam.transform.rotation);
        }

        // ------------------------------------------------------------------ maze generation

        void GenerateMaze()
        {
            wallE = new bool[Width, Height];
            wallN = new bool[Width, Height];
            for (int x = 0; x < Width; x++)
                for (int z = 0; z < Height; z++) { wallE[x, z] = true; wallN[x, z] = true; }

            var visited = new bool[Width, Height];
            var stack = new Stack<Vector2Int>();
            stack.Push(Vector2Int.zero);
            visited[0, 0] = true;
            var dirs = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (stack.Count > 0)
            {
                var c = stack.Peek();
                var options = new List<Vector2Int>();
                foreach (var d in dirs)
                {
                    var n = c + d;
                    if (n.x >= 0 && n.y >= 0 && n.x < Width && n.y < Height && !visited[n.x, n.y]) options.Add(n);
                }
                if (options.Count == 0) { stack.Pop(); continue; }
                var next = options[Random.Range(0, options.Count)];
                SetWall(c, next, false);
                visited[next.x, next.y] = true;
                stack.Push(next);
            }
            // a few loops so it's not a pure tree (gives escape routes from the stalker)
            for (int i = 0; i < Width * Height / 8; i++)
            {
                int x = Random.Range(0, Width - 1), z = Random.Range(0, Height - 1);
                if (Random.value < 0.5f) wallE[x, z] = false; else wallN[x, z] = false;
            }
        }

        void SetWall(Vector2Int a, Vector2Int b, bool value)
        {
            if (a.x != b.x) wallE[Mathf.Min(a.x, b.x), a.y] = value;
            else wallN[a.x, Mathf.Min(a.y, b.y)] = value;
        }

        bool Open(Vector2Int a, Vector2Int b)
        {
            if (b.x < 0 || b.y < 0 || b.x >= Width || b.y >= Height) return false;
            if (a.x != b.x) return !wallE[Mathf.Min(a.x, b.x), a.y];
            return !wallN[a.x, Mathf.Min(a.y, b.y)];
        }

        List<Vector2Int> OpenNeighbours(int x, int z)
        {
            var c = new Vector2Int(x, z);
            var list = new List<Vector2Int>();
            foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                if (Open(c, c + d)) list.Add(c + d);
            return list;
        }

        int[,] Distances(Vector2Int from)
        {
            var dist = new int[Width, Height];
            for (int x = 0; x < Width; x++) for (int z = 0; z < Height; z++) dist[x, z] = int.MaxValue;
            var q = new Queue<Vector2Int>();
            dist[from.x, from.y] = 0;
            q.Enqueue(from);
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                foreach (var n in OpenNeighbours(c.x, c.y))
                    if (dist[n.x, n.y] == int.MaxValue) { dist[n.x, n.y] = dist[c.x, c.y] + 1; q.Enqueue(n); }
            }
            return dist;
        }

        /// <summary>BFS path (world points) between cells. Used by the stalker.</summary>
        public List<Vector3> FindPath(Vector2Int from, Vector2Int to)
        {
            var prev = new Dictionary<Vector2Int, Vector2Int>();
            var q = new Queue<Vector2Int>();
            q.Enqueue(from);
            prev[from] = from;
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                if (c == to) break;
                foreach (var n in OpenNeighbours(c.x, c.y))
                    if (!prev.ContainsKey(n)) { prev[n] = c; q.Enqueue(n); }
            }
            var path = new List<Vector3>();
            if (!prev.ContainsKey(to)) return path;
            for (var c = to; c != from; c = prev[c]) path.Add(CellCenter(c.x, c.y));
            path.Reverse();
            return path;
        }

        public Vector2Int RandomCell() => new Vector2Int(Random.Range(0, Width), Random.Range(0, Height));

        // ------------------------------------------------------------------ geometry

        void BuildGeometry()
        {
            float w = Width * CellSize, h = Height * CellSize;
            Vector3 mid = new Vector3((Width - 1) * CellSize * 0.5f, 0, (Height - 1) * CellSize * 0.5f);
            Box("Floor", mid + Vector3.down * 0.5f, new Vector3(w, 1f, h), new Color(0.2f, 0.18f, 0.16f));
            Box("Ceiling", mid + Vector3.up * (WallHeight + 0.5f), new Vector3(w, 1f, h), new Color(0.1f, 0.08f, 0.1f));
            // outer walls (east wall has a gap at the exit cell)
            Box("WallS", mid + new Vector3(0, WallHeight * 0.5f, -h * 0.5f), new Vector3(w, WallHeight, 0.5f), WallA);
            Box("WallN", mid + new Vector3(0, WallHeight * 0.5f, h * 0.5f), new Vector3(w, WallHeight, 0.5f), WallA);
            Box("WallW", mid + new Vector3(-w * 0.5f, WallHeight * 0.5f, 0), new Vector3(0.5f, WallHeight, h), WallA);
            float eastX = (Width - 0.5f) * CellSize;
            float gapZ = (Height - 1) * CellSize;
            float lowLen = gapZ - CellSize * 0.5f + CellSize * 0.5f;
            Box("WallE", new Vector3(eastX, WallHeight * 0.5f, (-CellSize * 0.5f + gapZ - CellSize * 0.5f) * 0.5f), new Vector3(0.5f, WallHeight, lowLen), WallA);

            for (int x = 0; x < Width; x++)
                for (int z = 0; z < Height; z++)
                {
                    Vector3 c = CellCenter(x, z);
                    Color col = (x + z) % 2 == 0 ? WallA : WallB;
                    if (x < Width - 1 && wallE[x, z])
                        Box("W", c + new Vector3(CellSize * 0.5f, WallHeight * 0.5f, 0), new Vector3(0.5f, WallHeight, CellSize + 0.5f), col);
                    if (z < Height - 1 && wallN[x, z])
                        Box("W", c + new Vector3(0, WallHeight * 0.5f, CellSize * 0.5f), new Vector3(CellSize + 0.5f, WallHeight, 0.5f), col);

                    // creepy decor
                    float r = Random.value;
                    if (r < 0.08f) Poster(c, x, z);
                    else if (r < 0.14f) Prim.Sphere(transform, "TeddyHead", c + new Vector3(Random.Range(-1.5f, 1.5f), 0.6f, Random.Range(-1.5f, 1.5f)), Vector3.one * 1.2f, new Color(0.55f, 0.35f, 0.2f));
                    else if (r < 0.2f) Prim.Box(transform, "ToyBlock", c + new Vector3(Random.Range(-1.5f, 1.5f), 0.4f, Random.Range(-1.5f, 1.5f)), Vector3.one * 0.8f, Palette.Random(Palette.ClothesColors), false);
                    if ((x * 7 + z * 3) % 23 == 0) RedLamp(c);
                }
        }

        void Poster(Vector3 c, int x, int z)
        {
            // glowing smiley on whichever wall exists
            Vector3 off = wallN[x, z] && z < Height - 1 ? new Vector3(0, 2.5f, CellSize * 0.5f - 0.3f) : new Vector3(0, 2.5f, -CellSize * 0.5f + 0.3f);
            var p = Prim.Empty(transform, "Smiley", c + off).transform;
            Prim.GlowBox(p, "EyeL", new Vector3(-0.35f, 0.3f, 0), new Vector3(0.25f, 0.35f, 0.05f), Palette.GiftGold);
            Prim.GlowBox(p, "EyeR", new Vector3(0.35f, 0.3f, 0), new Vector3(0.25f, 0.35f, 0.05f), Palette.GiftGold);
            Prim.GlowBox(p, "Mouth", new Vector3(0, -0.3f, 0), new Vector3(1.1f, 0.15f, 0.05f), Palette.GiftGold);
        }

        void RedLamp(Vector3 c)
        {
            var l = new GameObject("RedLamp").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.transform.position = c + Vector3.up * (WallHeight - 0.4f);
            l.type = LightType.Point;
            l.color = new Color(1f, 0.15f, 0.1f);
            l.range = 9f;
            l.intensity = 2.5f;
            Prim.GlowBox(transform, "LampBulb", l.transform.position, Vector3.one * 0.3f, Color.red);
        }
    }

    /// <summary>
    /// The maze monster. Original design: very tall pink plush with long dangly arms and a huge glowing grin.
    /// Patrols random cells, chases on line-of-sight, stunned for a few seconds by any hit.
    /// </summary>
    public class MazeStalker : MonoBehaviour
    {
        public float PatrolSpeed = 3f;
        public float ChaseSpeed = 7f;
        public float SightRange = 22f;
        public float GraceTime = 6f;

        Level2_HorrorMaze maze;
        List<Vector3> path = new List<Vector3>();
        int pathIndex;
        float repath, stun, lastSeen = -99f, catchCd, grace;
        bool chasing, enraged;
        ProceduralAnimator anim;

        public static MazeStalker Create(Transform parent, Level2_HorrorMaze maze, Vector3 pos)
        {
            var go = Prim.Empty(parent, "GrinnyLongarms", pos);
            var col = go.AddComponent<CapsuleCollider>();
            col.height = 3.4f; col.radius = 0.6f; col.center = Vector3.up * 1.7f;
            var hp = go.AddComponent<Health>();
            hp.Team = Team.Enemy;
            hp.SetMax(99999f);
            var s = go.AddComponent<MazeStalker>();
            s.maze = maze;
            s.grace = s.GraceTime;
            Color pink = new Color(1f, 0.45f, 0.7f);
            s.anim = HumanoidBuilder.Build(go.transform, 3.4f, pink, pink, pink, 0.2f);
            s.anim.LeftArm.localScale = new Vector3(1, 2.2f, 1);
            s.anim.RightArm.localScale = new Vector3(1, 2.2f, 1);
            s.anim.SwingAngle = 25f;
            var head = s.anim.Body.Find("Head");
            Vector3 hp0 = head ? head.localPosition : Vector3.up * 3f;
            Prim.GlowBox(s.anim.Body, "Grin", hp0 + new Vector3(0, -0.12f, 0.3f), new Vector3(0.55f, 0.12f, 0.05f), Color.white);
            Prim.GlowBox(s.anim.Body, "EyeL", hp0 + new Vector3(-0.14f, 0.12f, 0.3f), new Vector3(0.12f, 0.12f, 0.05f), Color.black);
            Prim.GlowBox(s.anim.Body, "EyeR", hp0 + new Vector3(0.14f, 0.12f, 0.3f), new Vector3(0.12f, 0.12f, 0.05f), Color.black);
            hp.OnDamaged += (a, k) => s.Stun();
            return s;
        }

        public void Stun()
        {
            stun = 3f;
            FX.Pop(transform.position + Vector3.up * 2.5f, Color.cyan, 2f);
            GetComponent<Health>().ResetFull();
        }

        public void Enrage()
        {
            enraged = true;
            ChaseSpeed *= 1.1f;
            chasing = true;
            lastSeen = Time.time;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var p = GameManager.I ? GameManager.I.Player : null;
            if (!p || maze == null) return;
            if (anim) anim.Tick(chasing ? 0.9f : 0.3f, true, dt);

            grace -= dt;
            catchCd -= dt;
            if (grace > 0f) return;
            if (stun > 0f)
            {
                stun -= dt;
                transform.Rotate(0, 400f * dt, 0);
                return;
            }

            Vector3 eye = transform.position + Vector3.up * 2.8f;
            Vector3 toPlayer = p.Center - eye;
            bool sees = toPlayer.magnitude < SightRange &&
                        !Physics.Linecast(eye, p.Center, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            if (sees) { lastSeen = Time.time; if (!chasing) GameManager.I.Hud.Toast("IT SEES YOU. RUN.", 1.5f); chasing = true; }
            if (chasing && !enraged && Time.time - lastSeen > 5f) chasing = false;

            repath -= dt;
            if (repath <= 0f || pathIndex >= path.Count)
            {
                repath = chasing ? 0.5f : 5f;
                var target = chasing ? maze.WorldToCell(p.transform.position) : maze.RandomCell();
                path = maze.FindPath(maze.WorldToCell(transform.position), target);
                pathIndex = 0;
            }

            if (pathIndex < path.Count)
            {
                Vector3 wp = path[pathIndex];
                wp.y = transform.position.y;
                float spd = chasing ? ChaseSpeed : PatrolSpeed;
                transform.position = Vector3.MoveTowards(transform.position, wp, spd * dt);
                Vector3 d = wp - transform.position;
                if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 10f * dt);
                if (d.magnitude < 0.2f) pathIndex++;
            }
            if (chasing && sees && toPlayer.magnitude < 6f)
            {
                // final lunge straight at the player
                Vector3 flat = p.transform.position - transform.position; flat.y = 0;
                transform.position += flat.normalized * ChaseSpeed * 0.5f * dt;
            }

            if (catchCd <= 0f && Vector3.Distance(transform.position, p.transform.position) < 1.8f)
            {
                catchCd = 2f;
                grace = 2.5f;
                maze.PlayerCaught();
                path.Clear();
            }

            if (chasing && GameManager.I.Cam) GameManager.I.Cam.Shake(0.02f);
        }
    }
}
