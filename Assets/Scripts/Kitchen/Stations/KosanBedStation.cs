using UnityEngine;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Interactive bed inside KosanPlayer: lets the player sleep until 06:00 next morning,
	/// restoring energy to 100%, auto-saving, and displaying the Cozy Daily Report modal.
	/// </summary>
	public class KosanBedStation : MonoBehaviour, IInteractable
	{
		[Header("Sleep Settings")]
		[SerializeField, Range(0, 23)] private int wakeHour = 6;
		[SerializeField] private string actionLabel = "TIDUR\n(06:00)";
		[SerializeField] private StationHighlightVisual highlightVisual;

		private bool _isSleeping;
		private DailyReportSnapshot _pendingReport;

		public bool CanInteract(PlayerCarryInteractor player)
		{
			if (player == null || _isSleeping)
			{
				return false;
			}

			if (player.HasItem)
			{
				return false;
			}

			if (GameSessionManager.Instance != null && GameSessionManager.Instance.IsTransitioning)
			{
				return false;
			}

			if (SceneTransitionOverlay.Instance != null && SceneTransitionOverlay.Instance.IsTransitioning)
			{
				return false;
			}

			if (DailyReportModalUI.Instance != null && DailyReportModalUI.Instance.IsOpen)
			{
				return false;
			}

			return true;
		}

		public string GetActionLabel(PlayerCarryInteractor player)
		{
			return string.IsNullOrWhiteSpace(actionLabel) ? $"TIDUR\n({wakeHour:00}:00)" : actionLabel;
		}

		public void Interact(PlayerCarryInteractor player)
		{
			if (!CanInteract(player))
			{
				return;
			}

			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick, 0.65f);
			PlaceInteractPopupUI.GetOrCreate()?.ShowConfirm(
				"Kasur Tidur",
				$"Tidur sampai besok pagi ({wakeHour:00}:00)?\nEnergi pulih 100%.",
				"ISTIRAHAT",
				"Tidur",
				"Batal",
				BeginSleepSequence);
		}

		public void SetHighlighted(bool highlighted)
		{
			if (highlightVisual != null)
			{
				highlightVisual.SetHighlighted(highlighted);
			}
		}

		private void BeginSleepSequence()
		{
			if (_isSleeping)
			{
				return;
			}

			_isSleeping = true;
			SetPlayerLocked(true);
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.storeOpenClose);

			SceneTransitionOverlay.GetOrCreate().PlayFadeSequence(
				"Selamat Malam... Zzz",
				duringBlack: () =>
				{
					if (GameSessionManager.Instance != null)
					{
						_pendingReport = GameSessionManager.Instance.SleepToNextMorning(wakeHour);
					}
					else
					{
						_pendingReport = new DailyReportSnapshot
						{
							DayNumber = 1,
							RatingStart = 0.5f,
							RatingEnd = 0.5f
						};
					}
				},
				afterFadeIn: () =>
				{
					DailyReportModalUI modal = DailyReportModalUI.GetOrCreate();
					modal.ShowReport(_pendingReport, wakeHour, FinishSleepSequence);
				},
				holdBlackSeconds: 0.35f);
		}

		private void FinishSleepSequence()
		{
			_isSleeping = false;
			SetPlayerLocked(false);
		}

		private static void SetPlayerLocked(bool locked)
		{
			IsometricCharacterController ctrl = PersistentPlayer.Instance != null
				? PersistentPlayer.Instance.GetComponent<IsometricCharacterController>()
				: FindAnyObjectByType<IsometricCharacterController>();
			if (ctrl != null)
			{
				ctrl.enabled = !locked;
			}
		}
	}
}
