using UnityEngine;

namespace IsometricMobile.Kitchen
{
	public enum EquipmentVisualSource
	{
		Stove,
		RiceCooker,
		Chiller,
		Pantry
	}

	/// <summary>
	/// Menukar GameObject / model 3D secara otomatis sesuai level upgrade alat.
	/// Aman terhadap urutan Start() karena otomatis retry bind sampai manager tersedia.
	/// </summary>
	public class EquipmentLevelVisual : MonoBehaviour
	{
		[SerializeField] private EquipmentVisualSource sourceType;
		[SerializeField] private GameObject[] levelModels;
		[Tooltip("Opsional: objek tambahan yang baru aktif di level tertinggi (misal tungku ke-2 saat Kompor Lv 3).")]
		[SerializeField] private GameObject[] extraObjectsAtMaxLevel;

		private MenuProgressionManager _menu;
		private RiceCookerStation _riceCooker;
		private KitchenStockManager _stock;
		private bool _subscribed;

		private void Start()
		{
			TryBindAndSubscribe();
			ApplyVisual();
		}

		private void Update()
		{
			// Jika manager dibuat dinamis oleh KioskUiBootstrap setelah Start(), bind otomatis di frame berikutnya.
			if (!_subscribed)
			{
				if (TryBindAndSubscribe())
				{
					ApplyVisual();
				}
			}
		}

		private void OnDestroy()
		{
			if (_menu != null) _menu.OnMenuChanged -= ApplyVisual;
			if (_riceCooker != null) _riceCooker.OnCookerChanged -= ApplyVisual;
			if (_stock != null) _stock.OnStockChanged -= ApplyVisual;
		}

		private bool TryBindAndSubscribe()
		{
			switch (sourceType)
			{
			case EquipmentVisualSource.Stove:
				if (_menu == null) _menu = FindAnyObjectByType<MenuProgressionManager>();
				if (_menu == null) return false;
				_menu.OnMenuChanged -= ApplyVisual;
				_menu.OnMenuChanged += ApplyVisual;
				_subscribed = true;
				return true;

			case EquipmentVisualSource.RiceCooker:
				if (_riceCooker == null) _riceCooker = GetComponent<RiceCookerStation>() ?? FindAnyObjectByType<RiceCookerStation>();
				if (_riceCooker == null) return false;
				_riceCooker.OnCookerChanged -= ApplyVisual;
				_riceCooker.OnCookerChanged += ApplyVisual;
				_subscribed = true;
				return true;

			case EquipmentVisualSource.Chiller:
			case EquipmentVisualSource.Pantry:
				if (_stock == null) _stock = FindAnyObjectByType<KitchenStockManager>();
				if (_stock == null) return false;
				_stock.OnStockChanged -= ApplyVisual;
				_stock.OnStockChanged += ApplyVisual;
				_subscribed = true;
				return true;

			default:
				return false;
			}
		}

		public void ApplyVisual()
		{
			int level = GetCurrentLevel();
			int maxLevel = levelModels != null && levelModels.Length > 0 ? levelModels.Length : 1;
			int activeIndex = Mathf.Clamp(level - 1, 0, maxLevel - 1);

			if (levelModels != null)
			{
				for (int i = 0; i < levelModels.Length; i++)
				{
					if (levelModels[i] != null)
					{
						levelModels[i].SetActive(i == activeIndex);
					}
				}
			}

			if (extraObjectsAtMaxLevel != null)
			{
				bool isMax = level >= maxLevel;
				for (int i = 0; i < extraObjectsAtMaxLevel.Length; i++)
				{
					if (extraObjectsAtMaxLevel[i] != null)
					{
						extraObjectsAtMaxLevel[i].SetActive(isMax);
					}
				}
			}
		}

		private int GetCurrentLevel()
		{
			switch (sourceType)
			{
			case EquipmentVisualSource.Stove:
				return _menu != null ? _menu.StoveLevel : 1;
			case EquipmentVisualSource.RiceCooker:
				return _riceCooker != null ? _riceCooker.CookerLevel : 1;
			case EquipmentVisualSource.Chiller:
				return _stock != null ? _stock.GetLevel("chiller") : 1;
			case EquipmentVisualSource.Pantry:
				return _stock != null ? _stock.GetLevel("pantry") : 1;
			default:
				return 1;
			}
		}
	}
}