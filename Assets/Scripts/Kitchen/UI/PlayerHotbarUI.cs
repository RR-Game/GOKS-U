using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Bottom-center hotbar showing the item held by the player, its condition,
    /// and a Makan button for cooked dishes.
    /// </summary>
    public class PlayerHotbarUI : MonoBehaviour
    {
        [Header("Manual Canvas Wiring")]
        [SerializeField] private Image slotIcon;
        [SerializeField] private Text itemName;
        [SerializeField] private Text itemSubText;
        [SerializeField] private Button eatButton;

        private PlayerCarryInteractor _interactor;
        private PlayerVitals _vitals;
        private Image _slotIcon;
        private Text _itemName;
        private Text _itemSubText;
        private Button _eatButton;
        private float _refreshTimer;

        private void Start()
        {
            AutoResolveVisualReferences();

            if (_eatButton != null)
            {
                _eatButton.onClick.RemoveListener(HandleEatClicked);
                _eatButton.onClick.AddListener(HandleEatClicked);
            }

            PlayerCarryInteractor foundInteractor = _interactor != null ? _interactor : FindAnyObjectByType<PlayerCarryInteractor>();
            PlayerVitals foundVitals = _vitals != null ? _vitals : FindAnyObjectByType<PlayerVitals>();
            if (foundInteractor != null || foundVitals != null)
            {
                RebindPlayer(foundInteractor, foundVitals);
            }
            else
            {
                Refresh();
            }
        }

        public void RebindPlayer(PlayerCarryInteractor interactor, PlayerVitals vitals)
        {
            if (_interactor != null)
            {
                _interactor.OnInteractionStateChanged -= Refresh;
            }

            _interactor = interactor;
            _vitals = vitals != null ? vitals : (_interactor != null ? _interactor.GetComponent<PlayerVitals>() : null);

            if (_interactor != null)
            {
                _interactor.OnInteractionStateChanged += Refresh;
            }

            AutoResolveVisualReferences();
            Refresh();
        }

        private void AutoResolveVisualReferences()
        {
            if (_slotIcon == null)
            {
                _slotIcon = slotIcon != null
                    ? slotIcon
                    : transform.Find("SlotFrame/SlotIcon")?.GetComponent<Image>()
                        ?? transform.Find("Slot/ItemIcon")?.GetComponent<Image>();
            }
            if (_itemName == null)
            {
                _itemName = itemName != null
                    ? itemName
                    : transform.Find("ItemName")?.GetComponent<Text>();
            }
            if (_itemSubText == null)
            {
                _itemSubText = itemSubText != null
                    ? itemSubText
                    : transform.Find("ItemSubText")?.GetComponent<Text>();
            }
            if (_eatButton == null)
            {
                _eatButton = eatButton != null
                    ? eatButton
                    : transform.Find("EatButton")?.GetComponent<Button>();
            }

            if (_eatButton != null)
            {
                _eatButton.onClick.RemoveListener(HandleEatClicked);
                _eatButton.onClick.AddListener(HandleEatClicked);
            }
        }

        public static PlayerHotbarUI Create(
            Transform canvas,
            PlayerCarryInteractor interactor,
            PlayerVitals vitals)
        {
            RectTransform root = RuntimeUiFactory.CreateRect(canvas, "HotbarUI");
            RuntimeUiFactory.SetRect(
                root,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 12f),
                new Vector2(480f, 200f));

            PlayerHotbarUI ui = root.gameObject.AddComponent<PlayerHotbarUI>();
            ui.Build(interactor, vitals);
            return ui;
        }

        private void Build(PlayerCarryInteractor interactor, PlayerVitals vitals)
        {
            _interactor = interactor;
            _vitals = vitals;

            Image slot = RuntimeUiFactory.CreateImage(
                transform,
                "Slot",
                new Color(0.08f, 0.10f, 0.14f, 0.88f));

            RuntimeUiFactory.SetRect(
                slot.rectTransform,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                Vector2.zero,
                new Vector2(136f, 136f));

            _slotIcon = RuntimeUiFactory.CreateImage(
                slot.transform,
                "ItemIcon",
                new Color(0.16f, 0.18f, 0.22f, 0.95f));

            RuntimeUiFactory.Stretch(_slotIcon.rectTransform, 12f);

            _itemName = RuntimeUiFactory.CreateText(
                transform,
                "ItemName",
                "Tangan: Kosong",
                24,
                Color.white,
                TextAnchor.MiddleCenter);

            RuntimeUiFactory.SetRect(
                _itemName.rectTransform,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 142f),
                new Vector2(480f, 38f));

            _eatButton = RuntimeUiFactory.CreateButton(
                transform,
                "EatButton",
                "MAKAN",
                new Color(0.20f, 0.62f, 0.34f, 0.95f),
                out _);

            RuntimeUiFactory.SetRect(
                _eatButton.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(152f, 16f),
                new Vector2(122f, 68f));

            _eatButton.onClick.AddListener(HandleEatClicked);

            if (_interactor != null)
            {
                _interactor.OnInteractionStateChanged += Refresh;
            }

            Refresh();
        }

        private void Update()
        {
            if (_interactor == null || _vitals == null)
            {
                PlayerCarryInteractor foundInteractor = _interactor != null ? _interactor : FindAnyObjectByType<PlayerCarryInteractor>();
                PlayerVitals foundVitals = _vitals != null ? _vitals : FindAnyObjectByType<PlayerVitals>();
                if (foundInteractor != _interactor || foundVitals != _vitals)
                {
                    RebindPlayer(foundInteractor, foundVitals);
                }
            }

            _refreshTimer -= Time.deltaTime;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = 0.15f;
                Refresh();
            }
        }

        private void OnDestroy()
        {
            if (_interactor != null)
            {
                _interactor.OnInteractionStateChanged -= Refresh;
            }
        }

        private void HandleEatClicked()
        {
            _vitals?.TryEatHeldItem();
            Refresh();
        }

        private void Refresh()
        {
            AutoResolveVisualReferences();

            if (_interactor == null || _vitals == null)
            {
                PlayerCarryInteractor foundInteractor = _interactor != null ? _interactor : FindAnyObjectByType<PlayerCarryInteractor>();
                PlayerVitals foundVitals = _vitals != null ? _vitals : FindAnyObjectByType<PlayerVitals>();
                if (foundInteractor != _interactor)
                {
                    if (_interactor != null) _interactor.OnInteractionStateChanged -= Refresh;
                    _interactor = foundInteractor;
                    if (_interactor != null) _interactor.OnInteractionStateChanged += Refresh;
                }
                if (foundVitals != null) _vitals = foundVitals;
            }

            if (_interactor == null || _slotIcon == null || _itemName == null)
            {
                return;
            }

            KitchenItemInstance held = _interactor.HeldItem;

            if (held == null)
            {
                _slotIcon.sprite = RuntimeUiFactory.WhiteSprite;
                _slotIcon.color = new Color(0.92f, 0.85f, 0.72f, 0.9f);
                _itemName.text = "Tangan Kosong";
                if (_itemSubText != null) _itemSubText.text = "Ambil bahan di dapur";

                if (_eatButton != null)
                {
                    _eatButton.gameObject.SetActive(false);
                }

                return;
            }

            Sprite heldIcon = held.DisplayIcon;
            _slotIcon.sprite = heldIcon != null ? heldIcon : RuntimeUiFactory.WhiteSprite;
            _slotIcon.color = heldIcon != null ? Color.white : held.DisplayColor;
            _slotIcon.preserveAspect = heldIcon != null;

            int grade = Mathf.Clamp(Mathf.RoundToInt(held.EffectiveStar), 1, 3);
            string stars = new string('★', grade);
            string extra = held.State == KitchenItemState.Raw
                ? $"Grade {grade} {stars}"
                : held.State == KitchenItemState.Cooked ? $"Matang · Grade {grade} {stars}" : "Gosong";

            if (_itemSubText != null)
            {
                _itemName.text = held.DisplayName;
                _itemSubText.text = extra;
                _itemSubText.color = held.State == KitchenItemState.Burned
                    ? new Color32(201, 74, 56, 255)
                    : grade >= 2
                        ? new Color32(194, 122, 18, 255)
                        : new Color32(117, 79, 52, 255);
            }
            else
            {
                _itemName.text = $"Tangan: {held.DisplayName} ({extra})";
            }

            if (_eatButton != null)
            {
                _eatButton.gameObject.SetActive(held.State == KitchenItemState.Cooked);
            }
        }
    }
}
