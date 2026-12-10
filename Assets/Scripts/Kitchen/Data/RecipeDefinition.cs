using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// ScriptableObject definition for a cookable dish, including its ingredient list,
    /// cooking/burn timers and price. Supports multi-ingredient recipes.
    /// </summary>
    [CreateAssetMenu(menuName = "Isometric Kitchen/Recipe Definition", fileName = "Recipe_New")]
    public class RecipeDefinition : ScriptableObject
    {
        [SerializeField] private string recipeId = "nasi_goreng";
        [SerializeField] private string displayName = "Nasi Goreng";

        [Header("Ingredients")]
        // Legacy single-ingredient field kept so old assets/data still resolve.
        [SerializeField] private IngredientDefinition requiredIngredient;
        [SerializeField] private IngredientRequirement[] requiredIngredients = new IngredientRequirement[0];

        [Header("Cooking")]
        [SerializeField, Min(0.5f)] private float cookDuration = 3.5f;
        [SerializeField, Min(1f)] private float burnGraceDuration = 4.5f;
        [SerializeField, Min(100)] private int sellPrice = 15000;
        [SerializeField] private Color dishColor = new Color(0.85f, 0.48f, 0.18f);

	    [Header("Menu Progression")]
	    [SerializeField] private bool unlockedAtStart;
	    [SerializeField, Min(1)] private int requiredStoveLevel = 1;
	    [SerializeField, Range(1, 10)] private int requiredSkillLevel = 1;
        
	    [Header("3D Visual (Opsional)")]
	    [SerializeField] private GameObject rawDishPrefab;       // Saat baru diracik (Raw)
	    [SerializeField] private GameObject wokDishPrefab;       // Tanpa piring saat berada di atas kompor/wok
	    [SerializeField] private GameObject cookedDishPrefab;    // Dengan piring saat sudah matang & diangkat
	    [SerializeField] private GameObject burnedDishPrefab;    // Versi gosong di atas piring
	    [SerializeField] private GameObject burnedWokDishPrefab; // Versi gosong di atas wok

	    [Header("UI Icon (Opsional)")]
	    [SerializeField] private Sprite icon;
	    [SerializeField] private Sprite burnedIcon;

	    public GameObject RawDishPrefab => rawDishPrefab;
	    public GameObject WokDishPrefab => wokDishPrefab;
	    public GameObject CookedDishPrefab => cookedDishPrefab;
	    public GameObject BurnedDishPrefab => burnedDishPrefab;
	    public GameObject BurnedWokDishPrefab => burnedWokDishPrefab;
	    public Sprite Icon => icon;
	    public Sprite BurnedIcon => burnedIcon;

        public string RecipeId => recipeId;
        public string DisplayName => displayName;
        public IReadOnlyList<IngredientRequirement> RequiredIngredients => requiredIngredients;
        public float CookDuration => cookDuration;
        public float BurnGraceDuration => burnGraceDuration;
        public int SellPrice => sellPrice;
        public Color DishColor => dishColor;
        public bool UnlockedAtStart => unlockedAtStart;
	    public int RequiredStoveLevel => Mathf.Max(1, requiredStoveLevel);
	    public int RequiredSkillLevel => Mathf.Clamp(requiredSkillLevel, 1, 10);

        /// <summary>First required ingredient, kept for code that only needs a representative ingredient.</summary>
        public IngredientDefinition RequiredIngredient
        {
            get
            {
                if (requiredIngredients != null)
                {
                    for (int i = 0; i < requiredIngredients.Length; i++)
                    {
                        IngredientRequirement req = requiredIngredients[i];
                        if (req != null && req.Ingredient != null)
                        {
                            return req.Ingredient;
                        }
                    }
                }

                return requiredIngredient;
            }
        }

        public int TotalRequiredAmount
        {
            get
            {
                int total = 0;
                if (requiredIngredients != null)
                {
                    for (int i = 0; i < requiredIngredients.Length; i++)
                    {
                        IngredientRequirement req = requiredIngredients[i];
                        if (req != null && req.Ingredient != null)
                        {
                            total += req.Amount;
                        }
                    }
                }

                return total > 0 ? total : (requiredIngredient != null ? 1 : 0);
            }
        }

        /// <summary>Checks whether the supplied ingredient multiset matches this recipe exactly.</summary>
        public bool Matches(IReadOnlyList<IngredientDefinition> provided)
        {
            if (provided == null)
            {
                return false;
            }

            int expectedTotal = 0;
            if (requiredIngredients != null)
            {
                for (int i = 0; i < requiredIngredients.Length; i++)
                {
                    IngredientRequirement req = requiredIngredients[i];
                    if (req != null && req.Ingredient != null)
                    {
                        expectedTotal += req.Amount;
                    }
                }
            }

            if (expectedTotal == 0)
            {
                return requiredIngredient != null
                    && provided.Count == 1
                    && provided[0] == requiredIngredient;
            }

            if (provided.Count != expectedTotal)
            {
                return false;
            }

            if (requiredIngredients != null)
            {
                for (int i = 0; i < requiredIngredients.Length; i++)
                {
                    IngredientRequirement req = requiredIngredients[i];
                    if (req == null || req.Ingredient == null)
                    {
                        continue;
                    }

                    int found = 0;
                    for (int j = 0; j < provided.Count; j++)
                    {
                        if (provided[j] == req.Ingredient)
                        {
                            found++;
                        }
                    }

                    if (found != req.Amount)
                    {
                        return false;
                    }
                }
            }

            return true;
        }
	    /// <summary>
	    /// Mengecek apakah daftar bahan saat ini merupakan bagian sah (subset) dari resep ini,
	    /// tanpa ada bahan asing dan tanpa melebihi jumlah yang dibutuhkan.
	    /// </summary>
	    public bool IsPartialMatch(IReadOnlyList<IngredientDefinition> provided)
	    {
		    if (provided == null || provided.Count == 0)
		    {
			    return false;
		    }

		    int expectedTotal = TotalRequiredAmount;
		    if (expectedTotal == 0 || provided.Count > expectedTotal)
		    {
			    return false;
		    }

		    // Fallback resep 1 bahan (legacy)
		    if (requiredIngredients == null || requiredIngredients.Length == 0)
		    {
			    return requiredIngredient != null
				    && provided.Count == 1
				    && provided[0] == requiredIngredient;
		    }

		    // Pastikan setiap bahan yang dimasukkan memang ada di resep & tidak melebihi batas Amount
		    for (int i = 0; i < provided.Count; i++)
		    {
			    IngredientDefinition ing = provided[i];
			    if (ing == null)
			    {
				    return false;
			    }

			    int allowedAmount = 0;
			    for (int r = 0; r < requiredIngredients.Length; r++)
			    {
				    IngredientRequirement req = requiredIngredients[r];
				    if (req != null && req.Ingredient == ing)
				    {
					    allowedAmount += req.Amount;
				    }
			    }

			    // Bahan tidak ada dalam resep ini -> tolak
			    if (allowedAmount == 0)
			    {
				    return false;
			    }

			    int providedCount = 0;
			    for (int j = 0; j < provided.Count; j++)
			    {
				    if (provided[j] == ing)
				    {
					    providedCount++;
				    }
			    }

			    // Jumlah bahan ini melebihi kebutuhan resep -> tolak
			    if (providedCount > allowedAmount)
			    {
				    return false;
			    }
		    }

		    return true;
	    }

        /// <summary>Human readable ingredient list, e.g. "Bahan Nasi Goreng + Bahan Telur".</summary>
        public string IngredientSummary
        {
            get
            {
                StringBuilder builder = new StringBuilder();
                bool any = false;

                if (requiredIngredients != null)
                {
                    for (int i = 0; i < requiredIngredients.Length; i++)
                    {
                        IngredientRequirement req = requiredIngredients[i];
                        if (req == null || req.Ingredient == null)
                        {
                            continue;
                        }

                        if (any)
                        {
                            builder.Append(" + ");
                        }

                        builder.Append(req.Ingredient.DisplayName);
                        if (req.Amount > 1)
                        {
                            builder.Append(" x").Append(req.Amount);
                        }

                        any = true;
                    }
                }

                if (!any && requiredIngredient != null)
                {
                    builder.Append(requiredIngredient.DisplayName);
                }

                return builder.ToString();
            }
        }

        /// <summary>Configures a legacy single-ingredient recipe programmatically.</summary>
        public void Configure(
            string id,
            string label,
            IngredientDefinition ingredient,
            float cookTime,
            float burnGraceTime,
            int price,
            Color color)
        {
            Configure(
                id,
                label,
                new[] { new IngredientRequirement(ingredient) },
                cookTime,
                burnGraceTime,
                price,
                color);
        }

        /// <summary>Configures a multi-ingredient recipe programmatically.</summary>
        public void Configure(
            string id,
            string label,
            IngredientRequirement[] requirements,
            float cookTime,
            float burnGraceTime,
            int price,
            Color color,
            bool unlockedAtStart = false,
            int requiredStoveLevel = 1)
        {
            recipeId = id;
            displayName = label;
            requiredIngredients = requirements ?? new IngredientRequirement[0];
            requiredIngredient = RequiredIngredient;
            cookDuration = cookTime;
            burnGraceDuration = burnGraceTime;
            sellPrice = price;
            dishColor = color;
            this.unlockedAtStart = unlockedAtStart;
            this.requiredStoveLevel = Mathf.Max(1, requiredStoveLevel);
        }

        /// <summary>Assigns 3D prefabs and UI icons from editor auto-assign tools.</summary>
        public void SetVisuals(
            GameObject rawPrefab,
            GameObject wokPrefab,
            GameObject cookedPrefab,
            GameObject burnedPrefab,
            GameObject burnedWokPrefab,
            Sprite menuIcon,
            Sprite burnedMenuIcon)
        {
            rawDishPrefab = rawPrefab;
            wokDishPrefab = wokPrefab;
            cookedDishPrefab = cookedPrefab;
            burnedDishPrefab = burnedPrefab;
            burnedWokDishPrefab = burnedWokPrefab;
            icon = menuIcon;
            burnedIcon = burnedMenuIcon;
        }
    }
}
