using System.Collections.Generic;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Chiller storage: takes ingredients from KitchenStockManager (container "chiller").
    /// Level 1 has limited slots; stock is consumed when taken.
    /// </summary>
    public class ChillerStorageStation : MonoBehaviour, IInteractable
    {
        [SerializeField] private IngredientDefinition[] ingredients;
        [SerializeField] private StationHighlightVisual highlightVisual;
        [SerializeField] private ItemListPopupUI popup;
        [SerializeField] private KitchenStockManager stockManager;

        private readonly List<ItemListPopupEntry> _entries = new List<ItemListPopupEntry>();
        private readonly List<IngredientDefinition> _listedIngredients = new List<IngredientDefinition>();

        public void Configure(IngredientDefinition[] availableIngredients, StationHighlightVisual highlight)
        {
            ingredients = availableIngredients;
            highlightVisual = highlight;
        }

        public void SetPopup(ItemListPopupUI listPopup)
        {
            popup = listPopup;
        }

        public void SetStockManager(KitchenStockManager manager)
        {
            stockManager = manager;
        }

        public bool CanInteract(PlayerCarryInteractor player)
        {
            return player != null && !player.HasItem && ingredients != null && ingredients.Length > 0;
        }

        public string GetActionLabel(PlayerCarryInteractor player)
        {
            if (stockManager == null) return "CHILLER\n(KOSONG)";
            int used = stockManager.GetUsedSlots("chiller");
            int cap = stockManager.GetCapacity("chiller");
            return $"CHILLER\n{used}/{cap}";
        }

        public void Interact(PlayerCarryInteractor player)
        {
            if (!CanInteract(player)) return;
            if (popup == null)
            {
                Debug.LogWarning("[ChillerStorageStation] Popup UI reference is missing.");
                return;
            }
            if (stockManager == null)
            {
                Debug.LogWarning("[ChillerStorageStation] KitchenStockManager reference is missing.");
                return;
            }

            _entries.Clear();
            _listedIngredients.Clear();
            for (int i = 0; i < ingredients.Length; i++)
            {
                IngredientDefinition ingredient = ingredients[i];
                if (ingredient == null) continue;
                int qty = stockManager.GetStock("chiller", ingredient);
                string status = qty > 0 ? $"Stok: {qty}  |  Dingin" : "Habis";
                _listedIngredients.Add(ingredient);
                _entries.Add(new ItemListPopupEntry(ingredient.DisplayName, status, ingredient.VisualColor));
            }

            popup.Show($"CHILLER ({stockManager.GetUsedSlots("chiller")}/{stockManager.GetCapacity("chiller")})", _entries, index => TakeIngredient(player, index));
        }

        public void SetHighlighted(bool highlighted)
        {
            if (highlightVisual != null) highlightVisual.SetHighlighted(highlighted);
        }

        private void TakeIngredient(PlayerCarryInteractor player, int index)
        {
            if (player == null || player.HasItem) return;
            if (index < 0 || index >= _listedIngredients.Count) return;
            IngredientDefinition ingredient = _listedIngredients[index];
            if (ingredient == null) return;
            if (stockManager == null) return;

            if (!stockManager.TryTake("chiller", ingredient, 1)) return;
            player.TryGiveItem(new KitchenItemInstance(ingredient, ingredient.MaxFreshness));
        }
    }
}
