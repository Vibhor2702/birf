using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// Base for the 4 levels. A level is a self-contained GameObject that builds itself in Build(),
    /// runs its own rules in Update(), and reports back with Complete() or Fail().
    /// Destroying the level GameObject removes everything it built.
    ///
    /// To add a new level: subclass this, register it in LevelFactory, add a name to GameManager.LevelNames
    /// and a portal in CityBuilder.
    /// </summary>
    public abstract class LevelBase : MonoBehaviour
    {
        public int Index;
        public Vector3 SpawnPoint = new Vector3(0, 1, 0);
        public Quaternion SpawnRotation = Quaternion.identity;
        public Vector3 Checkpoint;

        /// <summary>Seconds; 0 = no time limit.</summary>
        public float TimeLimit = 0f;
        public float KillY = -25f;

        public abstract string Title { get; }
        public abstract string Objective { get; }
        public virtual bool AllowVehicles => false;

        protected float timeLeft;
        protected bool finished;

        protected GameManager GM => GameManager.I;
        protected PlayerController Player => GameManager.I ? GameManager.I.Player : null;
        protected CharacterType Character => GameManager.I ? GameManager.I.SelectedCharacter : CharacterType.LankySpider;
        protected HUD Hud => GameManager.I ? GameManager.I.Hud : null;

        /// <summary>Build all geometry, enemies, pickups. Set SpawnPoint here.</summary>
        public abstract void Build();

        /// <summary>Called after the player is placed in the level.</summary>
        public virtual void Begin()
        {
            timeLeft = TimeLimit;
            Checkpoint = SpawnPoint;
            ApplyAtmosphere();
        }

        protected virtual void ApplyAtmosphere() => RetroLook.CityAtmosphere();

        protected virtual void Update()
        {
            if (finished || GM == null || GM.Paused) return;
            if (TimeLimit > 0f)
            {
                timeLeft -= Time.deltaTime;
                Hud.SetTimer(timeLeft);
                if (timeLeft <= 0f) { Fail("Out of time!"); return; }
            }
            if (Player && Player.transform.position.y < KillY) OnPlayerFell();
        }

        public virtual void OnPlayerFell()
        {
            if (!Player) return;
            Player.Ability.OnAreaChanged();
            Player.Teleport(Checkpoint + Vector3.up, Player.Visual ? Player.Visual.rotation : Quaternion.identity);
            Player.Health.TakeDamage(10f);
            Hud.Toast("Whoops. Back to checkpoint.");
        }

        public void SetCheckpoint(Vector3 p)
        {
            if ((p - Checkpoint).sqrMagnitude < 1f) return;
            Checkpoint = p;
            Hud.Toast("Checkpoint!");
        }

        public void Complete()
        {
            if (finished) return;
            finished = true;
            Hud.SetTimer(-1f);
            GM.CompleteLevel(Index);
        }

        public void Fail(string reason)
        {
            if (finished) return;
            finished = true;
            GM.FailLevel(reason);
        }

        // ---- shared builders ----

        /// <summary>Where Box() puts things. Point it at a child to static-batch level geometry.</summary>
        protected Transform BuildRoot;

        protected GameObject Box(string name, Vector3 pos, Vector3 size, Color c, bool collider = true)
            => Prim.Box(BuildRoot ? BuildRoot : transform, name, pos, size, c, collider);

        /// <summary>Creates a child for non-moving geometry; call StaticBatchingUtility.Combine on it when done.</summary>
        protected Transform BeginStatic()
        {
            BuildRoot = Prim.Empty(transform, "StaticGeometry").transform;
            return BuildRoot;
        }

        protected GiftPickup SpawnGift(Vector3 pos) => GiftPickup.Create(transform, pos, this);

        protected CheckpointZone AddCheckpoint(Vector3 pos, float radius = 3f) => CheckpointZone.Create(transform, pos, radius, this);
    }

    /// <summary>Touch it to set the respawn point.</summary>
    public class CheckpointZone : MonoBehaviour
    {
        public float Radius = 3f;
        LevelBase level;

        public static CheckpointZone Create(Transform parent, Vector3 pos, float radius, LevelBase level)
        {
            var go = Prim.Make(PrimitiveType.Cylinder, parent, "Checkpoint", pos, new Vector3(radius * 2f, 0.05f, radius * 2f), Palette.Glow(Palette.NeonCyan, 1f), false);
            var c = go.AddComponent<CheckpointZone>();
            c.Radius = radius;
            c.level = level;
            return c;
        }

        void Update()
        {
            var p = GameManager.I ? GameManager.I.Player : null;
            if (!p) return;
            Vector3 d = p.transform.position - transform.position;
            if (Mathf.Abs(d.y) < 2.5f && new Vector2(d.x, d.z).magnitude < Radius) level.SetCheckpoint(transform.position + Vector3.up * 0.5f);
        }
    }

    /// <summary>Maps level index -> level script. Swap a level by changing one line here.</summary>
    public static class LevelFactory
    {
        public static LevelBase Add(int index, GameObject root)
        {
            switch (index)
            {
                case 0: return root.AddComponent<Level1_ConstructionParkour>();
                case 1: return root.AddComponent<Level2_HorrorMaze>();
                case 2: return root.AddComponent<Level3_LankyArena>();
                default: return root.AddComponent<Level4_GrinchBoss>();
            }
        }
    }
}
