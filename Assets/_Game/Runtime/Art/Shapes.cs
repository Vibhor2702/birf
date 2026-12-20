using System.Collections.Generic;
using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// Placeholder art: flat-colour materials (cached per colour so batching works) and primitive builders.
    /// Base materials live in Resources/Materials so their shaders survive WebGL build stripping.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // statics are reset by hand: no domain reload
    public static class Shapes
    {
        static Material litBase, unlitBase;
        static readonly Dictionary<Color, Material> lit = new Dictionary<Color, Material>();
        static readonly Dictionary<Color, Material> glow = new Dictionary<Color, Material>();
        static readonly Dictionary<Color, Material> unlit = new Dictionary<Color, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            litBase = unlitBase = null;
            lit.Clear();
            glow.Clear();
            unlit.Clear();
        }

        static Material Base(ref Material cache, string resource, string shader)
        {
            if (cache != null) return cache;
            cache = Resources.Load<Material>("Materials/" + resource);
            if (cache == null) cache = new Material(Shader.Find(shader));
            return cache;
        }

        public static Material Lit(Color c)
        {
            if (lit.TryGetValue(c, out var m) && m != null) return m;
            m = new Material(Base(ref litBase, "BaseLit", "Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
            return lit[c] = m;
        }

        public static Material Glow(Color c, float intensity = 2f)
        {
            if (glow.TryGetValue(c, out var m) && m != null) return m;
            m = new Material(Base(ref litBase, "BaseLitGlow", "Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * intensity);
            return glow[c] = m;
        }

        public static Material Unlit(Color c)
        {
            if (unlit.TryGetValue(c, out var m) && m != null) return m;
            m = new Material(Base(ref unlitBase, "BaseUnlit", "Universal Render Pipeline/Unlit"));
            m.SetColor("_BaseColor", c);
            return unlit[c] = m;
        }

        public static GameObject Make(PrimitiveType type, Transform parent, string name, Vector3 localPos, Vector3 scale,
            Material material, bool collider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider)
            {
                var col = go.GetComponent<Collider>();
                if (Application.isPlaying) Object.Destroy(col); else Object.DestroyImmediate(col);
            }
            return go;
        }

        public static GameObject Box(Transform parent, string name, Vector3 localPos, Vector3 size, Color c, bool collider = true)
            => Make(PrimitiveType.Cube, parent, name, localPos, size, Lit(c), collider);

        public static GameObject Ball(Transform parent, string name, Vector3 localPos, Vector3 size, Color c)
            => Make(PrimitiveType.Sphere, parent, name, localPos, size, Lit(c), false);

        public static GameObject Pill(Transform parent, string name, Vector3 localPos, Vector3 size, Color c)
            => Make(PrimitiveType.Capsule, parent, name, localPos, size, Lit(c), false);

        public static GameObject Tube(Transform parent, string name, Vector3 localPos, Vector3 size, Color c)
            => Make(PrimitiveType.Cylinder, parent, name, localPos, size, Lit(c), false);

        public static GameObject GlowBox(Transform parent, string name, Vector3 localPos, Vector3 size, Color c)
            => Make(PrimitiveType.Cube, parent, name, localPos, size, Glow(c), false);

        public static Transform Empty(Transform parent, string name, Vector3 localPos = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }
    }
}
