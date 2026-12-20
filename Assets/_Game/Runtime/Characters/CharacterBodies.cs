using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// Placeholder bodies built from primitives. Each returns a ProceduralRig with limb pivots.
    /// To use a real model, replace one Build method and keep the rig fields (or swap in an Animator).
    /// </summary>
    public static class CharacterBodies
    {
        public static ProceduralRig Build(CharacterId id, Transform parent)
        {
            var root = Shapes.Empty(parent, "Visual");
            var body = Shapes.Empty(root, "Body");
            var rig = root.gameObject.AddComponent<ProceduralRig>();
            rig.Root = root;
            rig.Body = body;
            switch (id)
            {
                case CharacterId.KungFuCat: Cat(rig, body); break;
                case CharacterId.LankyWebSlinger: Lanky(rig, body); break;
                case CharacterId.CyberDriver: Cyber(rig, body); break;
                default: Baby(rig, body); break;
            }
            return rig;
        }

        static Transform Limb(Transform parent, string name, Vector3 pivot, float length, float thick, Color c)
        {
            var p = Shapes.Empty(parent, name, pivot);
            Shapes.Pill(p, name + "Mesh", new Vector3(0f, -length * 0.5f, 0f), new Vector3(thick, length * 0.5f, thick), c);
            return p;
        }

        static void Cat(ProceduralRig r, Transform b)
        {
            Color fur = new Color(1f, 0.6f, 0.2f), silk = new Color(0.8f, 0.05f, 0.1f), gold = new Color(1f, 0.8f, 0.15f);
            Shapes.Tube(b, "Robe", new Vector3(0f, 0.68f, 0f), new Vector3(0.48f, 0.27f, 0.42f), silk);
            Shapes.Box(b, "Trim", new Vector3(0f, 0.86f, 0.2f), new Vector3(0.06f, 0.3f, 0.04f), gold, false);
            Shapes.Box(b, "Sash", new Vector3(0f, 0.56f, 0f), new Vector3(0.5f, 0.07f, 0.45f), gold, false);
            Shapes.Ball(b, "Head", new Vector3(0f, 1.1f, 0f), new Vector3(0.52f, 0.45f, 0.47f), fur);
            Shapes.Box(b, "EarL", new Vector3(-0.16f, 1.33f, 0f), new Vector3(0.12f, 0.16f, 0.06f), fur, false).transform.localRotation = Quaternion.Euler(0f, 0f, 20f);
            Shapes.Box(b, "EarR", new Vector3(0.16f, 1.33f, 0f), new Vector3(0.12f, 0.16f, 0.06f), fur, false).transform.localRotation = Quaternion.Euler(0f, 0f, -20f);
            Shapes.Box(b, "EyeL", new Vector3(-0.1f, 1.14f, 0.22f), new Vector3(0.08f, 0.1f, 0.03f), Color.black, false);
            Shapes.Box(b, "EyeR", new Vector3(0.1f, 1.14f, 0.22f), new Vector3(0.08f, 0.1f, 0.03f), Color.black, false);
            Shapes.Box(b, "Cap", new Vector3(0f, 1.34f, 0f), new Vector3(0.28f, 0.06f, 0.28f), Color.black, false);
            Shapes.Tube(b, "Tail", new Vector3(0f, 0.55f, -0.32f), new Vector3(0.08f, 0.28f, 0.08f), fur).transform.localRotation = Quaternion.Euler(-50f, 0f, 0f);
            r.ArmL = Limb(b, "ArmL", new Vector3(-0.25f, 0.86f, 0f), 0.38f, 0.11f, silk);
            r.ArmR = Limb(b, "ArmR", new Vector3(0.25f, 0.86f, 0f), 0.38f, 0.11f, silk);
            r.LegL = Limb(b, "LegL", new Vector3(-0.1f, 0.45f, 0f), 0.45f, 0.13f, fur);
            r.LegR = Limb(b, "LegR", new Vector3(0.1f, 0.45f, 0f), 0.45f, 0.13f, fur);
            r.StepRate = 13f;
        }

        static void Lanky(ProceduralRig r, Transform b)
        {
            Color red = new Color(0.85f, 0.1f, 0.15f), blue = new Color(0.15f, 0.25f, 0.8f);
            Shapes.Pill(b, "Torso", new Vector3(0f, 1.65f, 0f), new Vector3(0.45f, 0.5f, 0.3f), red);
            Shapes.Ball(b, "Head", new Vector3(0f, 2.35f, 0f), new Vector3(0.38f, 0.48f, 0.38f), red);
            Shapes.GlowBox(b, "EyeL", new Vector3(-0.09f, 2.38f, 0.17f), new Vector3(0.12f, 0.08f, 0.05f), Color.white);
            Shapes.GlowBox(b, "EyeR", new Vector3(0.09f, 2.38f, 0.17f), new Vector3(0.12f, 0.08f, 0.05f), Color.white);
            r.ArmL = Limb(b, "ArmL", new Vector3(-0.3f, 2f, 0f), 1.15f, 0.13f, red);
            r.ArmR = Limb(b, "ArmR", new Vector3(0.3f, 2f, 0f), 1.15f, 0.13f, red);
            r.LegL = Limb(b, "LegL", new Vector3(-0.12f, 1.2f, 0f), 1.2f, 0.15f, blue);
            r.LegR = Limb(b, "LegR", new Vector3(0.12f, 1.2f, 0f), 1.2f, 0.15f, blue);
            r.SwingAngle = 55f; r.StepRate = 7f;
        }

        static void Cyber(ProceduralRig r, Transform b)
        {
            Color jacket = new Color(0.08f, 0.08f, 0.12f), pink = new Color(1f, 0.2f, 0.75f), cyan = new Color(0.1f, 0.95f, 1f);
            Shapes.Box(b, "Torso", new Vector3(0f, 1.2f, 0f), new Vector3(0.58f, 0.68f, 0.34f), jacket, false);
            Shapes.GlowBox(b, "Trim", new Vector3(0f, 1.2f, 0.18f), new Vector3(0.05f, 0.68f, 0.02f), pink);
            Shapes.Ball(b, "Head", new Vector3(0f, 1.7f, 0f), new Vector3(0.33f, 0.35f, 0.33f), new Color(0.85f, 0.65f, 0.5f));
            Shapes.GlowBox(b, "Visor", new Vector3(0f, 1.72f, 0.15f), new Vector3(0.32f, 0.08f, 0.06f), cyan);
            r.ArmL = Limb(b, "ArmL", new Vector3(-0.37f, 1.5f, 0f), 0.72f, 0.15f, jacket);
            r.ArmR = Limb(b, "ArmR", new Vector3(0.37f, 1.5f, 0f), 0.72f, 0.15f, jacket);
            r.LegL = Limb(b, "LegL", new Vector3(-0.15f, 0.86f, 0f), 0.86f, 0.19f, new Color(0.2f, 0.2f, 0.25f));
            r.LegR = Limb(b, "LegR", new Vector3(0.15f, 0.86f, 0f), 0.86f, 0.19f, new Color(0.2f, 0.2f, 0.25f));
        }

        static void Baby(ProceduralRig r, Transform b)
        {
            Color skin = new Color(0.3f, 0.7f, 0.25f);
            Shapes.Ball(b, "Diaper", new Vector3(0f, 0.45f, 0f), new Vector3(0.75f, 0.4f, 0.6f), Color.white);
            Shapes.Ball(b, "Torso", new Vector3(0f, 0.8f, 0f), new Vector3(0.95f, 0.65f, 0.7f), skin);
            Shapes.Ball(b, "Head", new Vector3(0f, 1.25f, 0f), new Vector3(0.7f, 0.65f, 0.65f), skin);
            Shapes.Box(b, "Brow", new Vector3(0f, 1.35f, 0.3f), new Vector3(0.4f, 0.05f, 0.05f), Color.black, false);
            r.ArmL = Limb(b, "ArmL", new Vector3(-0.5f, 1f, 0f), 0.55f, 0.25f, skin);
            r.ArmR = Limb(b, "ArmR", new Vector3(0.5f, 1f, 0f), 0.55f, 0.25f, skin);
            Shapes.Ball(r.ArmL, "FistL", new Vector3(0f, -0.6f, 0f), Vector3.one * 0.38f, skin);
            Shapes.Ball(r.ArmR, "FistR", new Vector3(0f, -0.6f, 0f), Vector3.one * 0.38f, skin);
            r.LegL = Limb(b, "LegL", new Vector3(-0.2f, 0.38f, 0f), 0.38f, 0.22f, skin);
            r.LegR = Limb(b, "LegR", new Vector3(0.2f, 0.38f, 0f), 0.38f, 0.22f, skin);
            r.ArmRest = new Vector3(0f, 0f, 18f); r.SwingAngle = 30f; r.StepRate = 11f;
        }
    }
}
