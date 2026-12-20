using System.Collections.Generic;
using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// Shared flat-colour materials (retro look). Materials are cached per colour so the
    /// SRP Batcher can batch everything. Base materials live in Resources/ (created by the
    /// "Santa Chaos > Setup Project" menu) so the shaders survive WebGL build stripping.
    /// </summary>
    public static class Palette
    {
        // ---- the brainrot colour set: loud, mismatched, on purpose ----
        public static readonly Color Asphalt = new Color(0.18f, 0.18f, 0.21f);
        public static readonly Color Sidewalk = new Color(0.55f, 0.53f, 0.5f);
        public static readonly Color Grass = new Color(0.33f, 0.55f, 0.3f);
        public static readonly Color Snow = new Color(0.92f, 0.95f, 1f);
        public static readonly Color LaneYellow = new Color(1f, 0.85f, 0.2f);
        public static readonly Color SantaRed = new Color(0.85f, 0.1f, 0.12f);
        public static readonly Color GiftGold = new Color(1f, 0.8f, 0.15f);
        public static readonly Color NeonPink = new Color(1f, 0.2f, 0.75f);
        public static readonly Color NeonCyan = new Color(0.1f, 0.95f, 1f);
        public static readonly Color GrinchGreen = new Color(0.45f, 0.75f, 0.15f);
        public static readonly Color HulkGreen = new Color(0.3f, 0.7f, 0.25f);
        public static readonly Color Steel = new Color(0.45f, 0.48f, 0.52f);
        public static readonly Color HazardOrange = new Color(1f, 0.55f, 0.05f);
        public static readonly Color Wood = new Color(0.55f, 0.38f, 0.2f);
        public static readonly Color Black = new Color(0.06f, 0.06f, 0.07f);
        public static readonly Color White = Color.white;

        public static readonly Color[] BuildingColors =
        {
            new Color(0.85f, 0.55f, 0.45f), new Color(0.55f, 0.65f, 0.85f), new Color(0.95f, 0.85f, 0.55f),
            new Color(0.6f, 0.85f, 0.65f), new Color(0.8f, 0.6f, 0.85f), new Color(0.9f, 0.9f, 0.88f),
            new Color(0.5f, 0.5f, 0.55f), new Color(0.95f, 0.6f, 0.7f), new Color(0.45f, 0.75f, 0.8f),
        };

        public static readonly Color[] ClothesColors =
        {
            Color.red, Color.blue, Color.yellow, new Color(1f, 0.5f, 0f), new Color(0.6f, 0f, 1f),
            Color.green, Color.cyan, Color.magenta, Color.white, new Color(0.3f, 0.2f, 0.1f),
        };

        static Material litBase, unlitBase;
        static readonly Dictionary<Color, Material> lit = new Dictionary<Color, Material>();
        static readonly Dictionary<Color, Material> glow = new Dictionary<Color, Material>();
        static readonly Dictionary<Color, Material> unlit = new Dictionary<Color, Material>();

        static Material LitBase
        {
            get
            {
                if (litBase) return litBase;
                litBase = Resources.Load<Material>("SantaChaos_BaseLit");
                if (!litBase)
                {
                    var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    litBase = new Material(sh);
                }
                return litBase;
            }
        }

        static Material UnlitBase
        {
            get
            {
                if (unlitBase) return unlitBase;
                unlitBase = Resources.Load<Material>("SantaChaos_Unlit");
                if (!unlitBase)
                {
                    var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                    unlitBase = new Material(sh);
                }
                return unlitBase;
            }
        }

        /// <summary>Flat, matte, lit material.</summary>
        public static Material Get(Color c)
        {
            if (lit.TryGetValue(c, out var m) && m) return m;
            m = new Material(LitBase) { name = "Lit_" + ColorUtility.ToHtmlStringRGB(c) };
            m.SetColor("_BaseColor", c);
            m.color = c;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
            lit[c] = m;
            return m;
        }

        /// <summary>Lit material that also glows (windows, neon, gifts).</summary>
        public static Material Glow(Color c, float intensity = 2f)
        {
            if (glow.TryGetValue(c, out var m) && m) return m;
            m = new Material(Get(c)) { name = "Glow_" + ColorUtility.ToHtmlStringRGB(c) };
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            m.SetColor("_EmissionColor", c * intensity);
            glow[c] = m;
            return m;
        }

        /// <summary>Unlit colour (lines, particles, web strings, tracers).</summary>
        public static Material Unlit(Color c)
        {
            if (unlit.TryGetValue(c, out var m) && m) return m;
            m = new Material(UnlitBase) { name = "Unlit_" + ColorUtility.ToHtmlStringRGB(c) };
            m.SetColor("_BaseColor", c);
            m.color = c;
            unlit[c] = m;
            return m;
        }

        public static Color Random(Color[] set) => set[UnityEngine.Random.Range(0, set.Length)];
    }
}
