using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Pantry (dry storage): mengambil bahan dari KitchenStockManager (container "pantry"),
	/// menyimpan bahan mentah yang dipegang, dan menyetor belanjaan cocok dari Tas Belanja.
	/// </summary>
	public class PantryStorageStation : MonoBehaviour, IInteractable
	{
		private const string ContainerId = "pantry";

		[Tooltip("Daftar jenis bahan yang BOLEH disimpan di Pantry (bukan stok awal).")]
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
			if (player == null)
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

			int matchingBag = CountMatchingBagItems();
			if (matchingBag > 0)
			{
				return $"PANTRY\nSETOR +{matchingBag} TAS";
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

			// Cabang 2: Tangan kosong -> buka popup setor / ambil bahan
			if (popup == null)
			{
				Debug.LogWarning("[PantryStorageStation] Popup UI reference is missing.");
				return;
			}

			AudioManager.Instance?.PlaySfx(AudioManager.Instance.storageOpen);
			OpenPopup(player);
		}

		private void OpenPopup(PlayerCarryInteractor player)
		{
			_entries.Clear();
			_listedIngredients.Clear();

			if (ingredients == null || ingredients.Length == 0)
			{
				Debug.LogWarning("[PantryStorageStation] Array 'ingredients' kosong! Isi daftar bahan Pantry di Inspector.");
				_entries.Add(new ItemListPopupEntry(
					"Daftar Bahan Pantry Belum Diisi",
					"Isi array Ingredients di Inspector (bukan stok awal)",
					new Color(0.85f, 0.35f, 0.25f)));
				popup.Show("PANTRY", _entries, _ => { });
				return;
			}

			GameSessionManager session = GameSessionManager.Instance;
			int bagMatchingCount = CountMatchingBagItems();
			int totalBagItems = session != null ? session.TotalShoppingBagItems : 0;

			bool hasBagDepositRow = bagMatchingCount > 0;
			bool hasBagMismatchRow = !hasBagDepositRow && totalBagItems > 0;
			int headerRows = (hasBagDepositRow || hasBagMismatchRow) ? 1 : 0;

			if (hasBagDepositRow)
			{
				_entries.Add(new ItemListPopupEntry(
					$"SETOR SEMUA DARI TAS ({bagMatchingCount} item)",
					"Masukkan semua bahan Pantry dari tas ke penyimpanan",
					new Color(0.22f, 0.78f, 0.42f)));
			}
			else if (hasBagMismatchRow)
			{
				_entries.Add(new ItemListPopupEntry(
					$"TAS BELANJA ({totalBagItems} item)",
					"Tidak ada bahan Pantry di tas — coba setor ke Chiller",
					new Color(0.88f, 0.66f, 0.22f)));
			}

			for (int i = 0; i < ingredients.Length; i++)
			{
				IngredientDefinition ingredient = ingredients[i];
				if (ingredient == null || ingredient.PreferredContainerId != ContainerId) continue;

				int qty = stockManager.GetStock(ContainerId, ingredient);
				int inBag = GetBagItemCount(ingredient.IngredientId);
				string unit = ingredient.IngredientId == "beras_raw" ? " kg" : "";

				string status = qty > 0 ? $"Stok: {qty}{unit}" : "Habis";
				if (inBag > 0)
				{
					status += qty > 0 ? $"  |  Di Tas: {inBag}" : $"  |  Di Tas: {inBag} (Tap untuk setor)";
				}

				_listedIngredients.Add(ingredient);
				_entries.Add(new ItemListPopupEntry(ingredient.DisplayName, status, ingredient.VisualColor, ingredient.Icon));
			}

			popup.Show(
				$"PANTRY ({stockManager.GetUsedSlots(ContainerId)}/{stockManager.GetCapacity(ContainerId)})",
				_entries,
				index =>
				{
					if (hasBagDepositRow && index == 0)
					{
						DepositMatchingFromShoppingBag();
						StartCoroutine(ReopenPopupNextFrame(player));
						return;
					}

					if (hasBagMismatchRow && index == 0)
					{
						return;
					}

					int ingIndex = index - headerRows;
					if (ingIndex < 0 || ingIndex >= _listedIngredients.Count) return;

					IngredientDefinition chosen = _listedIngredients[ingIndex];
					if (chosen != null &&
						stockManager.GetStock(ContainerId, chosen) <= 0 &&
						GetBagItemCount(chosen.IngredientId) > 0)
					{
						DepositSingleIngredientFromBag(chosen);
						StartCoroutine(ReopenPopupNextFrame(player));
						return;
					}

					TakeIngredient(player, ingIndex);
				});
		}

		private IEnumerator ReopenPopupNextFrame(PlayerCarryInteractor player)
		{
			yield return null;
			if (player != null && !player.HasItem && popup != null && stockManager != null)
			{
				OpenPopup(player);
			}
		}

		public void SetHighlighted(bool highlighted)
		{
			if (highlightVisual != null)
			{
				highlightVisual.SetHighlighted(highlighted);
			}
		}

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
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.storageOpen);
			}
		}

		private bool IsSupportedIngredient(IngredientDefinition ingredient)
		{
			if (ingredient == null || ingredients == null)
			{
				return false;
			}
			if (ingredient.PreferredContainerId != ContainerId)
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
			if (player.TryGiveItem(takenItem))
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.storageOpen);
			}
		}

		private int GetBagItemCount(string ingredientId)
		{
			GameSessionManager session = GameSessionManager.Instance;
			if (session == null || string.IsNullOrEmpty(ingredientId)) return 0;

			var bag = session.CurrentData.shoppingBag;
			for (int i = 0; i < bag.Count; i++)
			{
				if (bag[i].ingredientId == ingredientId)
				{
					return Mathf.Max(0, bag[i].quantity);
				}
			}

			return 0;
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
			int totalStored = 0;
			for (int i = bag.Count - 1; i >= 0; i--)
			{
				IngredientDefinition ing = FindSupportedIngredientById(bag[i].ingredientId);
				if (ing == null) continue;
				totalStored += DepositSingleIngredientFromBag(ing);
			}

			if (totalStored == 0)
			{
				Debug.Log("[PantryStorageStation] Pantry penuh atau tidak ada item cocok untuk disetor.");
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
				WorldFloatingText.Spawn(transform.position + Vector3.up * 1.55f, "Stok Penuh!", new Color32(216, 90, 84, 255));
			}
		}

		private int DepositSingleIngredientFromBag(IngredientDefinition ing)
		{
			GameSessionManager session = GameSessionManager.Instance;
			if (session == null || stockManager == null || ing == null) return 0;

			int qty = GetBagItemCount(ing.IngredientId);
			int stored = 0;
			for (int k = 0; k < qty; k++)
			{
				if (stockManager.TryAdd(ContainerId, ing, 1))
				{
					IngredientStar bagStar = CookingQualitySystem.PopBagStar(ing.IngredientId);
					stockManager.RecordStar(ContainerId, ing.IngredientId, bagStar);
					stored++;
				}
				else
				{
					break;
				}
			}

			if (stored > 0)
			{
				session.TryTakeFromShoppingBag(ing.IngredientId, stored);
			}

			return stored;
		}

		private IngredientDefinition FindSupportedIngredientById(string id)
		{
			if (string.IsNullOrEmpty(id) || ingredients == null) return null;
			for (int i = 0; i < ingredients.Length; i++)
			{
				if (ingredients[i] != null &&
					ingredients[i].IngredientId == id &&
					ingredients[i].PreferredContainerId == ContainerId)
				{
					return ingredients[i];
				}
			}

			return null;
		}
	}
}