using UnityEngine;

namespace SantaLost
{
    public enum Difficulty { Easy = 0, Medium = 1, Hard = 2 }

    /// <summary>All difficulty numbers for one setting. Assets live in Resources/Difficulty.</summary>
    [CreateAssetMenu(menuName = "Santa Lost/Difficulty Profile")]
    public sealed class DifficultyProfile : ScriptableObject
    {
        [Header("Player")]
        public float damageTaken = 1f;
        [Range(0, 1)] public float aimAssist = 0.4f;

        [Header("Level 1 - Construction")]
        [Tooltip("1 = keep every checkpoint, 0.5 = keep every second one.")]
        [Range(0, 1)] public float checkpointDensity = 0.75f;
        [Range(0, 1)] public float movingHazards = 0.4f;

        [Header("Level 2 - Maze")]
        public float stalkerSpeed = 1f;
        public float stalkerHearing = 1f;
        [Tooltip("How long the stalker keeps searching after losing the player. Longer is harder.")]
        public float stalkerSearchSeconds = 10f;

        [Header("Level 3 - Rush")]
        public int lankiesToDefeat = 25;
        public float timeLimit = 150f;
        public float secondsPerKill = 2f;
        public float lankyHealth = 1f;
        [Tooltip("How many lankies may attack at the same time.")]
        public int attackTokens = 2;

        [Header("Level 4 - Boss")]
        public float bossHealth = 1f;
        public float telegraphTime = 1f;

        /// <summary>Starting values from the design spec, section 9.</summary>
        public static DifficultyProfile CreateDefault(Difficulty d)
        {
            var p = CreateInstance<DifficultyProfile>();
            p.name = d.ToString();
            switch (d)
            {
                case Difficulty.Easy:
                    p.damageTaken = 0.6f; p.aimAssist = 0.8f;
                    p.checkpointDensity = 1f; p.movingHazards = 0f;
                    p.stalkerSpeed = 0.8f; p.stalkerHearing = 0.7f; p.stalkerSearchSeconds = 6f;
                    p.lankiesToDefeat = 15; p.secondsPerKill = 3f; p.attackTokens = 1;
                    p.bossHealth = 0.7f; p.telegraphTime = 1.35f;
                    break;
                case Difficulty.Hard:
                    p.damageTaken = 1.4f; p.aimAssist = 0f;
                    p.checkpointDensity = 0.5f; p.movingHazards = 1f;
                    p.stalkerSpeed = 1.15f; p.stalkerHearing = 1.4f; p.stalkerSearchSeconds = 16f;
                    p.lankiesToDefeat = 35; p.secondsPerKill = 1f; p.lankyHealth = 1.5f; p.attackTokens = 4;
                    p.bossHealth = 1.4f; p.telegraphTime = 0.75f;
                    break;
            }
            return p;
        }
    }
}
