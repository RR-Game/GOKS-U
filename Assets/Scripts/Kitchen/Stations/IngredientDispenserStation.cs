using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Chiller/Storage station that dispenses a fresh raw ingredient when interacted with empty hands.
    /// </summary>
    public class IngredientDispenserStation : MonoBehaviour, IInteractable
    {
        [SerializeField] private IngredientDefinition ingredient;
        [SerializeField, Range(0.05f, 1f)] private float chillerDecayMultiplier = 0.4f;
        [SerializeField] private StationHighlightVisual highlightVisual;

        public float ChillerDecayMultiplier => chillerDecayMultiplier;

        public void Configure(IngredientDefinition def, StationHighlightVisual highlight)
        {
            ingredient = def;
            highlightVisual = highlight;
        }

        public bool CanInteract(PlayerCarryInteractor player)
        {
            return ingredient != null && !player.HasItem;
        }

        public string GetActionLabel(PlayerCarryInteractor player)
        {
            return ingredient != null ? $"AMBIL\n{ingredient.DisplayName}" : "AMBIL";
        }

        public void Interact(PlayerCarryInteractor player)
        {
            if (!CanInteract(player))
            {
                return;
            }

            KitchenItemInstance spawned = new KitchenItemInstance(ingredient, ingredient.MaxFreshness);
            if (player.TryGiveItem(spawned))
            {
                AudioManager.Instance?.PlaySfx(AudioManager.Instance.itemPickup);
                WorldFloatingText.PunchScale(transform, 0.14f, 0.14f);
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
