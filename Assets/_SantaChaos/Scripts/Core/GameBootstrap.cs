using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// Press Play in ANY scene and the game builds itself: this creates the GameManager
    /// if the scene doesn't already have one. Add a DisableSantaChaosBootstrap component
    /// to a scene to opt out (e.g. for an art test scene).
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            // Legacy template: only runs in its own scene while its parts are ported to Assets/_Game.
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Main") return;
            if (Object.FindAnyObjectByType<DisableSantaChaosBootstrap>() != null) return;
            if (Object.FindAnyObjectByType<GameManager>() != null) return;
            new GameObject("[SantaChaos] GameManager").AddComponent<GameManager>();
        }
    }

    /// <summary>Marker: put on any GameObject to stop the auto-bootstrap in that scene.</summary>
    public class DisableSantaChaosBootstrap : MonoBehaviour { }

    /// <summary>Physics layers used by the game (built-in layers only, so no TagManager edits needed).</summary>
    public static class Layers
    {
        /// Player + player's car live on "Ignore Raycast" so aiming / camera rays skip them.
        public const int Player = 2;
        public const int Default = 0;
        public static readonly int WorldMask = ~(1 << Player);
    }
}
