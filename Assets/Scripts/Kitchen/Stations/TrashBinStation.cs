using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Discards any held raw, cooked, or burned item so the player never gets soft-locked.
    /// </summary>
    public class TrashBinStation : MonoBehaviour, IInteractable
    {
        [SerializeField] private StationHighlightVisual highlightVisual;

        public void Configure(StationHighlightVisual highlight)
        {
            highlightVisual = highlight;
        }

        public bool CanInteract(PlayerCarryInteractor player)
        {
            return player.HasItem;
        }

        public string GetActionLabel(PlayerCarryInteractor player)
        {
            return "BUANG";
        }

        public void Interact(PlayerCarryInteractor player)
        {
            if (CanInteract(player))
            {
                player.TakeHeldItem();
                AudioManager.Instance?.PlaySfx(AudioManager.Instance.trashDump);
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
