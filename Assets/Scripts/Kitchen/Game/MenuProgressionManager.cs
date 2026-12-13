using System;
using System.Collections.Generic;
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
        [SerializeField, Min(1)] private int maxStoveLevel = 5;

        [Tooltip("Upgrade cost from level 1 -> 2, 2 -> 3, 3 -> 4, 4 -> 5.")]
        [SerializeField] private int[] upgradeCosts = { 150000, 400000, 800000, 1500000 };

        [Tooltip("Fallback unlock counts (in list order) for recipe assets without progression data.")]
        [SerializeField] private int[] unlockedRecipeCounts = { 1, 3, 4 };

        private static readonly Dictionary<string, (int stove, int skill, string text)> RecipeUnlockRules =
            new Dictionary<string, (int stove, int skill, string text)>(StringComparer.OrdinalIgnoreCase)
            {
                { "nasi_goreng", (1, 1, "Terbuka dari awal (Stove 1, Skill 1)") },
                { "mie_goreng", (2, 2, "Kompor Lv.2 + Skill Lv.2") },
                { "tumis_sayur", (2, 2, "Kompor Lv.2 + Skill Lv.2") },
                { "nasi_ayam", (2, 3, "Kompor Lv.2 + Skill Lv.3") },
                { "mie_bakso", (3, 4, "Kompor Lv.3 + Skill Lv.4") },
                { "mie_ayam", (3, 4, "Kompor Lv.3 + Skill Lv.4") },
                { "nasi_goreng_bakso", (3, 5, "Kompor Lv.3 + Skill Lv.5") },
                { "capcay_ayam", (3, 5, "Kompor Lv.3 + Skill Lv.5") },
                { "kwetiau_goreng", (4, 6, "Kompor Lv.4 + Skill Lv.6") },
                { "kwetiau_ayam", (4, 6, "Kompor Lv.4 + Skill Lv.6") },
                { "mie_seafood", (4, 7, "Kompor Lv.4 + Skill Lv.7") },
                { "nasi_goreng_seafood", (4, 7, "Kompor Lv.4 + Skill Lv.7") },
                { "kwetiau_seafood", (5, 8, "Kompor Lv.5 + Skill Lv.8") },
                { "nasi_sapi_lada_hitam", (5, 9, "Kompor Lv.5 + Skill Lv.9") }
            };

        private readonly HashSet<string> _disabledRecipeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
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

			    GetUnlockRequirement(next, out int reqStove, out int reqSkill);
			    return $"Berikutnya: {next.DisplayName} (Kompor Lv.{reqStove} & Skill Lv.{reqSkill})";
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

        public static void GetUnlockRequirement(RecipeDefinition recipe, out int reqStove, out int reqSkill)
        {
            if (recipe != null && !string.IsNullOrEmpty(recipe.RecipeId) &&
                RecipeUnlockRules.TryGetValue(recipe.RecipeId, out var rule))
            {
                reqStove = rule.stove;
                reqSkill = rule.skill;
                return;
            }

            reqStove = recipe != null ? recipe.RequiredStoveLevel : 1;
            reqSkill = recipe != null ? recipe.RequiredSkillLevel : 1;
        }

        public static string GetUnlockRequirementText(RecipeDefinition recipe)
        {
            if (recipe == null) return "-";
            if (!string.IsNullOrEmpty(recipe.RecipeId) &&
                RecipeUnlockRules.TryGetValue(recipe.RecipeId, out var rule))
            {
                return rule.text;
            }

            return recipe.UnlockedAtStart || (recipe.RequiredStoveLevel <= 1 && recipe.RequiredSkillLevel <= 1)
                ? "Terbuka dari awal (Stove 1, Skill 1)"
                : $"Kompor Lv.{recipe.RequiredStoveLevel} + Skill Lv.{recipe.RequiredSkillLevel}";
        }

        public bool IsSellingEnabled(RecipeDefinition recipe)
        {
            if (recipe == null || string.IsNullOrEmpty(recipe.RecipeId))
            {
                return false;
            }

            return !_disabledRecipeIds.Contains(recipe.RecipeId);
        }

        public bool TrySetSellingEnabled(RecipeDefinition recipe, bool enabled, out string errorMessage)
        {
            errorMessage = string.Empty;
            if (recipe == null || string.IsNullOrEmpty(recipe.RecipeId))
            {
                errorMessage = "Resep tidak valid.";
                return false;
            }

            if (!IsUnlocked(recipe))
            {
                errorMessage = "Menu ini masih terkunci.";
                return false;
            }

            if (enabled)
            {
                if (_disabledRecipeIds.Remove(recipe.RecipeId))
                {
                    OnMenuChanged?.Invoke();
                }
                return true;
            }

            if (_disabledRecipeIds.Contains(recipe.RecipeId))
            {
                return true;
            }

            int activeCount = 0;
            RecipeDefinition[] unlocked = GetUnlockedRecipes();
            for (int i = 0; i < unlocked.Length; i++)
            {
                if (unlocked[i] != null && IsSellingEnabled(unlocked[i]))
                {
                    activeCount++;
                }
            }

            if (activeCount <= 1)
            {
                errorMessage = "Minimal 1 menu yang sudah terbuka harus tetap dijual (ON)!";
                return false;
            }

            _disabledRecipeIds.Add(recipe.RecipeId);
            OnMenuChanged?.Invoke();
            return true;
        }

        public RecipeDefinition[] GetOrderableRecipes()
        {
            RecipeDefinition[] unlocked = GetUnlockedRecipes();
            if (unlocked == null || unlocked.Length == 0)
            {
                return unlocked;
            }

            List<RecipeDefinition> active = new List<RecipeDefinition>(unlocked.Length);
            for (int i = 0; i < unlocked.Length; i++)
            {
                if (unlocked[i] != null && IsSellingEnabled(unlocked[i]))
                {
                    active.Add(unlocked[i]);
                }
            }

            return active.Count > 0 ? active.ToArray() : unlocked;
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
		        GetUnlockRequirement(recipe, out int reqStove, out int reqSkill);
		        if (recipe.UnlockedAtStart || (reqStove <= 1 && reqSkill <= 1)) return true;
		        return stoveLevel >= reqStove && CurrentSkillLevel >= reqSkill;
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
