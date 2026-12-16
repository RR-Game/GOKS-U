using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Service counter where queued customers receive their matching cooked dish and pay.
    /// </summary>
    public class CashierCounterStation : MonoBehaviour, IInteractable
    {
        [SerializeField] private CustomerQueueManager queueManager;
        [SerializeField] private StationHighlightVisual highlightVisual;

        public void Configure(CustomerQueueManager manager, StationHighlightVisual highlight)
        {
            queueManager = manager;
            highlightVisual = highlight;
        }

        public bool CanInteract(PlayerCarryInteractor player)
        {
            if (queueManager == null || !player.HasItem)
            {
                return false;
            }

            KitchenItemInstance held = player.HeldItem;
            if (held.State != KitchenItemState.Cooked || held.Recipe == null)
            {
                return false;
            }

            return queueManager.CanServeFrontCustomer(held.Recipe);
        }

        public string GetActionLabel(PlayerCarryInteractor player)
        {
            return "SAJIKAN";
        }

        public void Interact(PlayerCarryInteractor player)
        {
            if (!CanInteract(player))
            {
                return;
            }

            KitchenItemInstance dish = player.TakeHeldItem();
            int comboStep = queueManager.AdvanceServeCombo();
            queueManager.ServeFrontCustomer(dish);
            player.GetComponent<PlayerVitals>()?.ConsumeEnergy(1.0f);
            WorldFloatingText.PunchScale(transform, 0.18f, 0.15f);
            AudioManager.Instance?.PlayComboSfx(AudioManager.Instance.cashRegister, comboStep);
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
