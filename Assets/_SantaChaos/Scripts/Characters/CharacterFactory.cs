using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// Builds a playable character: CharacterController + Health + PlayerController + the right Ability,
    /// plus a primitive "model". To use a real model later, replace the Build*Visual method for that
    /// character and keep the limb pivots (or swap ProceduralAnimator for an Animator).
    /// </summary>
    public static class CharacterFactory
    {
        public static PlayerController Spawn(CharacterType type, Vector3 pos, Quaternion rot)
        {
            var def = CharacterRoster.Get(type);
            var root = new GameObject("Player_" + type);
            root.transform.position = pos;
            root.AddComponent<CharacterController>();
            root.AddComponent<Health>();
            var pc = root.AddComponent<PlayerController>();

            var visual = Prim.Empty(root.transform, "Visual").transform;
            visual.rotation = rot;
            var body = Prim.Empty(visual, "Body").transform;
            var anim = visual.gameObject.AddComponent<ProceduralAnimator>();
            anim.Body = body;

            CharacterAbility ability;
            switch (type)
            {
                case CharacterType.LankySpider: BuildSpider(body, anim); ability = root.AddComponent<LankySpiderAbility>(); break;
                case CharacterType.CyberRunner: BuildCyber(body, anim); ability = root.AddComponent<CyberRunnerAbility>(); break;
                case CharacterType.KungFuCat: BuildCat(body, anim); ability = root.AddComponent<KungFuCatAbility>(); break;
                default: BuildHulk(body, anim); ability = root.AddComponent<BabyHulkAbility>(); break;
            }

            Prim.SetLayerRecursive(root, Layers.Player);
            pc.Init(def, visual, anim, ability);
            return pc;
        }

        /// <summary>Creates a pivot at 'pivot' with a limb mesh hanging down 'length'.</summary>
        static Transform Limb(Transform parent, string name, Vector3 pivot, float length, float thick, Color c, bool capsule = true)
        {
            var p = Prim.Empty(parent, name, pivot).transform;
            if (capsule) Prim.Capsule(p, name + "_mesh", new Vector3(0, -length * 0.5f, 0), new Vector3(thick, length * 0.5f, thick), c);
            else Prim.Box(p, name + "_mesh", new Vector3(0, -length * 0.5f, 0), new Vector3(thick, length, thick), c, false);
            return p;
        }

        // ---------------------------------------------------------------- Lanky Spider-Guy (2.6m)
        static void BuildSpider(Transform b, ProceduralAnimator a)
        {
            Color red = new Color(0.85f, 0.1f, 0.15f), blue = new Color(0.15f, 0.25f, 0.8f);
            Prim.Capsule(b, "Torso", new Vector3(0, 1.65f, 0), new Vector3(0.45f, 0.5f, 0.3f), red);
            Prim.Box(b, "Belt", new Vector3(0, 1.25f, 0), new Vector3(0.42f, 0.12f, 0.28f), blue, false);
            Prim.Sphere(b, "Head", new Vector3(0, 2.35f, 0), new Vector3(0.38f, 0.48f, 0.38f), red);
            Prim.GlowBox(b, "EyeL", new Vector3(-0.09f, 2.38f, 0.17f), new Vector3(0.12f, 0.08f, 0.05f), Color.white);
            Prim.GlowBox(b, "EyeR", new Vector3(0.09f, 2.38f, 0.17f), new Vector3(0.12f, 0.08f, 0.05f), Color.white);
            Prim.Box(b, "Spider", new Vector3(0, 1.75f, 0.16f), new Vector3(0.12f, 0.16f, 0.02f), Palette.Black, false);
            a.LeftArm = Limb(b, "ArmL", new Vector3(-0.3f, 2.0f, 0), 1.15f, 0.13f, red);
            a.RightArm = Limb(b, "ArmR", new Vector3(0.3f, 2.0f, 0), 1.15f, 0.13f, red);
            a.LeftLeg = Limb(b, "LegL", new Vector3(-0.12f, 1.2f, 0), 1.2f, 0.15f, blue);
            a.RightLeg = Limb(b, "LegR", new Vector3(0.12f, 1.2f, 0), 1.2f, 0.15f, blue);
            a.SwingAngle = 55f;
            a.StepRate = 7f;
        }

        // ---------------------------------------------------------------- Cyber Runner (2.0m)
        static void BuildCyber(Transform b, ProceduralAnimator a)
        {
            Color jacket = new Color(0.08f, 0.08f, 0.12f), pants = new Color(0.2f, 0.2f, 0.25f);
            Prim.Box(b, "Torso", new Vector3(0, 1.25f, 0), new Vector3(0.6f, 0.7f, 0.35f), jacket, false);
            Prim.GlowBox(b, "Trim", new Vector3(0, 1.25f, 0.18f), new Vector3(0.05f, 0.7f, 0.02f), Palette.NeonPink);
            Prim.GlowBox(b, "Collar", new Vector3(0, 1.6f, 0), new Vector3(0.62f, 0.06f, 0.37f), Palette.NeonCyan);
            Prim.Sphere(b, "Head", new Vector3(0, 1.78f, 0), new Vector3(0.34f, 0.36f, 0.34f), new Color(0.85f, 0.65f, 0.5f));
            Prim.Box(b, "Hair", new Vector3(0, 1.95f, -0.02f), new Vector3(0.12f, 0.18f, 0.4f), Palette.NeonPink, false);
            Prim.GlowBox(b, "Visor", new Vector3(0, 1.8f, 0.15f), new Vector3(0.32f, 0.08f, 0.06f), Palette.NeonCyan);
            a.LeftArm = Limb(b, "ArmL", new Vector3(-0.38f, 1.55f, 0), 0.75f, 0.16f, jacket, false);
            a.RightArm = Limb(b, "ArmR", new Vector3(0.38f, 1.55f, 0), 0.75f, 0.16f, jacket, false);
            Prim.Box(a.RightArm, "Gun", new Vector3(0, -0.75f, 0.15f), new Vector3(0.1f, 0.15f, 0.4f), Palette.Steel, false);
            Prim.GlowBox(a.RightArm, "GunGlow", new Vector3(0, -0.7f, 0.15f), new Vector3(0.11f, 0.03f, 0.3f), Palette.NeonCyan);
            a.LeftLeg = Limb(b, "LegL", new Vector3(-0.15f, 0.9f, 0), 0.9f, 0.2f, pants, false);
            a.RightLeg = Limb(b, "LegR", new Vector3(0.15f, 0.9f, 0), 0.9f, 0.2f, pants, false);
        }

        // ---------------------------------------------------------------- Kung Fu Mao (1.4m)
        static void BuildCat(Transform b, ProceduralAnimator a)
        {
            Color fur = new Color(1f, 0.6f, 0.2f), qipao = new Color(0.8f, 0.05f, 0.1f), gold = Palette.GiftGold;
            Prim.Cylinder(b, "Qipao", new Vector3(0, 0.75f, 0), new Vector3(0.5f, 0.3f, 0.45f), qipao);
            Prim.Box(b, "GoldTrim", new Vector3(0, 0.95f, 0.21f), new Vector3(0.06f, 0.35f, 0.04f), gold, false);
            Prim.Box(b, "Sash", new Vector3(0, 0.62f, 0), new Vector3(0.52f, 0.07f, 0.47f), gold, false);
            Prim.Sphere(b, "Head", new Vector3(0, 1.22f, 0), new Vector3(0.55f, 0.48f, 0.5f), fur);
            Prim.Box(b, "EarL", new Vector3(-0.17f, 1.47f, 0), new Vector3(0.12f, 0.16f, 0.06f), fur, false).transform.localRotation = Quaternion.Euler(0, 0, 20);
            Prim.Box(b, "EarR", new Vector3(0.17f, 1.47f, 0), new Vector3(0.12f, 0.16f, 0.06f), fur, false).transform.localRotation = Quaternion.Euler(0, 0, -20);
            Prim.Box(b, "EyeL", new Vector3(-0.11f, 1.26f, 0.23f), new Vector3(0.08f, 0.1f, 0.03f), Palette.Black, false);
            Prim.Box(b, "EyeR", new Vector3(0.11f, 1.26f, 0.23f), new Vector3(0.08f, 0.1f, 0.03f), Palette.Black, false);
            Prim.Box(b, "Hat", new Vector3(0, 1.48f, 0), new Vector3(0.3f, 0.06f, 0.3f), Palette.Black, false);
            Prim.Sphere(b, "HatBall", new Vector3(0, 1.53f, 0), Vector3.one * 0.08f, qipao);
            var tail = Prim.Cylinder(b, "Tail", new Vector3(0, 0.6f, -0.35f), new Vector3(0.08f, 0.3f, 0.08f), fur);
            tail.transform.localRotation = Quaternion.Euler(-50, 0, 0);
            a.LeftArm = Limb(b, "ArmL", new Vector3(-0.27f, 0.95f, 0), 0.4f, 0.11f, qipao);
            a.RightArm = Limb(b, "ArmR", new Vector3(0.27f, 0.95f, 0), 0.4f, 0.11f, qipao);
            a.LeftLeg = Limb(b, "LegL", new Vector3(-0.1f, 0.5f, 0), 0.5f, 0.13f, fur);
            a.RightLeg = Limb(b, "LegR", new Vector3(0.1f, 0.5f, 0), 0.5f, 0.13f, fur);
            a.StepRate = 13f;
        }

        // ---------------------------------------------------------------- Baby Smash (1.6m, wide)
        static void BuildHulk(Transform b, ProceduralAnimator a)
        {
            Color skin = Palette.HulkGreen;
            Prim.Sphere(b, "Diaper", new Vector3(0, 0.5f, 0), new Vector3(0.75f, 0.4f, 0.6f), Color.white);
            Prim.Sphere(b, "Torso", new Vector3(0, 0.85f, 0), new Vector3(0.95f, 0.65f, 0.7f), skin);
            Prim.Sphere(b, "Head", new Vector3(0, 1.32f, 0), new Vector3(0.7f, 0.65f, 0.65f), skin);
            Prim.Box(b, "Hair", new Vector3(0, 1.62f, 0), new Vector3(0.1f, 0.12f, 0.1f), Palette.Black, false);
            Prim.Box(b, "BrowAngry", new Vector3(0, 1.42f, 0.3f), new Vector3(0.4f, 0.05f, 0.05f), Palette.Black, false);
            Prim.Sphere(b, "Pacifier", new Vector3(0, 1.2f, 0.33f), new Vector3(0.18f, 0.12f, 0.08f), new Color(0.4f, 0.7f, 1f));
            a.LeftArm = Limb(b, "ArmL", new Vector3(-0.5f, 1.05f, 0), 0.55f, 0.25f, skin);
            a.RightArm = Limb(b, "ArmR", new Vector3(0.5f, 1.05f, 0), 0.55f, 0.25f, skin);
            Prim.Sphere(a.LeftArm, "FistL", new Vector3(0, -0.6f, 0), Vector3.one * 0.38f, skin);
            Prim.Sphere(a.RightArm, "FistR", new Vector3(0, -0.6f, 0), Vector3.one * 0.38f, skin);
            a.LeftLeg = Limb(b, "LegL", new Vector3(-0.2f, 0.4f, 0), 0.4f, 0.22f, skin);
            a.RightLeg = Limb(b, "LegR", new Vector3(0.2f, 0.4f, 0), 0.4f, 0.22f, skin);
            a.ArmRestEuler = new Vector3(0, 0, 18f);
            a.SwingAngle = 30f;
            a.StepRate = 11f;
        }
    }
}
