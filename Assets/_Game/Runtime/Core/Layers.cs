using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// Physics layers. Only Unity's built-in layers are used, so no TagManager edits are needed.
    /// Layer collision matrix: everything collides with everything (Unity default). Queries exclude the player.
    ///   0 Default        world, props, NPCs, enemies, traffic
    ///   2 Ignore Raycast the player and the car they drive (camera, aiming and AI line-of-sight rays skip it)
    ///   4 Water          trigger volumes only (kill planes, checkpoints, gates)
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // statics are reset by hand: no domain reload
    public static class Layers
    {
        public const int Default = 0;
        public const int Player = 2;
        public const int Triggers = 4;

        public static readonly int WorldMask = ~((1 << Player) | (1 << Triggers));
        public static readonly int PlayerMask = 1 << Player;

        public static void SetRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetRecursive(child.gameObject, layer);
        }
    }
}
