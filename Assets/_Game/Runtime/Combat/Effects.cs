using System.Collections.Generic;
using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// Pooled primitive effects: impact pops, expanding rings, tracer lines and debris chunks.
    /// Nothing is instantiated during play after warm-up, which avoids browser garbage-collection hitches.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // statics are reset by hand: no domain reload
    public sealed class Effects : MonoBehaviour
    {
        static Effects instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        static Effects I
        {
            get
            {
                if (instance == null)
                {
                    instance = new GameObject("[Effects]").AddComponent<Effects>();
                    DontDestroyOnLoad(instance.gameObject);
                }
                return instance;
            }
        }

        struct Live { public Transform t; public float age, life, from, to; public bool flat; }

        readonly Stack<Transform> pops = new Stack<Transform>();
        readonly Stack<LineRenderer> lines = new Stack<LineRenderer>();
        readonly Stack<Rigidbody> chunks = new Stack<Rigidbody>();
        readonly List<Live> live = new List<Live>();
        readonly List<(LineRenderer l, float until)> liveLines = new List<(LineRenderer, float)>();
        readonly List<(Rigidbody b, float until)> liveChunks = new List<(Rigidbody, float)>();

        public static void Pop(Vector3 at, float size, Color? color = null) => I.Spawn(at, size, 0.18f, false, color ?? new Color(1f, 0.92f, 0.5f));
        public static void Ring(Vector3 at, float radius, Color? color = null) => I.Spawn(at, radius * 2f, 0.35f, true, color ?? Color.white);
        public static void Tracer(Vector3 a, Vector3 b, Color c) => I.Line(a, b, c);
        public static void Debris(Vector3 at, Vector3 size, Color c, int count, Vector3 push) => I.Chunks(at, size, c, count, push);

        void Spawn(Vector3 at, float size, float life, bool flat, Color c)
        {
            Transform t = pops.Count > 0 ? pops.Pop() : Shapes.Make(flat ? PrimitiveType.Cylinder : PrimitiveType.Sphere, transform, "fx", Vector3.zero, Vector3.one, Shapes.Glow(c), false).transform;
            t.gameObject.SetActive(true);
            t.GetComponent<Renderer>().sharedMaterial = Shapes.Glow(c, 2.5f);
            t.position = at;
            live.Add(new Live { t = t, life = life, from = size * 0.25f, to = size, flat = flat });
        }

        void Line(Vector3 a, Vector3 b, Color c)
        {
            LineRenderer l;
            if (lines.Count > 0) l = lines.Pop();
            else
            {
                l = new GameObject("tracer").AddComponent<LineRenderer>();
                l.transform.SetParent(transform, false);
                l.positionCount = 2;
                l.startWidth = 0.05f;
                l.endWidth = 0.02f;
                l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            l.sharedMaterial = Shapes.Unlit(c);
            l.SetPosition(0, a);
            l.SetPosition(1, b);
            l.enabled = true;
            liveLines.Add((l, Time.time + 0.06f));
        }

        void Chunks(Vector3 at, Vector3 size, Color c, int count, Vector3 push)
        {
            for (int i = 0; i < count; i++)
            {
                Rigidbody body;
                if (chunks.Count > 0) body = chunks.Pop();
                else
                {
                    var go = Shapes.Make(PrimitiveType.Cube, transform, "chunk", Vector3.zero, Vector3.one, Shapes.Lit(c), true);
                    body = go.AddComponent<Rigidbody>();
                    body.mass = 5f;
                }
                body.gameObject.SetActive(true);
                body.GetComponent<Renderer>().sharedMaterial = Shapes.Lit(c);
                body.transform.SetPositionAndRotation(at + Vector3.Scale(Random.insideUnitSphere, size * 0.5f), Random.rotation);
                body.transform.localScale = Vector3.one * Random.Range(0.25f, 0.6f) * Mathf.Min(1.5f, size.magnitude * 0.25f);
                body.linearVelocity = push + Random.insideUnitSphere * 4f + Vector3.up * 3f;
                body.angularVelocity = Random.insideUnitSphere * 8f;
                liveChunks.Add((body, Time.time + 5f));
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                p.age += dt;
                float k = p.age / p.life;
                float s = Mathf.Lerp(p.from, p.to, k);
                p.t.localScale = p.flat ? new Vector3(s, 0.03f, s) : Vector3.one * s;
                if (k >= 1f) { p.t.gameObject.SetActive(false); pops.Push(p.t); live.RemoveAt(i); }
                else live[i] = p;
            }
            for (int i = liveLines.Count - 1; i >= 0; i--)
                if (Time.time >= liveLines[i].until) { liveLines[i].l.enabled = false; lines.Push(liveLines[i].l); liveLines.RemoveAt(i); }
            for (int i = liveChunks.Count - 1; i >= 0; i--)
                if (Time.time >= liveChunks[i].until) { liveChunks[i].b.gameObject.SetActive(false); chunks.Push(liveChunks[i].b); liveChunks.RemoveAt(i); }
        }
    }
}
