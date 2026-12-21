using System;
using UnityEngine;

namespace SantaLost
{
    public enum AttackEventType
    {
        Hitbox,         // sphere at offset/radius deals the attack's damage once per target while active
        Invulnerable,   // attacker cannot be hurt while active
        CancelWindow,   // the next attack (or a dodge) may start while active
        Lunge,          // attacker moves forward at 'value' m/s while active
        Shake,          // camera shake 'value' on enter
        HitStop,        // freeze 'value' seconds, only if this attack has hit something
        Sound,          // play 'sound' on enter
        Telegraph,      // warning flash for enemy/boss wind-ups (radius = danger zone)
        Vulnerable,     // attacker takes 'value' x damage while active (boss openings)
        Pose,           // body pose on enter: value 0 = left punch, 1 = right punch, 2 = spin, 3 = both arms
    }

    [Serializable]
    public struct AttackEvent
    {
        public AttackEventType type;
        public float start, end;
        public float value;
        public Vector3 offset;    // local to the attacker's facing (x right, y up, z forward)
        public float radius;
        public Sfx sound;

        public static AttackEvent Make(AttackEventType t, float start, float end, float value = 0f) =>
            new AttackEvent { type = t, start = start, end = end, value = value };

        public static AttackEvent Hit(float start, float end, Vector3 offset, float radius) =>
            new AttackEvent { type = AttackEventType.Hitbox, start = start, end = end, offset = offset, radius = radius };
    }

    /// <summary>
    /// One attack as data: a duration and a list of timed events (enter / active / exit windows), the same idea
    /// as an animation event timeline. Used by the player characters, lankies and the boss.
    /// </summary>
    [CreateAssetMenu(menuName = "Santa Lost/Attack")]
    public sealed class AttackDef : ScriptableObject
    {
        public float duration = 0.4f;
        public float damage = 10f;
        public float knockback = 6f;
        public float upward = 0.3f;
        public bool heavy;
        public float stunSeconds;
        [Tooltip("Pressing attack inside a CancelWindow chains into this.")]
        public AttackDef next;
        public AttackEvent[] events = Array.Empty<AttackEvent>();

        public static AttackDef Create(string name, float duration, float damage, float knockback, params AttackEvent[] events)
        {
            var a = CreateInstance<AttackDef>();
            a.name = name;
            a.duration = duration;
            a.damage = damage;
            a.knockback = knockback;
            a.events = events;
            return a;
        }
    }
}
