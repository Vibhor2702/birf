using System;
using System.Collections.Generic;
using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// Put one in each scene. Declares the default camera mode, which modes the player may cycle to,
    /// optional per-mode settings, and fixed camera anchors (children named "Anchor*" or listed explicitly).
    /// Example: the horror maze allows Orbit, Shoulder, FirstPerson and Fixed; the boss arena drops FirstPerson.
    /// </summary>
    public sealed class CameraRules : MonoBehaviour
    {
        public CameraMode defaultMode = CameraMode.Orbit;
        public List<CameraMode> allowed = new List<CameraMode>
            { CameraMode.Orbit, CameraMode.Shoulder, CameraMode.FarChase, CameraMode.FirstPerson, CameraMode.TopDown };
        public List<Transform> anchors = new List<Transform>();

        [Serializable]
        public struct Override { public CameraMode mode; public CameraModeSettings settings; }
        public List<Override> overrides = new List<Override>();

        public bool Allows(CameraMode m) => m == defaultMode || allowed.Contains(m);

        public bool TryGetOverride(CameraMode m, out CameraModeSettings s)
        {
            for (int i = 0; i < overrides.Count; i++)
                if (overrides[i].mode == m) { s = overrides[i].settings; return true; }
            s = default;
            return false;
        }

        public Transform NearestAnchor(Vector3 point)
        {
            Transform best = null;
            float bestSq = float.MaxValue;
            for (int i = 0; i < anchors.Count; i++)
            {
                var a = anchors[i];
                if (a == null) continue;
                float d = (a.position - point).sqrMagnitude;
                if (d < bestSq) { bestSq = d; best = a; }
            }
            return best;
        }

        void OnEnable()
        {
            if (App.Camera != null) App.Camera.SetRules(this);
        }
    }
}
