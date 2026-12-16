using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Small panel for spending store cash on stove upgrades, which unlock new menu items.
    /// </summary>
    public class EquipmentUpgradeUI : MonoBehaviour
    {
        private MenuProgressionManager _menu;
        private CustomerQueueManager _queue;
        private RiceCookerStation _riceCooker;
        private Text _levelText;
        private Text _menuText;
        private Button _upgradeButton;
        private Text _upgradeLabel;
        private Text _cookerLevelText;
        private Button _cookerUpgradeButton;
        private Text _cookerUpgradeLabel;

        public static EquipmentUpgradeUI Create(
            Transform canvas,
            MenuProgressionManager menu,
            CustomerQueueManager queue)
        {
            Image panel = RuntimeUiFactory.CreateImage(
                canvas,
                "EquipmentUpgradePanel",
                new Color(0.08f, 0.10f, 0.14f, 0.78f));

            RuntimeUiFactory.SetRect(
                panel.rectTransform,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-36f, -444f),
                new Vector2(470f, 206f));

            EquipmentUpgradeUI ui = panel.gameObject.AddComponent<EquipmentUpgradeUI>();
            ui.Build(menu, queue);
            return ui;
        }

        private void Build(MenuProgressionManager menu, CustomerQueueManager queue)
        {
            _menu = menu;
            _queue = queue;
            _riceCooker = FindAnyObjectByType<RiceCookerStation>();

            _levelText = RuntimeUiFactory.CreateText(
                transform,
                "LevelText",
                "KOMPOR LEVEL 1",
                22,
                new Color(1f, 0.84f, 0.34f),
                TextAnchor.MiddleLeft);

            RuntimeUiFactory.SetRect(
                _levelText.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(16f, -10f),
                new Vector2(230f, 28f));

            _menuText = RuntimeUiFactory.CreateText(
                transform,
                "MenuText",
                "Menu: -",
                17,
                new Color(0.86f, 0.92f, 0.98f),
                TextAnchor.UpperLeft);

            RuntimeUiFactory.SetRect(
                _menuText.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(16f, -42f),
                new Vector2(238f, 74f));

            _menuText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _menuText.verticalOverflow = VerticalWrapMode.Truncate;

            _upgradeButton = RuntimeUiFactory.CreateButton(
                transform,
                "UpgradeButton",
                "UPGRADE",
                new Color(0.92f, 0.58f, 0.18f, 0.95f),
                out _upgradeLabel);

            RuntimeUiFactory.SetRect(
                _upgradeButton.GetComponent<RectTransform>(),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-14f, -18f),
                new Vector2(196f, 92f));

            _upgradeLabel.fontSize = 20;
            _upgradeButton.onClick.AddListener(HandleUpgradeClicked);

            _cookerLevelText = RuntimeUiFactory.CreateText(
                transform,
                "CookerLevelText",
                "RICE COOKER LV 1",
                19,
                new Color(0.62f, 0.92f, 1f),
                TextAnchor.MiddleLeft);

            RuntimeUiFactory.SetRect(
                _cookerLevelText.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(16f, 18f),
                new Vector2(238f, 52f));

            _cookerUpgradeButton = RuntimeUiFactory.CreateButton(
                transform,
                "CookerUpgradeButton",
                "UPGRADE",
                new Color(0.22f, 0.68f, 0.85f, 0.95f),
                out _cookerUpgradeLabel);

            RuntimeUiFactory.SetRect(
                _cookerUpgradeButton.GetComponent<RectTransform>(),
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-14f, 12f),
                new Vector2(196f, 64f));

            _cookerUpgradeLabel.fontSize = 18;
            _cookerUpgradeButton.onClick.AddListener(HandleCookerUpgradeClicked);

            if (_menu != null)
            {
                _menu.OnMenuChanged += Refresh;
            }

            if (_queue != null)
            {
                _queue.OnStatsChanged += Refresh;
            }

            if (_riceCooker != null)
            {
                _riceCooker.OnCookerChanged += Refresh;
            }

            Refresh();
        }

        private void OnDestroy()
        {
            if (_menu != null)
            {
                _menu.OnMenuChanged -= Refresh;
            }

            if (_queue != null)
            {
                _queue.OnStatsChanged -= Refresh;
            }

            if (_riceCooker != null)
            {
                _riceCooker.OnCookerChanged -= Refresh;
            }
        }

        private void HandleUpgradeClicked()
        {
            if (_menu != null && _menu.TryUpgrade())
            {
                AudioManager.Instance?.PlaySfx(AudioManager.Instance.upgradeChime);
                if (_upgradeButton != null) WorldFloatingText.PunchScale(_upgradeButton.transform, 0.14f, 0.14f);
            }
            else
            {
                AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
            }
            Refresh();
        }

        private void HandleCookerUpgradeClicked()
        {
            if (_riceCooker != null && _riceCooker.TryUpgrade(_queue))
            {
                AudioManager.Instance?.PlaySfx(AudioManager.Instance.upgradeChime);
                if (_cookerUpgradeButton != null) WorldFloatingText.PunchScale(_cookerUpgradeButton.transform, 0.14f, 0.14f);
            }
            else
            {
                AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
            }
            Refresh();
        }

        private void Refresh()
        {
            if (_menu == null || _levelText == null)
            {
                return;
            }

            _levelText.text = $"KOMPOR LEVEL {_menu.StoveLevel}";
            _menuText.text = $"Menu: {_menu.UnlockedMenuSummary}\n{_menu.NextUnlockSummary}";

            if (_upgradeButton != null && _upgradeLabel != null)
            {
                if (_menu.IsMaxLevel)
                {
                    _upgradeButton.interactable = false;
                    _upgradeLabel.text = "MAX\nLEVEL";
                }
                else
                {
                    int cost = _menu.NextUpgradeCost;
                    bool affordable = _queue == null || _queue.Money >= cost;
                    _upgradeButton.interactable = affordable;
                    _upgradeLabel.text = $"UPGRADE\nRp {cost:N0}";
                }
            }

            RefreshCookerSection();
        }

        private void RefreshCookerSection()
        {
            if (_cookerLevelText == null || _cookerUpgradeButton == null || _cookerUpgradeLabel == null)
            {
                return;
            }

            if (_riceCooker == null)
            {
                _riceCooker = FindAnyObjectByType<RiceCookerStation>();
            }

            if (_riceCooker == null)
            {
                _cookerLevelText.text = "RICE COOKER: -";
                _cookerUpgradeButton.interactable = false;
                _cookerUpgradeLabel.text = "N/A";
                return;
            }

            _cookerLevelText.text = $"RICE COOKER LV {_riceCooker.CookerLevel}\nKap: {_riceCooker.MaxCapacityKg} kg ({_riceCooker.MaxCapacityKg * _riceCooker.PortionsPerKg} nasi)";
            if (_riceCooker.IsMaxLevel)
            {
                _cookerUpgradeButton.interactable = false;
                _cookerUpgradeLabel.text = $"MAX\n({_riceCooker.MaxCapacityKg} kg)";
                return;
            }

            int cost = _riceCooker.NextUpgradeCost;
            bool affordable = _queue == null || _queue.Money >= cost;
            _cookerUpgradeButton.interactable = affordable;
            _cookerUpgradeLabel.text = $"UPGRADE\nRp {cost:N0}";
        }
    }
}
