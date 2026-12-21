using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// Everything that makes one character move differently. One asset per character in
    /// Resources/Characters. The motor reads these numbers; abilities add behaviour on top.
    /// Jumps are tuned by height and time to the top (not by force), so designers think in metres and seconds.
    /// </summary>
    [CreateAssetMenu(menuName = "Santa Lost/Ability Set")]
    public sealed class AbilitySet : ScriptableObject
    {
        public CharacterId id;
        public string displayName = "Character";
        [TextArea] public string blurb;
        public Color menuColor = Color.white;

        [Header("Body")]
        public float height = 1.8f;
        public float radius = 0.4f;
        public float maxHealth = 100f;
        [Tooltip("Scales incoming hits' reach; the cat's small body is harder to hit.")]
        public float hurtboxScale = 1f;

        [Header("Ground movement (m/s)")]
        public float walkSpeed = 4f;
        public float runSpeed = 7f;
        public float sprintSpeed = 10f;
        [Tooltip("Seconds of sprinting to reach full sprint speed.")]
        public float sprintBuildTime = 0.5f;
        public float acceleration = 45f;
        public float deceleration = 55f;
        [Tooltip("Degrees per second. Low values feel heavy.")]
        public float turnSpeed = 900f;
        [Tooltip("0..1 of ground acceleration available in the air.")]
        public float airControl = 0.5f;

        [Header("Jump")]
        public float jumpHeight = 1.6f;
        public float timeToApex = 0.36f;
        [Tooltip("Gravity multiplier while falling; >1 makes jumps snappier.")]
        public float fallGravityScale = 1.6f;
        [Tooltip("Gravity multiplier when jump is released early (short hop).")]
        public float lowJumpGravityScale = 2.2f;
        public float maxFallSpeed = 40f;
        public float coyoteTime = 0.12f;
        public float jumpBuffer = 0.14f;
        public int extraAirJumps;
        [Tooltip("The character's ability handles ground jumps itself (Baby Smash's charged jump).")]
        public bool customGroundJump;

        [Header("Feel")]
        public float landSquash = 0.25f;
        public float leanAmount = 12f;
        public float cameraHeight = 1.5f;

        /// <summary>Gravity that produces jumpHeight in timeToApex: g = 2h / t^2.</summary>
        public float Gravity => 2f * jumpHeight / (timeToApex * timeToApex);

        /// <summary>Launch speed for a jump of the given height under this set's gravity: v = sqrt(2 g h).</summary>
        public float JumpVelocity(float height) => Mathf.Sqrt(2f * Gravity * Mathf.Max(0f, height));
    }
}
