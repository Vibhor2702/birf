using UnityEngine;
using UnityEngine.InputSystem;

namespace SantaChaos
{
    /// <summary>
    /// One place for every key/mouse binding. Change bindings here, nowhere else.
    /// Uses the Input System package directly (project is set to "Input System only").
    /// </summary>
    public static class GameInput
    {
        public static float MouseSensitivity = 0.12f;

        static Keyboard K => Keyboard.current;
        static Mouse M => Mouse.current;
        static Gamepad G => Gamepad.current;

        public static Vector2 Move
        {
            get
            {
                Vector2 v = Vector2.zero;
                if (K != null)
                {
                    if (K.wKey.isPressed || K.upArrowKey.isPressed) v.y += 1;
                    if (K.sKey.isPressed || K.downArrowKey.isPressed) v.y -= 1;
                    if (K.dKey.isPressed || K.rightArrowKey.isPressed) v.x += 1;
                    if (K.aKey.isPressed || K.leftArrowKey.isPressed) v.x -= 1;
                }
                if (G != null) v += G.leftStick.ReadValue();
                return Vector2.ClampMagnitude(v, 1f);
            }
        }

        /// <summary>Camera look delta (already scaled by sensitivity).</summary>
        public static Vector2 Look
        {
            get
            {
                Vector2 v = Vector2.zero;
                if (M != null) v += M.delta.ReadValue() * MouseSensitivity;
                if (G != null) v += G.rightStick.ReadValue() * 180f * Time.unscaledDeltaTime;
                return v;
            }
        }

        public static bool JumpDown => (K != null && K.spaceKey.wasPressedThisFrame) || (G != null && G.buttonSouth.wasPressedThisFrame);
        public static bool JumpHeld => (K != null && K.spaceKey.isPressed) || (G != null && G.buttonSouth.isPressed);
        public static bool JumpUp => (K != null && K.spaceKey.wasReleasedThisFrame) || (G != null && G.buttonSouth.wasReleasedThisFrame);
        public static bool Sprint => (K != null && K.leftShiftKey.isPressed) || (G != null && G.leftStickButton.isPressed);

        public static bool PrimaryDown => (M != null && M.leftButton.wasPressedThisFrame) || (G != null && G.rightTrigger.wasPressedThisFrame);
        public static bool PrimaryHeld => (M != null && M.leftButton.isPressed) || (G != null && G.rightTrigger.isPressed);
        public static bool SecondaryDown => (M != null && M.rightButton.wasPressedThisFrame) || (G != null && G.leftTrigger.wasPressedThisFrame);
        public static bool SecondaryHeld => (M != null && M.rightButton.isPressed) || (G != null && G.leftTrigger.isPressed);
        public static bool SecondaryUp => (M != null && M.rightButton.wasReleasedThisFrame) || (G != null && G.leftTrigger.wasReleasedThisFrame);

        public static bool AbilityDown => (K != null && K.qKey.wasPressedThisFrame) || (G != null && G.buttonNorth.wasPressedThisFrame);
        public static bool InteractDown => (K != null && K.eKey.wasPressedThisFrame) || (G != null && G.buttonWest.wasPressedThisFrame);
        public static bool VehicleDown => (K != null && K.fKey.wasPressedThisFrame) || (G != null && G.buttonEast.wasPressedThisFrame);
        public static bool PauseDown => (K != null && K.escapeKey.wasPressedThisFrame) || (G != null && G.startButton.wasPressedThisFrame);
        public static bool AnyClick => M != null && M.leftButton.wasPressedThisFrame;

        public static bool NumberDown(int n)
        {
            if (K == null) return false;
            switch (n)
            {
                case 1: return K.digit1Key.wasPressedThisFrame;
                case 2: return K.digit2Key.wasPressedThisFrame;
                case 3: return K.digit3Key.wasPressedThisFrame;
                case 4: return K.digit4Key.wasPressedThisFrame;
            }
            return false;
        }

        /// <summary>Debug cheat: F1-F4 jumps straight into a level (editor/dev builds only).</summary>
        public static int DebugLevelKey()
        {
            if (!Debug.isDebugBuild || K == null) return -1;
            if (K.f1Key.wasPressedThisFrame) return 0;
            if (K.f2Key.wasPressedThisFrame) return 1;
            if (K.f3Key.wasPressedThisFrame) return 2;
            if (K.f4Key.wasPressedThisFrame) return 3;
            return -1;
        }
    }
}
