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
		private readonly Dictionary<string, int> _menuPrices = new Dictionary<string, int>();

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

		// Versi presisi float: ★1+★2 = 1.5 (30%), ★2+★3 = 2.5 (50%)
		public DishQualityData EvaluateCookedDish(
			float averageStar,
			int baseRecipePrice,
			bool isBurned = false,
			float freshness = 100f)
		{
			if (isBurned)
			{
				return BuildResult(0f, baseRecipePrice);
			}

			float clampedStar = Mathf.Clamp(averageStar, 1f, 3f);
			float ingredientPart = (clampedStar / 3f) * 60f;
			float skillPart = (Mathf.Clamp(skillLevel, 1, 10) / 10f) * 40f;

			// Penalti basi hanya aktif jika EnableFreshnessDecay = true
			if (KitchenItemInstance.EnableFreshnessDecay && freshness < 30f)
			{
				ingredientPart *= Mathf.Lerp(0.25f, 1f, freshness / 30f);
			}

			float total = Mathf.Clamp(ingredientPart + skillPart, 0f, 100f);
			return BuildResult(total, baseRecipePrice);
		}
		private DishQualityData BuildResult(float score, int basePrice)
		{
			DishTasteTier tier = score < 20f ? DishTasteTier.KurangEnak
				: score <= 45f ? DishTasteTier.Biasa
				: score <= 75f ? DishTasteTier.Enak
				: DishTasteTier.Mantap;

			// Harga wajar dibulatkan kelipatan Rp500 (0.65x untuk Kurang Enak s.d. 1.5x untuk Mantap)
			float mult = Mathf.Lerp(0.65f, 1.5f, score / 100f);
			int fair = Mathf.Max(1000, Mathf.RoundToInt((basePrice * mult) / 500f) * 500);

			return new DishQualityData { Score = score, Tier = tier, FairPrice = fair };
		}

		// --- 2. HITUNG REVIEW PELANGGAN (1 - 10) UNTUK StoreRatingManager ---
		public float CalculateReviewScore(DishQualityData dish, int sellingPrice)
		{
			// Nilai dasar rasa: 4.0 (Kurang Enak) sampai 9.6 (Mantap) pada skala 10 bintang
			float baseReview = Mathf.Lerp(4.0f, 9.6f, dish.Score / 100f);
			float ratio = sellingPrice / Mathf.Max(500f, (float)dish.FairPrice);

			// Jika dijual murah/pas, masakan rendah pun tidak bikin reputasi minus
			float priceBonus = ratio <= 0.85f ? +2.0f
				: ratio <= 1.05f ? +0.6f
				: ratio <= 1.25f ? -1.4f
				: -3.6f; // Overpriced

			return Mathf.Clamp(baseReview + priceBonus, 1f, 10f);
		}

		// --- 3. PROGRESI SKILL & BERGURU ---
		public void AddCookExp(int bonus = 0)
		{
			if (IsMaxLevel) return;
			currentExp += expPerCook + Mathf.Max(0, bonus);

			while (!IsMaxLevel && currentExp >= ExpNeeded)
			{
				currentExp -= ExpNeeded;
				skillLevel++;
			}

			if (IsMaxLevel) currentExp = 0;
			OnSkillUpdated?.Invoke();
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
			_menuPrices[recipeId] = Mathf.Max(1000, price);
		}

		public int GetMenuPrice(string recipeId, int defaultPrice)
		{
			if (!string.IsNullOrEmpty(recipeId) && _menuPrices.TryGetValue(recipeId, out int custom))
				return custom;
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
		/// <summary>
		/// Peluang (0.0 - 1.0) calon pelanggan jadi masuk warung berdasarkan harga jual vs harga wajar.
		/// > 2.0x harga standar = 0% (tidak ada pelanggan yang mau datang sama sekali).
		/// </summary>
		public float GetPriceDemandChance(RecipeDefinition recipe)
		{
			if (recipe == null) return 1f;

			int sellPrice = GetMenuPrice(recipe.RecipeId, recipe.SellPrice);
			// Patokan harga wajar naik seiring level skill player (Lv 1: 1.0x, Lv 10: 1.45x)
			float skillAllowance = Mathf.Lerp(1.0f, 1.45f, (Mathf.Clamp(skillLevel, 1, 10) - 1f) / 9f);
			float standardPrice = Mathf.Max(1000f, recipe.SellPrice * skillAllowance);
			float ratio = sellPrice / standardPrice;

			if (ratio <= 1.15f) return 1.0f;                                        // Normal / Murah -> 100% ramai
			if (ratio <= 1.50f) return Mathf.Lerp(1.0f, 0.40f, (ratio - 1.15f) / 0.35f); // Agak sepi
			if (ratio <= 2.00f) return Mathf.Lerp(0.40f, 0.05f, (ratio - 1.50f) / 0.50f); // Sepi banget!
			return 0f;                                                              // > 2x harga standar -> 0 pelanggan!
		}

		public string GetPriceStatusLabel(RecipeDefinition recipe, out Color statusColor)
		{
			float chance = GetPriceDemandChance(recipe);
			if (chance <= 0.001f)
			{
				statusColor = new Color(1f, 0.32f, 0.32f);
				return "KEMAHALAN! (0 Pelanggan)";
			}
			if (chance < 0.35f)
			{
				statusColor = new Color(1f, 0.60f, 0.25f);
				return $"Sepi Banget ({Mathf.RoundToInt(chance * 100f)}%)";
			}
			if (chance < 0.85f)
			{
				statusColor = new Color(0.98f, 0.86f, 0.36f);
				return $"Agak Sepi ({Mathf.RoundToInt(chance * 100f)}%)";
			}
			statusColor = new Color(0.55f, 0.95f, 0.65f);
			return "Harga Pas (Ramai)";
		}
	}
}