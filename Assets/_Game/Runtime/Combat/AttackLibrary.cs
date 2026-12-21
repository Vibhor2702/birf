using System.Collections.Generic;
using UnityEngine;
using E = SantaLost.AttackEventType;

namespace SantaLost
{
    /// <summary>
    /// Every attack's default timeline. An asset at Resources/Attacks/(name) overrides the default with no code
    /// change; the Setup menu writes these defaults out as editable assets. Offsets are (right, up, forward).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // statics are reset by hand: no domain reload
    public static class AttackLibrary
    {
        static readonly Dictionary<string, AttackDef> cache = new Dictionary<string, AttackDef>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => cache.Clear();

        public static readonly string[] All =
        {
            "cat_jab1", "cat_jab2", "cat_spin", "cat_flykick",
            "lanky_punch1", "lanky_punch2",
            "baby_punch1", "baby_punch2", "baby_slam", "baby_pound",
        };

        public static AttackDef Get(string name)
        {
            if (cache.TryGetValue(name, out var a) && a != null) return a;
            a = Resources.Load<AttackDef>("Attacks/" + name);
            bool madeHere = a == null;
            if (madeHere) a = CreateDefault(name);
            cache[name] = a;
            // only wire combos on code-made defaults; assets keep whatever 'next' was authored
            if (madeHere && a != null) a.next = NextOf(name);
            return a;
        }

        static AttackDef NextOf(string name)
        {
            switch (name)
            {
                case "cat_jab1": return Get("cat_jab2");
                case "cat_jab2": return Get("cat_spin");
                case "lanky_punch1": return Get("lanky_punch2");
                case "baby_punch1": return Get("baby_punch2");
                case "baby_punch2": return Get("baby_slam");
                default: return null;
            }
        }

        static AttackEvent Ev(E type, float s, float e, float v = 0f) => AttackEvent.Make(type, s, e, v);
        static AttackEvent Hit(float s, float e, float x, float y, float z, float r) => AttackEvent.Hit(s, e, new Vector3(x, y, z), r);

        public static AttackDef CreateDefault(string name)
        {
            AttackDef a;
            switch (name)
            {
                // ---- Kung-Fu Cat: fast, light, chains into a spin that hits all around
                case "cat_jab1":
                    a = AttackDef.Create(name, 0.26f, 9f, 5f, Ev(E.Pose, 0f, 0f, 0f), Ev(E.Lunge, 0.02f, 0.09f, 5f),
                        Hit(0.06f, 0.13f, 0f, 0.65f, 0.65f, 0.55f), Ev(E.CancelWindow, 0.12f, 0.26f), Ev(E.HitStop, 0.07f, 0.07f, 0.03f));
                    break;
                case "cat_jab2":
                    a = AttackDef.Create(name, 0.26f, 10f, 5f, Ev(E.Pose, 0f, 0f, 1f), Ev(E.Lunge, 0.02f, 0.09f, 5f),
                        Hit(0.06f, 0.13f, 0f, 0.65f, 0.65f, 0.55f), Ev(E.CancelWindow, 0.12f, 0.26f), Ev(E.HitStop, 0.07f, 0.07f, 0.03f));
                    break;
                case "cat_spin":
                    a = AttackDef.Create(name, 0.45f, 18f, 9f, Ev(E.Pose, 0f, 0f, 2f), Hit(0.1f, 0.26f, 0f, 0.6f, 0f, 1.6f),
                        Ev(E.Shake, 0.12f, 0.12f, 0.15f), Ev(E.HitStop, 0.13f, 0.13f, 0.06f));
                    a.upward = 0.6f;
                    break;
                case "cat_flykick":
                    a = AttackDef.Create(name, 0.42f, 16f, 12f, Ev(E.Pose, 0f, 0f, 1f), Ev(E.Lunge, 0f, 0.3f, 20f),
                        Hit(0.03f, 0.3f, 0f, 0.6f, 0.6f, 0.7f), Ev(E.Invulnerable, 0f, 0.22f), Ev(E.HitStop, 0.1f, 0.1f, 0.05f));
                    break;

                // ---- Lanky: long reach, slower
                case "lanky_punch1":
                    a = AttackDef.Create(name, 0.36f, 12f, 7f, Ev(E.Pose, 0f, 0f, 0f), Hit(0.1f, 0.18f, 0f, 1.5f, 1.15f, 0.8f),
                        Ev(E.CancelWindow, 0.18f, 0.36f), Ev(E.HitStop, 0.11f, 0.11f, 0.04f));
                    break;
                case "lanky_punch2":
                    a = AttackDef.Create(name, 0.42f, 16f, 10f, Ev(E.Pose, 0f, 0f, 1f), Ev(E.Lunge, 0.04f, 0.12f, 6f),
                        Hit(0.1f, 0.2f, 0f, 1.5f, 1.3f, 0.9f), Ev(E.Shake, 0.11f, 0.11f, 0.12f), Ev(E.HitStop, 0.11f, 0.11f, 0.05f));
                    break;

                // ---- Baby Smash: slow, heavy, smashes breakables
                case "baby_punch1":
                    a = AttackDef.Create(name, 0.42f, 22f, 11f, Ev(E.Pose, 0f, 0f, 0f), Hit(0.14f, 0.22f, 0f, 0.9f, 1f, 1f),
                        Ev(E.CancelWindow, 0.22f, 0.42f), Ev(E.Shake, 0.15f, 0.15f, 0.15f), Ev(E.HitStop, 0.15f, 0.15f, 0.06f));
                    a.heavy = true;
                    break;
                case "baby_punch2":
                    a = AttackDef.Create(name, 0.45f, 26f, 12f, Ev(E.Pose, 0f, 0f, 1f), Hit(0.15f, 0.24f, 0f, 0.9f, 1.05f, 1f),
                        Ev(E.CancelWindow, 0.24f, 0.45f), Ev(E.Shake, 0.16f, 0.16f, 0.18f), Ev(E.HitStop, 0.16f, 0.16f, 0.07f));
                    a.heavy = true;
                    break;
                case "baby_slam":
                    a = AttackDef.Create(name, 0.7f, 40f, 16f, Ev(E.Pose, 0f, 0f, 3f), Hit(0.3f, 0.42f, 0f, 0.3f, 1.3f, 2.2f),
                        Ev(E.Shake, 0.31f, 0.31f, 0.4f), Ev(E.HitStop, 0.31f, 0.31f, 0.09f));
                    a.heavy = true;
                    a.upward = 0.8f;
                    break;
                case "baby_pound":   // fired by code on landing from a ground pound; radius scaled there
                    a = AttackDef.Create(name, 0.1f, 30f, 14f, Hit(0f, 0.05f, 0f, 0.3f, 0f, 3f), Ev(E.Shake, 0f, 0f, 0.5f),
                        Ev(E.HitStop, 0.01f, 0.01f, 0.08f));
                    a.heavy = true;
                    a.upward = 0.9f;
                    break;
                default:
                    Debug.LogWarning("No default attack named " + name);
                    return null;
            }
            return a;
        }
    }
}
