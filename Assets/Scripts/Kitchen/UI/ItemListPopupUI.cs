using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
    /// <summary>One selectable row shown in a storage popup.</summary>
    public struct ItemListPopupEntry
    {
        public string label;
        public string sublabel;
        public Color color;
        public Sprite icon;

        public ItemListPopupEntry(string label, string sublabel, Color color, Sprite icon = null)
        {
            this.label = label;
            this.sublabel = sublabel;
            this.color = color;
            this.icon = icon;
        }
    }

    /// <summary>
    /// Shared modal list popup for storage stations. Rows are generated at runtime so the
    /// same UI can show chiller ingredients or prepared cooking templates.
    /// </summary>
    public class ItemListPopupUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private RectTransform contentRoot;
        [SerializeField] private Text titleText;
        [SerializeField] private Button closeButton;
        [SerializeField] private GameDayManager dayManager;

        [Header("Row Style")]
        [SerializeField] private Font font;
        [SerializeField] private Sprite rowSprite;
        [SerializeField, Min(40f)] private float rowHeight = 74f;
        [SerializeField, Min(0f)] private float rowSpacing = 6f;

        private readonly List<GameObject> _rows = new List<GameObject>();
        private Action<int> _onSelect;
        private GameDayManager _subscribedDayManager;

        public bool IsOpen { get; private set; }

        private void OnEnable()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
                closeButton.onClick.AddListener(Close);
            }

            SubscribeToDayManager();
        }

        private void OnDisable()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
            }

            UnsubscribeFromDayManager();
        }

        public void Configure(
            GameObject panel,
            RectTransform content,
            Text title,
            Button close,
            Font uiFont,
            Sprite whiteSprite,
            GameDayManager manager)
        {
            panelRoot = panel;
            contentRoot = content;
            titleText = title;
            closeButton = close;
            font = uiFont;
            rowSprite = whiteSprite;
            dayManager = manager;

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
                closeButton.onClick.AddListener(Close);
            }

            SubscribeToDayManager();
        }

        public void Show(
            string title,
            IReadOnlyList<ItemListPopupEntry> entries,
            Action<int> onSelect)
        {
            _onSelect = onSelect;

            if (titleText != null)
            {
                titleText.text = title;
            }

            RebuildRows(entries);

            if (panelRoot != null)
            {
                EnsurePopupSortingAboveFloatingLabels();
                panelRoot.transform.SetAsLastSibling();
                panelRoot.SetActive(true);
            }

            IsOpen = true;
        }

        private void EnsurePopupSortingAboveFloatingLabels()
        {
            if (panelRoot == null) return;
            Canvas panelCanvas = panelRoot.GetComponent<Canvas>();
            if (panelCanvas == null)
            {
                Canvas parentCanvas = panelRoot.GetComponentInParent<Canvas>();
                if (parentCanvas != null && parentCanvas.sortingOrder >= 220)
                {
                    return;
                }

                panelCanvas = panelRoot.AddComponent<Canvas>();
            }

            panelCanvas.overrideSorting = true;
            panelCanvas.sortingOrder = 220;
            if (panelRoot.GetComponent<GraphicRaycaster>() == null)
            {
                panelRoot.AddComponent<GraphicRaycaster>();
            }
        }

        public void Close()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }

            _onSelect = null;
            IsOpen = false;
            ClearRows();
        }

        private void RebuildRows(IReadOnlyList<ItemListPopupEntry> entries)
        {
            ClearRows();

            if (contentRoot == null)
            {
                return;
            }

            if (entries == null || entries.Count == 0)
            {
                CreateEmptyLabel();
                return;
            }

            for (int i = 0; i < entries.Count; i++)
            {
                CreateRow(entries[i], i);
            }
        }

        private void CreateRow(ItemListPopupEntry entry, int index)
        {
            GameObject row = new GameObject(
                $"ItemRow_{index}",
                typeof(RectTransform),
                typeof(Image),
                typeof(Button));

            row.transform.SetParent(contentRoot, false);

            RectTransform rect = row.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -index * (rowHeight + rowSpacing));
            rect.sizeDelta = new Vector2(-12f, rowHeight);

            Image background = row.GetComponent<Image>();
            Sprite resolvedRowSprite = ResolveRowSprite();
            background.sprite = resolvedRowSprite;
            if (resolvedRowSprite != null && resolvedRowSprite.border != Vector4.zero)
            {
                background.type = Image.Type.Sliced;
            }
            background.color = new Color(0.14f, 0.17f, 0.22f, 0.98f);

            Button button = row.GetComponent<Button>();
            button.targetGraphic = background;
            int capturedIndex = index;
            button.onClick.AddListener(() => Select(capturedIndex));

            GameObject swatchGo = new GameObject("ColorSwatch", typeof(RectTransform), typeof(Image));
            swatchGo.transform.SetParent(row.transform, false);
            RectTransform swatchRect = swatchGo.GetComponent<RectTransform>();
            swatchRect.anchorMin = new Vector2(0f, 0.5f);
            swatchRect.anchorMax = new Vector2(0f, 0.5f);
            swatchRect.pivot = new Vector2(0f, 0.5f);
            swatchRect.anchoredPosition = new Vector2(16f, 0f);
            swatchRect.sizeDelta = new Vector2(46f, 46f);
            Image swatch = swatchGo.GetComponent<Image>();
            swatch.sprite = entry.icon != null ? entry.icon : resolvedRowSprite;
            swatch.color = entry.icon != null ? Color.white : entry.color;
            swatch.preserveAspect = entry.icon != null;
            swatch.raycastTarget = false;

            Text label = CreateRowText(
                row.transform,
                "Label",
                new Vector2(78f, -40f),
                new Vector2(-100f, -10f),
                26,
                Color.white);
            label.text = entry.label;

            Text sublabel = CreateRowText(
                row.transform,
                "SubLabel",
                new Vector2(78f, -60f),
                new Vector2(-100f, -38f),
                18,
                new Color(0.72f, 0.80f, 0.88f));
            sublabel.text = entry.sublabel;

            GameObject chevron = new GameObject("Chevron", typeof(RectTransform), typeof(Text));
            chevron.transform.SetParent(row.transform, false);
            RectTransform chevronRect = chevron.GetComponent<RectTransform>();
            chevronRect.anchorMin = new Vector2(1f, 0.5f);
            chevronRect.anchorMax = new Vector2(1f, 0.5f);
            chevronRect.pivot = new Vector2(1f, 0.5f);
            chevronRect.anchoredPosition = new Vector2(-18f, 0f);
            chevronRect.sizeDelta = new Vector2(32f, 32f);
            Text chevronText = chevron.GetComponent<Text>();
            chevronText.font = ResolveFont();
            chevronText.text = ">";
            chevronText.fontSize = 28;
            chevronText.fontStyle = FontStyle.Bold;
            chevronText.alignment = TextAnchor.MiddleCenter;
            chevronText.color = new Color(0.95f, 0.78f, 0.30f);
            chevronText.raycastTarget = false;

            _rows.Add(row);
        }

        private void CreateEmptyLabel()
        {
            GameObject row = new GameObject("EmptyRow", typeof(RectTransform), typeof(Text));
            row.transform.SetParent(contentRoot, false);

            RectTransform rect = row.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(-12f, rowHeight);

            Text text = row.GetComponent<Text>();
            text.font = ResolveFont();
            text.text = "Tidak ada item.";
            text.fontSize = 22;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.72f, 0.78f, 0.84f);
            text.raycastTarget = false;

            _rows.Add(row);
        }

        private Text CreateRowText(
            Transform parent,
            string name,
            Vector2 offsetMin,
            Vector2 offsetMax,
            int fontSize,
            Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;

            Text text = go.GetComponent<Text>();
            text.font = ResolveFont();
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleLeft;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private Font ResolveFont()
        {
            return font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private Sprite ResolveRowSprite()
        {
#if UNITY_EDITOR
            if (rowSprite == null)
            {
                rowSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_BarFill.png");
            }
#endif
            return rowSprite;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (rowSprite == null)
            {
                rowSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CozyIcons/Cozy_BarFill.png");
            }
        }
#endif

        private void Select(int index)
        {
            Action<int> callback = _onSelect;
            Close();
            callback?.Invoke(index);
        }

        private void ClearRows()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                if (_rows[i] == null)
                {
                    continue;
                }

                if (Application.isPlaying)
                {
                    Destroy(_rows[i]);
                }
                else
                {
                    DestroyImmediate(_rows[i]);
                }
            }

            _rows.Clear();
        }

        private void SubscribeToDayManager()
        {
            if (_subscribedDayManager == dayManager)
            {
                return;
            }

            UnsubscribeFromDayManager();

            if (dayManager != null)
            {
                dayManager.OnStateChanged += HandleDayStateChanged;
                _subscribedDayManager = dayManager;
            }
        }

        private void UnsubscribeFromDayManager()
        {
            if (_subscribedDayManager == null)
            {
                return;
            }

            _subscribedDayManager.OnStateChanged -= HandleDayStateChanged;
            _subscribedDayManager = null;
        }

        private void HandleDayStateChanged()
        {
            if (dayManager != null && dayManager.State != GameDayState.Running)
            {
                Close();
            }
        }
    }
}
