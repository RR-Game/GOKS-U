using UnityEngine;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Shared visual display for a KitchenItemInstance in player hands or on a station.
	/// Menampilkan prefab 3D jika tersedia di RecipeDefinition / IngredientDefinition,
	/// atau otomatis fallback ke placeholder box berwarna jika prefab belum diisi.
	/// </summary>
	public class CarryItemVisual : MonoBehaviour
	{
		private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
		private static readonly int ColorId = Shader.PropertyToID("_Color");

		[SerializeField] private GameObject visualRoot;
		[SerializeField] private Renderer itemRenderer;
		[SerializeField] private GameObject plateVisual;
		[SerializeField] private Vector3 modelLocalOffset = Vector3.zero;
		[SerializeField] private Vector3 modelLocalScale = Vector3.one;
		
		// Tambahkan di deklarasi field CarryItemVisual:
		[Tooltip("Centang khusus pada ItemDisplay milik WokCookingStation agar menampilkan model tanpa piring.")]
		[SerializeField] private bool useWokVisual;

		private MaterialPropertyBlock _propBlock;
		private GameObject _currentPrefabSource;
		private GameObject _spawnedModel;

		private void Awake()
		{
			_propBlock = new MaterialPropertyBlock();
			Refresh(null);
		}

		public void Configure(GameObject root, Renderer foodRenderer, GameObject plate = null)
		{
			visualRoot = root;
			itemRenderer = foodRenderer;
			plateVisual = plate;
			if (_propBlock == null)
			{
				_propBlock = new MaterialPropertyBlock();
			}

			Refresh(null);
		}

		public void Refresh(KitchenItemInstance item)
		{
			bool visible = item != null;
			if (visualRoot != null)
			{
				visualRoot.SetActive(visible);
			}

			if (!visible)
			{
				if (_spawnedModel != null)
				{
					_spawnedModel.SetActive(false);
				}
				return;
			}

			GameObject prefab = ResolvePrefab(item);

			if (prefab != null)
			{
				// Sembunyikan box & piring placeholder lama
				if (itemRenderer != null) itemRenderer.gameObject.SetActive(false);
				if (plateVisual != null) plateVisual.SetActive(false);

				ShowModelPrefab(prefab);
				return;
			}

			// Fallback ke box placeholder berwarna jika prefab belum dipasang
			if (_spawnedModel != null)
			{
				_spawnedModel.SetActive(false);
			}

			if (itemRenderer != null)
			{
				itemRenderer.gameObject.SetActive(true);
				if (_propBlock == null)
				{
					_propBlock = new MaterialPropertyBlock();
				}

				Color c = item.DisplayColor;
				itemRenderer.GetPropertyBlock(_propBlock);
				_propBlock.SetColor(BaseColorId, c);
				_propBlock.SetColor(ColorId, c);
				itemRenderer.SetPropertyBlock(_propBlock);
			}

			if (plateVisual != null)
			{
				plateVisual.SetActive(item.State != KitchenItemState.Raw);
			}
		}

		private GameObject ResolvePrefab(KitchenItemInstance item)
		{
			if (item == null) return null;

			if (item.Recipe != null)
			{
				if (item.State == KitchenItemState.Burned)
				{
					if (useWokVisual && item.Recipe.BurnedWokDishPrefab != null)
					{
						return item.Recipe.BurnedWokDishPrefab;
					}

					return item.Recipe.BurnedDishPrefab;
				}

				// Jika visual ini milik WokCookingStation, tampilkan model tanpa piring (Raw & Cooked di atas wok)
				if (useWokVisual && item.Recipe.WokDishPrefab != null)
				{
					return item.Recipe.WokDishPrefab;
				}

				return item.State == KitchenItemState.Cooked
					? item.Recipe.CookedDishPrefab
					: item.Recipe.RawDishPrefab;
			}

			return item.Ingredient != null ? item.Ingredient.ItemPrefab : null;
		}
		
		private void ShowModelPrefab(GameObject prefab)
		{
			if (_currentPrefabSource != prefab || _spawnedModel == null)
			{
				if (_spawnedModel != null)
				{
					Destroy(_spawnedModel);
				}

				Transform parent = visualRoot != null ? visualRoot.transform : transform;
				_spawnedModel = Instantiate(prefab, parent);
				_spawnedModel.name = prefab.name + "_Visual";
				_spawnedModel.transform.localPosition = modelLocalOffset;
				_spawnedModel.transform.localRotation = Quaternion.identity;
				_spawnedModel.transform.localScale = modelLocalScale;

				// Matikan collider pada model 3D agar tidak bentrok dengan CharacterController / raycast
				Collider[] cols = _spawnedModel.GetComponentsInChildren<Collider>(true);
				for (int i = 0; i < cols.Length; i++)
				{
					cols[i].enabled = false;
				}

				_currentPrefabSource = prefab;
			}

			_spawnedModel.SetActive(true);
		}
	}
}