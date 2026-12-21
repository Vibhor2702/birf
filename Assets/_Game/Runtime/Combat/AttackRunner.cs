using System;
using System.Collections.Generic;
using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// Plays AttackDefs. Each frame compares the previous and current attack time, so every event gets a
    /// clean Enter / Active / Exit even when a window is shorter than one frame.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // statics are reset by hand: no domain reload
    public sealed class AttackRunner : MonoBehaviour
    {
        public Team team = Team.Player;
        /// <summary>Which way the attacker faces (defaults to transform.forward).</summary>
        public Func<Vector3> FacingSource;
        /// <summary>Lunge: called with a velocity while a Lunge window is active.</summary>
        public Action<Vector3> LungeSink;
        public ProceduralRig rig;
        public Health self;

        public AttackDef Current { get; private set; }
        public bool Busy => Current != null;
        public bool InCancelWindow { get; private set; }
        public float DamageTakenScale { get; private set; } = 1f;
        public event Action<Health, DamageInfo> Hit;
        public event Action<AttackDef> Finished;

        static readonly Collider[] overlap = new Collider[48];
        readonly HashSet<Health> hitThisAttack = new HashSet<Health>();
        float time, previous;
        bool hitAnything;

        Vector3 Facing
        {
            get
            {
                Vector3 f = FacingSource != null ? FacingSource() : transform.forward;
                f.y = 0f;
                return f.sqrMagnitude > 0.0001f ? f.normalized : Vector3.forward;
            }
        }

        /// <summary>Starts an attack if idle, or chains if inside a cancel window. Returns false if refused.</summary>
        public bool TryStart(AttackDef attack)
        {
            if (attack == null) return false;
            if (Busy && !InCancelWindow) return false;
            End(false);
            Current = attack;
            time = 0f;
            previous = -0.0001f;
            hitAnything = false;
            hitThisAttack.Clear();
            Step(0f);
            return true;
        }

        /// <summary>Starts the attack's follow-up if one is queued and allowed, otherwise the given attack.</summary>
        public bool TryCombo(AttackDef first)
        {
            if (Busy && InCancelWindow && Current.next != null) return TryStart(Current.next);
            return !Busy && TryStart(first);
        }

        public void Cancel() => End(false);

        void Update()
        {
            if (Current != null) Step(Time.deltaTime);
        }

        void Step(float dt)
        {
            previous = time;
            time += dt;
            InCancelWindow = false;
            DamageTakenScale = 1f;
            bool invulnerable = false;
            var events = Current.events;
            for (int i = 0; i < events.Length; i++)
            {
                var e = events[i];
                bool enter = previous < e.start && time >= e.start || (previous < 0f && e.start <= 0f);
                bool active = (time >= e.start && time <= e.end) || (enter && e.end <= time);
                if (!active && !enter) continue;
                switch (e.type)
                {
                    case AttackEventType.Hitbox: DoHitbox(e); break;
                    case AttackEventType.Invulnerable: invulnerable = true; break;
                    case AttackEventType.CancelWindow: InCancelWindow = true; break;
                    case AttackEventType.Vulnerable: DamageTakenScale = Mathf.Max(DamageTakenScale, e.value); break;
                    case AttackEventType.Lunge: LungeSink?.Invoke(Facing * e.value); break;
                    case AttackEventType.Shake: if (enter) App.Camera.Shake(e.value); break;
                    case AttackEventType.HitStop: if (enter && hitAnything) App.Camera.HitStop(e.value); break;
                    case AttackEventType.Sound: if (enter) App.Audio.PlayAt(e.sound, transform.position); break;
                    case AttackEventType.Pose: if (enter && rig != null) Pose((int)e.value); break;
                }
            }
            if (self != null) self.Invulnerable = invulnerable;
            if (time >= Current.duration) End(true);
        }

        void Pose(int pose)
        {
            switch (pose)
            {
                case 0: rig.Punch(false); break;
                case 1: rig.Punch(true); break;
                case 2: rig.Spin(1f); break;
                default: rig.Punch(false); rig.Punch(true); break;
            }
        }

        void DoHitbox(AttackEvent e)
        {
            Vector3 f = Facing;
            Vector3 r = Vector3.Cross(Vector3.up, f);
            Vector3 center = transform.position + r * e.offset.x + Vector3.up * e.offset.y + f * e.offset.z;
            int n = Physics.OverlapSphereNonAlloc(center, e.radius, overlap, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var col = overlap[i];
                if (col.transform.IsChildOf(transform)) continue;
                var hp = col.GetComponentInParent<Health>();
                if (hp == null)
                {
                    // loose physics objects still get shoved
                    var body = col.attachedRigidbody;
                    if (body != null && !body.isKinematic) body.AddForce((col.bounds.center - center).normalized * Current.knockback, ForceMode.VelocityChange);
                    continue;
                }
                if (!hitThisAttack.Add(hp)) continue;
                Vector3 away = hp.transform.position - transform.position;
                away.y = 0f;
                away = away.sqrMagnitude > 0.01f ? away.normalized : f;
                var info = new DamageInfo
                {
                    amount = Current.damage,
                    knockback = (away + Vector3.up * Current.upward) * Current.knockback,
                    point = col.ClosestPoint(center),
                    source = gameObject,
                    team = team,
                    heavy = Current.heavy,
                    stunSeconds = Current.stunSeconds,
                };
                if (hp.Apply(info))
                {
                    hitAnything = true;
                    Hit?.Invoke(hp, info);
                    App.Audio.PlayAt(Current.heavy ? Sfx.Smash : Sfx.Punch, info.point);
                    Effects.Pop(info.point, Current.heavy ? 1.4f : 0.8f);
                }
            }
        }

        void End(bool finished)
        {
            if (Current == null) return;
            var done = Current;
            Current = null;
            InCancelWindow = false;
            DamageTakenScale = 1f;
            if (self != null) self.Invulnerable = false;
            if (finished) Finished?.Invoke(done);
        }
    }
}
