using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace SantaChaos
{
    /// <summary>
    /// The "old school comfy" render look: the main camera renders into a low-resolution render texture
    /// (TargetHeight pixels tall, point-filtered) that is stretched over the screen = chunky pixels.
    /// UI is drawn on top at full resolution. Set Enabled = false (or TargetHeight higher) for a cleaner look.
    /// Also holds the atmosphere presets (sky colour, fog, ambient, sun) used by the city and each level.
    /// </summary>
    public class RetroLook : MonoBehaviour
    {
        public bool Enabled = true;
        [Range(180, 1080)] public int TargetHeight = 360;

        RenderTexture rt;
        RawImage screen;
        Camera cam;
        int lastW, lastH, lastTarget;

        void Awake()
        {
            var canvas = UIFactory.ScreenCanvas("[RetroScreen]", -100);
            canvas.transform.SetParent(transform, false);
            screen = UIFactory.Rect(canvas.transform, "Screen", Vector2.zero, Vector2.one).gameObject.AddComponent<RawImage>();
            screen.raycastTarget = false;

            // A camera that renders nothing straight to the screen. Without it the Editor's Game view shows
            // "No cameras rendering" because the main camera draws into the low-res texture instead.
            var blank = new GameObject("[ScreenCam]").AddComponent<Camera>();
            blank.transform.SetParent(transform, false);
            blank.cullingMask = 0;
            blank.clearFlags = CameraClearFlags.SolidColor;
            blank.backgroundColor = Color.black;
            blank.depth = -100;
        }

        void LateUpdate()
        {
            var c = Camera.main;
            if (!Enabled)
            {
                if (cam) cam.targetTexture = null;
                screen.enabled = false;
                return;
            }
            if (c != cam || Screen.width != lastW || Screen.height != lastH || TargetHeight != lastTarget || rt == null)
                Rebuild(c);
        }

        void Rebuild(Camera c)
        {
            if (cam && cam != c) cam.targetTexture = null;
            cam = c;
            lastW = Screen.width; lastH = Screen.height; lastTarget = TargetHeight;
            if (!cam) return;

            cam.targetTexture = null;
            if (rt) { rt.Release(); Destroy(rt); }
            int h = Mathf.Min(TargetHeight, Mathf.Max(1, Screen.height));
            int w = Mathf.Max(1, Mathf.RoundToInt(h * Screen.width / (float)Mathf.Max(1, Screen.height)));
            rt = new RenderTexture(w, h, 24) { filterMode = FilterMode.Point, name = "RetroRT" };
            rt.Create();
            cam.targetTexture = rt;
            screen.texture = rt;
            screen.enabled = true;
        }

        void OnDestroy()
        {
            if (cam) cam.targetTexture = null;
            if (rt) rt.Release();
        }

        /// <summary>Atmosphere presets used by the city and each level.</summary>
        public static void SetAtmosphere(Color sky, Color fog, float fogDensity, Color ambient, float sunIntensity, Color sunColor)
        {
            RenderSettings.fog = fogDensity > 0f;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            var cam = Camera.main;
            if (cam)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = sky;
            }
            var sun = RenderSettings.sun;
            if (sun)
            {
                sun.intensity = sunIntensity;
                sun.color = sunColor;
                sun.enabled = sunIntensity > 0f;
            }
        }

        public static void CityAtmosphere() =>
            SetAtmosphere(new Color(0.55f, 0.7f, 0.95f), new Color(0.75f, 0.82f, 0.95f), 0.006f,
                new Color(0.55f, 0.55f, 0.65f), 1.1f, new Color(1f, 0.93f, 0.8f));
    }
}
