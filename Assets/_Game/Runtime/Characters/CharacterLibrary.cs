using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// Loads a character's AbilitySet from Resources/Characters/(id). If the asset is missing, the defaults below
    /// are used, so the game always runs. The Setup menu writes these defaults out as editable assets.
    /// </summary>
    public static class CharacterLibrary
    {
        public static AbilitySet Load(CharacterId id)
        {
            var asset = Resources.Load<AbilitySet>("Characters/" + id);
            return asset != null ? asset : CreateDefault(id);
        }

        public static AbilitySet CreateDefault(CharacterId id)
        {
            var s = ScriptableObject.CreateInstance<AbilitySet>();
            s.name = id.ToString();
            s.id = id;
            switch (id)
            {
                case CharacterId.LankyWebSlinger:
                    s.displayName = "Lanky Web-Slinger";
                    s.blurb = "Seven feet of noodle. Swings, clings, zips.";
                    s.menuColor = new Color(0.9f, 0.15f, 0.2f);
                    Body(s, 2.6f, 0.35f, 90f, 1.1f);
                    Ground(s, 4f, 8f, 12f, 42f, 48f, 720f, 0.7f);
                    Jump(s, 2.3f, 0.42f, 1.4f, 2f);
                    s.cameraHeight = 2.1f; s.leanAmount = 10f; s.landSquash = 0.2f;
                    break;
                case CharacterId.CyberDriver:
                    s.displayName = "Cyber Driver";
                    s.blurb = "Neon jacket, overheating blaster, car on speed dial.";
                    s.menuColor = new Color(1f, 0.25f, 0.8f);
                    Body(s, 1.9f, 0.4f, 100f, 1f);
                    Ground(s, 4f, 7f, 10f, 50f, 60f, 900f, 0.45f);
                    Jump(s, 1.5f, 0.34f, 1.7f, 2.2f);
                    s.cameraHeight = 1.6f; s.leanAmount = 8f;
                    break;
                case CharacterId.KungFuCat:
                    s.displayName = "Kung-Fu Cat";
                    s.blurb = "Fastest paws in town. Wall-runs, dashes, kicks.";
                    s.menuColor = new Color(1f, 0.6f, 0.1f);
                    Body(s, 1.3f, 0.3f, 80f, 0.7f);
                    Ground(s, 4.5f, 8.5f, 13f, 70f, 80f, 1080f, 0.65f);
                    Jump(s, 1.9f, 0.33f, 1.7f, 2.4f);
                    s.cameraHeight = 1.05f; s.leanAmount = 14f; s.landSquash = 0.3f;
                    break;
                default:
                    s.displayName = "Baby Smash";
                    s.blurb = "Diaper. Rage. Jumps over buildings, punches cars.";
                    s.menuColor = new Color(0.3f, 0.75f, 0.25f);
                    Body(s, 1.5f, 0.55f, 160f, 1.2f);
                    Ground(s, 3.5f, 6.5f, 15f, 26f, 30f, 420f, 0.5f);
                    s.sprintBuildTime = 2.4f;   // builds into an unstoppable charge
                    Jump(s, 1.3f, 0.32f, 1.8f, 2f);
                    s.cameraHeight = 1.25f; s.leanAmount = 6f; s.landSquash = 0.4f;
                    s.customGroundJump = true;
                    break;
            }
            return s;
        }

        static void Body(AbilitySet s, float height, float radius, float health, float hurtbox)
        {
            s.height = height; s.radius = radius; s.maxHealth = health; s.hurtboxScale = hurtbox;
        }

        static void Ground(AbilitySet s, float walk, float run, float sprint, float accel, float decel, float turn, float air)
        {
            s.walkSpeed = walk; s.runSpeed = run; s.sprintSpeed = sprint;
            s.acceleration = accel; s.deceleration = decel; s.turnSpeed = turn; s.airControl = air;
        }

        static void Jump(AbilitySet s, float height, float apex, float fall, float low)
        {
            s.jumpHeight = height; s.timeToApex = apex; s.fallGravityScale = fall; s.lowJumpGravityScale = low;
        }
    }
}
