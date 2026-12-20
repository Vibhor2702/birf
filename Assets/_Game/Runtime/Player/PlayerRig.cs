using System;
using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// The player object: builds motor + body + abilities for a character, feeds input to the motor
    /// (camera-relative), and handles camera mode and cursor capture. One per scene, spawned by PlayerSpawner.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // statics are reset by hand: no domain reload
    public sealed class PlayerRig : MonoBehaviour
    {
        public static PlayerRig Current { get; private set; }

        public CharacterMotor Motor { get; private set; }
        public ProceduralRig Body { get; private set; }
        public AbilitySet Set { get; private set; }
        public PlayerAbility[] Abilities { get; private set; } = Array.Empty<PlayerAbility>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        public static PlayerRig Spawn(CharacterId id, Vector3 position, Quaternion rotation)
        {
            var set = CharacterLibrary.Load(id);
            var go = new GameObject("Player_" + id);
            go.transform.position = position;
            go.AddComponent<CharacterController>();
            AddAbilities(go, id);
            var rig = go.AddComponent<PlayerRig>();
            rig.Set = set;
            rig.Motor = go.AddComponent<CharacterMotor>();
            rig.Motor.Init(set);
            rig.Abilities = go.GetComponents<PlayerAbility>();
            rig.Body = CharacterBodies.Build(id, go.transform);
            rig.Body.Bind(rig.Motor);
            Layers.SetRecursive(go, Layers.Player);
            rig.Motor.Teleport(position, rotation);
            rig.Motor.Landed += rig.OnLanded;
            rig.Motor.Jumped += () => App.Audio.Play(Sfx.Jump, 0.6f);

            Current = rig;
            App.Camera.SetTarget(go.transform, set.cameraHeight);
            return rig;
        }

        static void AddAbilities(GameObject go, CharacterId id)
        {
            switch (id)
            {
                case CharacterId.KungFuCat: go.AddComponent<CatMoves>(); break;
                // Phase 2: web swing / car + gun / charged jump + smash
            }
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        void OnLanded(float speed)
        {
            if (speed < 6f) return;
            App.Audio.PlayAt(Sfx.Land, transform.position, Mathf.Clamp01(speed / 20f));
            if (speed > 14f) App.Camera.Shake(Mathf.Clamp01(speed / 50f));
        }

        public void Respawn(Vector3 position, Quaternion rotation)
        {
            foreach (var a in Abilities) a.ResetAbility();
            Motor.Revive();
            Motor.Teleport(position, rotation);
            App.Camera.Snap();
        }

        void Update()
        {
            var input = App.Input;
            if (input == null || Motor == null) return;

            // capture the mouse on click; Escape frees it (the pause menu arrives in Phase 8)
            if (Cursor.lockState != CursorLockMode.Locked && UnityEngine.InputSystem.Mouse.current != null
                && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame && Time.timeScale > 0f)
                SetCursorLocked(true);
            if (input.PausePressed) SetCursorLocked(false);
            if (input.CameraModePressed) App.Camera.CycleMode();

            Vector2 stick = input.Move;
            float yaw = App.Camera.Yaw * Mathf.Deg2Rad;
            Vector3 fwd = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
            Motor.MoveInput = Vector3.ClampMagnitude(fwd * stick.y + right * stick.x, 1f);
            Motor.SprintInput = input.SprintHeld;
            Motor.JumpHeldInput = input.JumpHeld;
            if (input.JumpPressed) Motor.PressJump();
        }

        public static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
