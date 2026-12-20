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
        public bool showReadout = true;

        PlayerRig rig;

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
            Vector3 p = rig != null ? rig.transform.position : transform.position;
            Quaternion r = rig != null ? Quaternion.LookRotation(rig.Motor.Facing) : transform.rotation;
            if (rig != null) Destroy(rig.gameObject);
            rig = PlayerRig.Spawn(id, p + Vector3.up * 0.5f, r);
        }

        void Update()
        {
            if (rig != null && rig.transform.position.y < killY) rig.Respawn(transform.position, transform.rotation);
        }

        void OnGUI()
        {
            if (!showReadout || !Debug.isDebugBuild || rig == null) return;
            var m = rig.Motor;
            string text = rig.Set.displayName + "   " + m.State + "   " + m.HorizontalSpeed.ToString("0.0") + " m/s   y " +
                          m.Velocity.y.ToString("0.0") + "\ncamera " + App.Camera.Mode + " (C)   click to capture mouse, Esc to free it";
            foreach (var a in rig.Abilities) if (a.Hint.Length > 0) text += "\n" + a.Hint;
            GUI.Label(new Rect(12, Screen.height - 70, 900, 70), text);
        }
    }
}
