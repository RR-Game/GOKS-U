using UnityEngine;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Pintu / portal antar scene (Kios <-> Kota <-> Warung / Sayur 24 Jam / Minimarket / Kopdes).
	/// </summary>
	public class SceneTransitionStation : MonoBehaviour, IInteractable
	{
		[Header("Tujuan Scene")]
		[Tooltip("Nama persis scene tujuan yang sudah didaftarkan di Build Settings.")]
		[SerializeField] private string targetSceneName = "TownStreetScene";

		[Tooltip("ID titik spawn di scene tujuan. Di scene tujuan buat Empty bernama 'Spawn_<ID>'.")]
		[SerializeField] private string targetSpawnPointId = "FromKios";

		[Tooltip("Teks pada tombol aksi saat player mendekat.")]
		[SerializeField] private string actionLabel = "KELUAR\nKE KOTA";

		[Header("Aturan")]
		[Tooltip("Aktifkan untuk pintu keluar Kios agar player tidak keluar saat toko masih buka.")]
		[SerializeField] private bool blockWhenStoreIsOpen = true;

		[Header("Info Tempat & Jam Operasional")]
		[SerializeField] private string placeDisplayName = string.Empty;
		[SerializeField] private ShopCatalogDefinition shopCatalog;
		[SerializeField] private bool useCustomHours;
		[SerializeField, Range(0, 23)] private int openHour = 6;
		[SerializeField, Range(1, 24)] private int closeHour = 21;
		[SerializeField] private bool is24Hours = true;
		[SerializeField] private bool showInteractPopup = true;

		[Header("Visual")]
		[SerializeField] private StationHighlightVisual highlightVisual;

		private GameDayManager _dayManager;

		private void Awake()
		{
			_dayManager = FindAnyObjectByType<GameDayManager>();
		}

		public bool CanInteract(PlayerCarryInteractor player)
		{
			if (player == null || string.IsNullOrWhiteSpace(targetSceneName))
			{
				return false;
			}

			// Player tidak boleh membawa piring/bahan mentah di tangan saat keluar scene
			if (player.HasItem)
			{
				return false;
			}

			if (IsBlockedByOpenStore())
			{
				return false;
			}

			return true;
		}

		public string GetActionLabel(PlayerCarryInteractor player)
		{
			if (IsBlockedByOpenStore())
			{
				return "TUTUP KIOS\nDULU";
			}

			if (!IsCurrentlyOpen())
			{
				return $"{ResolvePlaceName()}\n(TUTUP)";
			}

			return string.IsNullOrWhiteSpace(actionLabel) ? "PINDAH\nLOKASI" : actionLabel;
		}

		public void Interact(PlayerCarryInteractor player)
		{
			if (!CanInteract(player))
			{
				return;
			}

			if (!IsCurrentlyOpen())
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
				PlaceInteractPopupUI.GetOrCreate()?.ShowClosed(ResolvePlaceName(), BuildShopClosedMessage());
				return;
			}

			if (GameSessionManager.Instance == null)
			{
				Debug.LogWarning("[SceneTransitionStation] GameSessionManager belum ada di scene!");
				return;
			}

			if (showInteractPopup)
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick);
				bool is24H = shopCatalog != null ? shopCatalog.Is24Hours : false;
				PlaceInteractPopupUI.GetOrCreate()?.ShowEnterConfirm(
					ResolvePlaceName(),
					BuildShopOpenHoursText(),
					is24H,
					ExecuteTransition);
				return;
			}

			ExecuteTransition();
		}

		private void ExecuteTransition()
		{
			if (GameSessionManager.Instance == null)
			{
				Debug.LogWarning("[SceneTransitionStation] GameSessionManager belum ada di scene!");
				return;
			}

			if (GameSessionManager.Instance.IsTransitioning)
			{
				return;
			}

			AudioManager.Instance?.PlaySfx(AudioManager.Instance.doorTransition);
			GameSessionManager.Instance.TransitionToScene(targetSceneName, targetSpawnPointId);
		}

		private string ResolvePlaceName()
		{
			if (shopCatalog != null && !string.IsNullOrWhiteSpace(shopCatalog.ShopName))
			{
				return shopCatalog.ShopName;
			}

			if (!string.IsNullOrWhiteSpace(placeDisplayName))
			{
				return placeDisplayName;
			}

			if (!string.IsNullOrWhiteSpace(actionLabel))
			{
				string clean = actionLabel.Replace('\r', ' ').Replace('\n', ' ').Trim();
				while (clean.Contains("  ")) clean = clean.Replace("  ", " ");
				return clean;
			}

			return targetSceneName;
		}

		private int ResolveCurrentMinutesOfDay()
		{
			if (_dayManager == null)
			{
				_dayManager = FindAnyObjectByType<GameDayManager>();
			}

			if (_dayManager != null)
			{
				return Mathf.Clamp(_dayManager.CurrentClockMinutes, 0, 1439);
			}

			if (GameSessionManager.Instance != null)
			{
				int totalMin = Mathf.FloorToInt(GameSessionManager.Instance.CurrentData.currentTimeMinutes);
				return Mathf.Clamp(totalMin, 0, 1439);
			}

			return 8 * 60;
		}

		private int ResolveCurrentHour()
		{
			return Mathf.Clamp(ResolveCurrentMinutesOfDay() / 60, 0, 23);
		}

		private void ResolveSchedule(out bool schedule24H, out int scheduleOpen, out int scheduleClose)
		{
			if (shopCatalog != null)
			{
				schedule24H = shopCatalog.Is24Hours;
				scheduleOpen = shopCatalog.OpenHour;
				scheduleClose = shopCatalog.CloseHour;
				return;
			}

			if (useCustomHours)
			{
				schedule24H = is24Hours;
				scheduleOpen = openHour;
				scheduleClose = closeHour;
				return;
			}

			schedule24H = true;
			scheduleOpen = 0;
			scheduleClose = 24;
		}

		private bool IsCurrentlyOpen()
		{
			int hour = ResolveCurrentHour();
			if (shopCatalog != null)
			{
				return shopCatalog.IsOpenAtHour(hour);
			}

			ResolveSchedule(out bool schedule24H, out int openH, out int closeH);
			if (schedule24H)
			{
				return true;
			}

			if (openH < closeH)
			{
				return hour >= openH && hour < closeH;
			}

			return hour >= openH || hour < closeH;
		}

		private string BuildShopOpenHoursText()
		{
			if (shopCatalog == null)
			{
				return string.Empty;
			}

			if (shopCatalog.Is24Hours)
			{
				return "Buka 24 Jam";
			}

			return $"Buka jam {shopCatalog.OpenHour:00}:00 • Tutup jam {shopCatalog.CloseHour:00}:00";
		}

		private string BuildShopClosedMessage()
		{
			if (shopCatalog == null)
			{
				return string.Empty;
			}

			int currentMin = ResolveCurrentMinutesOfDay();
			int openTotalMin = shopCatalog.OpenHour * 60;
			int diffMin = openTotalMin - currentMin;
			if (diffMin <= 0)
			{
				diffMin += 1440;
			}

			int remHours = diffMin / 60;
			int remMins = diffMin % 60;
			string countdown = remHours > 0
				? (remMins > 0 ? $"{remHours} jam {remMins} menit lagi" : $"{remHours} jam lagi")
				: $"{remMins} menit lagi";

			return $"{shopCatalog.ShopName} sedang tutup.\n" +
				$"Buka jam {shopCatalog.OpenHour:00}:00 – Tutup jam {shopCatalog.CloseHour:00}:00\n" +
				$"Buka kembali {countdown}";
		}

		public string PlaceDisplayName => ResolvePlaceName();
		public bool IsCurrentlyOpenPublic => IsCurrentlyOpen();

		public void SetHighlighted(bool highlighted)
		{
			if (highlightVisual != null)
			{
				highlightVisual.SetHighlighted(highlighted);
			}
			InteractableEntranceBeacon beacon = GetComponent<InteractableEntranceBeacon>();
			if (beacon != null)
			{
				beacon.SetHighlighted(highlighted);
			}
		}

		private bool IsBlockedByOpenStore()
		{
			if (!blockWhenStoreIsOpen)
			{
				return false;
			}

			if (_dayManager == null)
			{
				_dayManager = FindAnyObjectByType<GameDayManager>();
			}

			return _dayManager != null && _dayManager.IsStoreOpen;
		}
	}
}