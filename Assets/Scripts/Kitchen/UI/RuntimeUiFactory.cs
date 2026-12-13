using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Small runtime-only UI factory. New HUD pieces are created when Play starts so the
    /// project no longer depends on running the editor setup menu after every change.
    /// </summary>
    internal static class RuntimeUiFactory
    {
        private static Sprite _whiteSprite;
        private static Sprite _cozyBubbleSprite;
        private static Sprite _cozyTrackSprite;
        private static Font _font;

        public static Sprite WhiteSprite
        {
            get
            {
                if (_whiteSprite == null)
                {
                    Texture2D texture = Texture2D.whiteTexture;
                    _whiteSprite = Sprite.Create(
                        texture,
                        new Rect(0f, 0f, texture.width, texture.height),
                        new Vector2(0.5f, 0.5f),
                        100f);
                    _whiteSprite.name = "RuntimeWhiteSprite";
                }

                return _whiteSprite;
            }
        }

        public static Sprite CozyBubbleSprite =>
            _cozyBubbleSprite ??= CreateRoundedBoxSprite(
                "RuntimeCozyBubble", 64, 14, 3, 3,
                new Color32(253, 246, 231, 255),
                new Color32(107, 66, 38, 255),
                new Color32(82, 49, 27, 255),
                new Vector4(18, 18, 18, 18));

        public static Sprite CozyTrackSprite =>
            _cozyTrackSprite ??= CreateRoundedBoxSprite(
                "RuntimeCozyTrack", 32, 4, 2, 0,
                new Color32(230, 213, 184, 255),
                new Color32(107, 66, 38, 255),
                new Color32(82, 49, 27, 255),
                new Vector4(6, 6, 6, 6));

        private static Sprite CreateRoundedBoxSprite(
            string name,
            int size,
            float radius,
            int border,
            int shadowBottom,
            Color32 fill,
            Color32 outline,
            Color32 shadow,
            Vector4 sliceBorder)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = name;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float r = radius;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float minX = 1f;
                    float maxX = size - 2f;
                    float minY = 1f + shadowBottom;
                    float maxY = size - 2f;

                    Color32 col = new Color32(0, 0, 0, 0);
                    float dMain = RoundedBoxSdf(x, y, minX, minY, maxX, maxY, r);
                    if (dMain <= 0f)
                    {
                        col = dMain >= -border ? outline : fill;
                    }
                    else if (shadowBottom > 0)
                    {
                        float dShad = RoundedBoxSdf(x, y, minX, 1f, maxX, maxY - shadowBottom, r);
                        if (dShad <= 0f) col = shadow;
                    }
                    tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, sliceBorder);
        }

        private static float RoundedBoxSdf(float px, float py, float minX, float minY, float maxX, float maxY, float radius)
        {
            float cx = (minX + maxX) * 0.5f;
            float cy = (minY + maxY) * 0.5f;
            float hx = Mathf.Max(1f, (maxX - minX) * 0.5f - radius);
            float hy = Mathf.Max(1f, (maxY - minY) * 0.5f - radius);
            float dx = Mathf.Max(Mathf.Abs(px - cx) - hx, 0f);
            float dy = Mathf.Max(Mathf.Abs(py - cy) - hy, 0f);
            return Mathf.Sqrt(dx * dx + dy * dy) - radius;
        }

        public static Font UiFont
        {
            get
            {
                if (_font == null)
                {
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }

                return _font;
            }
        }

        public static RectTransform CreateRect(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(100f, 100f);
            return rect;
        }

        public static void SetRect(
            RectTransform rect,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPosition,
            Vector2 size)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
        }

        public static void Stretch(RectTransform rect, float padding = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
        }

        public static Image CreateImage(Transform parent, string name, Color color, bool raycastTarget = false)
        {
            RectTransform rect = CreateRect(parent, name);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = WhiteSprite;
            image.color = color;
            image.raycastTarget = raycastTarget;
            Stretch(rect);
            return image;
        }

        public static Text CreateText(
            Transform parent,
            string name,
            string content,
            int fontSize,
            Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            RectTransform rect = CreateRect(parent, name);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = UiFont;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            Stretch(rect);
            return text;
        }

        public static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Color backgroundColor,
            out Text labelText)
        {
            RectTransform rect = CreateRect(parent, name);
            Image background = rect.gameObject.AddComponent<Image>();
            background.sprite = WhiteSprite;
            background.color = backgroundColor;
            background.raycastTarget = true;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;

            labelText = CreateText(rect, "Label", label, 22, Color.white);
            return button;
        }
    }
}
