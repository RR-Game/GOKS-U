using System;
using System.Collections.Generic;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
	// Cukup 3 tier biar slot kulkas/inventori di mobile tidak meledak
	public enum IngredientStar
	{
		Biasa = 1,   // ★1 (Toko Kelontong)   -> 20%
		Segar = 2,   // ★2 (Sayur 24 Jam)     -> 40%
		Premium = 3  // ★3 (Pasar Pagi)       -> 60%
	}

	public enum DishTasteTier
	{
		KurangEnak,  // < 20% (gosong / bahan basi)
		Biasa,       // 20% - 45% (aman untuk Hari 1)
		Enak,        // 46% - 75%
		Mantap       // > 75% (Legendaris)
	}

	[Serializable]
	public struct DishQualityData
	{
		[Range(0f, 100f)] public float Score;
		public DishTasteTier Tier;
		public int FairPrice;

		public string Label => Tier switch
		{
			DishTasteTier.KurangEnak => "Kurang Enak",
			DishTasteTier.Biasa => "Biasa",
			DishTasteTier.Enak => "Enak",
			DishTasteTier.Mantap => "Mantap",
			_ => "Biasa"
		};
	}

	/// <summary>
	/// Sistem ringkas: Kualitas Bahan (3 bintang = 60%) + Skill Masak (Lv 1-10 = 40%),
	/// fitur Berguru, dan pengatur harga jual agar reputasi aman.
	/// </summary>
	public class CookingQualitySystem : MonoBehaviour
	{
		public static CookingQualitySystem Instance { get; private set; }

		[Header("Skill Masak Global (Lv 1 - 10)")]
		[SerializeField, Range(1, 10)] private int skillLevel = 1;
		[SerializeField, Min(0)] private int currentExp = 0;
		[SerializeField, Min(10)] private int expPerLevelStep = 50;
		[SerializeField, Min(1)] private int expPerCook = 10;

		// Harga custom per RecipeId yang diatur player
		private readonly Dictionary<string, int> _menuPrices = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		private bool _isSyncingFromSession;

		public event Action OnSkillUpdated;

		public int SkillLevel => skillLevel;
		public int CurrentExp => currentExp;
		public bool IsMaxLevel => skillLevel >= 10;
		public int ExpNeeded => IsMaxLevel ? 0 : skillLevel * expPerLevelStep;

		private void Awake()
		{
			if (Instance != null && Instance != this)
			{
				Destroy(gameObject);
				return;
			}
			Instance = this;
		}

		public static int RoundDishGrade(float averageStar)
		{
			return Mathf.Clamp((int)Math.Round(averageStar, MidpointRounding.AwayFromZero), 1, 3);
		}

		public static float GetGradePriceTolerance(int grade)
		{
			return grade switch
			{
				3 => 1.40f,
				2 => 1.20f,
				_ => 1.00f
			};
		}

		public static float GetSkillPriceBonus(int level)
		{
			return Mathf.Lerp(1.00f, 1.12f, (Mathf.Clamp(level, 1, 10) - 1f) / 9f);
		}

		// --- 1. HITUNG KUALITAS MASAKAN ---
		// Overload lama tetap aman untuk UI (misal MenuPriceUI)
		public DishQualityData EvaluateCookedDish(
			IngredientStar ingredientStar,
			int baseRecipePrice,
			bool isBurned = false,
			float freshness = 100f)
		{
			return EvaluateCookedDish((float)(int)ingredientStar, baseRecipePrice, isBurned, freshness);
		}

		// Versi presisi float: ★1 = 1.00x, ★2 = 1.20x, ★3 = 1.40x toleransi harga wajar
		public DishQualityData EvaluateCookedDish(
			float averageStar,
			int baseRecipePrice,
			bool isBurned = false,
			float freshness = 100f)
		{
			if (isBurned)
			{
				return BuildResult(0f, baseRecipePrice, 1, true);
			}

			float clampedStar = Mathf.Clamp(averageStar, 1f, 3f);
			int dishGrade = RoundDishGrade(clampedStar);
			float ingredientPart = (clampedStar / 3f) * 60f;
			float skillPart = (Mathf.Clamp(skillLevel, 1, 10) / 10f) * 40f;

			// Penalti basi hanya aktif jika EnableFreshnessDecay = true
			if (KitchenItemInstance.EnableFreshnessDecay && freshness < 30f)
			{
				ingredientPart *= Mathf.Lerp(0.25f, 1f, freshness / 30f);
			}

			float total = Mathf.Clamp(ingredientPart + skillPart, 0f, 100f);
			return BuildResult(total, baseRecipePrice, dishGrade, false);
		}

		private DishQualityData BuildResult(float score, int basePrice, int dishGrade = 1, bool isBurned = false)
		{
			DishTasteTier tier = score < 20f ? DishTasteTier.KurangEnak
				: score <= 45f ? DishTasteTier.Biasa
				: score <= 75f ? DishTasteTier.Enak
				: DishTasteTier.Mantap;

			float mult = isBurned
				? 0.50f
				: GetGradePriceTolerance(dishGrade) * GetSkillPriceBonus(skillLevel);
			int fair = Mathf.Max(500, Mathf.RoundToInt((basePrice * mult) / 500f) * 500);

			return new DishQualityData { Score = score, Tier = tier, FairPrice = fair };
		}

		// --- 2. HITUNG REVIEW PELANGGAN (1 - 10) UNTUK StoreRatingManager ---
		public float CalculateReviewScore(DishQualityData dish, int sellingPrice, int dishGrade = 1)
		{
			// Nilai dasar rasa: 4.0 (Kurang Enak) sampai 9.6 (Mantap) pada skala 10 bintang
			float baseReview = Mathf.Lerp(4.0f, 9.6f, dish.Score / 100f);
			float ratio = sellingPrice / Mathf.Max(500f, (float)dish.FairPrice);

			float priceBonus = ratio <= 0.90f ? +1.5f
				: ratio <= 1.00f ? +0.6f
				: ratio <= 1.12f ? -0.6f
				: ratio <= 1.30f ? -1.8f
				: -3.6f; // Overpriced

			float gradeBonus = dishGrade >= 3 ? +1.0f : (dishGrade == 2 ? +0.5f : 0f);
			return Mathf.Clamp(baseReview + priceBonus + gradeBonus, 1f, 10f);
		}

		// --- 3. PROGRESI SKILL & BERGURU ---
		public void AddCookExp(int bonus = 0)
		{
			if (IsMaxLevel) return;
			int gained = expPerCook + Mathf.Max(0, bonus);
			currentExp += gained;
			bool leveledUp = false;

			while (!IsMaxLevel && currentExp >= ExpNeeded)
			{
				currentExp -= ExpNeeded;
				skillLevel++;
				leveledUp = true;
			}

			if (IsMaxLevel) currentExp = 0;

			Vector3? feedbackPos = ResolveSkillFeedbackWorldPos();
			if (feedbackPos.HasValue)
			{
				Vector3 p = feedbackPos.Value;
				WorldFloatingText.Spawn(p + Vector3.up * 2.15f, $"+{gained} EXP", new Color(0.45f, 0.84f, 1.0f), 1.05f, 0.96f);
				if (leveledUp)
				{
					WorldFloatingText.Spawn(p + Vector3.up * 2.65f, $"Skill Masak Lv.{skillLevel}!", new Color(1f, 0.86f, 0.18f), 1.35f, 1.24f);
				}
			}

			if (leveledUp)
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.upgradeChime);
			}

			OnSkillUpdated?.Invoke();
		}

		private static Vector3? ResolveSkillFeedbackWorldPos()
		{
			if (PersistentPlayer.Instance != null)
			{
				return PersistentPlayer.Instance.transform.position;
			}

			PlayerCarryInteractor player = FindAnyObjectByType<PlayerCarryInteractor>();
			return player != null ? player.transform.position : (Vector3?)null;
		}

		public bool TryBerguru(int playerMoney, int cost, int expGain, out int moneyAfter)
		{
			moneyAfter = playerMoney;
			if (IsMaxLevel || playerMoney < cost) return false;

			moneyAfter = playerMoney - cost;
			AddCookExp(expGain - expPerCook); // Total tambahan = expGain
			return true;
		}

		// --- 4. ATUR HARGA MENU ---
		public void SetMenuPrice(string recipeId, int price)
		{
			if (string.IsNullOrEmpty(recipeId)) return;
			int clamped = Mathf.Max(500, price);
			_menuPrices[recipeId] = clamped;

			if (!_isSyncingFromSession && GameSessionManager.Instance != null)
			{
				GameSessionManager.Instance.SetMenuPrice(recipeId, clamped);
			}
		}

		public void SyncMenuPriceFromSession(string recipeId, int price)
		{
			if (string.IsNullOrEmpty(recipeId)) return;
			_isSyncingFromSession = true;
			_menuPrices[recipeId] = Mathf.Max(500, price);
			_isSyncingFromSession = false;
		}

		public int GetMenuPrice(string recipeId, int defaultPrice)
		{
			if (!string.IsNullOrEmpty(recipeId))
			{
				if (GameSessionManager.Instance != null && GameSessionManager.Instance.TryGetMenuPrice(recipeId, out int sessionPrice))
				{
					_menuPrices[recipeId] = sessionPrice;
					return sessionPrice;
				}
				if (_menuPrices.TryGetValue(recipeId, out int custom))
				{
					return custom;
				}
			}
			return defaultPrice;
		}

		public void SetSkillProgress(int level, int exp = 0)
		{
			skillLevel = Mathf.Clamp(level, 1, 10);
			currentExp = IsMaxLevel ? 0 : Mathf.Max(0, exp);
			OnSkillUpdated?.Invoke();
		}

		public Dictionary<string, int> GetCustomMenuPricesSnapshot()
		{
			return new Dictionary<string, int>(_menuPrices);
		}
		// --- 5. ANTREAN BINTANG TAS BELANJA (STATIC AGAR TAHAN PINDAH SCENE) ---
		private static readonly Dictionary<string, Queue<IngredientStar>> _bagStars =
			new Dictionary<string, Queue<IngredientStar>>();

		public static void RecordBagStar(string ingredientId, IngredientStar star)
		{
			if (string.IsNullOrEmpty(ingredientId)) return;
			if (!_bagStars.TryGetValue(ingredientId, out var q))
			{
				q = new Queue<IngredientStar>();
				_bagStars[ingredientId] = q;
			}
			q.Enqueue(star);
		}

		public static IngredientStar PopBagStar(string ingredientId)
		{
			if (!string.IsNullOrEmpty(ingredientId) &&
				_bagStars.TryGetValue(ingredientId, out var q) && q.Count > 0)
			{
				return q.Dequeue();
			}
			return IngredientStar.Biasa;
		}
		public static float GetAverageStockStarForRecipe(RecipeDefinition recipe, KitchenStockManager stockOverride = null)
		{
			return TryGetAverageStockStarForRecipe(recipe, stockOverride, out float avg) ? avg : 1f;
		}

		public static bool TryGetAverageStockStarForRecipe(
			RecipeDefinition recipe,
			KitchenStockManager stockOverride,
			out float averageStar)
		{
			averageStar = 1f;
			if (recipe == null) return false;
			KitchenStockManager stock = stockOverride != null ? stockOverride : FindAnyObjectByType<KitchenStockManager>();
			GameSessionManager session = GameSessionManager.Instance;

			float sum = 0f;
			int count = 0;

			var reqs = recipe.RequiredIngredients;
			if (reqs != null && reqs.Count > 0)
			{
				for (int i = 0; i < reqs.Count; i++)
				{
					var req = reqs[i];
					if (req == null || req.Ingredient == null) continue;
					if (TryGetIngredientStockAvgStar(req.Ingredient, stock, session, out float star))
					{
						sum += star;
						count++;
					}
				}
			}
			else if (recipe.RequiredIngredient != null)
			{
				if (TryGetIngredientStockAvgStar(recipe.RequiredIngredient, stock, session, out float star))
				{
					sum += star;
					count++;
				}
			}

			if (count == 0) return false;
			averageStar = Mathf.Clamp(sum / count, 1f, 3f);
			return true;
		}

		private static int GetStockQty(KitchenStockManager stock, string containerId, string ingredientId)
		{
			var map = stock != null ? stock.GetRawStockMap(containerId) : null;
			return map != null && map.TryGetValue(ingredientId, out int qty) ? qty : 0;
		}

		private static bool TryGetIngredientStockAvgStar(
			IngredientDefinition ing,
			KitchenStockManager stock,
			GameSessionManager session,
			out float avgStar)
		{
			avgStar = 1f;
			if (ing == null || string.IsNullOrEmpty(ing.IngredientId)) return false;

			string id = ing.IngredientId;
			if (stock != null)
			{
				string containerId = ing.PreferredContainerId;
				int qty = GetStockQty(stock, containerId, id);
				if (qty > 0)
				{
					stock.GetStarCounts(containerId, id, qty, out int g1, out int g2, out int g3);
					int total = g1 + g2 + g3;
					if (total > 0)
					{
						avgStar = (g1 * 1f + g2 * 2f + g3 * 3f) / total;
						return true;
					}
				}

				// Jika nasi belum dimasak di chiller, fallback ke stok beras di pantry
				if (string.Equals(id, "nasi_raw", StringComparison.OrdinalIgnoreCase))
				{
					int berasQty = GetStockQty(stock, "pantry", "beras_raw");
					if (berasQty > 0)
					{
						stock.GetStarCounts("pantry", "beras_raw", berasQty, out int b1, out int b2, out int b3);
						int bTotal = b1 + b2 + b3;
						if (bTotal > 0)
						{
							avgStar = (b1 * 1f + b2 * 2f + b3 * 3f) / bTotal;
							return true;
						}
					}
				}
				return false;
			}

			if (session != null)
			{
				if (session.TryGetIngredientAverageStar(id, out avgStar))
				{
					return true;
				}
				if (string.Equals(id, "nasi_raw", StringComparison.OrdinalIgnoreCase) &&
					session.TryGetIngredientAverageStar("beras_raw", out avgStar))
				{
					return true;
				}
			}

			return false;
		}

		public static float EvaluatePriceDemandChance(
			int sellPrice,
			RecipeDefinition recipe,
			int skillLv,
			float stockAverageStar,
			out float standardPrice,
			out float ratio)
		{
			if (recipe == null)
			{
				standardPrice = 1000f;
				ratio = 1f;
				return 1f;
			}

			int grade = RoundDishGrade(stockAverageStar);
			float mult = GetGradePriceTolerance(grade) * GetSkillPriceBonus(skillLv);
			standardPrice = Mathf.Max(500f, recipe.SellPrice * mult);
			ratio = sellPrice / standardPrice;

			if (ratio <= 1.00f) return 1.0f;
			if (ratio <= 1.12f) return Mathf.Lerp(1.00f, 0.72f, (ratio - 1.00f) / 0.12f);
			if (ratio <= 1.30f) return Mathf.Lerp(0.72f, 0.35f, (ratio - 1.12f) / 0.18f);
			if (ratio <= 1.55f) return Mathf.Lerp(0.35f, 0.05f, (ratio - 1.30f) / 0.25f);
			return 0f;
		}

		public static string FormatPriceStatusLabel(float ratio, float chance, out Color statusColor)
		{
			if (chance <= 0.001f)
			{
				statusColor = new Color32(196, 48, 42, 255);
				return "KEMAHALAN! (0 Pelanggan)";
			}
			if (chance < 0.35f)
			{
				statusColor = new Color32(204, 88, 28, 255);
				return $"Sepi Banget ({Mathf.RoundToInt(chance * 100f)}%)";
			}
			if (chance < 0.72f)
			{
				statusColor = new Color32(184, 114, 18, 255);
				return $"Sepi ({Mathf.RoundToInt(chance * 100f)}%)";
			}
			if (chance < 0.999f)
			{
				statusColor = new Color32(162, 128, 22, 255);
				return $"Mulai Sepi ({Mathf.RoundToInt(chance * 100f)}%)";
			}
			if (ratio <= 0.90f)
			{
				statusColor = new Color32(34, 138, 66, 255);
				return "Murah (Sangat Ramai)";
			}

			statusColor = new Color32(58, 132, 68, 255);
			return "Harga Pas (Ramai)";
		}

		/// <summary>
		/// Peluang (0.0 - 1.0) calon pelanggan jadi masuk warung berdasarkan harga jual vs harga wajar.
		/// Tanpa toleransi gratis >1.0x: begitu lewat patokan wajar langsung mulai sepi.
		/// </summary>
		public float GetPriceDemandChance(RecipeDefinition recipe)
		{
			float avgStar = GetAverageStockStarForRecipe(recipe);
			return GetPriceDemandChance(recipe, avgStar);
		}

		public float GetPriceDemandChance(RecipeDefinition recipe, float stockAverageStar)
		{
			if (recipe == null) return 1f;
			int sellPrice = GetMenuPrice(recipe.RecipeId, recipe.SellPrice);
			return EvaluatePriceDemandChance(sellPrice, recipe, skillLevel, stockAverageStar, out _, out _);
		}

		public string GetPriceStatusLabel(RecipeDefinition recipe, out Color statusColor)
		{
			float avgStar = GetAverageStockStarForRecipe(recipe);
			return GetPriceStatusLabel(recipe, avgStar, out statusColor);
		}

		public string GetPriceStatusLabel(RecipeDefinition recipe, float stockAverageStar, out Color statusColor)
		{
			int sellPrice = recipe != null ? GetMenuPrice(recipe.RecipeId, recipe.SellPrice) : 0;
			float chance = EvaluatePriceDemandChance(sellPrice, recipe, skillLevel, stockAverageStar, out _, out float ratio);
			return FormatPriceStatusLabel(ratio, chance, out statusColor);
		}
	}
}