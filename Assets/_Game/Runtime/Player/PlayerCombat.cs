using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// Player health and melee: wires Health and AttackRunner to the motor (knockback, stun, lunge, facing),
    /// starts the character's combo on Attack, and respawns at the spawner after death.
    /// </summary>
    public sealed class PlayerCombat : PlayerAbility
    {
        public string firstAttack;      // empty = no melee on Attack (Cyber Driver shoots instead)

        public Health Health { get; private set; }
        public AttackRunner Runner { get; private set; }

        public override int Priority => 5;

        protected override void OnBind()
        {
            Health = GetComponent<Health>();
            Health.team = Team.Player;
            Health.SetMax(Motor.Set.maxHealth);
            Health.invulnerableAfterHit = 0.5f;
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;

            Runner = GetComponent<AttackRunner>();
            Runner.team = Team.Player;
            Runner.self = Health;
            Runner.FacingSource = () => Motor.Facing;
            Runner.LungeSink = v => { Motor.Velocity.x = v.x; Motor.Velocity.z = v.z; };
        }

        public void BindRig(ProceduralRig rig) => Runner.rig = rig;

        public override void Tick(float dt)
        {
            if (string.IsNullOrEmpty(firstAttack) || !Input.AttackPressed || Motor.Owner != null) return;
            // face where the camera looks before swinging, like most third-person brawlers
            float yaw = App.Camera.Yaw * Mathf.Deg2Rad;
            Vector3 aim = Motor.MoveInput.sqrMagnitude > 0.04f ? Motor.MoveInput : new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
            if (!Runner.Busy) Motor.SetFacing(aim, instant: true);
            Runner.TryCombo(AttackLibrary.Get(firstAttack));
        }

        void OnDamaged(DamageInfo hit)
        {
            Motor.AddImpulse(hit.knockback);
            if (hit.stunSeconds > 0f) Motor.Stun(hit.stunSeconds);
            App.Camera.Shake(0.25f);
            App.Audio.Play(Sfx.Hurt);
        }

        void OnDied(DamageInfo hit)
        {
            Runner.Cancel();
            Motor.Kill();
            Invoke(nameof(Respawn), 1.5f);
        }

        void Respawn()
        {
            var spawner = FindAnyObjectByType<PlayerSpawner>();
            var rig = GetComponent<PlayerRig>();
            if (spawner != null && rig != null) rig.Respawn(spawner.transform.position, spawner.transform.rotation);
            Health.Revive();
        }

        public override void ResetAbility()
        {
            Runner.Cancel();
            base.ResetAbility();
        }
    }
}
