using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Chiller storage: mengambil bahan dari KitchenStockManager (container "chiller"),
	/// menyimpan bahan mentah yang dipegang, dan menyetor belanjaan cocok dari Tas Belanja.
	/// </summary>
	public class ChillerStorageStation : MonoBehaviour, IInteractable
	{
		private const string ContainerId = "chiller";

		[Tooltip("Daftar jenis bahan yang BOLEH disimpan di Chiller (bukan stok awal).")]
		[SerializeField] private IngredientDefinition[] ingredients;
		[SerializeField] private StationHighlightVisual highlightVisual;
		[SerializeField, HideInInspector] private ItemListPopupUI popup;
		[SerializeField] private StoragePopupUI storagePopup;
		[SerializeField] private KitchenStockManager stockManager;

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
				return "CHILLER\n(KOSONG)";
			}

			if (player != null && player.HasItem && CanStoreHeldItem(player))
			{
				return $"SIMPAN\n{player.HeldItem.Ingredient.DisplayName}";
			}

			int used = stockManager.GetUsedSlots(ContainerId);
			int cap = stockManager.GetCapacity(ContainerId);
			return $"CHILLER\n{used}/{cap}";
		}

		public void Interact(PlayerCarryInteractor player)
		{
			if (!CanInteract(player))
			{
				return;
			}

			if (stockManager == null)
			{
				Debug.LogWarning("[ChillerStorageStation] KitchenStockManager reference is missing.");
				return;
			}

			// Cabang 1: Player memegang bahan mentah yang cocok -> simpan kembali ke Chiller
			if (player.HasItem)
			{
				StoreHeldItem(player);
				return;
			}

			// Cabang 2: Tangan kosong -> buka Cozy StoragePopupUI
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.storageOpen);
			OpenPopup(player);
		}

		private void OpenPopup(PlayerCarryInteractor player)
		{
			StoragePopupUI ui = storagePopup != null ? storagePopup : StoragePopupUI.GetOrCreate();
			storagePopup = ui;
			ui.Open(
				ContainerId,
				"CHILLER",
				StoragePopupUI.ChillerAccent,
				ingredients,
				stockManager,
				player,
				() => 0,
				_ => 0,
				null,
				null,
				ing => TakeIngredient(player, ing));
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

		private void TakeIngredient(PlayerCarryInteractor player, IngredientDefinition ingredient)
		{
			if (player == null || player.HasItem || ingredient == null || stockManager == null) return;

			if (!stockManager.TryTake(ContainerId, ingredient, 1)) return;

			IngredientStar star = stockManager.PopStar(ContainerId, ingredient.IngredientId);
			var takenItem = new KitchenItemInstance(ingredient, ingredient.MaxFreshness);
			takenItem.Star = star;
			if (player.TryGiveItem(takenItem))
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.storageOpen);
			}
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