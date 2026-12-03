using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// One required ingredient and its amount inside a RecipeDefinition.
    /// Serialized inline by Unity inside recipe assets.
    /// </summary>
    [System.Serializable]
    public class IngredientRequirement
    {
        [SerializeField] private IngredientDefinition ingredient;
        [SerializeField, Min(1)] private int amount = 1;

        public IngredientDefinition Ingredient => ingredient;
        public int Amount => amount;

        public IngredientRequirement()
        {
        }

        public IngredientRequirement(IngredientDefinition requiredIngredient, int requiredAmount = 1)
        {
            ingredient = requiredIngredient;
            amount = Mathf.Max(1, requiredAmount);
        }

        public void Configure(IngredientDefinition requiredIngredient, int requiredAmount = 1)
        {
            ingredient = requiredIngredient;
            amount = Mathf.Max(1, requiredAmount);
        }
    }
}
