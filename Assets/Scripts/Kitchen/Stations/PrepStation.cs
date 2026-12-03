using System.Collections.Generic;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Prep/assembly board. Raw single ingredients are added one by one; when the collected
    /// ingredients exactly match a supported recipe, the player receives a prepared raw dish
    /// that can be cooked at a wok. Taking back the last ingredient is always allowed.
    /// </summary>
    public class PrepStation : MonoBehaviour, IInteractable
    {
        [SerializeField] private RecipeDefinition[] supportedRecipes;
        [SerializeField] private StationHighlightVisual highlightVisual;
        [SerializeField] private CarryItemVisual contentsVisual;

        private readonly List<KitchenItemInstance> _addedItems = new List<KitchenItemInstance>();
        private readonly List<IngredientDefinition> _ingredientBuffer = new List<IngredientDefinition>();
        private MenuProgressionManager _menuProgression;

        private void Update()
        {
            for (int i = 0; i < _addedItems.Count; i++)
            {
                _addedItems[i]?.DecayFreshness(Time.deltaTime);
            }
        }

        public void Configure(
            RecipeDefinition[] recipes,
            StationHighlightVisual highlight,
            CarryItemVisual itemVisual)
        {
            supportedRecipes = recipes;
            highlightVisual = highlight;
            contentsVisual = itemVisual;
            RefreshVisual();
        }

        public bool CanInteract(PlayerCarryInteractor player)
        {
            if (player == null)
            {
                return false;
            }

            if (player.HasItem)
            {
                KitchenItemInstance held = player.HeldItem;
                return held != null
                    && held.State == KitchenItemState.Raw
                    && held.Recipe == null
                    && held.Ingredient != null;
            }

            return _addedItems.Count > 0;
        }

        public string GetActionLabel(PlayerCarryInteractor player)
        {
            if (player != null && player.HasItem)
            {
                return $"TAMBAH\n{player.HeldItem.DisplayName}";
            }

            if (TryFindMatchingRecipe(out RecipeDefinition recipe))
            {
                return $"AMBIL\n{recipe.DisplayName}";
            }

            if (_addedItems.Count > 0)
            {
                return $"AMBIL\n{_addedItems[_addedItems.Count - 1].DisplayName}";
            }

            return "RACIK";
        }

        public void Interact(PlayerCarryInteractor player)
        {
            if (!CanInteract(player))
            {
                return;
            }

            if (player.HasItem)
            {
                KitchenItemInstance item = player.TakeHeldItem();
                if (item == null)
                {
                    return;
                }

                _addedItems.Add(item);

                // Auto-complete as soon as a recipe matches so mobile play needs fewer taps.
                if (TryFindMatchingRecipe(out RecipeDefinition recipe))
                {
                    KitchenItemInstance dish = CreateDish(recipe);
                    if (player.TryGiveItem(dish))
                    {
                        _addedItems.Clear();
                    }
                }
            }
            else if (TryFindMatchingRecipe(out RecipeDefinition recipe))
            {
                KitchenItemInstance dish = CreateDish(recipe);
                if (player.TryGiveItem(dish))
                {
                    _addedItems.Clear();
                }
            }
            else
            {
                int lastIndex = _addedItems.Count - 1;
                KitchenItemInstance item = _addedItems[lastIndex];
                _addedItems.RemoveAt(lastIndex);

                if (!player.TryGiveItem(item))
                {
                    _addedItems.Add(item);
                }
            }

            RefreshVisual();
        }

        public void SetHighlighted(bool highlighted)
        {
            if (highlightVisual != null)
            {
                highlightVisual.SetHighlighted(highlighted);
            }
        }

        private bool TryFindMatchingRecipe(out RecipeDefinition recipe)
        {
            recipe = null;
            if (_addedItems.Count == 0 || supportedRecipes == null)
            {
                return false;
            }

            _ingredientBuffer.Clear();
            for (int i = 0; i < _addedItems.Count; i++)
            {
                _ingredientBuffer.Add(_addedItems[i].Ingredient);
            }

            for (int i = 0; i < supportedRecipes.Length; i++)
            {
                RecipeDefinition candidate = supportedRecipes[i];
                if (candidate != null && IsRecipeUnlocked(candidate) && candidate.Matches(_ingredientBuffer))
                {
                    recipe = candidate;
                    return true;
                }
            }

            return false;
        }

        private bool IsRecipeUnlocked(RecipeDefinition recipe)
        {
            if (_menuProgression == null)
            {
                _menuProgression = FindAnyObjectByType<MenuProgressionManager>();
            }

            return _menuProgression == null || _menuProgression.IsUnlocked(recipe);
        }

        private KitchenItemInstance CreateDish(RecipeDefinition recipe)
        {
            _ingredientBuffer.Clear();
            float totalFreshness = 0f;

            for (int i = 0; i < _addedItems.Count; i++)
            {
                _ingredientBuffer.Add(_addedItems[i].Ingredient);
                totalFreshness += _addedItems[i].Freshness;
            }

            float averageFreshness = _addedItems.Count > 0
                ? totalFreshness / _addedItems.Count
                : 100f;

            return new KitchenItemInstance(recipe, _ingredientBuffer, averageFreshness);
        }

        private void RefreshVisual()
        {
            if (contentsVisual == null)
            {
                return;
            }

            KitchenItemInstance preview = null;

            if (TryFindMatchingRecipe(out RecipeDefinition recipe))
            {
                preview = CreateDish(recipe);
            }
            else if (_addedItems.Count > 0)
            {
                preview = _addedItems[_addedItems.Count - 1];
            }

            contentsVisual.Refresh(preview);
        }
    }
}

