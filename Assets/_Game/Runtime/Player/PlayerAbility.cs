using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// Base for character abilities. An ability reads input in Tick, and may take over the motor with
    /// Motor.TryTake(this, state); while it owns the motor, Simulate is called instead of default movement.
    /// </summary>
    public abstract class PlayerAbility : MonoBehaviour
    {
        protected CharacterMotor Motor { get; private set; }
        protected GameInput Input => App.Input;
        protected bool Owns => Motor != null && Motor.Owner == this;

        /// <summary>Higher priority may interrupt lower priority owners.</summary>
        public virtual int Priority => 10;

        /// <summary>One line for the HUD controls panel, for example "Q  Dash".</summary>
        public virtual string Hint => "";

        /// <summary>0..1 cooldown or charge for the HUD; negative hides it.</summary>
        public virtual float Meter => -1f;

        public void Bind(CharacterMotor motor)
        {
            Motor = motor;
            OnBind();
        }

        protected virtual void OnBind() { }
        public virtual void Tick(float dt) { }
        public virtual void Simulate(float dt) { }
        public virtual void AfterMove(float dt) { }
        public virtual void OnReleased() { }
        public virtual void OnBump(ControllerColliderHit hit) { }

        /// <summary>Called on respawn and when leaving a level: cancel anything in progress.</summary>
        public virtual void ResetAbility()
        {
            if (Owns) Motor.Release(this);
        }
    }
}
