using System.Collections.Generic;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Rack that stores assembled-but-uncooked dishes ("template siap masak") so the player
    /// can prepare several portions before opening and cook them quickly during rush hour.
    /// </summary>
    public class PrepRackStation : MonoBehaviour, IInteractable
    {
        [SerializeField, Min(1)] private int capacity = 6;
        [SerializeField, Range(0f, 1f)] private float storageDecayMultiplier = 0.35f;
        [SerializeField] private StationHighlightVisual highlightVisual;
        [SerializeField] private CarryItemVisual contentsVisual;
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
                return IsCookingTemplate(player.HeldItem) && _stored.Count < capacity;
            }

            return _stored.Count > 0;
        }

        public string GetActionLabel(PlayerCarryInteractor player)
        {
            if (player != null && player.HasItem && IsCookingTemplate(player.HeldItem))
            {
                return $"SIMPAN\nTEMPLATE ({_stored.Count}/{capacity})";
            }

            if (_stored.Count > 0)
            {
                return $"AMBIL\nTEMPLATE ({_stored.Count}/{capacity})";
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
                RefreshVisual();
                return;
            }

            if (popup == null)
            {
                Debug.LogWarning("[PrepRackStation] Popup UI reference is missing.");
                return;
            }

            BuildEntries();
            popup.Show($"RAK TEMPLATE ({_stored.Count}/{capacity})", _entries, index => TakeTemplate(player, index));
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

                _entries.Add(new ItemListPopupEntry(
                    item.DisplayName,
                    $"Siap masak  |  Grade {Mathf.RoundToInt(item.Freshness)}%",
                    item.DisplayColor));
            }
        }

        private void TakeTemplate(PlayerCarryInteractor player, int index)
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

            RefreshVisual();
        }

        private static bool IsCookingTemplate(KitchenItemInstance item)
        {
            return item != null
                && item.State == KitchenItemState.Raw
                && item.Recipe != null;
        }

        private void RefreshVisual()
        {
            if (contentsVisual == null)
            {
                return;
            }

            KitchenItemInstance preview = _stored.Count > 0 ? _stored[_stored.Count - 1] : null;
            contentsVisual.Refresh(preview);
        }
    }
}
