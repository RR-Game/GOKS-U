using System.Collections.Generic;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Rak penyimpanan/pemanas makanan yang bisa menyimpan masakan matang (siap jual)
	/// maupun template racikan siap masak sebelum toko buka.
	/// </summary>
	public class PrepRackStation : MonoBehaviour, IInteractable
	{
		[SerializeField, Min(1)] private int capacity = 6;
		[SerializeField, Range(0f, 1f)] private float storageDecayMultiplier = 0.35f;
		[SerializeField] private StationHighlightVisual highlightVisual;
		[SerializeField] private CarryItemVisual contentsVisual;
		[Tooltip("Opsional: 6 slot CarryItemVisual untuk menampilkan semua piring sekaligus di rak FoodWarmer.")]
		[SerializeField] private CarryItemVisual[] slotVisuals;
		[SerializeField] private ItemListPopupUI popup;

		private readonly List<KitchenItemInstance> _stored = new List<KitchenItemInstance>();
		private readonly List<ItemListPopupEntry> _entries = new List<ItemListPopupEntry>();

		public int Count => _stored.Count;
		public int Capacity => capacity;

		private void Update()
		{
			for (int i = 0; i < _stored.Count; i++)
			{
				_stored[i]?.DecayFreshness(Time.deltaTime, storageDecayMultiplier);
			}
		}

		public void Configure(int maxCapacity, StationHighlightVisual highlight, CarryItemVisual itemVisual)
		{
			capacity = Mathf.Max(1, maxCapacity);
			highlightVisual = highlight;
			contentsVisual = itemVisual;
			RefreshVisual();
		}

		public void SetPopup(ItemListPopupUI listPopup)
		{
			popup = listPopup;
		}

		public bool CanInteract(PlayerCarryInteractor player)
		{
			if (player == null)
			{
				return false;
			}

			if (player.HasItem)
			{
				return IsStorableDish(player.HeldItem) && _stored.Count < capacity;
			}

			return _stored.Count > 0;
		}

		public string GetActionLabel(PlayerCarryInteractor player)
		{
			if (player != null && player.HasItem && IsStorableDish(player.HeldItem))
			{
				string kind = player.HeldItem.State == KitchenItemState.Cooked ? "MASAKAN" : "TEMPLATE";
				return $"SIMPAN\n{kind} ({_stored.Count}/{capacity})";
			}

			if (_stored.Count > 0)
			{
				return $"AMBIL\nRAK ({_stored.Count}/{capacity})";
			}

			return "RAK\nKOSONG";
		}

		public void Interact(PlayerCarryInteractor player)
		{
			if (!CanInteract(player))
			{
				return;
			}

			if (player.HasItem)
			{
				KitchenItemInstance item = player.TakeHeldItem();
				if (item == null)
				{
					return;
				}

				_stored.Add(item);
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.itemPlace);
				WorldFloatingText.PunchScale(transform, 0.14f, 0.14f);
				RefreshVisual();
				return;
			}

			if (popup == null)
			{
				Debug.LogWarning("[PrepRackStation] Popup UI reference is missing.");
				return;
			}

			BuildEntries();
			popup.Show($"RAK MAKANAN ({_stored.Count}/{capacity})", _entries, index => TakeStoredItem(player, index));
		}

		public void SetHighlighted(bool highlighted)
		{
			if (highlightVisual != null)
			{
				highlightVisual.SetHighlighted(highlighted);
			}
		}

		private void BuildEntries()
		{
			_entries.Clear();
			for (int i = 0; i < _stored.Count; i++)
			{
				KitchenItemInstance item = _stored[i];
				if (item == null)
				{
					continue;
				}

				string statusLabel = item.State == KitchenItemState.Cooked
					? $"Matang (Siap Saji)  |  Grade {Mathf.RoundToInt(item.Freshness)}%"
					: $"Siap masak  |  Grade {Mathf.RoundToInt(item.Freshness)}%";

				_entries.Add(new ItemListPopupEntry(
					item.DisplayName,
					statusLabel,
					item.DisplayColor,
					item.DisplayIcon));
			}
		}

		private void TakeStoredItem(PlayerCarryInteractor player, int index)
		{
			if (player == null || player.HasItem)
			{
				return;
			}

			if (index < 0 || index >= _stored.Count)
			{
				return;
			}

			KitchenItemInstance item = _stored[index];
			_stored.RemoveAt(index);

			if (!player.TryGiveItem(item))
			{
				_stored.Insert(index, item);
			}
			else
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.itemPickup);
				WorldFloatingText.PunchScale(transform, 0.14f, 0.14f);
			}

			RefreshVisual();
		}

		/// <summary>
		/// Mengizinkan masakan matang (Cooked) maupun template siap masak (Raw),
		/// selama punya Recipe dan bukan Burned (gosong).
		/// </summary>
		private static bool IsStorableDish(KitchenItemInstance item)
		{
			return item != null
				&& item.Recipe != null
				&& (item.State == KitchenItemState.Raw || item.State == KitchenItemState.Cooked);
		}

		private void RefreshVisual()
		{
			// Jika menggunakan 6 slot visual terpisah di FoodWarmer_Rack_Empty, tampilkan semua item sesuai slotnya
			if (slotVisuals != null && slotVisuals.Length > 0)
			{
				for (int i = 0; i < slotVisuals.Length; i++)
				{
					if (slotVisuals[i] != null)
					{
						KitchenItemInstance slotItem = i < _stored.Count ? _stored[i] : null;
						slotVisuals[i].Refresh(slotItem);
					}
				}

				if (contentsVisual != null)
				{
					contentsVisual.Refresh(null);
				}

				return;
			}

			if (contentsVisual == null)
			{
				return;
			}

			KitchenItemInstance preview = _stored.Count > 0 ? _stored[_stored.Count - 1] : null;
			contentsVisual.Refresh(preview);
		}
	}
}