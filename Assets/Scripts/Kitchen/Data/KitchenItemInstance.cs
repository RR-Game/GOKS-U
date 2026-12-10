using System;
using System.Collections.Generic;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
    public enum KitchenItemState
    {
        Raw,
        Cooked,
        Burned
    }

    /// <summary>
    /// Runtime instance of an ingredient or dish carried by the player or resting on a station.
    /// A raw item may hold several ingredients once assembled at a prep station.
    /// </summary>
    [Serializable]
    public class KitchenItemInstance
    {
        public IngredientDefinition Ingredient;
        public RecipeDefinition Recipe;
        public KitchenItemState State;
	    public float Freshness;
	    public IngredientStar Star = IngredientStar.Biasa;
	    public static bool EnableFreshnessDecay = false;
	    public float AverageStar = 0f; // 0 = pakai (int)Star; >0 = hasil rata-rata dari PrepStation
	    public float EffectiveStar => AverageStar > 0f ? AverageStar : (int)Star;
	    public DishQualityData QualityData;

        private readonly List<IngredientDefinition> _ingredients = new List<IngredientDefinition>();
        private float _decayPerSecond = 0.25f;

        public IReadOnlyList<IngredientDefinition> Ingredients => _ingredients;

        public KitchenItemInstance(IngredientDefinition ingredient, float freshness = 100f)
        {
            Ingredient = ingredient;
            Recipe = null;
            State = KitchenItemState.Raw;
            Freshness = Mathf.Clamp(freshness, 0f, 100f);
            _decayPerSecond = ingredient != null ? ingredient.BaseDecayPerSecond : 0.25f;

            if (ingredient != null)
            {
                _ingredients.Add(ingredient);
            }
        }

        /// <summary>Creates a prepared (but still raw) dish assembled from several ingredients.</summary>
        public KitchenItemInstance(
            RecipeDefinition recipe,
            IEnumerable<IngredientDefinition> ingredients,
            float freshness = 100f)
        {
            Ingredient = null;
            Recipe = recipe;
            State = KitchenItemState.Raw;
            Freshness = Mathf.Clamp(freshness, 0f, 100f);

            if (ingredients == null)
            {
                return;
            }

            float totalDecay = 0f;
            int decaySamples = 0;

            foreach (IngredientDefinition ingredient in ingredients)
            {
                if (ingredient != null)
                {
                    _ingredients.Add(ingredient);
                    totalDecay += ingredient.BaseDecayPerSecond;
                    decaySamples++;
                }
            }

            _decayPerSecond = decaySamples > 0 ? totalDecay / decaySamples : 0.25f;
        }

        public bool IsAssembled => Recipe != null && State == KitchenItemState.Raw;

        public string DisplayName
        {
            get
            {
                if (State == KitchenItemState.Burned)
                {
                    return "Masakan Gosong";
                }

                if (Recipe != null)
                {
                    return Recipe.DisplayName;
                }

                return Ingredient != null ? Ingredient.DisplayName : "Item";
            }
        }

        public Color DisplayColor
        {
            get
            {
                if (State == KitchenItemState.Burned)
                {
                    return new Color(0.12f, 0.11f, 0.11f);
                }

                if (Recipe != null)
                {
                    return Recipe.DishColor;
                }

                return Ingredient != null ? Ingredient.VisualColor : Color.white;
            }
        }

        public Sprite DisplayIcon
        {
            get
            {
                if (State == KitchenItemState.Burned && Recipe != null && Recipe.BurnedIcon != null)
                {
                    return Recipe.BurnedIcon;
                }

                if (Recipe != null && Recipe.Icon != null)
                {
                    return Recipe.Icon;
                }

                return Ingredient != null ? Ingredient.Icon : null;
            }
        }

        public void DecayFreshness(float deltaTime, float storageMultiplier = 1f)
        {
	        if (!EnableFreshnessDecay || State != KitchenItemState.Raw)
	        {
		        return;
	        }

            Freshness = Mathf.Max(0f, Freshness - _decayPerSecond * storageMultiplier * deltaTime);
        }
    }
}
