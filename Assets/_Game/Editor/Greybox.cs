using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SantaLost.EditorTools
{
    /// <summary>
    /// Editor-time greybox building: saved scenes must reference material assets, not runtime materials,
    /// so every colour gets one shared asset in Assets/_Game/Art/Greybox (also keeps draw calls batchable).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // statics are reset by hand: no domain reload
    public static class Greybox
    {
        const string Dir = "Assets/_Game/Art/Greybox";
        static readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();

        public static Material Mat(Color c)
        {
            if (cache.TryGetValue(c, out var m) && m != null) return m;
            Directory.CreateDirectory(Dir);
            string path = Dir + "/Grey_" + ColorUtility.ToHtmlStringRGB(c) + ".mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.SetColor("_BaseColor", c);
                m.SetFloat("_Smoothness", 0.05f);
                m.enableInstancing = true;
                AssetDatabase.CreateAsset(m, path);
            }
            return cache[c] = m;
        }

        public static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Color c, float yaw = 0f, float pitch = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(pitch, yaw, 0f));
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = Mat(c);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        /// <summary>A ramp whose top surface rises 'rise' metres over 'length' metres, starting at 'start'.</summary>
        public static GameObject Ramp(Transform parent, string name, Vector3 start, float length, float rise, float width, float yaw, Color c)
        {
            float angle = Mathf.Atan2(rise, length) * Mathf.Rad2Deg;
            float slant = Mathf.Sqrt(length * length + rise * rise);
            Quaternion rot = Quaternion.Euler(-angle, yaw, 0f);
            Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector3 center = start + dir * (length * 0.5f) + Vector3.up * (rise * 0.5f) - rot * Vector3.up * 0.25f;
            var go = Box(parent, name, center, new Vector3(width, 0.5f, slant), c);
            go.transform.rotation = rot;
            return go;
        }

        public static void CreateBaseMaterials()
        {
            const string res = "Assets/_Game/Resources/Materials";
            Directory.CreateDirectory(res);
            Make(res + "/BaseLit.mat", "Universal Render Pipeline/Lit", false);
            Make(res + "/BaseLitGlow.mat", "Universal Render Pipeline/Lit", true);
            Make(res + "/BaseUnlit.mat", "Universal Render Pipeline/Unlit", false);
        }

        static void Make(string path, string shader, bool emission)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            var m = new Material(Shader.Find(shader));
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
            if (emission)
            {
                // keeps the emission shader variant in WebGL builds for runtime glow materials
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.white);
            }
            AssetDatabase.CreateAsset(m, path);
        }
    }
}
