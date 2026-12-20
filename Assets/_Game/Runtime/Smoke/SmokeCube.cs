using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SantaLost
{
    /// <summary>Phase 0 gate: proves input, rendering, audio, JSON loading and UI in a browser build.</summary>
    public sealed class SmokeCube : MonoBehaviour
    {
        public float speed = 4f;
        public Text readout;

        float smoothed = 1f / 60f;
        float refresh;

        void Update()
        {
            Vector2 move = Vector2.zero;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.wKey.isPressed || k.upArrowKey.isPressed) move.y += 1f;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) move.y -= 1f;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) move.x += 1f;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) move.x -= 1f;
                if (k.spaceKey.wasPressedThisFrame) App.Audio.Play(Sfx.Jump);
                if (k.rKey.wasPressedThisFrame) App.Retro.SetMode((RetroMode)(((int)App.Retro.Mode + 1) % 3));
            }
            if (Gamepad.current != null) move += Gamepad.current.leftStick.ReadValue();

            move = Vector2.ClampMagnitude(move, 1f);
            transform.position += new Vector3(move.x, 0f, move.y) * (speed * Time.deltaTime);
            transform.Rotate(0f, 45f * Time.deltaTime, 0f, Space.World);

            smoothed = Mathf.Lerp(smoothed, Time.unscaledDeltaTime, 0.05f);
            refresh -= Time.unscaledDeltaTime;
            if (refresh > 0f || readout == null) return;
            refresh = 0.25f;
            Vector3 p = transform.position;
            readout.text = "SMOKE TEST for " + App.Personal.Data.birthdayPersonName +
                           "\nWASD moves the cube   x " + p.x.ToString("0.0") + "  z " + p.z.ToString("0.0") +
                           "\n" + (1f / smoothed).ToString("0") + " fps   retro " + App.Retro.Mode + " (R)  rebuilds " +
                           App.Retro.Rebuilds + "   json " + (App.Personal.Ready ? "ready" : "loading") +
                           "\n" + Screen.width + "x" + Screen.height + "  " + SystemInfo.graphicsDeviceType;
        }
    }
}
