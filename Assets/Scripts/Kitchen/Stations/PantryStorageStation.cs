using System.Collections.Generic;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Pantry (dry storage) for long-lasting ingredients. Uses KitchenStockManager container "pantry".
	/// Supports both taking ingredients (when hands are empty) and storing raw pantry ingredients back.
	/// </summary>
	public class PantryStorageStation : MonoBehaviour, IInteractable
	{
		private const string ContainerId = "pantry";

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
			if (player == null || ingredients == null || ingredients.Length == 0)
			{
				return false;
			}

			if (player.HasItem)
			{
				return CanStoreHeldItem(player);
			}

			return true;
		}

		public string GetActionLabel(PlayerCarryInteractor player)
		{
			if (stockManager == null)
			{
				return "PANTRY\n(KOSONG)";
			}

			if (player != null && player.HasItem && CanStoreHeldItem(player))
			{
				return $"SIMPAN\n{player.HeldItem.Ingredient.DisplayName}";
			}

			int used = stockManager.GetUsedSlots(ContainerId);
			int cap = stockManager.GetCapacity(ContainerId);
			return $"PANTRY\n{used}/{cap}";
		}

		public void Interact(PlayerCarryInteractor player)
		{
			if (!CanInteract(player))
			{
				return;
			}

			if (stockManager == null)
			{
				Debug.LogWarning("[PantryStorageStation] KitchenStockManager reference is missing.");
				return;
			}

			// Cabang 1: Player memegang bahan mentah yang cocok -> simpan kembali ke Pantry
			if (player.HasItem)
			{
				StoreHeldItem(player);
				return;
			}

			// Cabang 2: Tangan kosong -> buka popup ambil bahan
			if (popup == null)
			{
				Debug.LogWarning("[PantryStorageStation] Popup UI reference is missing.");
				return;
			}

			_entries.Clear();
			_listedIngredients.Clear();
			for (int i = 0; i < ingredients.Length; i++)
			{
				IngredientDefinition ingredient = ingredients[i];
				if (ingredient == null) continue;
				int qty = stockManager.GetStock(ContainerId, ingredient);
				string unit = ingredient.IngredientId == "beras_raw" ? " kg" : "";
				string status = qty > 0 ? $"Stok: {qty}{unit}" : "Habis";
				_listedIngredients.Add(ingredient);
				_entries.Add(new ItemListPopupEntry(ingredient.DisplayName, status, ingredient.VisualColor));
			}

			popup.Show(
				$"PANTRY ({stockManager.GetUsedSlots(ContainerId)}/{stockManager.GetCapacity(ContainerId)})",
				_entries,
				index => TakeIngredient(player, index));
		}

		public void SetHighlighted(bool highlighted)
		{
			if (highlightVisual != null)
			{
				highlightVisual.SetHighlighted(highlighted);
			}
		}

		/// <summary>
		/// Menyimpan sejumlah bahan mentah ke Pantry (bisa dipakai juga oleh sistem belanja/tas nanti).
		/// </summary>
		public bool TryStoreIngredient(IngredientDefinition ingredient, int amount = 1)
		{
			if (stockManager == null || ingredient == null || amount <= 0)
			{
				return false;
			}

			if (!IsSupportedIngredient(ingredient))
			{
				return false;
			}

			return stockManager.TryAdd(ContainerId, ingredient, amount);
		}

		private bool CanStoreHeldItem(PlayerCarryInteractor player)
		{
			if (player == null || !player.HasItem || stockManager == null)
			{
				return false;
			}

			KitchenItemInstance held = player.HeldItem;
			if (held == null || held.State != KitchenItemState.Raw || held.Recipe != null || held.Ingredient == null)
			{
				return false;
			}

			if (!IsSupportedIngredient(held.Ingredient))
			{
				return false;
			}

			return stockManager.CanStore(ContainerId, held.Ingredient, 1);
		}

		private void StoreHeldItem(PlayerCarryInteractor player)
		{
			if (!CanStoreHeldItem(player))
			{
				return;
			}

			IngredientDefinition ingredient = player.HeldItem.Ingredient;
			if (stockManager.TryAdd(ContainerId, ingredient, 1))
			{
				player.TakeHeldItem();
			}
		}

		private bool IsSupportedIngredient(IngredientDefinition ingredient)
		{
			if (ingredient == null || ingredients == null)
			{
				return false;
			}

			for (int i = 0; i < ingredients.Length; i++)
			{
				if (ingredients[i] == ingredient)
				{
					return true;
				}
			}

			return false;
		}

		private void TakeIngredient(PlayerCarryInteractor player, int index)
		{
			if (player == null || player.HasItem) return;
			if (index < 0 || index >= _listedIngredients.Count) return;
			IngredientDefinition ingredient = _listedIngredients[index];
			if (ingredient == null || stockManager == null) return;

			if (!stockManager.TryTake(ContainerId, ingredient, 1)) return;
			player.TryGiveItem(new KitchenItemInstance(ingredient, ingredient.MaxFreshness));
		}
	}
}