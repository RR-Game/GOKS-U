using System.Collections.Generic;
using System.Text;
using UnityEngine;
namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Prep/assembly board bergaya Overcooked/PlateUp:
	/// - Meja kosong: bisa menaruh 1 masakan jadi ATAU 1 raw ingredient.
	/// - Meja berisi bahan mentah: hanya bisa ditambah bahan lain jika membentuk subset resep valid.
	/// - Meja berisi masakan jadi: tidak bisa ditumpuk item apa pun.
	/// </summary>
	public class PrepStation : MonoBehaviour, IInteractable
	{
		[SerializeField] private RecipeDefinition[] supportedRecipes;
		[SerializeField] private StationHighlightVisual highlightVisual;
		[SerializeField] private CarryItemVisual contentsVisual;

		private readonly List<KitchenItemInstance> _addedItems = new List<KitchenItemInstance>();
		private readonly List<IngredientDefinition> _ingredientBuffer = new List<IngredientDefinition>();
		private KitchenItemInstance _placedDish;
		private MenuProgressionManager _menuProgression;
		
		private CarryItemFloatingLabel _floatingLabel;
		private readonly StringBuilder _labelBuilder = new StringBuilder();

		public bool HasAnyItem => _placedDish != null || _addedItems.Count > 0;

		private void Update()
		{
			float dt = Time.deltaTime;

			if (_placedDish != null)
			{
				_placedDish.DecayFreshness(dt);
			}

			for (int i = 0; i < _addedItems.Count; i++)
			{
				_addedItems[i]?.DecayFreshness(dt);
			}
			if (_floatingLabel == null)
			{
				_floatingLabel = CarryItemFloatingLabel.CreateForPrepStation(this);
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
		/// <summary>
		/// Mengembalikan teks UI kecil untuk floating label di atas PrepStation:
		/// - Jika ada masakan jadi: nama masakan + status (Matang / Gosong / %)
		/// - Jika sedang meracik bahan: daftar bahan yang sudah masuk + rata-rata freshness
		/// </summary>
		public string GetFloatingLabelText()
		{
			if (_placedDish != null)
			{
				return CarryItemFloatingLabel.FormatSingleItem(_placedDish);
			}

			if (_addedItems.Count == 0)
			{
				return string.Empty;
			}

			_labelBuilder.Clear();
			float totalFreshness = 0f;

			for (int i = 0; i < _addedItems.Count; i++)
			{
				KitchenItemInstance item = _addedItems[i];
				if (item == null)
				{
					continue;
				}

				if (_labelBuilder.Length > 0)
				{
					_labelBuilder.Append(" + ");
				}

				_labelBuilder.Append(item.DisplayName);
				totalFreshness += item.Freshness;
			}

			// Jika baru sebagian bahan masuk, beri penanda "+ ..." agar player tahu bisa ditambah bahan resep lain.
			if (!TryFindMatchingRecipe(out _))
			{
				_labelBuilder.Append(" + ...");
			}

			if (KitchenItemInstance.EnableFreshnessDecay)
			{
			    int avgFreshness = Mathf.RoundToInt(totalFreshness / _addedItems.Count);
			    _labelBuilder.Append('\n').Append(avgFreshness).Append('%');
			}
			else
			{
			    float sumStar = 0f;
			    for (int i = 0; i < _addedItems.Count; i++)
				    if (_addedItems[i] != null) sumStar += _addedItems[i].EffectiveStar;
			    float avgStar = sumStar / _addedItems.Count;
			    _labelBuilder.Append("\n★").Append(avgStar.ToString("0.#"));
			}

			return _labelBuilder.ToString();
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

				// Tidak bisa menumpuk apa pun di atas masakan jadi.
				if (_placedDish != null)
				{
					return false;
				}

				// Meja kosong -> boleh taruh masakan jadi ATAU 1 bahan mentah apa saja.
				if (_addedItems.Count == 0)
				{
					return IsPlaceableDish(held) || IsRawSingleIngredient(held);
				}

				// Meja sudah ada bahan mentah -> HANYA boleh tumpuk jika cocok jadi bagian resep valid.
				return IsRawSingleIngredient(held) && CanCombineWith(held.Ingredient);
			}

			return _placedDish != null || _addedItems.Count > 0;
		}

		public string GetActionLabel(PlayerCarryInteractor player)
		{
			if (player != null && player.HasItem)
			{
				if (_addedItems.Count == 0 && _placedDish == null)
				{
					return $"TARUH\n{player.HeldItem.DisplayName}";
				}

				return $"RACIK +\n{player.HeldItem.DisplayName}";
			}

			if (_placedDish != null)
			{
				return $"AMBIL\n{_placedDish.DisplayName}";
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

				if (IsPlaceableDish(item))
				{
					_placedDish = item;
					WorldFloatingText.PunchScale(transform, 0.14f, 0.15f);
					RefreshVisual();
					return;
				}

				_addedItems.Add(item);
				WorldFloatingText.PunchScale(transform, 0.14f, 0.15f);

				// Otomatis jadi masakan mentah siap wok begitu semua bahan resep lengkap.
				if (TryFindMatchingRecipe(out RecipeDefinition recipe))
				{
					KitchenItemInstance dish = CreateDish(recipe);
					if (player.TryGiveItem(dish))
					{
						_addedItems.Clear();
						player.GetComponent<PlayerVitals>()?.ConsumeEnergy(1.5f);
						SpawnPrepCombineFeedback(recipe, dish);
					}
				}
			}
			else if (_placedDish != null)
			{
				KitchenItemInstance dishToGive = _placedDish;
				_placedDish = null;

				if (!player.TryGiveItem(dishToGive))
				{
					_placedDish = dishToGive;
				}
				else
				{
					WorldFloatingText.PunchScale(transform, 0.12f, 0.15f);
				}
			}
			else if (TryFindMatchingRecipe(out RecipeDefinition recipe))
			{
				KitchenItemInstance dish = CreateDish(recipe);
				if (player.TryGiveItem(dish))
				{
					_addedItems.Clear();
					player.GetComponent<PlayerVitals>()?.ConsumeEnergy(1.5f);
					SpawnPrepCombineFeedback(recipe, dish);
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
				else
				{
					WorldFloatingText.PunchScale(transform, 0.12f, 0.15f);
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

		private static bool IsRawSingleIngredient(KitchenItemInstance item)
		{
			return item != null
				&& item.State == KitchenItemState.Raw
				&& item.Recipe == null
				&& item.Ingredient != null;
		}

		private static bool IsPlaceableDish(KitchenItemInstance item)
		{
			return item != null && item.Recipe != null;
		}

		/// <summary>
		/// Mengecek apakah bahan baru + bahan yang sudah ada di meja masih bisa membentuk minimal 1 resep terbuka.
		/// </summary>
		private bool CanCombineWith(IngredientDefinition nextIngredient)
		{
			if (nextIngredient == null || supportedRecipes == null)
			{
				return false;
			}

			_ingredientBuffer.Clear();
			for (int i = 0; i < _addedItems.Count; i++)
			{
				_ingredientBuffer.Add(_addedItems[i].Ingredient);
			}
			_ingredientBuffer.Add(nextIngredient);

			for (int i = 0; i < supportedRecipes.Length; i++)
			{
				RecipeDefinition candidate = supportedRecipes[i];
				if (candidate != null && IsRecipeUnlocked(candidate) && candidate.IsPartialMatch(_ingredientBuffer))
				{
					return true;
				}
			}

			return false;
		}

		private bool TryFindMatchingRecipe(out RecipeDefinition recipe)
		{
			recipe = null;
			if (_placedDish != null || _addedItems.Count == 0 || supportedRecipes == null)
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
			float totalStars = 0f;

			for (int i = 0; i < _addedItems.Count; i++)
			{
				_ingredientBuffer.Add(_addedItems[i].Ingredient);
				totalFreshness += _addedItems[i].Freshness;
				totalStars += (int)_addedItems[i].Star;
			}

			float averageFreshness = _addedItems.Count > 0
				? totalFreshness / _addedItems.Count
				: 100f;

			float avgStarFloat = _addedItems.Count > 0
			    ? totalStars / _addedItems.Count
			    : 1f;

			int roundedGrade = CookingQualitySystem.RoundDishGrade(avgStarFloat);
			KitchenItemInstance dish = new KitchenItemInstance(recipe, _ingredientBuffer, averageFreshness);
			dish.AverageStar = roundedGrade;
			dish.Star = (IngredientStar)roundedGrade;
			return dish;
		}

		private void SpawnPrepCombineFeedback(RecipeDefinition recipe, KitchenItemInstance dish)
		{
			WorldFloatingText.PunchScale(transform, 0.18f, 0.15f);
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.prepCombine);

			int grade = dish != null ? CookingQualitySystem.RoundDishGrade(dish.EffectiveStar) : 1;
			string stars = new string('★', grade);
			string dishName = recipe != null ? recipe.DisplayName : "Siap Masak!";
			Color textColor = grade >= 2 ? new Color(1f, 0.88f, 0.22f) : new Color(1f, 0.96f, 0.86f);
			float size = grade >= 2 ? 1.08f : 1.0f;
			WorldFloatingText.Spawn(transform.position + Vector3.up * 1.35f, $"{dishName} • Grade {stars}", textColor, 1.2f, size);
		}
		private void RefreshVisual()
		{
			_floatingLabel?.ForceRefresh();

			if (contentsVisual == null)
			{
				return;
			}

			KitchenItemInstance preview = null;

			if (_placedDish != null)
			{
				preview = _placedDish;
			}
			else if (TryFindMatchingRecipe(out RecipeDefinition recipe))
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