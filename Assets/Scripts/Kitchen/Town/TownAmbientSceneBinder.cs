using IsometricMobile.Vehicles;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Komponen lokal di TownStreetScene.unity yang membuat Object Pool 3D kendaraan &amp; NPC,
	/// menyinkronkannya ke TownAmbientSimulationManager, serta melakukan distance culling (&gt;35m).
	/// </summary>
	public class TownAmbientSceneBinder : MonoBehaviour
	{
		private static readonly int IsWalkingHash = Animator.StringToHash("IsWalking");

		[Header("Vehicle Prefabs (0..5 Mobil, 6..13 Motor)")]
		[SerializeField] private GameObject[] vehiclePrefabs;
		[SerializeField] private int motorcycleStartIndex = 6;
		[SerializeField] private float vehicleScale = 1.25f;

		[Header("Pedestrian Prefab & 10 Indo Skins")]
		[SerializeField] private GameObject pedestrianPrefab;
		[SerializeField] private Material[] pedestrianSkinMaterials;
		[SerializeField] private float pedestrianScale = 1.0f;

		[Header("Culling & Performance")]
		[SerializeField] private float detailCullDistance = 35f;

		[Header("Generated Waypoint Routes")]
		[SerializeField] private AmbientWaypointRoute[] vehicleRoutes;
		[SerializeField] private AmbientWaypointRoute[] pedestrianRoutes;

		private Transform _runtimeRoot;
		private readonly GameObject[] _vehicleRoots = new GameObject[TownAmbientSimulationManager.MaxVehicles];
		private readonly VehicleWheelRigController[] _vehicleRigs = new VehicleWheelRigController[TownAmbientSimulationManager.MaxVehicles];
		private readonly GameObject[] _pedRoots = new GameObject[TownAmbientSimulationManager.MaxPedestrians];
		private readonly Animator[] _pedAnimators = new Animator[TownAmbientSimulationManager.MaxPedestrians];
		private readonly bool[] _pedLastWalking = new bool[TownAmbientSimulationManager.MaxPedestrians];

		private TownAmbientSimulationManager _sim;
		private Transform _playerTransform;
		private Camera _mainCamera;
		private float _retryBindTimer;

		public void ConfigureAssetsAndRoutes(
			GameObject[] vehicles,
			int motoStartIdx,
			GameObject npcPrefab,
			Material[] skins,
			AmbientWaypointRoute[] vRoutes,
			AmbientWaypointRoute[] pRoutes)
		{
			vehiclePrefabs = vehicles;
			motorcycleStartIndex = motoStartIdx;
			pedestrianPrefab = npcPrefab;
			pedestrianSkinMaterials = skins;
			vehicleRoutes = vRoutes;
			pedestrianRoutes = pRoutes;
		}

		private void Start()
		{
			_mainCamera = Camera.main;
			ResolvePlayerTransform();

			_sim = TownAmbientSimulationManager.GetOrCreate();
			_sim.ConfigureCatalogAndRoutes(
				vehicleRoutes,
				pedestrianRoutes,
				vehiclePrefabs != null ? vehiclePrefabs.Length : 1,
				motorcycleStartIndex,
				pedestrianSkinMaterials != null ? pedestrianSkinMaterials.Length : 1);
			_sim.SetTownSceneActive(true, _playerTransform);

			BuildPools();
			SyncAllVisuals();
		}

		private void OnDestroy()
		{
			if (_sim != null)
			{
				_sim.SetTownSceneActive(false, null);
			}
		}

		private void LateUpdate()
		{
			if (_sim == null) return;

			if (_playerTransform == null || _mainCamera == null || !_mainCamera.isActiveAndEnabled)
			{
				_retryBindTimer -= Time.unscaledDeltaTime;
				if (_retryBindTimer <= 0f)
				{
					_retryBindTimer = 0.75f;
					if (_playerTransform == null)
					{
						ResolvePlayerTransform();
						if (_playerTransform != null)
						{
							_sim.SetPlayerTransform(_playerTransform);
						}
					}
					if (_mainCamera == null || !_mainCamera.isActiveAndEnabled)
					{
						_mainCamera = Camera.main;
					}
				}
			}

			SyncAllVisuals();
		}

		private void ResolvePlayerTransform()
		{
			if (PersistentPlayer.Instance != null)
			{
				_playerTransform = PersistentPlayer.Instance.transform;
				return;
			}

			PlayerCarryInteractor interactor = FindAnyObjectByType<PlayerCarryInteractor>();
			if (interactor != null)
			{
				_playerTransform = interactor.transform;
			}
		}

		private void BuildPools()
		{
			Transform existing = transform.Find("TownAmbientRuntime");
			if (existing != null)
			{
				Destroy(existing.gameObject);
			}

			GameObject runtimeGo = new GameObject("TownAmbientRuntime");
			runtimeGo.transform.SetParent(transform, false);
			_runtimeRoot = runtimeGo.transform;

			VehicleSimState[] vStates = _sim.Vehicles;
			for (int i = 0; i < TownAmbientSimulationManager.MaxVehicles; i++)
			{
				if (vehiclePrefabs == null || vehiclePrefabs.Length == 0) break;

				int prefabIdx = Mathf.Clamp(vStates[i].prefabIndex, 0, vehiclePrefabs.Length - 1);
				GameObject prefab = vehiclePrefabs[prefabIdx];
				if (prefab == null) continue;

				GameObject root = new GameObject($"AmbientVehicle_{i}_{prefab.name}");
				root.transform.SetParent(_runtimeRoot, false);

				GameObject visual = Instantiate(prefab, root.transform);
				visual.name = "Model";
				visual.transform.localPosition = Vector3.zero;
				// Depan model FBX kendaraan menghadap -Z -> putar 180 deg pada Y agar maju searah +Z root
				visual.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
				visual.transform.localScale = Vector3.one * vehicleScale;

				DisableNonAmbientColliders(visual);

				VehicleWheelRigController rig = visual.GetComponent<VehicleWheelRigController>();
				if (rig == null)
				{
					rig = visual.AddComponent<VehicleWheelRigController>();
				}
				rig.AutoBindRigNodes();
				rig.wheelRadius = vStates[i].isMotorcycle ? 0.24f : 0.30f;

				root.SetActive(vStates[i].isActive);
				_vehicleRoots[i] = root;
				_vehicleRigs[i] = rig;
			}

			PedestrianSimState[] pStates = _sim.Pedestrians;
			for (int i = 0; i < TownAmbientSimulationManager.MaxPedestrians; i++)
			{
				if (pedestrianPrefab == null) break;

				GameObject root = new GameObject($"AmbientPedestrian_{i}");
				root.transform.SetParent(_runtimeRoot, false);

				GameObject visual = Instantiate(pedestrianPrefab, root.transform);
				visual.name = "Body";
				visual.transform.localPosition = Vector3.zero;
				visual.transform.localRotation = Quaternion.identity;
				visual.transform.localScale = Vector3.one * pedestrianScale;

				DisableNonAmbientColliders(visual);
				DisableCustomerScripts(visual);

				ApplyPedestrianSkin(visual, pStates[i].skinIndex);

				Animator anim = visual.GetComponentInChildren<Animator>(true);
				if (anim != null)
				{
					anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
				}

				root.SetActive(pStates[i].isActive);
				_pedRoots[i] = root;
				_pedAnimators[i] = anim;
				_pedLastWalking[i] = false;
			}
		}

		private void ApplyPedestrianSkin(GameObject visual, int skinIndex)
		{
			if (pedestrianSkinMaterials == null || pedestrianSkinMaterials.Length == 0) return;

			NpcSkinRandomizer randomizer = visual.GetComponent<NpcSkinRandomizer>();
			if (randomizer == null)
			{
				randomizer = visual.AddComponent<NpcSkinRandomizer>();
			}
			randomizer.SetSkinMaterials(pedestrianSkinMaterials);
			int idx = Mathf.Clamp(skinIndex, 0, pedestrianSkinMaterials.Length - 1);
			randomizer.ApplySkinIndex(idx);
		}

		private void SyncAllVisuals()
		{
			Vector3 cullOrigin = _playerTransform != null
				? _playerTransform.position
				: (_mainCamera != null ? _mainCamera.transform.position : Vector3.zero);
			float cullDistSq = detailCullDistance * detailCullDistance;

			VehicleSimState[] vStates = _sim.Vehicles;
			for (int i = 0; i < TownAmbientSimulationManager.MaxVehicles; i++)
			{
				GameObject root = _vehicleRoots[i];
				if (root == null) continue;

				bool active = vStates[i].isActive;
				if (root.activeSelf != active)
				{
					root.SetActive(active);
				}
				if (!active) continue;

				root.transform.position = vStates[i].worldPos;
				if (vStates[i].forwardDir.sqrMagnitude > 0.001f)
				{
					root.transform.rotation = Quaternion.LookRotation(vStates[i].forwardDir, Vector3.up);
				}

				VehicleWheelRigController rig = _vehicleRigs[i];
				if (rig != null)
				{
					Vector3 delta = vStates[i].worldPos - cullOrigin;
					bool withinRange = (delta.x * delta.x + delta.z * delta.z) <= cullDistSq;
					if (rig.enabled != withinRange)
					{
						rig.enabled = withinRange;
					}
					if (withinRange)
					{
						rig.currentSpeedMetersPerSec = vStates[i].currentSpeed;
						rig.steerInput = vStates[i].steerInput;
					}
				}
			}

			PedestrianSimState[] pStates = _sim.Pedestrians;
			for (int i = 0; i < TownAmbientSimulationManager.MaxPedestrians; i++)
			{
				GameObject root = _pedRoots[i];
				if (root == null) continue;

				bool active = pStates[i].isActive;
				if (root.activeSelf != active)
				{
					root.SetActive(active);
				}
				if (!active) continue;

				root.transform.position = pStates[i].worldPos;
				if (pStates[i].forwardDir.sqrMagnitude > 0.001f)
				{
					root.transform.rotation = Quaternion.LookRotation(pStates[i].forwardDir, Vector3.up);
				}

				Animator anim = _pedAnimators[i];
				if (anim != null)
				{
					Vector3 delta = pStates[i].worldPos - cullOrigin;
					bool withinRange = (delta.x * delta.x + delta.z * delta.z) <= cullDistSq;
					if (anim.enabled != withinRange)
					{
						anim.enabled = withinRange;
					}
					if (withinRange)
					{
						bool walking = !pStates[i].isStopped && pStates[i].currentSpeed > 0.05f;
						if (_pedLastWalking[i] != walking)
						{
							_pedLastWalking[i] = walking;
							anim.SetBool(IsWalkingHash, walking);
						}
					}
				}
			}
		}

		private static void DisableNonAmbientColliders(GameObject go)
		{
			Collider[] cols = go.GetComponentsInChildren<Collider>(true);
			for (int i = 0; i < cols.Length; i++)
			{
				if (cols[i] != null) cols[i].enabled = false;
			}
		}

		private static void DisableCustomerScripts(GameObject go)
		{
			CustomerAgent[] agents = go.GetComponentsInChildren<CustomerAgent>(true);
			for (int i = 0; i < agents.Length; i++)
			{
				if (agents[i] != null) agents[i].enabled = false;
			}
		}

		private void OnDrawGizmosSelected()
		{
			DrawRouteArrayGizmos(vehicleRoutes, Color.cyan, new Color(1f, 0.85f, 0.2f), 0.35f);
			DrawRouteArrayGizmos(pedestrianRoutes, new Color(0.35f, 0.92f, 0.45f), new Color(0.35f, 0.92f, 0.45f), 0.25f);
		}

		private static void DrawRouteArrayGizmos(
			AmbientWaypointRoute[] routes,
			Color primaryColor,
			Color secondaryColor,
			float liftY)
		{
			if (routes == null) return;
			for (int r = 0; r < routes.Length; r++)
			{
				AmbientWaypointRoute route = routes[r];
				if (route == null || route.waypoints == null || route.waypoints.Length < 2) continue;

				Gizmos.color = route.category == AmbientRouteCategory.MotorcycleOnly ? secondaryColor : primaryColor;
				int count = route.waypoints.Length;
				int segs = route.closedLoop ? count : count - 1;
				for (int i = 0; i < segs; i++)
				{
					Vector3 a = route.waypoints[i].position + Vector3.up * liftY;
					Vector3 b = route.waypoints[(i + 1) % count].position + Vector3.up * liftY;
					Gizmos.DrawLine(a, b);
					Gizmos.DrawSphere(a, 0.32f);

					Vector3 dir = (b - a);
					if (dir.sqrMagnitude > 0.25f)
					{
						Vector3 mid = Vector3.Lerp(a, b, 0.55f);
						Vector3 right = Vector3.Cross(Vector3.up, dir.normalized);
						Vector3 tip = mid + dir.normalized * 0.65f;
						Gizmos.DrawLine(tip, mid - dir.normalized * 0.25f + right * 0.35f);
						Gizmos.DrawLine(tip, mid - dir.normalized * 0.25f - right * 0.35f);
					}
				}
			}
		}
	}
}
