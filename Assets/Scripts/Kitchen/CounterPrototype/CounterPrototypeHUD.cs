using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen.CounterProto
{
    /// <summary>
    /// Minimal cozy cream-wood HUD for the First-Person Counter prototype
    /// (CanvasScaler 1280x720, Match Height = 1.0, thumb-friendly bottom trays).
    /// </summary>
    public class CounterPrototypeHUD : MonoBehaviour
    {
        public class IngredientButtonView
        {
            public IngredientDefinition Ingredient;
            public Button Button;
            public Image BgImage;
            public Text BadgeText;
        }

        [Header("Sprites (CozyIcons)")]
        public Sprite cardSprite;
        public Sprite pillSprite;
        public Sprite buttonSprite;
        public Sprite coinSprite;

        private Text _clockText;
        private Text _fpsText;
        private Text _moneyText;
        private Text _statusHintText;
        private GameObject _toastRoot;
        private Text _toastText;
        private float _toastTimer;

        private int _frameCount;
        private float _fpsAccum;

        private readonly Dictionary<string, IngredientButtonView> _buttonsById =
            new Dictionary<string, IngredientButtonView>(StringComparer.OrdinalIgnoreCase);

        private static readonly Color WoodDark = new Color32(82, 49, 27, 255);
        private static readonly Color WoodText = new Color32(70, 42, 22, 255);
        private static readonly Color CreamWood = new Color32(253, 246, 231, 255);
        private static readonly Color CreamLight = new Color32(255, 250, 240, 255);
        private static readonly Color MatchaGreen = new Color32(79, 138, 91, 255);
        private static readonly Color TerracottaRed = new Color32(201, 74, 56, 255);
        private static readonly Color GoldWarm = new Color32(242, 183, 73, 255);
        private static readonly Color CarboTint = new Color32(255, 238, 198, 255);
        private static readonly Color LaukTint = new Color32(236, 245, 228, 255);

        public void Build(
            IngredientDefinition[] leftCarboIngredients,
            IngredientDefinition[] rightLaukIngredients,
            Action<IngredientDefinition> onIngredientTap,
            Action onResetTap)
        {
            Canvas canvas = GetComponent<Canvas>();
            if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler cs = GetComponent<CanvasScaler>();
            if (cs == null) cs = gameObject.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1280f, 720f);
            cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            cs.matchWidthOrHeight = 1.0f;

            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // --- TOP LEFT: Day | Clock + Mini FPS ---
            Image topLeft = CreateBox(transform, "TopLeftPill", pillSprite, CreamWood, false);
            SetRect(topLeft.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -14f), new Vector2(268f, 44f));
            AddOutline(topLeft.gameObject, WoodDark);

            _clockText = CreateLabel(topLeft.transform, "ClockText", font, "Day 1 | 10:30", 17, WoodText, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetRect(_clockText.rectTransform, new Vector2(0f, 0f), new Vector2(0.66f, 1f), new Vector2(0.5f, 0.5f), new Vector2(10f, 0f), new Vector2(-10f, 0f));

            _fpsText = CreateLabel(topLeft.transform, "FpsText", font, "-- FPS", 15, MatchaGreen, FontStyle.Bold, TextAnchor.MiddleRight);
            SetRect(_fpsText.rectTransform, new Vector2(0.62f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-10f, 0f), new Vector2(-10f, 0f));

            // --- TOP RIGHT: Money + Reset Test ---
            Image moneyPill = CreateBox(transform, "MoneyPill", pillSprite, CreamWood, false);
            SetRect(moneyPill.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-150f, -14f), new Vector2(190f, 44f));
            AddOutline(moneyPill.gameObject, WoodDark);

            if (coinSprite != null)
            {
                Image coin = CreateBox(moneyPill.transform, "CoinIcon", coinSprite, Color.white, false);
                coin.preserveAspect = true;
                SetRect(coin.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(26f, 26f));
            }
            _moneyText = CreateLabel(moneyPill.transform, "MoneyText", font, "Rp 0", 17, MatchaGreen, FontStyle.Bold, TextAnchor.MiddleRight);
            _moneyText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _moneyText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _moneyText.rectTransform.offsetMin = new Vector2(42f, 2f);
            _moneyText.rectTransform.offsetMax = new Vector2(-14f, -2f);

            Button resetBtn = CreateButton(transform, "ResetTestBtn", buttonSprite, TerracottaRed, font, "Reset Test", 15, CreamLight);
            SetRect(resetBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -14f), new Vector2(122f, 44f));
            resetBtn.onClick.AddListener(() => onResetTap?.Invoke());

            // --- CENTER TOP TOAST ---
            Image toastImg = CreateBox(transform, "ToastBanner", pillSprite, MatchaGreen, false);
            SetRect(toastImg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(430f, 42f));
            AddOutline(toastImg.gameObject, WoodDark);
            _toastText = CreateLabel(toastImg.transform, "ToastText", font, "", 16, CreamLight, FontStyle.Bold, TextAnchor.MiddleCenter);
            Stretch(_toastText.rectTransform, 6f);
            _toastRoot = toastImg.gameObject;
            _toastRoot.SetActive(false);

            // --- CENTER BOTTOM HINT PILL ---
            Image hintPill = CreateBox(transform, "StatusHintPill", pillSprite, new Color(0.99f, 0.96f, 0.90f, 0.92f), false);
            SetRect(hintPill.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(430f, 38f));
            AddOutline(hintPill.gameObject, WoodDark);
            _statusHintText = CreateLabel(hintPill.transform, "HintText", font, "Tap bahan -> Wok aktif -> Masak!", 14, WoodText, FontStyle.Bold, TextAnchor.MiddleCenter);
            Stretch(_statusHintText.rectTransform, 6f);

            // --- BOTTOM LEFT: Carbo Tray (Nasi, Mie, Kwetiau) ---
            Image leftTray = CreateBox(transform, "LeftCarboTray", cardSprite, new Color(0.96f, 0.90f, 0.78f, 0.95f), true);
            SetRect(leftTray.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(18f, 14f), new Vector2(336f, 96f));
            AddOutline(leftTray.gameObject, WoodDark);
            HorizontalLayoutGroup leftHlg = leftTray.gameObject.AddComponent<HorizontalLayoutGroup>();
            leftHlg.padding = new RectOffset(10, 10, 10, 10);
            leftHlg.spacing = 8f;
            leftHlg.childControlWidth = true;
            leftHlg.childControlHeight = true;
            leftHlg.childForceExpandWidth = true;
            leftHlg.childForceExpandHeight = true;

            if (leftCarboIngredients != null)
            {
                for (int i = 0; i < leftCarboIngredients.Length; i++)
                {
                    IngredientDefinition ing = leftCarboIngredients[i];
                    if (ing == null) continue;
                    CreateIngredientButton(leftTray.transform, font, ing, CarboTint, onIngredientTap);
                }
            }

            // --- BOTTOM RIGHT: Lauk/Sayur Tray (Telur, Ayam, Bakso, Sayur, Udang, Sapi) ---
            Image rightTray = CreateBox(transform, "RightLaukTray", cardSprite, new Color(0.94f, 0.92f, 0.82f, 0.95f), true);
            SetRect(rightTray.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-18f, 14f), new Vector2(360f, 148f));
            AddOutline(rightTray.gameObject, WoodDark);
            GridLayoutGroup rightGrid = rightTray.gameObject.AddComponent<GridLayoutGroup>();
            rightGrid.padding = new RectOffset(10, 10, 10, 10);
            rightGrid.spacing = new Vector2(8f, 8f);
            rightGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            rightGrid.constraintCount = 3;
            rightGrid.cellSize = new Vector2(108f, 60f);

            if (rightLaukIngredients != null)
            {
                for (int i = 0; i < rightLaukIngredients.Length; i++)
                {
                    IngredientDefinition ing = rightLaukIngredients[i];
                    if (ing == null) continue;
                    CreateIngredientButton(rightTray.transform, font, ing, LaukTint, onIngredientTap);
                }
            }
        }

        private void CreateIngredientButton(
            Transform parent,
            Font font,
            IngredientDefinition ing,
            Color tint,
            Action<IngredientDefinition> onTap)
        {
            GameObject go = new GameObject($"Btn_{ing.IngredientId}", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Image bg = go.GetComponent<Image>();
            bg.sprite = buttonSprite;
            bg.type = (buttonSprite != null && buttonSprite.border != Vector4.zero) ? Image.Type.Sliced : Image.Type.Simple;
            bg.color = tint;
            AddOutline(go, WoodDark);

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = bg;
            IngredientDefinition captured = ing;
            btn.onClick.AddListener(() => onTap?.Invoke(captured));

            Text nameTxt = CreateLabel(go.transform, "Name", font, ing.DisplayName, 16, WoodText, FontStyle.Bold, TextAnchor.MiddleCenter);
            nameTxt.rectTransform.anchorMin = new Vector2(0f, 0.25f);
            nameTxt.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            nameTxt.rectTransform.offsetMin = new Vector2(4f, 0f);
            nameTxt.rectTransform.offsetMax = new Vector2(-4f, 0f);

            Image badge = CreateBox(go.transform, "Badge", pillSprite, GoldWarm, false);
            badge.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            badge.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            badge.rectTransform.pivot = new Vector2(0.5f, 0f);
            badge.rectTransform.anchoredPosition = new Vector2(0f, 4f);
            badge.rectTransform.sizeDelta = new Vector2(62f, 20f);

            Text badgeTxt = CreateLabel(badge.transform, "Count", font, "x20", 12, WoodDark, FontStyle.Bold, TextAnchor.MiddleCenter);
            Stretch(badgeTxt.rectTransform, 1f);

            _buttonsById[ing.IngredientId] = new IngredientButtonView
            {
                Ingredient = ing,
                Button = btn,
                BgImage = bg,
                BadgeText = badgeTxt
            };
        }

        private void Update()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastRoot != null) _toastRoot.SetActive(false);
            }

            if (_fpsText != null)
            {
                _frameCount++;
                _fpsAccum += Time.unscaledDeltaTime;
                if (_fpsAccum >= 0.5f)
                {
                    int fps = Mathf.RoundToInt(_frameCount / _fpsAccum);
                    _fpsText.text = $"{fps} FPS";
                    _fpsText.color = fps >= 28 ? MatchaGreen : (fps >= 20 ? new Color32(194, 135, 43, 255) : TerracottaRed);
                    _frameCount = 0;
                    _fpsAccum = 0f;
                }
            }
        }

        public void SetMoney(int money)
        {
            if (_moneyText != null) _moneyText.text = $"Rp {money:N0}";
        }

        public void SetClock(int day, int hour, int minute)
        {
            if (_clockText != null) _clockText.text = $"Day {day} | {hour:00}:{minute:00}";
        }

        public void SetHint(string hint)
        {
            if (_statusHintText != null) _statusHintText.text = hint;
        }

        public void SetIngredientStock(string ingredientId, int count, int maxOverride = -1)
        {
            if (!_buttonsById.TryGetValue(ingredientId, out IngredientButtonView v)) return;
            bool has = count > 0;
            if (v.Button != null) v.Button.interactable = has;
            if (v.BgImage != null)
            {
                Color c = v.BgImage.color;
                c.a = has ? 1f : 0.45f;
                v.BgImage.color = c;
            }
            if (v.BadgeText != null)
            {
                v.BadgeText.text = maxOverride > 0 ? $"{count}/{maxOverride}" : $"x{count}";
            }
        }

        public void ShowToast(string message, bool isError = false, float seconds = 2.0f)
        {
            if (_toastRoot == null || _toastText == null) return;
            _toastText.text = message;
            Image bg = _toastRoot.GetComponent<Image>();
            if (bg != null) bg.color = isError ? TerracottaRed : MatchaGreen;
            _toastRoot.SetActive(true);
            _toastTimer = seconds;
        }

        private static Image CreateBox(Transform parent, string name, Sprite sprite, Color color, bool raycast)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = (sprite != null && sprite.border != Vector4.zero) ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        private static Button CreateButton(Transform parent, string name, Sprite sprite, Color color, Font font, string label, int fontSize, Color textColor)
        {
            Image img = CreateBox(parent, name, sprite, color, true);
            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            AddOutline(img.gameObject, WoodDark);
            Text t = CreateLabel(img.transform, "Text", font, label, fontSize, textColor, FontStyle.Bold, TextAnchor.MiddleCenter);
            Stretch(t.rectTransform, 4f);
            return btn;
        }

        private static Text CreateLabel(Transform parent, string name, Font font, string content, int size, Color color, FontStyle style, TextAnchor align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text t = go.GetComponent<Text>();
            t.font = font;
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.fontStyle = style;
            t.alignment = align;
            t.supportRichText = true;
            t.raycastTarget = false;
            return t;
        }

        private static void AddOutline(GameObject go, Color color)
        {
            Outline o = go.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(1.5f, -1.5f);
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt, float pad)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }
    }
}
