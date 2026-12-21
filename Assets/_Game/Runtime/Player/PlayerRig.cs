using System;
using UnityEngine;
using Random = UnityEngine.Random;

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

        /// <summary>Click-to-capture the mouse. Automated tests switch it off so a real mouse can't steer the camera.</summary>
        public static bool AutoCaptureMouse { get; set; } = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Current = null;
            AutoCaptureMouse = true;
        }

        public static PlayerRig Spawn(CharacterId id, Vector3 position, Quaternion rotation)
        {
            var set = CharacterLibrary.Load(id);
            var go = new GameObject("Player_" + id);
            go.transform.position = position;
            go.AddComponent<CharacterController>();
            go.AddComponent<Health>();
            go.AddComponent<AttackRunner>();
            AddAbilities(go, id);
            var rig = go.AddComponent<PlayerRig>();
            rig.Set = set;
            rig.Motor = go.AddComponent<CharacterMotor>();
            rig.Motor.Init(set);
            rig.Abilities = go.GetComponents<PlayerAbility>();
            rig.Body = CharacterBodies.Build(id, go.transform);
            rig.Body.Bind(rig.Motor);
            go.GetComponent<PlayerCombat>().BindRig(rig.Body);
            Layers.SetRecursive(go, Layers.Player);
            rig.Motor.Teleport(position, rotation);
            rig.Motor.Landed += rig.OnLanded;
            rig.Body.Step += rig.OnStep;
            rig.Motor.Jumped += () => App.Audio.Play(Sfx.Jump, 0.6f);

            Current = rig;
            App.Input.UseGameplay();
            App.Camera.SetTarget(go.transform, set.cameraHeight);
            return rig;
        }

        static void AddAbilities(GameObject go, CharacterId id)
        {
            var combat = go.AddComponent<PlayerCombat>();
            switch (id)
            {
                case CharacterId.KungFuCat: go.AddComponent<CatMoves>(); combat.firstAttack = "cat_jab1"; break;
                case CharacterId.LankyWebSlinger: go.AddComponent<LankyMoves>(); combat.firstAttack = "lanky_punch1"; break;
                case CharacterId.CyberDriver: go.AddComponent<CyberMoves>(); break;
                case CharacterId.BabySmash: go.AddComponent<BabyMoves>(); combat.firstAttack = "baby_punch1"; break;
            }
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        void OnStep(float speed01)
        {
            bool heavy = Set.id == CharacterId.BabySmash;
            App.Audio.PlayAt(Sfx.Land, transform.position, (heavy ? 0.3f : 0.07f) * (0.4f + 0.6f * speed01), 0.15f);
            if (heavy && speed01 > 0.45f) App.Camera.Shake(0.05f + 0.08f * speed01);
        }

        float nextDust;

        void Dust()
        {
            if (!Motor.Skidding || Time.time < nextDust) return;
            nextDust = Time.time + 0.05f;
            Effects.Pop(transform.position + Random.insideUnitSphere * 0.2f, 0.45f, new Color(0.85f, 0.85f, 0.85f));
        }

        void OnLanded(float speed)
        {
            if (speed > 9f) Effects.Ring(transform.position + Vector3.up * 0.05f, Mathf.Clamp(speed * 0.06f, 0.5f, 1.6f), new Color(0.85f, 0.85f, 0.85f));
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
            if (AutoCaptureMouse && Cursor.lockState != CursorLockMode.Locked && UnityEngine.InputSystem.Mouse.current != null
                && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame && Time.timeScale > 0f)
                SetCursorLocked(true);
            if (input.PausePressed) SetCursorLocked(false);
            if (input.CameraModePressed) App.Camera.CycleMode();

            Dust();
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
