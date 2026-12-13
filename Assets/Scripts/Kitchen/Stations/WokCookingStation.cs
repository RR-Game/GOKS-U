using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Overcooked-style cooking station: cooks matching raw ingredients, locks the player
	/// into the cooking animation until finished, signals readiness, and burns the dish
	/// if left on the stove past burnGraceDuration.
	/// </summary>
	public class WokCookingStation : MonoBehaviour, IInteractable
	{
		[Header("Recipes")]
		[SerializeField] private RecipeDefinition[] supportedRecipes;

		[Header("Visuals")]
		[SerializeField] private StationHighlightVisual highlightVisual;
		[SerializeField] private CarryItemVisual contentsVisual;
		[SerializeField] private GameObject progressBarRoot;
		[SerializeField] private Image progressFillImage;
		[SerializeField] private Transform billboardTransform;

		private KitchenItemInstance _currentItem;
		private RecipeDefinition _activeRecipe;
		private float _cookTimer;
		private float _burnTimer;
		private bool _wokAudioActive;
		private bool _playedFlare;
		private float _burnWarningTimer;
		private Camera _mainCamera;
		private MenuProgressionManager _menuProgression;
		private IsometricCharacterController _cookingPlayer;

		private void Awake()
		{
			_mainCamera = Camera.main;
			UpdateVisuals();
		}

		private void OnDisable()
		{
			StopWokAudioIfNeeded();
			ReleaseCookingPlayer();
		}

		private void OnDestroy()
		{
			StopWokAudioIfNeeded();
			ReleaseCookingPlayer();
		}

		private void StopWokAudioIfNeeded()
		{
			if (_wokAudioActive)
			{
				_wokAudioActive = false;
				AudioManager.Instance?.StopWokCookingAudio();
			}
		}

		private void Update()
		{
			if (_currentItem == null || _activeRecipe == null)
			{
				return;
			}

			if (_currentItem.State == KitchenItemState.Raw)
			{
				_cookTimer += Time.deltaTime;
				if (!_playedFlare && _cookTimer >= _activeRecipe.CookDuration * 0.5f)
				{
					_playedFlare = true;
					AudioManager.Instance?.PlaySfx(AudioManager.Instance.wokFlareBurst);
				}

				if (_cookTimer >= _activeRecipe.CookDuration)
				{
					_currentItem.State = KitchenItemState.Cooked;
					if (CookingQualitySystem.Instance != null)
					{
						_currentItem.QualityData = CookingQualitySystem.Instance.EvaluateCookedDish(
							_currentItem.EffectiveStar, _activeRecipe.SellPrice, false, _currentItem.Freshness);
						CookingQualitySystem.Instance.AddCookExp();
					}
					_currentItem.Recipe = _activeRecipe;
					_burnTimer = 0f;
					_burnWarningTimer = 0.25f;

					StopWokAudioIfNeeded();
					AudioManager.Instance?.PlaySfx(AudioManager.Instance.dishReady);

					// Lepas kunci gerak player begitu masakan selesai matang.
					ReleaseCookingPlayer();

					if (contentsVisual != null)
					{
						contentsVisual.Refresh(_currentItem);
					}
				}

				UpdateProgressBar();
			}
			else if (_currentItem.State == KitchenItemState.Cooked)
			{
				_burnTimer += Time.deltaTime;
				if (_burnTimer >= _activeRecipe.BurnGraceDuration * 0.5f && _burnTimer < _activeRecipe.BurnGraceDuration)
				{
					_burnWarningTimer -= Time.deltaTime;
					if (_burnWarningTimer <= 0f)
					{
						_burnWarningTimer = 0.9f;
						AudioManager.Instance?.PlaySfx(AudioManager.Instance.burnWarning);
					}
				}

				if (_burnTimer >= _activeRecipe.BurnGraceDuration)
				{
					_currentItem.State = KitchenItemState.Burned;
					StopWokAudioIfNeeded();
					AudioManager.Instance?.PlaySfx(AudioManager.Instance.dishBurned);
					if (CookingQualitySystem.Instance != null && _activeRecipe != null)
					{
						_currentItem.QualityData = CookingQualitySystem.Instance.EvaluateCookedDish(
							_currentItem.EffectiveStar, _activeRecipe.SellPrice, true, _currentItem.Freshness);
					}
					if (contentsVisual != null)
					{
						contentsVisual.Refresh(_currentItem);
					}
				}

				UpdateProgressBar();
			}
		}

		private void LateUpdate()
		{
			if (billboardTransform == null || !billboardTransform.gameObject.activeSelf)
			{
				return;
			}

			if (_mainCamera == null)
			{
				_mainCamera = Camera.main;
			}

			if (_mainCamera != null)
			{
				billboardTransform.rotation = _mainCamera.transform.rotation;
			}
		}

		public void Configure(
			RecipeDefinition[] recipes,
			StationHighlightVisual highlight,
			CarryItemVisual itemVisual,
			GameObject barRoot,
			Image fillImage,
			Transform billboard)
		{
			supportedRecipes = recipes;
			highlightVisual = highlight;
			contentsVisual = itemVisual;
			progressBarRoot = barRoot;
			progressFillImage = fillImage;
			billboardTransform = billboard;
			UpdateVisuals();
		}

		public bool CanInteract(PlayerCarryInteractor player)
		{
			if (_currentItem == null)
			{
				return player.HasItem
					&& player.HeldItem.State == KitchenItemState.Raw
					&& ResolveRecipe(player.HeldItem) != null;
			}

			return !player.HasItem && _currentItem.State != KitchenItemState.Raw;
		}

		public string GetActionLabel(PlayerCarryInteractor player)
		{
			if (_currentItem == null)
			{
				RecipeDefinition recipe = player.HasItem ? ResolveRecipe(player.HeldItem) : null;
				return recipe != null ? $"MASAK\n{recipe.DisplayName}" : "MASAK";
			}

			return _currentItem.State == KitchenItemState.Burned ? "AMBIL\nGOSONG" : "ANGKAT\nMASAKAN";
		}

		public void Interact(PlayerCarryInteractor player)
		{
			if (!CanInteract(player))
			{
				return;
			}

			if (_currentItem == null)
			{
				KitchenItemInstance rawItem = player.TakeHeldItem();
				_activeRecipe = ResolveRecipe(rawItem);
				if (_activeRecipe == null)
				{
					player.TryGiveItem(rawItem);
					return;
				}

				// Mark the item as an assembled dish so its name/color follow the recipe while cooking.
				rawItem.Recipe = _activeRecipe;
				_currentItem = rawItem;
				_cookTimer = 0f;
				_burnTimer = 0f;

				// Kunci gerak player & jalankan animasi memasak menghadap kompor.
				_cookingPlayer = player.GetComponent<IsometricCharacterController>();
				_cookingPlayer?.SetCookingLock(true, transform);

				_wokAudioActive = true;
				_playedFlare = false;
				_burnWarningTimer = 0f;
				AudioManager.Instance?.StartWokCookingAudio();

				UpdateVisuals();
				return;
			}

			KitchenItemInstance finishedItem = _currentItem;
			_currentItem = null;
			_activeRecipe = null;
			_cookTimer = 0f;
			_burnTimer = 0f;
			StopWokAudioIfNeeded();
			ReleaseCookingPlayer();
			UpdateVisuals();
			player.TryGiveItem(finishedItem);
		}

		public void SetHighlighted(bool highlighted)
		{
			if (highlightVisual != null)
			{
				highlightVisual.SetHighlighted(highlighted);
			}
		}

		private void ReleaseCookingPlayer()
		{
			if (_cookingPlayer != null)
			{
				_cookingPlayer.SetCookingLock(false);
				_cookingPlayer = null;
			}
		}

		private RecipeDefinition ResolveRecipe(KitchenItemInstance item)
		{
			if (item == null || supportedRecipes == null)
			{
				return null;
			}

			// Prefer the exact recipe reference assigned at the prep station.
			if (item.Recipe != null)
			{
				for (int i = 0; i < supportedRecipes.Length; i++)
				{
					if (supportedRecipes[i] == item.Recipe && IsRecipeUnlocked(item.Recipe))
					{
						return item.Recipe;
					}
				}
			}

			for (int i = 0; i < supportedRecipes.Length; i++)
			{
				RecipeDefinition recipe = supportedRecipes[i];
				if (recipe != null && IsRecipeUnlocked(recipe) && recipe.Matches(item.Ingredients))
				{
					return recipe;
				}
			}

			return null;
		}

		private bool IsRecipeUnlocked(RecipeDefinition recipe)
		{
			if (_menuProgression == null)
			{
				_menuProgression = FindAnyObjectByType<MenuProgressionManager>();
			}

			return _menuProgression == null || _menuProgression.IsUnlocked(recipe);
		}

		private void UpdateVisuals()
		{
			if (contentsVisual != null)
			{
				contentsVisual.Refresh(_currentItem);
			}

			UpdateProgressBar();
		}

		private void UpdateProgressBar()
		{
			if (progressBarRoot == null || progressFillImage == null)
			{
				return;
			}

			if (_currentItem == null || _activeRecipe == null)
			{
				progressBarRoot.SetActive(false);
				return;
			}

			progressBarRoot.SetActive(true);

			if (_currentItem.State == KitchenItemState.Raw)
			{
				progressFillImage.fillAmount = Mathf.Clamp01(_cookTimer / _activeRecipe.CookDuration);
				progressFillImage.color = new Color(0.95f, 0.72f, 0.15f);
			}
			else if (_currentItem.State == KitchenItemState.Cooked)
			{
				float burnProgress = Mathf.Clamp01(_burnTimer / _activeRecipe.BurnGraceDuration);
				progressFillImage.fillAmount = 1f - burnProgress;

				// Flash bright red as dish nears burning.
				bool urgent = burnProgress > 0.45f;
				if (urgent)
				{
					float pulse = Mathf.PingPong(Time.time * 6f, 1f);
					progressFillImage.color = Color.Lerp(new Color(0.95f, 0.2f, 0.15f), Color.white, pulse * 0.5f);
				}
				else
				{
					progressFillImage.color = new Color(0.20f, 0.85f, 0.35f);
				}
			}
			else
			{
				progressFillImage.fillAmount = 1f;
				progressFillImage.color = new Color(0.18f, 0.18f, 0.18f);
			}
		}
	}
}