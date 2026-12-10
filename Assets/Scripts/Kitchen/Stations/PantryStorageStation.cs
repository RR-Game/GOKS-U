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
			int bagMatchingCount = CountMatchingBagItems();
			bool hasBagDepositRow = bagMatchingCount > 0;
			if (hasBagDepositRow)
			{
				_entries.Add(new ItemListPopupEntry(
					$"SETOR DARI TAS BELANJA ({bagMatchingCount} item)",
					"Masukkan semua bahan cocok ke penyimpanan",
					new Color(0.22f, 0.78f, 0.42f)));
			}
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
				index =>
				{
					if (hasBagDepositRow)
					{
						if (index == 0)
						{
							DepositMatchingFromShoppingBag();
							return;
						}
						index -= 1;
					}

					TakeIngredient(player, index);
				});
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
			IngredientStar heldStar = player.HeldItem.Star;
			if (stockManager.TryAdd(ContainerId, ingredient, 1))
			{
			    stockManager.RecordStar(ContainerId, ingredient.IngredientId, heldStar);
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
			IngredientStar star = stockManager.PopStar(ContainerId, ingredient.IngredientId);
			var takenItem = new KitchenItemInstance(ingredient, ingredient.MaxFreshness);
			takenItem.Star = star;
			player.TryGiveItem(takenItem);
		}
		private int CountMatchingBagItems()
		{
			GameSessionManager session = GameSessionManager.Instance;
			if (session == null || ingredients == null) return 0;

			int total = 0;
			var bag = session.CurrentData.shoppingBag;
			for (int i = 0; i < bag.Count; i++)
			{
				IngredientDefinition ing = FindSupportedIngredientById(bag[i].ingredientId);
				if (ing != null && bag[i].quantity > 0)
				{
					total += bag[i].quantity;
				}
			}

			return total;
		}

		private void DepositMatchingFromShoppingBag()
		{
			GameSessionManager session = GameSessionManager.Instance;
			if (session == null || stockManager == null) return;

			var bag = session.CurrentData.shoppingBag;
			for (int i = bag.Count - 1; i >= 0; i--)
			{
				IngredientDefinition ing = FindSupportedIngredientById(bag[i].ingredientId);
				if (ing == null) continue;

				int qty = bag[i].quantity;
				int stored = 0;
				for (int k = 0; k < qty; k++)
				{
					if (stockManager.TryAdd(ContainerId, ing, 1))
					{
						IngredientStar bagStar = CookingQualitySystem.PopBagStar(ing.IngredientId);
						stockManager.RecordStar(ContainerId, ing.IngredientId, bagStar);
						stored++;
					}
				}

				if (stored > 0)
				{
					session.TryTakeFromShoppingBag(ing.IngredientId, stored);
				}
			}
		}

		private IngredientDefinition FindSupportedIngredientById(string id)
		{
			if (string.IsNullOrEmpty(id) || ingredients == null) return null;
			for (int i = 0; i < ingredients.Length; i++)
			{
				if (ingredients[i] != null && ingredients[i].IngredientId == id)
				{
					return ingredients[i];
				}
			}

			return null;
		}
	}
}