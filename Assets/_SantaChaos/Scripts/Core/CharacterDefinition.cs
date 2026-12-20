using UnityEngine;

namespace SantaChaos
{
    public enum CharacterType { LankySpider = 0, CyberRunner = 1, KungFuCat = 2, BabyHulk = 3 }

    /// <summary>
    /// Plain data for one playable character: stats + menu text. Tweak numbers here.
    /// The *behaviour* lives in each character's Ability script (Scripts/Characters).
    /// </summary>
    [System.Serializable]
    public class CharacterDefinition
    {
        public CharacterType Type;
        public string DisplayName;
        public string Blurb;
        public Color MenuColor;

        public float WalkSpeed = 6f;
        public float SprintSpeed = 10f;
        public float JumpHeight = 1.6f;
        public float Gravity = 25f;
        public float AirControl = 0.45f;
        public float MaxHealth = 100f;

        // CharacterController capsule
        public float Height = 2f;
        public float Radius = 0.4f;
    }

    public static class CharacterRoster
    {
        public static readonly CharacterDefinition[] All =
        {
            new CharacterDefinition
            {
                Type = CharacterType.LankySpider, DisplayName = "Lanky Spider-Guy",
                Blurb = "7ft of noodle limbs. Web-swings, wall-climbs, web-zips.",
                MenuColor = new Color(0.9f, 0.15f, 0.2f),
                WalkSpeed = 6.5f, SprintSpeed = 11f, JumpHeight = 2.2f, Gravity = 24f, AirControl = 0.6f,
                MaxHealth = 90f, Height = 2.6f, Radius = 0.35f,
            },
            new CharacterDefinition
            {
                Type = CharacterType.CyberRunner, DisplayName = "Cyber Runner 2077-ish",
                Blurb = "Neon jacket, blaster, and a car on speed-dial (F).",
                MenuColor = new Color(1f, 0.2f, 0.8f),
                WalkSpeed = 6f, SprintSpeed = 10f, JumpHeight = 1.5f, Gravity = 26f, AirControl = 0.4f,
                MaxHealth = 100f, Height = 2f, Radius = 0.4f,
            },
            new CharacterDefinition
            {
                Type = CharacterType.KungFuCat, DisplayName = "Kung Fu Mao",
                Blurb = "A cat in a qipao. Zoomies, double jump, karate combos.",
                MenuColor = new Color(1f, 0.6f, 0.1f),
                WalkSpeed = 8f, SprintSpeed = 16f, JumpHeight = 1.8f, Gravity = 28f, AirControl = 0.7f,
                MaxHealth = 80f, Height = 1.4f, Radius = 0.35f,
            },
            new CharacterDefinition
            {
                Type = CharacterType.BabyHulk, DisplayName = "Baby Smash",
                Blurb = "Diaper. Rage. Charge-jumps to rooftops and punches cars.",
                MenuColor = new Color(0.3f, 0.75f, 0.25f),
                WalkSpeed = 5.5f, SprintSpeed = 8.5f, JumpHeight = 1.4f, Gravity = 30f, AirControl = 0.35f,
                MaxHealth = 160f, Height = 1.6f, Radius = 0.55f,
            },
        };

        public static CharacterDefinition Get(CharacterType t) => All[(int)t];
    }
}
