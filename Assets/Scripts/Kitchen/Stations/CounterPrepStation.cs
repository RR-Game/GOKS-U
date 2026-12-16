using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Neutral prep counter where the player can temporarily set down or pick up one item.
    /// </summary>
    public class CounterPrepStation : MonoBehaviour, IInteractable
    {
        [SerializeField] private StationHighlightVisual highlightVisual;
        [SerializeField] private CarryItemVisual contentsVisual;

        private KitchenItemInstance _storedItem;

        private void Update()
        {
            if (_storedItem != null)
            {
                _storedItem.DecayFreshness(Time.deltaTime);
            }
        }

        public void Configure(StationHighlightVisual highlight, CarryItemVisual itemVisual)
        {
            highlightVisual = highlight;
            contentsVisual = itemVisual;
            if (contentsVisual != null)
            {
                contentsVisual.Refresh(_storedItem);
            }
        }

        public bool CanInteract(PlayerCarryInteractor player)
        {
            return (_storedItem == null && player.HasItem) || (_storedItem != null && !player.HasItem);
        }

        public string GetActionLabel(PlayerCarryInteractor player)
        {
            return _storedItem == null ? "TARUH" : "AMBIL";
        }

        public void Interact(PlayerCarryInteractor player)
        {
            if (!CanInteract(player))
            {
                return;
            }

            if (_storedItem == null)
            {
                _storedItem = player.TakeHeldItem();
                if (_storedItem != null)
                {
                    AudioManager.Instance?.PlaySfx(AudioManager.Instance.itemPlace);
                    WorldFloatingText.PunchScale(transform, 0.14f, 0.14f);
                }
            }
            else
            {
                KitchenItemInstance picked = _storedItem;
                _storedItem = null;
                if (player.TryGiveItem(picked))
                {
                    AudioManager.Instance?.PlaySfx(AudioManager.Instance.itemPickup);
                    WorldFloatingText.PunchScale(transform, 0.14f, 0.14f);
                }
                else
                {
                    _storedItem = picked;
                }
            }

            if (contentsVisual != null)
            {
                contentsVisual.Refresh(_storedItem);
            }
        }

        public void SetHighlighted(bool highlighted)
        {
            if (highlightVisual != null)
            {
                highlightVisual.SetHighlighted(highlighted);
            }
        }
    }
}
