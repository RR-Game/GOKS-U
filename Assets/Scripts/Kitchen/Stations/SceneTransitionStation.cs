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

			return string.IsNullOrWhiteSpace(actionLabel) ? "PINDAH\nLOKASI" : actionLabel;
		}

		public void Interact(PlayerCarryInteractor player)
		{
			if (!CanInteract(player))
			{
				return;
			}

			if (GameSessionManager.Instance == null)
			{
				Debug.LogWarning("[SceneTransitionStation] GameSessionManager belum ada di scene!");
				return;
			}

			AudioManager.Instance?.PlaySfx(AudioManager.Instance.doorTransition);
			GameSessionManager.Instance.TransitionToScene(targetSceneName, targetSpawnPointId);
		}

		public void SetHighlighted(bool highlighted)
		{
			if (highlightVisual != null)
			{
				highlightVisual.SetHighlighted(highlighted);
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