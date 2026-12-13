using System.Collections.Generic;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Mengelola grid lantai dapur (default 1 tile = 0.80 m), cek tabrakan footprint,
	/// cek ruang upgrade (1x1 -> 2x1), dan menampilkan garis grid tipis saat Edit Mode.
	/// </summary>
	public class KitchenGridManager : MonoBehaviour
	{
		[Header("Konfigurasi Grid")]
		[SerializeField, Min(0.2f)] private float tileSize = 0.80f;
		[SerializeField, Min(2)] private int gridWidth = 10;
		[SerializeField, Min(2)] private int gridHeight = 10;
		[SerializeField] private Vector3 gridOriginWorld = new Vector3(-4f, 0f, -4f);

		[Header("Visual Grid Edit Mode")]
		[SerializeField] private Color gridLineColor = new Color(1f, 1f, 1f, 0.35f);
		[SerializeField] private float gridLineWidth = 0.02f;

		private PlaceableEquipment[,] _cells;
		private GameObject _gridVisualRoot;

		public float TileSize => tileSize;
		public int GridWidth => gridWidth;
		public int GridHeight => gridHeight;

		private void Awake()
		{
			_cells = new PlaceableEquipment[gridWidth, gridHeight];
			BuildGridLines();
			SetGridVisible(false);
		}

		/// <summary>Tile index dari posisi world (floor). Untuk snap presisi, gunakan SnapWorldToGridOriginForSize.</summary>
		public Vector2Int WorldToGrid(Vector3 worldPos)
		{
			Vector3 local = worldPos - gridOriginWorld;
			int gx = Mathf.FloorToInt(local.x / tileSize);
			int gz = Mathf.FloorToInt(local.z / tileSize);
			return new Vector2Int(gx, gz);
		}

		/// <summary>Pusat world dari satu cell grid (gx,gz).</summary>
		public Vector3 GetGridCellCenterWorld(int gx, int gz)
		{
			float cx = gridOriginWorld.x + (gx + 0.5f) * tileSize;
			float cz = gridOriginWorld.z + (gz + 0.5f) * tileSize;
			return new Vector3(cx, gridOriginWorld.y, cz);
		}

		/// <summary>
		/// Snap posisi world ke origin grid terdekat agar footprint (size) menempati tile dengan presisi.
		/// Lebih mudah dipakai pemain daripada WorldToGrid mentah.
		/// </summary>
		public Vector2Int SnapWorldToGridOriginForSize(Vector3 worldPos, Vector2Int size)
		{
			Vector3 local = worldPos - gridOriginWorld;
			// Pusat footprint yang diinginkan berada di sekitar local.xz; cari origin sehingga center paling dekat.
			float centerX = local.x;
			float centerZ = local.z;
			float originXf = (centerX / tileSize) - (size.x * 0.5f);
			float originZf = (centerZ / tileSize) - (size.y * 0.5f);
			int ox = Mathf.RoundToInt(originXf);
			int oz = Mathf.RoundToInt(originZf);
			ox = Mathf.Clamp(ox, 0, Mathf.Max(0, gridWidth - size.x));
			oz = Mathf.Clamp(oz, 0, Mathf.Max(0, gridHeight - size.y));
			return new Vector2Int(ox, oz);
		}

		/// <summary>Mengembalikan titik tengah world-space untuk footprint berukuran size mulai dari origin.</summary>
		public Vector3 GridToWorldCenter(Vector2Int origin, Vector2Int size)
		{
			float cx = gridOriginWorld.x + (origin.x + size.x * 0.5f) * tileSize;
			float cz = gridOriginWorld.z + (origin.y + size.y * 0.5f) * tileSize;
			return new Vector3(cx, gridOriginWorld.y, cz);
		}

		public bool IsInsideBounds(Vector2Int origin, Vector2Int size)
		{
			return origin.x >= 0
				&& origin.y >= 0
				&& origin.x + size.x <= gridWidth
				&& origin.y + size.y <= gridHeight;
		}

		public bool CanPlace(Vector2Int origin, Vector2Int size, PlaceableEquipment ignore = null)
		{
			if (_cells == null || !IsInsideBounds(origin, size))
			{
				return false;
			}

			// 1) Cek langsung terhadap SEMUA PlaceableEquipment aktif di scene berdasarkan posisi & ukuran grid-nya
			//    (tetap akurat walaupun ada alat yang belum sempat Register ke _cells)
			PlaceableEquipment[] allEquipments = FindObjectsByType<PlaceableEquipment>(FindObjectsSortMode.None);
			for (int i = 0; i < allEquipments.Length; i++)
			{
				PlaceableEquipment other = allEquipments[i];
				if (other == null || other == ignore || !other.isActiveAndEnabled) continue;

				// Abaikan objek di luar area lantai grid (misal CustomerSpawn / CustomerExit)
				Vector3 localPos = other.transform.position - gridOriginWorld;
				if (localPos.x < -tileSize || localPos.z < -tileSize ||
					localPos.x > (gridWidth + 1) * tileSize || localPos.z > (gridHeight + 1) * tileSize)
				{
					continue;
				}

				Vector2Int otherSize = other.CurrentSize;
				Vector2Int otherOrigin = SnapWorldToGridOriginForSize(other.transform.position, otherSize);

				bool overlapX = origin.x < otherOrigin.x + otherSize.x && origin.x + size.x > otherOrigin.x;
				bool overlapY = origin.y < otherOrigin.y + otherSize.y && origin.y + size.y > otherOrigin.y;
				if (overlapX && overlapY)
				{
					return false;
				}
			}

			// 2) Cek tabrakan fisik (OverlapBox) terhadap meja/halangan lain yang tidak punya PlaceableEquipment
			Vector3 worldCenter = GridToWorldCenter(origin, size);
			Vector3 boxCenter = new Vector3(worldCenter.x, gridOriginWorld.y + 0.65f, worldCenter.z);
			Vector3 halfExtents = new Vector3(size.x * tileSize * 0.45f, 0.45f, size.y * tileSize * 0.45f);

			Collider[] hits = Physics.OverlapBox(boxCenter, halfExtents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
			for (int i = 0; i < hits.Length; i++)
			{
				Collider col = hits[i];
				if (col == null) continue;
				if (ignore != null && col.transform.IsChildOf(ignore.transform)) continue;
				if (col.bounds.max.y <= gridOriginWorld.y + 0.08f) continue; // Abaikan lantai
				if (col.GetComponentInParent<IsometricCharacterController>() != null) continue; // Abaikan player
				return false;
			}

			return true;
		}

		public void Register(PlaceableEquipment eq)
		{
			if (eq == null || _cells == null) return;
			Unregister(eq);

			Vector2Int origin = eq.GridOrigin;
			Vector2Int size = eq.CurrentSize;
			if (!IsInsideBounds(origin, size)) return;

			for (int x = origin.x; x < origin.x + size.x; x++)
			{
				for (int y = origin.y; y < origin.y + size.y; y++)
				{
					_cells[x, y] = eq;
				}
			}
		}

		public void Unregister(PlaceableEquipment eq)
		{
			if (eq == null || _cells == null) return;

			for (int x = 0; x < gridWidth; x++)
			{
				for (int y = 0; y < gridHeight; y++)
				{
					if (_cells[x, y] == eq)
					{
						_cells[x, y] = null;
					}
				}
			}
		}

		public void ClearAllRegistrations()
		{
			if (_cells == null) return;
			for (int x = 0; x < gridWidth; x++)
			{
				for (int y = 0; y < gridHeight; y++)
				{
					_cells[x, y] = null;
				}
			}
		}

		/// <summary>Menerapkan ulang layout Edit Mode tersimpan dan mendaftarkannya ke grid.</summary>
		public void RestoreEquipmentLayouts(List<EquipmentLayoutData> layouts)
		{
			if (layouts == null || layouts.Count == 0) return;

			Dictionary<string, EquipmentLayoutData> map = new Dictionary<string, EquipmentLayoutData>();
			for (int i = 0; i < layouts.Count; i++)
			{
				EquipmentLayoutData d = layouts[i];
				if (d != null && !string.IsNullOrEmpty(d.equipmentId))
				{
					map[d.equipmentId] = d;
				}
			}

			ClearAllRegistrations();

			PlaceableEquipment[] allEquipments = FindObjectsByType<PlaceableEquipment>(FindObjectsSortMode.None);
			for (int i = 0; i < allEquipments.Length; i++)
			{
				PlaceableEquipment eq = allEquipments[i];
				if (eq == null || !eq.isActiveAndEnabled) continue;

				if (map.TryGetValue(eq.EquipmentSaveId, out EquipmentLayoutData saved))
				{
					eq.RestoreGridPlacement(new Vector2Int(saved.gridOriginX, saved.gridOriginY), saved.rotationSteps, this);
				}
				else
				{
					Register(eq);
				}
			}
		}

		/// <summary>Dipanggil sebelum Upgrade: memastikan tile tambahan untuk ukuran level baru masih kosong.</summary>
		public bool CanExpandForUpgrade(PlaceableEquipment eq, int nextLevel)
		{
			if (eq == null) return true;
			Vector2Int nextSize = eq.GetSizeForLevel(nextLevel, eq.RotationSteps);
			return CanPlace(eq.GridOrigin, nextSize, ignore: eq);
		}

		public bool TryMove(PlaceableEquipment eq, Vector2Int newOrigin, int newRotationSteps)
		{
			if (eq == null) return false;
			Vector2Int size = eq.GetSizeForLevel(eq.CurrentLevel, newRotationSteps);
			if (!CanPlace(newOrigin, size, ignore: eq))
			{
				return false;
			}

			Unregister(eq);
			eq.SetGridPlacement(newOrigin, newRotationSteps, this);
			Register(eq);
			return true;
		}

		public void SetGridVisible(bool visible)
		{
			if (_gridVisualRoot != null)
			{
				_gridVisualRoot.SetActive(visible);
			}
		}

		private void BuildGridLines()
		{
			_gridVisualRoot = new GameObject("GridOverlayLines");
			_gridVisualRoot.transform.SetParent(transform, false);

			Material lineMat = new Material(Shader.Find("Sprites/Default"));
			float y = gridOriginWorld.y + 0.05f;

			for (int x = 0; x <= gridWidth; x++)
			{
				float wx = gridOriginWorld.x + x * tileSize;
				CreateLine(_gridVisualRoot.transform, lineMat,
					new Vector3(wx, y, gridOriginWorld.z),
					new Vector3(wx, y, gridOriginWorld.z + gridHeight * tileSize));
			}

			for (int z = 0; z <= gridHeight; z++)
			{
				float wz = gridOriginWorld.z + z * tileSize;
				CreateLine(_gridVisualRoot.transform, lineMat,
					new Vector3(gridOriginWorld.x, y, wz),
					new Vector3(gridOriginWorld.x + gridWidth * tileSize, y, wz));
			}
		}

		private void CreateLine(Transform parent, Material mat, Vector3 a, Vector3 b)
		{
			GameObject go = new GameObject("Line");
			go.transform.SetParent(parent, false);
			LineRenderer lr = go.AddComponent<LineRenderer>();
			lr.material = mat;
			lr.startColor = gridLineColor;
			lr.endColor = gridLineColor;
			lr.startWidth = gridLineWidth;
			lr.endWidth = gridLineWidth;
			lr.positionCount = 2;
			lr.useWorldSpace = true;
			lr.SetPosition(0, a);
			lr.SetPosition(1, b);
			lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			lr.receiveShadows = false;
		}

		private void OnDrawGizmosSelected()
		{
			Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.6f);
			float y = gridOriginWorld.y + 0.06f;
			for (int x = 0; x <= gridWidth; x++)
			{
				float wx = gridOriginWorld.x + x * tileSize;
				Gizmos.DrawLine(new Vector3(wx, y, gridOriginWorld.z), new Vector3(wx, y, gridOriginWorld.z + gridHeight * tileSize));
			}
			for (int z = 0; z <= gridHeight; z++)
			{
				float wz = gridOriginWorld.z + z * tileSize;
				Gizmos.DrawLine(new Vector3(gridOriginWorld.x, y, wz), new Vector3(gridOriginWorld.x + gridWidth * tileSize, y, wz));
			}
		}
	}
}