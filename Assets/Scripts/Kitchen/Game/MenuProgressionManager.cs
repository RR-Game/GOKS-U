using System;
using System.Text;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Gates the menu by stove/equipment level. New dishes are unlocked by upgrading
    /// the stove, which costs money from the store cash box.
    ///
    /// Recipes that carry explicit progression data (unlockedAtStart / requiredStoveLevel)
    /// are honoured directly. Older recipe assets that were created before progression
    /// existed fall back to the index-based unlock table, so the prototype keeps working
    /// without forcing a destructive scene rebuild.
    /// </summary>
    public class MenuProgressionManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CustomerQueueManager queueManager;
        [SerializeField] private RecipeDefinition[] allRecipes;

        [Header("Stove Levels")]
        [SerializeField, Min(1)] private int stoveLevel = 1;
        [SerializeField, Min(1)] private int maxStoveLevel = 3;

        [Tooltip("Upgrade cost from level 1 -> 2, then 2 -> 3.")]
        [SerializeField] private int[] upgradeCosts = { 150000, 400000 };

        [Tooltip("Fallback unlock counts (in list order) for recipe assets without progression data.")]
        [SerializeField] private int[] unlockedRecipeCounts = { 1, 3, 4 };

        private bool? _usesRecipeProgression;

        public event Action OnMenuChanged;

        public int StoveLevel => stoveLevel;
        public int MaxStoveLevel => maxStoveLevel;
        public bool IsMaxLevel => stoveLevel >= maxStoveLevel;
        public RecipeDefinition[] AllRecipes => allRecipes;

        public int UnlockedRecipeCount
        {
            get
            {
                ResolveReferencesIfNeeded();

                if (allRecipes == null)
                {
                    return 0;
                }

                int count = 0;
                for (int i = 0; i < allRecipes.Length; i++)
                {
                    if (IsUnlockedNoResolve(allRecipes[i]))
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int NextUpgradeCost
        {
            get
            {
                if (IsMaxLevel || upgradeCosts == null || upgradeCosts.Length == 0)
                {
                    return 0;
                }

                int index = Mathf.Clamp(stoveLevel - 1, 0, upgradeCosts.Length - 1);
                return Mathf.Max(0, upgradeCosts[index]);
            }
        }

        /// <summary>The cheapest not-yet-available dish, used for the "Berikutnya" hint.</summary>
        public RecipeDefinition NextLockedRecipe
        {
            get
            {
                ResolveReferencesIfNeeded();

                if (allRecipes == null)
                {
                    return null;
                }

                RecipeDefinition best = null;
                int bestLevel = int.MaxValue;

                for (int i = 0; i < allRecipes.Length; i++)
                {
                    RecipeDefinition recipe = allRecipes[i];
                    if (recipe == null || IsUnlockedNoResolve(recipe))
                    {
                        continue;
                    }

                    int level = UsesRecipeProgression()
                        ? recipe.RequiredStoveLevel
                        : i + 1;

                    if (level < bestLevel)
                    {
                        best = recipe;
                        bestLevel = level;
                    }
                }

                return best;
            }
        }

        public string UnlockedMenuSummary
        {
            get
            {
                ResolveReferencesIfNeeded();

                if (allRecipes == null || allRecipes.Length == 0)
                {
                    return "-";
                }

                StringBuilder builder = new StringBuilder();

                for (int i = 0; i < allRecipes.Length; i++)
                {
                    RecipeDefinition recipe = allRecipes[i];
                    if (recipe == null || !IsUnlockedNoResolve(recipe))
                    {
                        continue;
                    }

                    if (builder.Length > 0)
                    {
                        builder.Append(", ");
                    }

                    builder.Append(recipe.DisplayName);
                }

                return builder.Length > 0 ? builder.ToString() : "-";
            }
        }

	    public string NextUnlockSummary
	    {
		    get
		    {
			    RecipeDefinition next = NextLockedRecipe;
			    if (next == null)
			    {
				    return "Semua menu sudah terbuka";
			    }

			    return $"Berikutnya: {next.DisplayName} (Kompor Lv.{next.RequiredStoveLevel} & Skill Lv.{next.RequiredSkillLevel})";
		    }
	    }

        private void Awake()
        {
            ResolveReferences();
        }

        private void Start()
        {
            ResolveReferences();
        }
	    private int CurrentSkillLevel =>
	    CookingQualitySystem.Instance != null ? CookingQualitySystem.Instance.SkillLevel : 1;

	    private void OnEnable()
	    {
		    if (CookingQualitySystem.Instance != null)
		    {
			    CookingQualitySystem.Instance.OnSkillUpdated += HandleSkillUpdated;
		    }
	    }

	    private void OnDisable()
	    {
		    if (CookingQualitySystem.Instance != null)
		    {
			    CookingQualitySystem.Instance.OnSkillUpdated -= HandleSkillUpdated;
		    }
	    }

	    private void HandleSkillUpdated()
	    {
		    OnMenuChanged?.Invoke();
	    }

        public void Configure(CustomerQueueManager queue, RecipeDefinition[] recipes)
        {
            queueManager = queue;
            if (recipes != null && recipes.Length > 0)
            {
                allRecipes = recipes;
            }

            _usesRecipeProgression = null;
            ResolveReferences();
        }

        public bool IsUnlocked(RecipeDefinition recipe)
        {
            if (recipe == null)
            {
                return false;
            }

            ResolveReferencesIfNeeded();
            return IsUnlockedNoResolve(recipe);
        }

        public RecipeDefinition[] GetUnlockedRecipes()
        {
            ResolveReferencesIfNeeded();

            if (allRecipes == null || allRecipes.Length == 0)
            {
                return queueManager != null ? queueManager.MenuRecipes : Array.Empty<RecipeDefinition>();
            }

            int count = 0;
            for (int i = 0; i < allRecipes.Length; i++)
            {
                if (IsUnlockedNoResolve(allRecipes[i]))
                {
                    count++;
                }
            }

            if (count == allRecipes.Length)
            {
                return allRecipes;
            }

            RecipeDefinition[] unlocked = new RecipeDefinition[count];
            int cursor = 0;

            for (int i = 0; i < allRecipes.Length; i++)
            {
                if (IsUnlockedNoResolve(allRecipes[i]))
                {
                    unlocked[cursor++] = allRecipes[i];
                }
            }

            return unlocked;
        }

        public bool TryUpgrade()
        {
            ResolveReferencesIfNeeded();

            if (queueManager == null || IsMaxLevel)
            {
                return false;
            }

            int cost = NextUpgradeCost;
            if (cost > 0 && queueManager.Money < cost)
            {
                return false;
            }

            if (cost > 0)
            {
                queueManager.SetMoney(queueManager.Money - cost);
            }

            stoveLevel = Mathf.Min(maxStoveLevel, stoveLevel + 1);
            Debug.Log($"[MenuProgression] Stove upgraded to level {stoveLevel}. Menu: {UnlockedMenuSummary}");
            OnMenuChanged?.Invoke();
            return true;
        }

        /// <summary>True when the recipe is inside the managed list and still locked.</summary>
        private bool IsUnlockedNoResolve(RecipeDefinition recipe)
        {
            if (recipe == null)
            {
                return false;
            }

            if (allRecipes == null || allRecipes.Length == 0)
            {
                return true;
            }

            int index = IndexOf(recipe);
            if (index < 0)
            {
                // A recipe outside the managed list is treated as starter content.
                return true;
            }

	        if (UsesRecipeProgression())
	        {
		        if (recipe.UnlockedAtStart) return true;
		        return recipe.RequiredStoveLevel <= stoveLevel
			        && recipe.RequiredSkillLevel <= CurrentSkillLevel;
	        }

            return index < ResolveUnlockedCountByIndex();
        }

        private bool UsesRecipeProgression()
        {
            if (_usesRecipeProgression.HasValue)
            {
                return _usesRecipeProgression.Value;
            }

            bool usesRecipeProgression = false;

            if (allRecipes != null)
            {
                for (int i = 0; i < allRecipes.Length; i++)
                {
                    RecipeDefinition recipe = allRecipes[i];
	                if (recipe != null && (recipe.UnlockedAtStart || recipe.RequiredStoveLevel > 1 || recipe.RequiredSkillLevel > 1))
                    {
                        usesRecipeProgression = true;
                        break;
                    }
                }
            }

            _usesRecipeProgression = usesRecipeProgression;
            return usesRecipeProgression;
        }

        private int ResolveUnlockedCountByIndex()
        {
            if (allRecipes == null || allRecipes.Length == 0)
            {
                return 0;
            }

            if (unlockedRecipeCounts == null || unlockedRecipeCounts.Length == 0)
            {
                return 1;
            }

            int index = Mathf.Clamp(stoveLevel - 1, 0, unlockedRecipeCounts.Length - 1);
            return Mathf.Clamp(unlockedRecipeCounts[index], 1, allRecipes.Length);
        }

        private int IndexOf(RecipeDefinition recipe)
        {
            if (allRecipes == null)
            {
                return -1;
            }

            for (int i = 0; i < allRecipes.Length; i++)
            {
                if (allRecipes[i] == recipe)
                {
                    return i;
                }
            }

            return -1;
        }

        private void ResolveReferencesIfNeeded()
        {
            if (queueManager == null || allRecipes == null || allRecipes.Length == 0)
            {
                ResolveReferences();
            }
        }

        private void ResolveReferences()
        {
            if (queueManager == null)
            {
                queueManager = FindAnyObjectByType<CustomerQueueManager>();
            }

            if (queueManager == null)
            {
                return;
            }

            queueManager.SetMenuProgression(this);

            if ((allRecipes == null || allRecipes.Length == 0) && queueManager.MenuRecipes != null)
            {
                allRecipes = queueManager.MenuRecipes;
                _usesRecipeProgression = null;
            }
        }
	    /// <summary>Memulihkan level kompor dari GameSessionManager / Save file.</summary>
	    public void SetStoveLevel(int level)
	    {
		    stoveLevel = Mathf.Clamp(level, 1, maxStoveLevel);
		    OnMenuChanged?.Invoke();
	    }
    }
}
