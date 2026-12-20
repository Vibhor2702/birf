using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// Tiny helpers for building everything out of Unity primitives (no imported art needed).
    /// Swap any of these for real models later; gameplay code never depends on the visuals.
    /// </summary>
    public static class Prim
    {
        public static GameObject Make(PrimitiveType type, Transform parent, string name, Vector3 localPos,
            Vector3 scale, Material mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        public static GameObject Box(Transform parent, string name, Vector3 localPos, Vector3 scale, Color c, bool collider = true)
            => Make(PrimitiveType.Cube, parent, name, localPos, scale, Palette.Get(c), collider);

        public static GameObject GlowBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Color c, bool collider = false)
            => Make(PrimitiveType.Cube, parent, name, localPos, scale, Palette.Glow(c), collider);

        public static GameObject Sphere(Transform parent, string name, Vector3 localPos, Vector3 scale, Color c, bool collider = false)
            => Make(PrimitiveType.Sphere, parent, name, localPos, scale, Palette.Get(c), collider);

        public static GameObject Capsule(Transform parent, string name, Vector3 localPos, Vector3 scale, Color c, bool collider = false)
            => Make(PrimitiveType.Capsule, parent, name, localPos, scale, Palette.Get(c), collider);

        public static GameObject Cylinder(Transform parent, string name, Vector3 localPos, Vector3 scale, Color c, bool collider = false)
            => Make(PrimitiveType.Cylinder, parent, name, localPos, scale, Palette.Get(c), collider);

        public static GameObject Empty(Transform parent, string name, Vector3 localPos = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        /// <summary>Cheap "cone" (squashed, tapered look using a scaled cylinder + sphere top).</summary>
        public static GameObject Cone(Transform parent, string name, Vector3 localPos, float radius, float height, Color c)
        {
            var root = Empty(parent, name, localPos);
            int steps = 4;
            for (int i = 0; i < steps; i++)
            {
                float t = i / (float)steps;
                float r = Mathf.Lerp(radius, radius * 0.15f, t);
                Cylinder(root.transform, "tier" + i, new Vector3(0, height * t + height / steps * 0.5f, 0),
                    new Vector3(r * 2, height / steps * 0.5f, r * 2), c);
            }
            return root;
        }

        public static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayerRecursive(t.gameObject, layer);
        }
    }
}
