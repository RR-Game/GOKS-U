namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Contract for kitchen stations, counters, and service points targeted by the contextual Interact button.
    /// </summary>
    public interface IInteractable
    {
        bool CanInteract(PlayerCarryInteractor player);
        string GetActionLabel(PlayerCarryInteractor player);
        void Interact(PlayerCarryInteractor player);
        void SetHighlighted(bool highlighted);
    }
}
