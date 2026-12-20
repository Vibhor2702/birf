using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SantaLost
{
    /// <summary>
    /// F1 in the Editor and development builds, Ctrl+Shift+F1 in release builds.
    /// Systems add their own buttons with DebugMenu.Register, so this file never needs to know about them.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // statics are reset by hand: no domain reload
    public sealed class DebugMenu : MonoBehaviour
    {
        struct Entry { public string Label; public Action Run; }

        static readonly List<Entry> entries = new List<Entry>();
        static readonly string[] Levels = { "Hub", "Level1", "Level2", "Level3", "Level4", "Finale" };

        public static bool GodMode { get; private set; }

        bool open;
        Vector2 scroll;
        float smoothed = 1f / 60f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            entries.Clear();
            GodMode = false;
        }

        public static void Register(string label, Action run) => entries.Add(new Entry { Label = label, Run = run });
        public static void Unregister(string label) => entries.RemoveAll(e => e.Label == label);

        void Update()
        {
            smoothed = Mathf.Lerp(smoothed, Time.unscaledDeltaTime, 0.05f);
            var k = Keyboard.current;
            if (k == null || !k.f1Key.wasPressedThisFrame) return;
            if (Debug.isDebugBuild || (k.ctrlKey.isPressed && k.shiftKey.isPressed)) open = !open;
            useGUILayout = open;
        }

        void Awake() => useGUILayout = false; // no layout cost while the menu is closed

        void OnGUI()
        {
            if (!open) return;
            GUILayout.BeginArea(new Rect(10, 10, 280, Screen.height - 20), GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label("DEBUG   " + (1f / Mathf.Max(0.0001f, smoothed)).ToString("0") + " fps");

            GUILayout.Label("Go to");
            foreach (var level in Levels)
            {
                GUI.enabled = SceneFlow.Exists(level);
                if (GUILayout.Button(level)) App.Scenes.Go(level, PhaseFor(level));
            }
            GUI.enabled = true;

            GUILayout.Label("Character: " + App.State.Character);
            foreach (CharacterId id in Enum.GetValues(typeof(CharacterId)))
                if (GUILayout.Button(id.ToString())) App.State.TrySetCharacter(id, force: true);

            GUILayout.Label("Difficulty: " + App.Difficulty.Current);
            foreach (Difficulty d in Enum.GetValues(typeof(Difficulty)))
                if (GUILayout.Button(d.ToString())) App.Difficulty.Set(d);

            var settings = App.Save.Data.settings;
            if (GUILayout.Button("Retro mode: " + App.Retro.Mode))
            {
                settings.retroMode = (RetroMode)(((int)App.Retro.Mode + 1) % 3);
                App.Retro.SetMode(settings.retroMode);
                App.Save.Write();
            }
            GodMode = GUILayout.Toggle(GodMode, "God mode");
            settings.brainrotEvents = GUILayout.Toggle(settings.brainrotEvents, "Brainrot events");

            for (int i = 0; i < entries.Count; i++)
                if (GUILayout.Button(entries[i].Label)) entries[i].Run();

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        static GamePhase PhaseFor(string level) =>
            level == "Hub" ? GamePhase.Hub : level == "Finale" ? GamePhase.Finale : GamePhase.Level;
    }
}
