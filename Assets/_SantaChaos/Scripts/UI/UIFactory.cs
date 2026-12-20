using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SantaChaos
{
    /// <summary>
    /// Builds uGUI elements from code (so the template needs no prefabs). Uses the built-in legacy font.
    /// Replace with prefabs / TextMeshPro whenever you want prettier UI — HUD.cs is the only consumer.
    /// </summary>
    public static class UIFactory
    {
        static Font font;
        public static Font Font
        {
            get
            {
                if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Canvas ScreenCanvas(string name, int sortOrder)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin = default, Vector2 offsetMax = default)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        public static Image Panel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color,
            Vector2 offsetMin = default, Vector2 offsetMax = default)
        {
            var rt = Rect(parent, name, anchorMin, anchorMax, offsetMin, offsetMax);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text Label(Transform parent, string name, string text, int size, TextAnchor align, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin = default, Vector2 offsetMax = default)
        {
            var rt = Rect(parent, name, anchorMin, anchorMax, offsetMin, offsetMax);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0, 0, 0, 0.85f);
            o.effectDistance = new Vector2(2, -2);
            return t;
        }

        public static Button Button(Transform parent, string name, string label, Color color, UnityAction onClick,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin = default, Vector2 offsetMax = default, int fontSize = 34)
        {
            var img = Panel(parent, name, anchorMin, anchorMax, color, offsetMin, offsetMax);
            var b = img.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.highlightedColor = new Color(1.2f, 1.2f, 1.2f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            b.colors = colors;
            b.onClick.AddListener(onClick);
            Label(img.transform, "Label", label, fontSize, TextAnchor.MiddleCenter, Color.white, Vector2.zero, Vector2.one);
            return b;
        }

        /// <summary>Horizontal bar; returns the fill RectTransform (set anchorMax.x = 0..1).</summary>
        public static RectTransform Bar(Transform parent, string name, Color back, Color fill,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var bg = Panel(parent, name, anchorMin, anchorMax, back, offsetMin, offsetMax);
            var f = Panel(bg.transform, "Fill", Vector2.zero, Vector2.one, fill, new Vector2(4, 4), new Vector2(-4, -4));
            return f.rectTransform;
        }

        public static void SetBar(RectTransform fill, float fraction)
        {
            fraction = Mathf.Clamp01(fraction);
            fill.anchorMax = new Vector2(fraction, 1f);
        }

        /// <summary>
        /// Floating text in the world (portal names, shop signs, "GIFT"). 'size' ≈ letter height in metres x2.
        /// Returns the Text; its parent is the canvas (rotate that to orient non-billboard signs).
        /// </summary>
        public static Text WorldLabel(Transform parent, string text, Vector3 localPos, float size, Color color, bool billboard = true)
        {
            var go = new GameObject("WorldLabel");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(1200, 400);
            float scale = size / 60f * 0.5f;
            // undo parent scale so labels look the same everywhere
            Vector3 ls = parent ? parent.lossyScale : Vector3.one;
            rt.localScale = new Vector3(scale / Mathf.Max(0.001f, ls.x), scale / Mathf.Max(0.001f, ls.y), scale / Mathf.Max(0.001f, ls.z));
            if (billboard) go.AddComponent<Billboard>();

            var t = Label(go.transform, "Text", text, 60, TextAnchor.MiddleCenter, color, Vector2.zero, Vector2.one);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }
    }
}
