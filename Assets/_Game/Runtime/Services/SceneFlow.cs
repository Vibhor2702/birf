using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SantaLost
{
    /// <summary>The only place that loads scenes. Ignores requests while a load is already running.</summary>
    public sealed class SceneFlow : MonoBehaviour
    {
        public bool Busy { get; private set; }
        public float Progress { get; private set; }
        public event Action<string> Loaded;

        public static bool Exists(string scene) => Application.CanStreamedLevelBeLoaded(scene);

        public bool Go(string scene, GamePhase phase)
        {
            if (Busy) return false;
            if (!Exists(scene))
            {
                Debug.LogError("Scene '" + scene + "' is not in the build list.");
                return false;
            }
            StartCoroutine(Load(scene, phase));
            return true;
        }

        IEnumerator Load(string scene, GamePhase phase)
        {
            Busy = true;
            Progress = 0f;
            Time.timeScale = 1f;
            var op = SceneManager.LoadSceneAsync(scene);
            while (!op.isDone)
            {
                Progress = op.progress;
                yield return null;
            }
            Progress = 1f;
            Busy = false;
            App.State.SetPhase(phase);
            Loaded?.Invoke(scene);
        }
    }
}
