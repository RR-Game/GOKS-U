using System.Collections.Generic;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Pantry (dry storage) for long-lasting ingredients. Uses KitchenStockManager container "pantry".
    /// </summary>
    public class PantryStorageStation : MonoBehaviour, IInteractable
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
            if (stockManager == null) return "PANTRY\n(KOSONG)";
            int used = stockManager.GetUsedSlots("pantry");
            int cap = stockManager.GetCapacity("pantry");
            return $"PANTRY\n{used}/{cap}";
        }

        public void Interact(PlayerCarryInteractor player)
        {
            if (!CanInteract(player)) return;
            if (popup == null)
            {
                Debug.LogWarning("[PantryStorageStation] Popup UI reference is missing.");
                return;
            }
            if (stockManager == null)
            {
                Debug.LogWarning("[PantryStorageStation] KitchenStockManager reference is missing.");
                return;
            }

            _entries.Clear();
            _listedIngredients.Clear();
            for (int i = 0; i < ingredients.Length; i++)
            {
                IngredientDefinition ingredient = ingredients[i];
                if (ingredient == null) continue;
                int qty = stockManager.GetStock("pantry", ingredient);
                string unit = ingredient.IngredientId == "beras_raw" ? " kg" : "";
                string status = qty > 0 ? $"Stok: {qty}{unit}" : "Habis";
                _listedIngredients.Add(ingredient);
                _entries.Add(new ItemListPopupEntry(ingredient.DisplayName, status, ingredient.VisualColor));
            }

            popup.Show($"PANTRY ({stockManager.GetUsedSlots("pantry")}/{stockManager.GetCapacity("pantry")})", _entries, index => TakeIngredient(player, index));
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

            if (!stockManager.TryTake("pantry", ingredient, 1)) return;
            player.TryGiveItem(new KitchenItemInstance(ingredient, ingredient.MaxFreshness));
        }
    }
}
