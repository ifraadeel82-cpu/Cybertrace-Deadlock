using UnityEngine;
using UnityEngine.UI;

namespace Cybertrace.UI
{
    /// <summary>
    /// Small helpers that create UI elements from code (Legacy Text, Image, Button).
    /// The UI scripts use these to build their own layout, so there are no
    /// Inspector references to forget.
    /// </summary>
    public static class UIFactory
    {
        private static Font font;
        public static Font DefaultFont
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static Image CreatePanel(string name, Transform parent, Color color)
        {
            Image image = CreateRect(name, parent).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static Text CreateText(string name, Transform parent, string content, int size,
                                      TextAnchor alignment, Color color, FontStyle style = FontStyle.Normal)
        {
            Text text = CreateRect(name, parent).gameObject.AddComponent<Text>();
            text.font = DefaultFont;
            text.text = content;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.fontStyle = style;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        public static Button CreateButton(string name, Transform parent, string label, int fontSize,
                                          Color background, Color textColor)
        {
            Image image = CreatePanel(name, parent, background);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            button.colors = colors;
            image.gameObject.AddComponent<UIClickSound>(); // soft click on press (UIAudio)

            Text text = CreateText("Label", image.transform, label, fontSize, TextAnchor.MiddleLeft, textColor);
            Stretch(text.rectTransform, 16f, 4f);
            return button;
        }

        /// <summary>Fill the parent, with optional padding.</summary>
        public static void Stretch(RectTransform rect, float padX = 0f, float padY = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padX, padY);
            rect.offsetMax = new Vector2(-padX, -padY);
        }

        /// <summary>Anchor + pivot at the same normalized point, then size and offset.</summary>
        public static void Place(RectTransform rect, Vector2 anchor, Vector2 size, Vector2 offset)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = offset;
        }

        /// <summary>Anchor between two normalized points (stretches with the screen).</summary>
        public static void Area(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
