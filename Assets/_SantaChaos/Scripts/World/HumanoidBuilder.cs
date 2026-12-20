using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// Builds a primitive humanoid body for NPCs and enemies (pedestrians, Lankies, Santa...).
    /// Returns the ProceduralAnimator so the owner can tick limb swing.
    /// </summary>
    public static class HumanoidBuilder
    {
        public static readonly string[] Hats = { "none", "cone", "toilet", "crown", "sombrero", "propeller", "fish" };

        public static ProceduralAnimator Build(Transform parent, float height, Color shirt, Color pants, Color skin,
            float limbThick = 0.16f, string hat = "none")
        {
            var visual = Prim.Empty(parent, "Visual").transform;
            var body = Prim.Empty(visual, "Body").transform;
            var anim = visual.gameObject.AddComponent<ProceduralAnimator>();
            anim.Body = body;

            float s = height / 1.8f;
            float hip = 0.85f * s, shoulder = 1.45f * s;
            Prim.Box(body, "Torso", new Vector3(0, (hip + shoulder) * 0.5f, 0), new Vector3(0.5f * s, shoulder - hip + 0.1f, 0.3f * s), shirt, false);
            Prim.Sphere(body, "Head", new Vector3(0, shoulder + 0.2f * s, 0), Vector3.one * 0.34f * s, skin);
            Prim.Box(body, "EyeL", new Vector3(-0.07f * s, shoulder + 0.24f * s, 0.15f * s), new Vector3(0.05f, 0.06f, 0.02f) * s, Palette.Black, false);
            Prim.Box(body, "EyeR", new Vector3(0.07f * s, shoulder + 0.24f * s, 0.15f * s), new Vector3(0.05f, 0.06f, 0.02f) * s, Palette.Black, false);

            anim.LeftArm = Limb(body, new Vector3(-0.32f * s, shoulder, 0), 0.65f * s, limbThick * s, shirt);
            anim.RightArm = Limb(body, new Vector3(0.32f * s, shoulder, 0), 0.65f * s, limbThick * s, shirt);
            anim.LeftLeg = Limb(body, new Vector3(-0.12f * s, hip, 0), hip, limbThick * 1.2f * s, pants);
            anim.RightLeg = Limb(body, new Vector3(0.12f * s, hip, 0), hip, limbThick * 1.2f * s, pants);

            AddHat(body, hat, shoulder + 0.38f * s, s);
            return anim;
        }

        static Transform Limb(Transform parent, Vector3 pivot, float length, float thick, Color c)
        {
            var p = Prim.Empty(parent, "Limb", pivot).transform;
            Prim.Box(p, "mesh", new Vector3(0, -length * 0.5f, 0), new Vector3(thick, length, thick), c, false);
            return p;
        }

        /// <summary>The brainrot hat collection. Add more silly hats here.</summary>
        public static void AddHat(Transform body, string hat, float y, float s)
        {
            switch (hat)
            {
                case "cone":
                    Prim.Cone(body, "Hat_Cone", new Vector3(0, y - 0.05f, 0), 0.18f * s, 0.45f * s, Palette.HazardOrange);
                    break;
                case "toilet":
                    Prim.Cylinder(body, "Hat_Toilet", new Vector3(0, y + 0.05f, 0), new Vector3(0.35f, 0.12f, 0.4f) * s, Color.white);
                    Prim.Box(body, "Hat_Tank", new Vector3(0, y + 0.2f * s, -0.15f * s), new Vector3(0.3f, 0.25f, 0.1f) * s, Color.white, false);
                    break;
                case "crown":
                    Prim.GlowBox(body, "Hat_Crown", new Vector3(0, y, 0), new Vector3(0.3f, 0.12f, 0.3f) * s, Palette.GiftGold);
                    break;
                case "sombrero":
                    Prim.Cylinder(body, "Hat_Brim", new Vector3(0, y - 0.05f, 0), new Vector3(0.8f, 0.02f, 0.8f) * s, new Color(0.9f, 0.75f, 0.3f));
                    Prim.Cylinder(body, "Hat_Top", new Vector3(0, y + 0.08f, 0), new Vector3(0.25f, 0.12f, 0.25f) * s, new Color(0.9f, 0.75f, 0.3f));
                    break;
                case "propeller":
                    Prim.Sphere(body, "Hat_Cap", new Vector3(0, y - 0.08f, 0), new Vector3(0.36f, 0.2f, 0.36f) * s, Palette.Random(Palette.ClothesColors));
                    var prop = Prim.Box(body, "Hat_Prop", new Vector3(0, y + 0.05f, 0), new Vector3(0.5f, 0.02f, 0.06f) * s, Color.red, false);
                    prop.AddComponent<Spinner>().Speed = new Vector3(0, 720, 0);
                    break;
                case "fish":
                    Prim.Capsule(body, "Hat_Fish", new Vector3(0, y, 0), new Vector3(0.15f, 0.3f, 0.15f) * s, new Color(0.5f, 0.7f, 0.9f))
                        .transform.localRotation = Quaternion.Euler(0, 0, 90);
                    break;
            }
        }
    }

    /// <summary>Spins forever. Used for propellers, portal rings, gifts.</summary>
    public class Spinner : MonoBehaviour
    {
        public Vector3 Speed = new Vector3(0, 90, 0);
        void Update() => transform.Rotate(Speed * Time.deltaTime, Space.Self);
    }

    /// <summary>Always faces the camera (world-space labels).</summary>
    public class Billboard : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam) transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
        }
    }
}
