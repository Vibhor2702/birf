using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// Creates the small, fixed set of persistent services before the first scene loads.
    /// This is the only place services are created. Reach them through App.Save, App.Audio and so on.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // statics are reset by hand: no domain reload
    public sealed class App : MonoBehaviour
    {
        public static App Instance { get; private set; }
        public static GameState State { get; private set; }
        public static SaveService Save { get; private set; }
        public static DifficultyService Difficulty { get; private set; }
        public static AudioService Audio { get; private set; }
        public static SceneFlow Scenes { get; private set; }
        public static PersonalService Personal { get; private set; }
        public static RetroScreen Retro { get; private set; }
        public static GameInput Input { get; private set; }
        public static CameraService Camera { get; private set; }

        // The project enters Play Mode without a domain reload, so statics must be cleared by hand.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            State = null;
            Save = null;
            Difficulty = null;
            Audio = null;
            Scenes = null;
            Personal = null;
            Retro = null;
            Input?.DisableAll();
            Input = null;
            Camera = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("[App]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<App>();

            State = new GameState();
            Save = new SaveService();
            Save.Load();
            Difficulty = new DifficultyService(Save);
            Scenes = go.AddComponent<SceneFlow>();
            Audio = go.AddComponent<AudioService>();
            Personal = go.AddComponent<PersonalService>();
            Retro = go.AddComponent<RetroScreen>();
            Input = new GameInput();
            Camera = go.AddComponent<CameraService>();
            go.AddComponent<DebugMenu>();
            GameInput.LookSensitivity = Save.Data.settings.lookSensitivity;

            Audio.ApplyVolumes(Save.Data.settings);
            Retro.SetMode(Save.Data.settings.retroMode);
            // In a browser -1 hands pacing to requestAnimationFrame, which is smoother than a fixed target.
            Application.targetFrameRate = Application.platform == RuntimePlatform.WebGLPlayer ? -1 : 60;
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) Save?.Write();
        }
    }
}
