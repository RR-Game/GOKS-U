using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Meja kasir / rak belanja di scene Warung, Sayur 24 Jam, Minimarket, dan Kopdes.
	/// Barang yang dibeli masuk ke Tas Belanja di GameSessionManager.
	/// </summary>
	public class ShopCounterStation : MonoBehaviour, IInteractable
	{
		[SerializeField] private ShopCatalogDefinition catalog;
		[SerializeField] private StationHighlightVisual highlightVisual;
		[SerializeField] private ItemListPopupUI popup;

		private readonly List<ItemListPopupEntry> _entries = new List<ItemListPopupEntry>();
		private readonly List<ShopItemEntry> _listedItems = new List<ShopItemEntry>();

		public bool CanInteract(PlayerCarryInteractor player)
		{
			return player != null && !player.HasItem && catalog != null;
		}

		public string GetActionLabel(PlayerCarryInteractor player)
		{
			if (catalog == null)
			{
				return "BELANJA";
			}

			if (!IsShopCurrentlyOpen())
			{
				return $"{catalog.ShopName.ToUpper()}\nTUTUP ({catalog.OpenHour:00}:00-{catalog.CloseHour:00}:00)";
			}

			return $"BELANJA\n{catalog.ShopName.ToUpper()}";
		}

		public void Interact(PlayerCarryInteractor player)
		{
			if (!CanInteract(player))
			{
				return;
			}

			if (!IsShopCurrentlyOpen())
			{
				Debug.Log($"[ShopCounterStation] {catalog.ShopName} tutup sekarang.");
				return;
			}

			if (popup == null)
			{
				popup = FindAnyObjectByType<ItemListPopupUI>();
				if (popup == null)
				{
					Debug.LogWarning("[ShopCounterStation] ItemListPopupUI belum ditemukan di scene.");
					return;
				}
			}

			if (GameSessionManager.Instance == null)
			{
				Debug.LogWarning("[ShopCounterStation] GameSessionManager belum ada.");
				return;
			}

			if (catalog.IsKopdes && catalog.RequireKopdesCard && !GameSessionManager.Instance.CurrentData.hasKopdesCard)
			{
				_entries.Clear();
				_entries.Add(new ItemListPopupEntry(
					"Butuh Kartu Anggota Kopdes",
					"Daftar anggota dulu untuk akses harga subsidi",
					new Color(0.85f, 0.25f, 0.25f)));
				popup.Show(catalog.ShopName, _entries, _ => { });
				return;
			}

			OpenShopPopup();
		}

		public void SetHighlighted(bool highlighted)
		{
			if (highlightVisual != null)
			{
				highlightVisual.SetHighlighted(highlighted);
			}
		}

		private void OpenShopPopup()
		{
			GameSessionManager session = GameSessionManager.Instance;
			if (session == null || popup == null || catalog == null)
			{
				return;
			}

			_entries.Clear();
			_listedItems.Clear();

			ShopItemEntry[] items = catalog.Items;
			if (items != null)
			{
				for (int i = 0; i < items.Length; i++)
				{
					ShopItemEntry item = items[i];
					if (item == null || item.ingredient == null)
					{
						continue;
					}

					string id = item.ingredient.IngredientId;
					string starLabel = item.quality == IngredientStar.Premium ? "★★★ Premium"
						: item.quality == IngredientStar.Segar ? "★★ Segar"
						: "★ Biasa";
					string sub = $"Rp{item.price:N0}  |  {starLabel}";

					if (item.dailyQuota > 0)
					{
						int used = session.GetKopdesUsedToday(id);
						int rem = Mathf.Max(0, item.dailyQuota - used);
						sub += rem > 0 ? $"  |  Kuota: {rem}/{item.dailyQuota}" : "  |  Kuota Habis";
					}

					if (session.TotalShoppingBagItems >= session.ShoppingBagCapacity)
					{
						sub += "  |  Tas Penuh";
					}
					else if (session.Money < item.price)
					{
						sub += "  |  Uang Kurang";
					}

					_listedItems.Add(item);
					_entries.Add(new ItemListPopupEntry(item.ingredient.DisplayName, sub, item.ingredient.VisualColor, item.ingredient.Icon));
				}
			}

			string title = $"{catalog.ShopName} | Rp{session.Money:N0} | Tas {session.TotalShoppingBagItems}/{session.ShoppingBagCapacity}";
			popup.Show(title, _entries, HandlePurchaseSelected);
		}

		private void HandlePurchaseSelected(int index)
		{
			GameSessionManager session = GameSessionManager.Instance;
			if (session == null || index < 0 || index >= _listedItems.Count)
			{
				return;
			}

			ShopItemEntry item = _listedItems[index];
			if (item == null || item.ingredient == null)
			{
				return;
			}

			string id = item.ingredient.IngredientId;

			if (item.dailyQuota > 0 && session.GetKopdesUsedToday(id) >= item.dailyQuota)
			{
				Debug.Log($"[ShopCounterStation] Kuota harian {item.ingredient.DisplayName} sudah habis.");
				StartCoroutine(ReopenPopupNextFrame());
				return;
			}

			if (session.TotalShoppingBagItems >= session.ShoppingBagCapacity)
			{
				Debug.Log("[ShopCounterStation] Tas belanja penuh!");
				StartCoroutine(ReopenPopupNextFrame());
				return;
			}

			if (!session.TrySpendMoney(item.price))
			{
				Debug.Log("[ShopCounterStation] Uang tidak cukup.");
				StartCoroutine(ReopenPopupNextFrame());
				return;
			}

			session.TryAddToShoppingBag(id, 1);
			CookingQualitySystem.RecordBagStar(id, item.quality);
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.cashRegister);

			if (item.dailyQuota > 0)
			{
				session.RecordKopdesPurchase(id, 1);
			}

			StartCoroutine(ReopenPopupNextFrame());
		}

		private IEnumerator ReopenPopupNextFrame()
		{
			yield return null;
			OpenShopPopup();
		}

		private bool IsShopCurrentlyOpen()
		{
			if (catalog == null || catalog.Is24Hours)
			{
				return true;
			}

			int hour = 8;
			GameDayManager dayManager = FindAnyObjectByType<GameDayManager>();
			if (dayManager != null)
			{
				hour = dayManager.CurrentClockMinutes / 60;
			}
			else if (GameSessionManager.Instance != null)
			{
				hour = Mathf.FloorToInt(GameSessionManager.Instance.CurrentData.currentTimeMinutes) / 60;
			}

			return catalog.IsOpenAtHour(hour);
		}
	}
}