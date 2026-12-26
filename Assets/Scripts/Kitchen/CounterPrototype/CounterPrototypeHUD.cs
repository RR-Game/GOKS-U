using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen.CounterProto
{
    /// <summary>
    /// Clean, icon-driven cozy HUD for the 1-Wok Counter prototype.
    /// Features safe-area inset, roomy bottom icon trays (no StatusHintPill clutter),
    /// pre-allocated flying icon arcs, punch-scale button feedback, and pooled "+Rp ..." popups.
    /// </summary>
    public class CounterPrototypeHUD : MonoBehaviour
    {
        public class IngredientButtonView
        {
            public IngredientDefinition Ingredient;
            public Button Button;
            public RectTransform Rect;
            public Image BgImage;
            public Image IconImage;
            public Text BadgeText;
            public float PunchTimer;
        }

        private class FlyingIconAnim
        {
            public Image Img;
            public RectTransform Rt;
            public bool Active;
            public Vector2 StartPos;
            public Vector2 EndPos;
            public float ArcHeight;
            public float Duration;
            public float Elapsed;
            public float StartScale;
            public float EndScale;
        }

        private class FloatingMoneyAnim
        {
            public Text Label;
            public RectTransform Rt;
            public bool Active;
            public Vector2 StartPos;
            public float Elapsed;
            public float Duration;
        }

        [Header("Sprites (CozyIcons)")]
        public Sprite cardSprite;
        public Sprite pillSprite;
        public Sprite buttonSprite;
        public Sprite circleSprite;
        public Sprite coinSprite;

        private RectTransform _safeRoot;
        private Canvas _canvas;
        private Text _clockText;
        private Text _fpsText;
        private Text _moneyText;
        private GameObject _toastRoot;
        private Text _toastText;
        private float _toastTimer;
        private int _frameCount;
        private float _fpsAccum;
        private Rect _lastSafeArea;

        private readonly Dictionary<string, IngredientButtonView> _buttonsById =
            new Dictionary<string, IngredientButtonView>(StringComparer.OrdinalIgnoreCase);
        private readonly List<IngredientButtonView> _allButtons = new List<IngredientButtonView>(10);

        private readonly FlyingIconAnim[] _flyingPool = new FlyingIconAnim[5];
        private readonly FloatingMoneyAnim[] _moneyPopPool = new FloatingMoneyAnim[4];

        private static readonly Color WoodDark = new Color32(82, 49, 27, 255);
        private static readonly Color WoodText = new Color32(66, 38, 18, 255);
        private static readonly Color CreamWood = new Color32(253, 246, 231, 252);
        private static readonly Color CreamLight = new Color32(255, 250, 240, 255);
        private static readonly Color MatchaGreen = new Color32(66, 138, 82, 255);
        private static readonly Color TerracottaRed = new Color32(201, 74, 56, 255);
        private static readonly Color GoldWarm = new Color32(246, 192, 78, 255);
        private static readonly Color CarboTint = new Color32(255, 242, 206, 255);
        private static readonly Color LaukTint = new Color32(236, 246, 228, 255);

        public void Build(
            IngredientDefinition[] leftCarboIngredients,
            IngredientDefinition[] rightLaukIngredients,
            Action<IngredientDefinition> onIngredientTap,
            Action onResetTap)
        {
            _canvas = GetComponent<Canvas>();
            if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            CanvasScaler cs = GetComponent<CanvasScaler>();
            if (cs == null) cs = gameObject.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1280f, 720f);
            cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            cs.matchWidthOrHeight = 1.0f;

            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Safe area wrapper (applied once on Start and whenever Screen.safeArea changes)
            GameObject safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform));
            safeGo.transform.SetParent(transform, false);
            _safeRoot = safeGo.GetComponent<RectTransform>();
            Stretch(_safeRoot, 0f);
            ApplySafeArea();

            // --- TOP LEFT: Day | Clock + Mini FPS ---
            Image topLeft = CreateBox(_safeRoot, "TopLeftPill", pillSprite, CreamWood, false);
            SetRect(topLeft.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -12f), new Vector2(262f, 44f));
            AddOutline(topLeft.gameObject, WoodDark);

            _clockText = CreateLabel(topLeft.transform, "ClockText", font, "Day 1 | 10:30", 16, WoodText, FontStyle.Bold, TextAnchor.MiddleLeft);
            SetRect(_clockText.rectTransform, new Vector2(0f, 0f), new Vector2(0.65f, 1f), new Vector2(0.5f, 0.5f), new Vector2(10f, 0f), new Vector2(-10f, 0f));

            _fpsText = CreateLabel(topLeft.transform, "FpsText", font, "-- FPS", 14, MatchaGreen, FontStyle.Bold, TextAnchor.MiddleRight);
            SetRect(_fpsText.rectTransform, new Vector2(0.62f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-10f, 0f), new Vector2(-10f, 0f));

            // --- TOP RIGHT: Money + Reset Test ---
            Image moneyPill = CreateBox(_safeRoot, "MoneyPill", pillSprite, CreamWood, false);
            SetRect(moneyPill.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-142f, -12f), new Vector2(186f, 44f));
            AddOutline(moneyPill.gameObject, WoodDark);

            if (coinSprite != null)
            {
                Image coin = CreateBox(moneyPill.transform, "CoinIcon", coinSprite, Color.white, false);
                coin.preserveAspect = true;
                SetRect(coin.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(26f, 26f));
            }
            _moneyText = CreateLabel(moneyPill.transform, "MoneyText", font, "Rp 0", 16, MatchaGreen, FontStyle.Bold, TextAnchor.MiddleRight);
            _moneyText.rectTransform.anchorMin = Vector2.zero;
            _moneyText.rectTransform.anchorMax = Vector2.one;
            _moneyText.rectTransform.offsetMin = new Vector2(42f, 2f);
            _moneyText.rectTransform.offsetMax = new Vector2(-14f, -2f);

            Button resetBtn = CreateButton(_safeRoot, "ResetTestBtn", buttonSprite, TerracottaRed, font, "Reset Test", 14, CreamLight);
            SetRect(resetBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -12f), new Vector2(116f, 44f));
            resetBtn.onClick.AddListener(() => onResetTap?.Invoke());

            // --- CENTER TOP TOAST ---
            Image toastImg = CreateBox(_safeRoot, "ToastBanner", pillSprite, MatchaGreen, false);
            SetRect(toastImg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(390f, 40f));
            AddOutline(toastImg.gameObject, WoodDark);
            _toastText = CreateLabel(toastImg.transform, "ToastText", font, "", 15, CreamLight, FontStyle.Bold, TextAnchor.MiddleCenter);
            Stretch(_toastText.rectTransform, 6f);
            _toastRoot = toastImg.gameObject;
            _toastRoot.SetActive(false);

            // --- BOTTOM LEFT: Carbo Tray (3 buttons, single sleek row, 108px tall) ---
            Image leftTray = CreateBox(_safeRoot, "LeftCarboTray", cardSprite, new Color(0.96f, 0.90f, 0.78f, 0.96f), true);
            SetRect(leftTray.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(16f, 12f), new Vector2(316f, 108f));
            AddOutline(leftTray.gameObject, WoodDark);
            HorizontalLayoutGroup leftHlg = leftTray.gameObject.AddComponent<HorizontalLayoutGroup>();
            leftHlg.padding = new RectOffset(10, 10, 9, 9);
            leftHlg.spacing = 8f;
            leftHlg.childControlWidth = true;
            leftHlg.childControlHeight = true;
            leftHlg.childForceExpandWidth = true;
            leftHlg.childForceExpandHeight = true;

            if (leftCarboIngredients != null)
            {
                for (int i = 0; i < leftCarboIngredients.Length; i++)
                {
                    if (leftCarboIngredients[i] != null)
                        CreateIngredientButton(leftTray.transform, font, leftCarboIngredients[i], CarboTint, onIngredientTap);
                }
            }

            // --- BOTTOM RIGHT: Lauk/Sayur Tray (6 buttons, sleek single row, 108px tall) ---
            Image rightTray = CreateBox(_safeRoot, "RightLaukTray", cardSprite, new Color(0.94f, 0.92f, 0.82f, 0.96f), true);
            SetRect(rightTray.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-16f, 12f), new Vector2(614f, 108f));
            AddOutline(rightTray.gameObject, WoodDark);
            HorizontalLayoutGroup rightHlg = rightTray.gameObject.AddComponent<HorizontalLayoutGroup>();
            rightHlg.padding = new RectOffset(10, 10, 9, 9);
            rightHlg.spacing = 8f;
            rightHlg.childControlWidth = true;
            rightHlg.childControlHeight = true;
            rightHlg.childForceExpandWidth = true;
            rightHlg.childForceExpandHeight = true;

            if (rightLaukIngredients != null)
            {
                for (int i = 0; i < rightLaukIngredients.Length; i++)
                {
                    if (rightLaukIngredients[i] != null)
                        CreateIngredientButton(rightTray.transform, font, rightLaukIngredients[i], LaukTint, onIngredientTap);
                }
            }

            // --- FX OVERLAY LAYER (pooled flying icons & floating "+Rp" popups, zero raycast) ---
            GameObject fxLayer = new GameObject("FxOverlay", typeof(RectTransform));
            fxLayer.transform.SetParent(transform, false);
            RectTransform fxRt = fxLayer.GetComponent<RectTransform>();
            Stretch(fxRt, 0f);

            for (int i = 0; i < _flyingPool.Length; i++)
            {
                Image img = CreateBox(fxRt, $"FlyIcon_{i}", null, Color.white, false);
                img.preserveAspect = true;
                img.rectTransform.sizeDelta = new Vector2(56f, 56f);
                img.gameObject.SetActive(false);
                _flyingPool[i] = new FlyingIconAnim { Img = img, Rt = img.rectTransform };
            }

            for (int i = 0; i < _moneyPopPool.Length; i++)
            {
                Text t = CreateLabel(fxRt, $"MoneyPop_{i}", font, "+Rp 0", 24, new Color32(42, 168, 72, 255), FontStyle.Bold, TextAnchor.MiddleCenter);
                t.rectTransform.sizeDelta = new Vector2(180f, 38f);
                Outline o = t.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(1f, 0.99f, 0.93f, 0.95f);
                o.effectDistance = new Vector2(2f, -2f);
                t.gameObject.SetActive(false);
                _moneyPopPool[i] = new FloatingMoneyAnim { Label = t, Rt = t.rectTransform };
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

            // Main icon centered in upper portion of button
            Image iconImg = CreateBox(go.transform, "Icon", ing.Icon, Color.white, false);
            iconImg.preserveAspect = true;
            iconImg.enabled = ing.Icon != null;
            iconImg.rectTransform.anchorMin = new Vector2(0.14f, 0.28f);
            iconImg.rectTransform.anchorMax = new Vector2(0.86f, 0.92f);
            iconImg.rectTransform.offsetMin = Vector2.zero;
            iconImg.rectTransform.offsetMax = Vector2.zero;

            // Concise label at bottom (shorten "Daging Sapi" to "Sapi" for crisp fit)
            string shortName = ShortenName(ing.DisplayName);
            Text nameTxt = CreateLabel(go.transform, "Name", font, shortName, 13, WoodText, FontStyle.Bold, TextAnchor.MiddleCenter);
            nameTxt.resizeTextForBestFit = true;
            nameTxt.resizeTextMinSize = 10;
            nameTxt.resizeTextMaxSize = 13;
            nameTxt.rectTransform.anchorMin = new Vector2(0f, 0.03f);
            nameTxt.rectTransform.anchorMax = new Vector2(1f, 0.30f);
            nameTxt.rectTransform.offsetMin = new Vector2(3f, 0f);
            nameTxt.rectTransform.offsetMax = new Vector2(-3f, 0f);

            // Round/pill stock badge in top-right corner
            Image badge = CreateBox(go.transform, "Badge", circleSprite != null ? circleSprite : pillSprite, GoldWarm, false);
            SetRect(badge.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-3f, -3f), new Vector2(32f, 22f));
            AddOutline(badge.gameObject, WoodDark);
            Text badgeTxt = CreateLabel(badge.transform, "Count", font, "20", 11, WoodDark, FontStyle.Bold, TextAnchor.MiddleCenter);
            Stretch(badgeTxt.rectTransform, 1f);

            IngredientButtonView view = new IngredientButtonView
            {
                Ingredient = ing,
                Button = btn,
                Rect = go.GetComponent<RectTransform>(),
                BgImage = bg,
                IconImage = iconImg,
                BadgeText = badgeTxt
            };

            IngredientDefinition captured = ing;
            btn.onClick.AddListener(() =>
            {
                view.PunchTimer = 0.12f;
                onTap?.Invoke(captured);
            });

            _buttonsById[ing.IngredientId] = view;
            _allButtons.Add(view);
        }

        private void ApplySafeArea()
        {
            if (_safeRoot == null) return;
            Rect safe = Screen.safeArea;
            _lastSafeArea = safe;
            if (Screen.width <= 0 || Screen.height <= 0 || safe.width <= 0f || safe.height <= 0f) return;
            _safeRoot.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            _safeRoot.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            _safeRoot.offsetMin = Vector2.zero;
            _safeRoot.offsetMax = Vector2.zero;
        }

        private void Update()
        {
            float udt = Time.unscaledDeltaTime;

            if (Screen.safeArea != _lastSafeArea)
            {
                ApplySafeArea();
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= udt;
                if (_toastTimer <= 0f && _toastRoot != null) _toastRoot.SetActive(false);
            }

            if (_fpsText != null)
            {
                _frameCount++;
                _fpsAccum += udt;
                if (_fpsAccum >= 0.5f)
                {
                    int fps = Mathf.RoundToInt(_frameCount / _fpsAccum);
                    _fpsText.text = $"{fps} FPS";
                    _fpsText.color = fps >= 28 ? MatchaGreen : (fps >= 20 ? new Color32(194, 135, 43, 255) : TerracottaRed);
                    _frameCount = 0;
                    _fpsAccum = 0f;
                }
            }

            // Button punch-scale updates (zero GC)
            for (int i = 0; i < _allButtons.Count; i++)
            {
                IngredientButtonView v = _allButtons[i];
                if (v.PunchTimer > 0f)
                {
                    v.PunchTimer -= udt;
                    float t = Mathf.Clamp01(v.PunchTimer / 0.12f);
                    float s = 1f + 0.16f * Mathf.Sin(t * Mathf.PI);
                    v.Rect.localScale = new Vector3(s, 2f - s, 1f);
                    if (v.PunchTimer <= 0f) v.Rect.localScale = Vector3.one;
                }
            }

            // Pooled flying icons parabola
            for (int i = 0; i < _flyingPool.Length; i++)
            {
                FlyingIconAnim fx = _flyingPool[i];
                if (!fx.Active) continue;
                fx.Elapsed += udt;
                float u = Mathf.Clamp01(fx.Elapsed / fx.Duration);
                Vector2 pos = Vector2.Lerp(fx.StartPos, fx.EndPos, u);
                pos.y += Mathf.Sin(u * Mathf.PI) * fx.ArcHeight;
                fx.Rt.position = pos;
                float sc = Mathf.Lerp(fx.StartScale, fx.EndScale, u);
                fx.Rt.localScale = new Vector3(sc, sc, 1f);
                if (u >= 1f)
                {
                    fx.Active = false;
                    fx.Img.gameObject.SetActive(false);
                }
            }

            // Pooled floating "+Rp ..." popups
            for (int i = 0; i < _moneyPopPool.Length; i++)
            {
                FloatingMoneyAnim m = _moneyPopPool[i];
                if (!m.Active) continue;
                m.Elapsed += udt;
                float u = Mathf.Clamp01(m.Elapsed / m.Duration);
                float easeOut = 1f - Mathf.Pow(1f - u, 2f);
                m.Rt.position = m.StartPos + new Vector2(0f, easeOut * 88f);
                Color c = m.Label.color;
                c.a = u < 0.65f ? 1f : 1f - (u - 0.65f) / 0.35f;
                m.Label.color = c;
                if (u >= 1f)
                {
                    m.Active = false;
                    m.Label.gameObject.SetActive(false);
                }
            }
        }

        public Vector3 GetIngredientButtonScreenPos(string ingredientId)
        {
            if (_buttonsById.TryGetValue(ingredientId, out IngredientButtonView v) && v.Rect != null)
            {
                return v.Rect.position;
            }
            return new Vector3(Screen.width * 0.5f, 60f, 0f);
        }

        public void LaunchFlyingIcon(Sprite sprite, Vector2 startScreenPos, Vector2 endScreenPos, float duration = 0.18f, float arcHeight = 95f, float startScale = 1.0f, float endScale = 0.72f)
        {
            if (sprite == null) return;
            for (int i = 0; i < _flyingPool.Length; i++)
            {
                FlyingIconAnim fx = _flyingPool[i];
                if (fx.Active) continue;
                fx.Active = true;
                fx.Img.sprite = sprite;
                fx.Img.color = Color.white;
                fx.StartPos = startScreenPos;
                fx.EndPos = endScreenPos;
                fx.ArcHeight = arcHeight;
                fx.Duration = duration;
                fx.Elapsed = 0f;
                fx.StartScale = startScale;
                fx.EndScale = endScale;
                fx.Rt.position = startScreenPos;
                fx.Rt.localScale = Vector3.one * startScale;
                fx.Img.gameObject.SetActive(true);
                return;
            }
        }

        public void SpawnFloatingMoney(int amount, Vector2 screenPos)
        {
            for (int i = 0; i < _moneyPopPool.Length; i++)
            {
                FloatingMoneyAnim m = _moneyPopPool[i];
                if (m.Active) continue;
                m.Active = true;
                m.Label.text = $"+Rp {amount:N0}";
                m.StartPos = screenPos;
                m.Elapsed = 0f;
                m.Duration = 0.90f;
                Color c = new Color32(46, 174, 78, 255);
                m.Label.color = c;
                m.Rt.position = screenPos;
                m.Label.gameObject.SetActive(true);
                return;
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
            if (v.IconImage != null)
            {
                Color ic = v.IconImage.color;
                ic.a = has ? 1f : 0.45f;
                v.IconImage.color = ic;
            }
            if (v.BadgeText != null)
            {
                v.BadgeText.text = maxOverride > 0 ? $"{count}/{maxOverride}" : $"{count}";
            }
        }

        public void ShowToast(string message, bool isError = false, float seconds = 1.6f)
        {
            if (_toastRoot == null || _toastText == null) return;
            _toastText.text = message;
            Image bg = _toastRoot.GetComponent<Image>();
            if (bg != null) bg.color = isError ? TerracottaRed : MatchaGreen;
            _toastRoot.SetActive(true);
            _toastTimer = seconds;
        }

        private static string ShortenName(string full)
        {
            if (string.IsNullOrEmpty(full)) return string.Empty;
            if (full.IndexOf("Daging Sapi", StringComparison.OrdinalIgnoreCase) >= 0) return "Sapi";
            return full;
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
