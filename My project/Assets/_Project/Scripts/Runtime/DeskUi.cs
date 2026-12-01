using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LowSignal
{
    internal sealed class DeskUi
    {
        public static readonly Color Background = new(.065f, .075f, .08f);
        public static readonly Color PanelTint = new(.13f, .14f, .145f);
        public static readonly Color Edge = new(.39f, .42f, .42f);
        public static readonly Color Foreground = new(.94f, .94f, .92f);
        public static readonly Color Muted = new(.72f, .75f, .74f);
        public static readonly Color Accent = new(.8f, .87f, .72f);
        static readonly Vector2 Reference = new(1280, 720);
        readonly TMP_FontAsset font;

        public DeskUi(TMP_FontAsset font) => this.font = font;

        public RectTransform Canvas(Transform parent, string name, int sorting)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(parent, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sorting;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referenceResolution = Reference;
            return root.GetComponent<RectTransform>();
        }

        public RectTransform Box(Transform parent, string name, Rect bounds, Vector2? reference = null)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Vector2 size = reference ?? Reference;
            rect.anchorMin = new Vector2(bounds.xMin / size.x, 1 - bounds.yMax / size.y);
            rect.anchorMax = new Vector2(bounds.xMax / size.x, 1 - bounds.yMin / size.y);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        public RectTransform Panel(Transform parent, string name, Rect bounds, Color color)
        {
            var rect = Box(parent, name, bounds);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        public TMP_Text Text(Transform parent, string text, Rect bounds, int size, Color? color = null,
            FontStyles style = FontStyles.Normal, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft,
            Vector2? reference = null)
        {
            var label = Box(parent, text, bounds, reference).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = style;
            label.alignment = alignment;
            label.color = color ?? Foreground;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Truncate; // the prototype font has no ellipsis glyph
            return label;
        }

        public Button Button(Transform parent, string text, Rect bounds, Action clicked, bool primary = false, int titleSize = 23)
        {
            var rect = Box(parent, text, bounds);
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.interactable = clicked != null;
            var colors = new ColorBlock
            {
                normalColor = primary ? new Color(.31f, .36f, .32f) : new Color(.225f, .24f, .25f),
                highlightedColor = new Color(.38f, .41f, .42f),
                selectedColor = new Color(.36f, .4f, .37f),
                pressedColor = new Color(.46f, .51f, .46f),
                disabledColor = new Color(.14f, .15f, .16f),
                colorMultiplier = 1,
                fadeDuration = 0
            };
            // Apply the first tint instantly so rebuilt screens do not fade in from white.
            button.colors = colors;
            colors.fadeDuration = .12f;
            button.colors = colors;
            Text(rect, text, new Rect(0, 0, 1280, 720), titleSize, clicked == null ? Muted : Foreground,
                FontStyles.Bold).margin = new Vector4(16, 0, 10, 0);
            if (clicked != null) button.onClick.AddListener(() => { GameAudio.Flat("ui_click", .5f); clicked(); });
            return button;
        }
    }
}
