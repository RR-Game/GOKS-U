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
        private static Sprite _cozyPillSprite;
        private static Sprite _cozyCircleSprite;
        private static Sprite _cozyHandIcon;
        private static Sprite _cozyDoorIcon;
        private static Sprite _cozyCoinIcon;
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

        public static Sprite CozyPillSprite =>
            _cozyPillSprite ??= CreateRoundedBoxSprite(
                "RuntimeCozyPill", 48, 20, 2, 0,
                new Color32(255, 250, 240, 255),
                new Color32(107, 66, 38, 255),
                new Color32(82, 49, 27, 255),
                new Vector4(22, 22, 22, 22));

        public static Sprite CozyCircleSprite =>
            _cozyCircleSprite ??= CreateCircleSprite("RuntimeCozyCircle", 128);

        public static Sprite CozyHandIcon =>
            _cozyHandIcon ??= CreateHandIconSprite("RuntimeCozyHand", 64);

        public static Sprite CozyDoorIcon =>
            _cozyDoorIcon ??= CreateDoorIconSprite("RuntimeCozyDoor", 64);

        public static Sprite CozyCoinIcon =>
            _cozyCoinIcon ??= CreateCoinIconSprite("RuntimeCozyCoin", 64);

        private static Sprite CreateCircleSprite(string name, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = name;
            float r = size * 0.5f;
            float rSq = r * r;
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 white = new Color32(255, 255, 255, 255);
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - r + 0.5f;
                    float dy = y - r + 0.5f;
                    pixels[y * size + x] = (dx * dx + dy * dy <= rSq) ? white : clear;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateHandIconSprite(string name, int s)
        {
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.name = name;
            ClearTex(tex);
            Color32 cream = new Color32(255, 250, 240, 255);
            FillRounded(tex, 18, 10, 28, 22, 8, cream);
            FillRounded(tex, 18, 28, 6, 18, 3, cream);
            FillRounded(tex, 25, 30, 6, 22, 3, cream);
            FillRounded(tex, 32, 30, 6, 22, 3, cream);
            FillRounded(tex, 39, 26, 6, 18, 3, cream);
            FillRounded(tex, 10, 18, 10, 14, 4, cream);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateDoorIconSprite(string name, int s)
        {
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.name = name;
            ClearTex(tex);
            Color32 cream = new Color32(255, 250, 240, 255);
            Color32 dark = new Color32(82, 49, 27, 255);
            FillRounded(tex, 16, 10, 32, 44, 4, cream);
            FillRounded(tex, 20, 10, 24, 38, 2, new Color32(0, 0, 0, 0));
            FillRounded(tex, 23, 12, 18, 34, 2, cream);
            FillRounded(tex, 35, 26, 5, 5, 2, dark);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateCoinIconSprite(string name, int s)
        {
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.name = name;
            ClearTex(tex);
            float c = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c, c));
                    if (d <= 24f) tex.SetPixel(x, y, d > 20f ? new Color32(82, 49, 27, 255) : new Color32(242, 183, 73, 255));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        private static void ClearTex(Texture2D tex)
        {
            tex.SetPixels32(new Color32[tex.width * tex.height]);
        }

        private static void FillRounded(Texture2D tex, int rx, int ry, int rw, int rh, int r, Color32 col)
        {
            for (int y = Mathf.Max(0, ry); y < Mathf.Min(tex.height, ry + rh); y++)
            {
                for (int x = Mathf.Max(0, rx); x < Mathf.Min(tex.width, rx + rw); x++)
                {
                    if (RoundedBoxSdf(x, y, rx, ry, rx + rw - 1, ry + rh - 1, r) <= 0f)
                    {
                        tex.SetPixel(x, y, col);
                    }
                }
            }
        }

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
