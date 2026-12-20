using UnityEngine;
using UnityEngine.InputSystem;

namespace SantaLost
{
    /// <summary>
    /// Every binding in the game, built in code as three action maps: Gameplay, Driving and UI.
    /// Keyboard + mouse and gamepad both work. Gameplay code reads the properties below, never devices.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // statics are reset by hand: no domain reload
    public sealed class GameInput
    {
        public readonly InputActionMap Gameplay, Driving, UI;

        readonly InputAction move, look, jump, sprint, attack, special, ability, interact, vehicle, cameraMode, crouch, pause;
        readonly InputAction steer, throttle, brake, exitCar, horn, driveLook, drivePause;
        readonly InputAction submit, cancel, navigate;

        public GameInput()
        {
            Gameplay = new InputActionMap("Gameplay");
            move = Gameplay.AddAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick").WithProcessor("stickDeadzone(min=0.15,max=0.95)");

            look = Gameplay.AddAction("Look", InputActionType.Value);
            look.AddBinding("<Mouse>/delta").WithProcessor("scaleVector2(x=0.08,y=0.08)");
            look.AddBinding("<Gamepad>/rightStick").WithProcessor("stickDeadzone(min=0.12,max=0.95),scaleVector2(x=4,y=3)");

            jump = Button(Gameplay, "Jump", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            sprint = Button(Gameplay, "Sprint", "<Keyboard>/leftShift", "<Gamepad>/leftStickPress");
            attack = Button(Gameplay, "Attack", "<Mouse>/leftButton", "<Gamepad>/buttonWest");
            special = Button(Gameplay, "Special", "<Mouse>/rightButton", "<Gamepad>/rightTrigger");
            ability = Button(Gameplay, "Ability", "<Keyboard>/q", "<Gamepad>/buttonNorth");
            interact = Button(Gameplay, "Interact", "<Keyboard>/e", "<Gamepad>/buttonEast");
            vehicle = Button(Gameplay, "Vehicle", "<Keyboard>/f", "<Gamepad>/dpad/up");
            cameraMode = Button(Gameplay, "CameraMode", "<Keyboard>/c", "<Gamepad>/rightStickPress");
            crouch = Button(Gameplay, "Crouch", "<Keyboard>/leftCtrl", "<Gamepad>/leftTrigger");
            pause = Button(Gameplay, "Pause", "<Keyboard>/escape", "<Gamepad>/start");

            Driving = new InputActionMap("Driving");
            steer = Driving.AddAction("Steer", InputActionType.Value);
            steer.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/a").With("Positive", "<Keyboard>/d");
            steer.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/leftArrow").With("Positive", "<Keyboard>/rightArrow");
            steer.AddBinding("<Gamepad>/leftStick/x").WithProcessor("axisDeadzone(min=0.12)");
            throttle = Driving.AddAction("Throttle", InputActionType.Value);
            throttle.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/s").With("Positive", "<Keyboard>/w");
            throttle.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/downArrow").With("Positive", "<Keyboard>/upArrow");
            throttle.AddCompositeBinding("1DAxis").With("Negative", "<Gamepad>/leftTrigger").With("Positive", "<Gamepad>/rightTrigger");
            brake = Button(Driving, "Handbrake", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            exitCar = Button(Driving, "Exit", "<Keyboard>/f", "<Gamepad>/buttonNorth");
            horn = Button(Driving, "Horn", "<Keyboard>/h", "<Gamepad>/leftStickPress");
            driveLook = Driving.AddAction("Look", InputActionType.Value);
            driveLook.AddBinding("<Mouse>/delta").WithProcessor("scaleVector2(x=0.08,y=0.08)");
            driveLook.AddBinding("<Gamepad>/rightStick").WithProcessor("stickDeadzone(min=0.12,max=0.95),scaleVector2(x=4,y=3)");
            drivePause = Button(Driving, "Pause", "<Keyboard>/escape", "<Gamepad>/start");

            UI = new InputActionMap("UI");
            submit = Button(UI, "Submit", "<Keyboard>/enter", "<Gamepad>/buttonSouth");
            cancel = Button(UI, "Cancel", "<Keyboard>/escape", "<Gamepad>/buttonEast");
            navigate = UI.AddAction("Navigate", InputActionType.Value);
            navigate.AddBinding("<Gamepad>/leftStick");
            navigate.AddBinding("<Gamepad>/dpad");

            UseGameplay();
        }

        static InputAction Button(InputActionMap map, string name, string key, string pad)
        {
            var a = map.AddAction(name, InputActionType.Button);
            a.AddBinding(key);
            a.AddBinding(pad);
            return a;
        }

        public void UseGameplay() { Driving.Disable(); UI.Disable(); Gameplay.Enable(); }
        public void UseDriving() { Gameplay.Disable(); UI.Disable(); Driving.Enable(); }
        public void UseUI() { Gameplay.Disable(); Driving.Disable(); UI.Enable(); }
        public void DisableAll() { Gameplay.Disable(); Driving.Disable(); UI.Disable(); }

        // ---- gameplay
        public Vector2 Move => move.ReadValue<Vector2>();
        public Vector2 Look => (Gameplay.enabled ? look : driveLook).ReadValue<Vector2>() * LookSensitivity;
        public bool JumpPressed => jump.WasPressedThisFrame();
        public bool JumpHeld => jump.IsPressed();
        public bool JumpReleased => jump.WasReleasedThisFrame();
        public bool SprintHeld => sprint.IsPressed();
        public bool AttackPressed => attack.WasPressedThisFrame();
        public bool AttackHeld => attack.IsPressed();
        public bool SpecialPressed => special.WasPressedThisFrame();
        public bool SpecialHeld => special.IsPressed();
        public bool SpecialReleased => special.WasReleasedThisFrame();
        public bool AbilityPressed => ability.WasPressedThisFrame();
        public bool InteractPressed => interact.WasPressedThisFrame();
        public bool VehiclePressed => vehicle.WasPressedThisFrame();
        public bool CameraModePressed => cameraMode.WasPressedThisFrame();
        public bool CrouchHeld => crouch.IsPressed();
        public bool PausePressed => pause.WasPressedThisFrame() || drivePause.WasPressedThisFrame();

        // ---- driving
        public float Steer => steer.ReadValue<float>();
        public float Throttle => throttle.ReadValue<float>();
        public bool HandbrakeHeld => brake.IsPressed();
        public bool ExitCarPressed => exitCar.WasPressedThisFrame();
        public bool HornPressed => horn.WasPressedThisFrame();

        // ---- ui
        public bool SubmitPressed => submit.WasPressedThisFrame();
        public bool CancelPressed => cancel.WasPressedThisFrame();

        public static float LookSensitivity = 1f;

        /// <summary>True if the last input came from a gamepad (for button prompts).</summary>
        public static bool UsingGamepad
        {
            get
            {
                var pad = Gamepad.current;
                var mouse = Mouse.current;
                if (pad == null) return false;
                return mouse == null || pad.lastUpdateTime > mouse.lastUpdateTime;
            }
        }
    }
}
