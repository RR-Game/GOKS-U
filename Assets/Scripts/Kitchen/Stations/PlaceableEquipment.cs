using UnityEngine;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Menyimpan posisi grid, rotasi (kelipatan 90°), dan ukuran tile per level untuk setiap alat dapur.
	/// Contoh Chiller/Kompor: Level 1 = (1,1), Level 2 = (1,1), Level 3 = (2,1).
	/// </summary>
	public class PlaceableEquipment : MonoBehaviour
	{
		[Header("Identitas & Ukuran per Level")]
		[SerializeField] private string displayName = "Alat Dapur";
		[SerializeField] private EquipmentVisualSource equipmentSource = EquipmentVisualSource.Chiller;
		[SerializeField] private Vector2Int[] footprintPerLevel = { new Vector2Int(1, 1), new Vector2Int(1, 1), new Vector2Int(2, 1) };
		[SerializeField] private bool autoSnapOnStart = true;

		[Header("Collider (Opsional: otomatis menyesuaikan ukuran tile)")]
		[SerializeField] private BoxCollider mainCollider;
		[SerializeField] private float colliderHeight = 1.4f;

		private KitchenGridManager _grid;
		private MenuProgressionManager _menu;
		private RiceCookerStation _cooker;
		private KitchenStockManager _stock;

		public string DisplayName => displayName;
		public string EquipmentSaveId => gameObject.name;
		public EquipmentVisualSource EquipmentSource => equipmentSource;
		public Vector2Int GridOrigin { get; private set; }
		public int RotationSteps { get; private set; } // 0=0°, 1=90°, 2=180°, 3=270°

		public int CurrentLevel
		{
			get
			{
				switch (equipmentSource)
				{
				case EquipmentVisualSource.Stove:
					return _menu != null ? _menu.StoveLevel : 1;
				case EquipmentVisualSource.RiceCooker:
					return _cooker != null ? _cooker.CookerLevel : 1;
				case EquipmentVisualSource.Chiller:
					return _stock != null ? _stock.GetLevel("chiller") : 1;
				case EquipmentVisualSource.Pantry:
					return _stock != null ? _stock.GetLevel("pantry") : 1;
				default:
					return 1;
				}
			}
		}

		public Vector2Int CurrentSize => GetSizeForLevel(CurrentLevel, RotationSteps);

		private void Start()
		{
			_grid = FindAnyObjectByType<KitchenGridManager>();
			_menu = FindAnyObjectByType<MenuProgressionManager>();
			_cooker = GetComponent<RiceCookerStation>() ?? FindAnyObjectByType<RiceCookerStation>();
			_stock = FindAnyObjectByType<KitchenStockManager>();

			if (mainCollider == null)
			{
				mainCollider = GetComponent<BoxCollider>();
			}

			RotationSteps = Mathf.RoundToInt(transform.eulerAngles.y / 90f) & 3;

			if (_grid != null)
			{
				Vector2Int size = CurrentSize;
				GridOrigin = _grid.SnapWorldToGridOriginForSize(transform.position, size);

				if (autoSnapOnStart)
				{
					SetGridPlacement(GridOrigin, RotationSteps, _grid);
				}
				else
				{
					_grid.Register(this);
				}
			}
		}

		private void OnDestroy()
		{
			if (_grid != null) _grid.Unregister(this);
		}

		public Vector2Int GetSizeForLevel(int level, int rotSteps)
		{
			Vector2Int raw = new Vector2Int(1, 1);
			if (footprintPerLevel != null && footprintPerLevel.Length > 0)
			{
				int idx = Mathf.Clamp(level - 1, 0, footprintPerLevel.Length - 1);
				raw = new Vector2Int(Mathf.Max(1, footprintPerLevel[idx].x), Mathf.Max(1, footprintPerLevel[idx].y));
			}

			// Jika diputar 90° atau 270°, tukar lebar (X) dan kedalaman (Y)
			return (rotSteps & 1) == 1 ? new Vector2Int(raw.y, raw.x) : raw;
		}

		public void SetGridPlacement(Vector2Int origin, int rotSteps, KitchenGridManager grid)
		{
			GridOrigin = origin;
			RotationSteps = rotSteps & 3;
			Vector2Int size = CurrentSize;

			if (grid != null)
			{
				transform.position = grid.GridToWorldCenter(origin, size);
			}

			transform.rotation = Quaternion.Euler(0f, RotationSteps * 90f, 0f);
			SyncColliderSize(grid != null ? grid.TileSize : 0.80f);
		}

		/// <summary>Memulihkan posisi grid, rotasi, dan registrasi grid saat scene Kios dimuat.</summary>
		public void RestoreGridPlacement(Vector2Int origin, int rotSteps, KitchenGridManager grid)
		{
			if (grid != null) _grid = grid;
			SetGridPlacement(origin, rotSteps, _grid);
			_grid?.Register(this);
		}

		/// <summary>Panggil setelah upgrade berhasil agar tile baru & BoxCollider ikut membesar.</summary>
		public void RefreshAfterUpgrade()
		{
			if (_grid == null) _grid = FindAnyObjectByType<KitchenGridManager>();
			if (_grid == null) return;

			SetGridPlacement(GridOrigin, RotationSteps, _grid);
			_grid.Register(this);
		}

		private void SyncColliderSize(float tileSize)
		{
			if (mainCollider == null) return;
			Vector3 ls = transform.lossyScale;
			float absX = Mathf.Abs(ls.x) > 0.001f ? Mathf.Abs(ls.x) : 1f;
			float absY = Mathf.Abs(ls.y) > 0.001f ? Mathf.Abs(ls.y) : 1f;
			float absZ = Mathf.Abs(ls.z) > 0.001f ? Mathf.Abs(ls.z) : 1f;

			float worldHeight = Mathf.Max(1.4f, colliderHeight * absY);
			float localHeight = worldHeight / absY;

			Vector2Int raw = GetSizeForLevel(CurrentLevel, 0);
			mainCollider.size = new Vector3((raw.x * tileSize * 0.92f) / absX, localHeight, (raw.y * tileSize * 0.92f) / absZ);
			mainCollider.center = new Vector3(0f, localHeight * 0.5f, 0f);
		}
	}
}