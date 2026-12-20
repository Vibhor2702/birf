using UnityEngine;
using UnityEngine.UI;

namespace SantaLost
{
    public enum RetroMode { Off = 0, Soft = 1, Crunchy = 2 }

    /// <summary>
    /// Retro Mode. The main camera renders into a smaller texture that is stretched over the screen with point
    /// filtering; UI stays sharp on top. URP 17.7 marks its public upscaling-filter property obsolete in favour of
    /// an internal priority list, so the scaling is done here instead.
    /// </summary>
    public sealed class RetroScreen : MonoBehaviour
    {
        static readonly float[] Scale = { 1f, 0.75f, 0.5f };

        public RetroMode Mode { get; private set; }

        /// <summary>How many times the low-res target was (re)created. Should stay tiny; shown by the smoke test.</summary>
        public int Rebuilds { get; private set; }

        Canvas canvas;
        RawImage image;
        Camera source, backdrop;
        RenderTexture texture;
        int width, height;

        void Awake()
        {
            var go = new GameObject("RetroCanvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -1000;
            image = new GameObject("Image").AddComponent<RawImage>();
            image.raycastTarget = false;
            var rt = image.rectTransform;
            rt.SetParent(go.transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            // Something has to draw to the real screen while the main camera draws to the texture.
            backdrop = new GameObject("Backdrop").AddComponent<Camera>();
            backdrop.transform.SetParent(transform, false);
            backdrop.cullingMask = 0;
            backdrop.clearFlags = CameraClearFlags.SolidColor;
            backdrop.backgroundColor = Color.black;
            backdrop.depth = -100;
            SetActive(false);
        }

        public void SetMode(RetroMode mode)
        {
            Mode = mode;
            Release();
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (Mode == RetroMode.Off || cam == null)
            {
                if (texture != null) Release();
                return;
            }
            int w = Mathf.Max(1, Mathf.RoundToInt(Screen.width * Scale[(int)Mode]));
            int h = Mathf.Max(1, Mathf.RoundToInt(Screen.height * Scale[(int)Mode]));
            if (texture != null && cam == source && w == width && h == height) return;

            Release();
            Rebuilds++;
            source = cam;
            width = w;
            height = h;
            texture = new RenderTexture(w, h, 24) { filterMode = FilterMode.Point, name = "RetroTarget" };
            source.targetTexture = texture;
            image.texture = texture;
            SetActive(true);
        }

        void SetActive(bool on)
        {
            canvas.enabled = on;
            backdrop.enabled = on;
        }

        void Release()
        {
            if (source != null) source.targetTexture = null;
            source = null;
            if (texture == null) return;
            image.texture = null;
            texture.Release();
            Destroy(texture);
            texture = null;
            SetActive(false);
        }

        void OnDestroy()
        {
            if (source != null) source.targetTexture = null;
            if (texture != null) texture.Release();
        }
    }
}
