using System.Collections;
using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// Throwaway visual effects made from primitives: hit pops, tracers, shockwave rings.
    /// Cheap on purpose (WebGL). Replace with particle prefabs whenever you like.
    /// </summary>
    public class FX : MonoBehaviour
    {
        static FX runner;
        static FX Runner
        {
            get
            {
                if (!runner) runner = new GameObject("[FX]").AddComponent<FX>();
                return runner;
            }
        }

        /// <summary>A little expanding/fading ball. Use for punches, impacts, pickups.</summary>
        public static void Pop(Vector3 pos, Color c, float size = 1f, float life = 0.25f)
        {
            var go = Prim.Make(PrimitiveType.Sphere, null, "fx_pop", pos, Vector3.one * size * 0.3f, Palette.Glow(c, 3f), false);
            Runner.StartCoroutine(Runner.Grow(go.transform, size, life));
        }

        /// <summary>Flat ring that expands (ground slam, boss shockwaves).</summary>
        public static void Ring(Vector3 pos, Color c, float radius, float life = 0.4f)
        {
            var go = Prim.Make(PrimitiveType.Cylinder, null, "fx_ring", pos, new Vector3(0.5f, 0.02f, 0.5f), Palette.Glow(c, 2f), false);
            Runner.StartCoroutine(Runner.Flat(go.transform, radius * 2f, life));
        }

        /// <summary>Instant line between two points (gun tracer, laser).</summary>
        public static void Tracer(Vector3 a, Vector3 b, Color c, float width = 0.06f, float life = 0.06f)
        {
            var go = new GameObject("fx_tracer");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.SetPosition(0, a);
            lr.SetPosition(1, b);
            lr.startWidth = lr.endWidth = width;
            lr.sharedMaterial = Palette.Unlit(c);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Destroy(go, life);
        }

        IEnumerator Grow(Transform t, float size, float life)
        {
            float time = 0;
            while (time < life && t)
            {
                time += Time.deltaTime;
                t.localScale = Vector3.one * Mathf.Lerp(size * 0.3f, size, time / life);
                yield return null;
            }
            if (t) Destroy(t.gameObject);
        }

        IEnumerator Flat(Transform t, float diameter, float life)
        {
            float time = 0;
            while (time < life && t)
            {
                time += Time.deltaTime;
                float d = Mathf.Lerp(0.5f, diameter, time / life);
                t.localScale = new Vector3(d, 0.02f, d);
                yield return null;
            }
            if (t) Destroy(t.gameObject);
        }
    }
}
