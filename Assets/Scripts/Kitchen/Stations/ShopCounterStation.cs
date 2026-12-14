using UnityEngine;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Meja kasir / rak belanja di scene Warung, Sayur 24 Jam, Minimarket, dan Kopdes.
	/// Membuka ShopCatalogCartUI bergaya Cozy 2 kolom dengan keranjang belanja dan checkout.
	/// </summary>
	public class ShopCounterStation : MonoBehaviour, IInteractable
	{
		[SerializeField] private ShopCatalogDefinition catalog;
		[SerializeField] private StationHighlightVisual highlightVisual;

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
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
				Debug.Log($"[ShopCounterStation] {catalog.ShopName} tutup sekarang.");
				return;
			}

			if (GameSessionManager.Instance == null)
			{
				Debug.LogWarning("[ShopCounterStation] GameSessionManager belum ada.");
				return;
			}

			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick);
			ShopCatalogCartUI.GetOrCreate().Open(catalog);
		}

		public void SetHighlighted(bool highlighted)
		{
			if (highlightVisual != null)
			{
				highlightVisual.SetHighlighted(highlighted);
			}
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