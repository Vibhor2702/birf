using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// Put one in a scene where the player should appear. Spawns the currently chosen character, and
    /// respawns here when the player falls below killY. Shows a small movement readout in dev builds.
    /// </summary>
    public sealed class PlayerSpawner : MonoBehaviour
    {
        public float killY = -30f;
        [Tooltip("Test-yard aids: movement readout, fps and keys 1-4 to switch character. Turn off in real levels.")]
        public bool showReadout = true;

        PlayerRig rig;
        float smoothedFrame = 1f / 60f;

        void Start()
        {
            rig = PlayerRig.Spawn(App.State.Character, transform.position, transform.rotation);
            App.State.CharacterChanged += Swap;
        }

        void OnDestroy()
        {
            if (App.State != null) App.State.CharacterChanged -= Swap;
        }

        /// <summary>Debug menu / costume booth: replace the player in place.</summary>
        void Swap(CharacterId id)
        {
            // cancel anything in progress first: leaving a car restores the controls, camera and car state
            if (rig != null) foreach (var a in rig.Abilities) a.ResetAbility();
            Vector3 p = rig != null ? rig.transform.position : transform.position;
            Quaternion r = rig != null ? Quaternion.LookRotation(rig.Motor.Facing) : transform.rotation;
            if (rig != null) Destroy(rig.gameObject);
            rig = PlayerRig.Spawn(id, p + Vector3.up * 0.5f, r);
        }

        void Update()
        {
            if (rig != null && rig.transform.position.y < killY) rig.Respawn(transform.position, transform.rotation);

            smoothedFrame = Mathf.Lerp(smoothedFrame, Time.unscaledDeltaTime, 0.05f);
            var keys = UnityEngine.InputSystem.Keyboard.current;
            if (!showReadout || keys == null) return;
            if (keys.digit1Key.wasPressedThisFrame) App.State.TrySetCharacter(CharacterId.LankyWebSlinger, force: true);
            if (keys.digit2Key.wasPressedThisFrame) App.State.TrySetCharacter(CharacterId.CyberDriver, force: true);
            if (keys.digit3Key.wasPressedThisFrame) App.State.TrySetCharacter(CharacterId.KungFuCat, force: true);
            if (keys.digit4Key.wasPressedThisFrame) App.State.TrySetCharacter(CharacterId.BabySmash, force: true);
        }

        void OnGUI()
        {
            if (!showReadout || rig == null) return;
            var m = rig.Motor;
            var hp = rig.GetComponent<Health>();
            string text = "[1-4] switch character   " + (1f / Mathf.Max(0.0001f, smoothedFrame)).ToString("0") + " fps\n" + rig.Set.displayName + "   HP " + (hp != null ? hp.Current.ToString("0") : "-") + "   " + m.State + "   " +
                          m.HorizontalSpeed.ToString("0.0") + " m/s   y " + m.Velocity.y.ToString("0.0") +
                          "\ncamera " + App.Camera.Mode + " (C)   click to capture mouse, Esc to free it";
            foreach (var a in rig.Abilities) if (a.Meter >= 0f) text += "   meter " + (a.Meter * 100f).ToString("0") + "%";
            foreach (var a in rig.Abilities) if (a.Hint.Length > 0) text += "\n" + a.Hint;
            GUI.Label(new Rect(12, Screen.height - 105, 1100, 105), text);
        }
    }
}
