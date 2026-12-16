using System.Collections.Generic;
using IsometricMobile.Kitchen;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace IsometricMobile.Editor
{
	public static class TownAmbientSetupEditor
	{
		private const string TownScenePath = "Assets/Scenes/TownStreetScene.unity";
		private const string BinderObjectName = "TownAmbientSystem";

		private static readonly string[] VehicleModelPaths =
		{
			// 0..5: Mobil
			"Assets/Data/Asset/indonesian_rigged_vehicles_v4_fbx/Models/Car_Brio_Red.fbx",
			"Assets/Data/Asset/indonesian_rigged_vehicles_v4_fbx/Models/Car_Brio_Yellow.fbx",
			"Assets/Data/Asset/indonesian_rigged_vehicles_v4_fbx/Models/Car_Pajero_Black.fbx",
			"Assets/Data/Asset/indonesian_rigged_vehicles_v4_fbx/Models/Car_Pajero_White.fbx",
			"Assets/Data/Asset/indonesian_rigged_vehicles_v4_fbx/Models/Car_Pickup_White.fbx",
			"Assets/Data/Asset/indonesian_rigged_vehicles_v4_fbx/Models/Car_PickupSayur_Blue.fbx",
			// 6..13: Motor
			"Assets/Data/Asset/indonesian_rigged_vehicles_v4_fbx/Models/Moto_RXKing_BlackRed.fbx",
			"Assets/Data/Asset/indonesian_rigged_vehicles_v4_fbx/Models/Moto_RXKing_BlueSilver.fbx",
			"Assets/Data/Asset/indonesian_rigged_vehicles_v4_fbx/Models/Moto_Scoopy_CreamMint.fbx",
			"Assets/Data/Asset/indonesian_rigged_vehicles_v4_fbx/Models/Moto_Scoopy_PastelPink.fbx",
			"Assets/Data/Asset/indonesian_rigged_vehicles_v4_fbx/Models/Moto_Supra_BlackBlue.fbx",
			"Assets/Data/Asset/indonesian_rigged_vehicles_v4_fbx/Models/Moto_Supra_BlackRed.fbx",
			"Assets/Data/Asset/indonesian_rigged_vehicles_v4_fbx/Models/Moto_Vario_BlueWhite.fbx",
			"Assets/Data/Asset/indonesian_rigged_vehicles_v4_fbx/Models/Moto_Vario_RedBlack.fbx"
		};

		private static readonly string[] SkinMaterialPaths =
		{
			"Assets/Data/Asset/Char/NPC_Customers_OBJ/IndoSkins/Mat_NPC_01_Karyawan_Kantoran.mat",
			"Assets/Data/Asset/Char/NPC_Customers_OBJ/IndoSkins/Mat_NPC_02_Bapak_Batik.mat",
			"Assets/Data/Asset/Char/NPC_Customers_OBJ/IndoSkins/Mat_NPC_03_Ibu_Daster_Coral.mat",
			"Assets/Data/Asset/Char/NPC_Customers_OBJ/IndoSkins/Mat_NPC_04_Ibu_Daster_Kuning.mat",
			"Assets/Data/Asset/Char/NPC_Customers_OBJ/IndoSkins/Mat_NPC_05_Ojol_Hijau.mat",
			"Assets/Data/Asset/Char/NPC_Customers_OBJ/IndoSkins/Mat_NPC_06_Kurir_Oranye.mat",
			"Assets/Data/Asset/Char/NPC_Customers_OBJ/IndoSkins/Mat_NPC_07_Pelajar_SMA.mat",
			"Assets/Data/Asset/Char/NPC_Customers_OBJ/IndoSkins/Mat_NPC_08_Mba_Pastel_Mint.mat",
			"Assets/Data/Asset/Char/NPC_Customers_OBJ/IndoSkins/Mat_NPC_09_Mba_Dusty_Pink.mat",
			"Assets/Data/Asset/Char/NPC_Customers_OBJ/IndoSkins/Mat_NPC_10_Mas_Hoodie_Denim.mat"
		};

		private const string NpcPrefabPath = "Assets/Data/Asset/pf/NPC (1).prefab";

		/// <summary>Populates TownStreetScene with vehicle &amp; pedestrian routes.</summary>
		[MenuItem("Tools/Isometric Mobile/Setup Town Traffic & Pedestrians")]
		public static void SetupTownAmbient()
		{
			var scene = EditorSceneManager.OpenScene(TownScenePath, OpenSceneMode.Single);

			GameObject[] vehicles = new GameObject[VehicleModelPaths.Length];
			for (int i = 0; i < VehicleModelPaths.Length; i++)
			{
				vehicles[i] = AssetDatabase.LoadAssetAtPath<GameObject>(VehicleModelPaths[i]);
				if (vehicles[i] == null)
				{
					Debug.LogWarning($"[TownAmbientSetup] Vehicle FBX missing: {VehicleModelPaths[i]}");
				}
			}

			Material[] skins = new Material[SkinMaterialPaths.Length];
			for (int i = 0; i < SkinMaterialPaths.Length; i++)
			{
				skins[i] = AssetDatabase.LoadAssetAtPath<Material>(SkinMaterialPaths[i]);
				if (skins[i] == null)
				{
					Debug.LogWarning($"[TownAmbientSetup] Skin material missing: {SkinMaterialPaths[i]}");
				}
			}

			GameObject npcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NpcPrefabPath);
			if (npcPrefab == null)
			{
				Debug.LogWarning($"[TownAmbientSetup] NPC prefab missing: {NpcPrefabPath}");
			}

			AmbientWaypointRoute[] vehicleRoutes = BuildVehicleRoutes();
			AmbientWaypointRoute[] pedRoutes = BuildPedestrianRoutes();

			GameObject binderGo = GameObject.Find(BinderObjectName);
			if (binderGo == null)
			{
				binderGo = new GameObject(BinderObjectName);
				Undo.RegisterCreatedObjectUndo(binderGo, "Create TownAmbientSystem");
			}

			TownAmbientSceneBinder binder = binderGo.GetComponent<TownAmbientSceneBinder>();
			if (binder == null)
			{
				binder = Undo.AddComponent<TownAmbientSceneBinder>(binderGo);
			}

			Undo.RecordObject(binder, "Configure TownAmbientSceneBinder");
			binder.ConfigureAssetsAndRoutes(vehicles, 6, npcPrefab, skins, vehicleRoutes, pedRoutes);
			EditorUtility.SetDirty(binder);

			EditorSceneManager.MarkSceneDirty(scene);
			EditorSceneManager.SaveScene(scene);

			Debug.Log(
				$"[TownAmbientSetup] Setup selesai di {TownScenePath}: " +
				$"{vehicles.Length} kendaraan, {skins.Length} skin NPC, " +
				$"{vehicleRoutes.Length} rute kendaraan (pool maks {TownAmbientSimulationManager.MaxVehicles}), " +
				$"{pedRoutes.Length} rute pejalan kaki (pool maks {TownAmbientSimulationManager.MaxPedestrians}).");
		}

		private static AmbientWaypointRoute[] BuildVehicleRoutes()
		{
			const float RoadY = 0.31f;
			const float LaneOffset = 2.15f;

			// 1. Alun-Alun Loop CW (X=57..133, Z=9.5..85.5)
			var routeCw = new AmbientWaypointRoute
			{
				routeName = "Alun-Alun Loop CW",
				category = AmbientRouteCategory.AllVehicles,
				closedLoop = true,
				waypoints = BuildLeftLaneClosedLoop(new[]
				{
					new Vector3(57f, 0f, 9.5f),
					new Vector3(57f, 0f, 85.5f),
					new Vector3(133f, 0f, 85.5f),
					new Vector3(133f, 0f, 9.5f)
				}, LaneOffset, RoadY, 4.2f, 0.65f)
			};

			// 2. Alun-Alun Loop CCW
			var routeCcw = new AmbientWaypointRoute
			{
				routeName = "Alun-Alun Loop CCW",
				category = AmbientRouteCategory.AllVehicles,
				closedLoop = true,
				waypoints = BuildLeftLaneClosedLoop(new[]
				{
					new Vector3(57f, 0f, 9.5f),
					new Vector3(133f, 0f, 9.5f),
					new Vector3(133f, 0f, 85.5f),
					new Vector3(57f, 0f, 85.5f)
				}, LaneOffset, RoadY, 4.2f, 0.65f)
			};

			// 3. Arteri Selatan - AlunAlun - Barat (X=95, Z=-18 <-> X=57, Z=9.5 <-> X=57, Z=47.5 <-> X=-8, Z=47.5)
			var routeArteriWest = new AmbientWaypointRoute
			{
				routeName = "Arteri Selatan-AlunAlun-Barat",
				category = AmbientRouteCategory.AllVehicles,
				closedLoop = true,
				waypoints = BuildLeftLaneClosedLoop(new[]
				{
					new Vector3(95f, 0f, -18f),
					new Vector3(95f, 0f, 9.5f),
					new Vector3(57f, 0f, 9.5f),
					new Vector3(57f, 0f, 47.5f),
					new Vector3(-8f, 0f, 47.5f),
					new Vector3(57f, 0f, 47.5f),
					new Vector3(57f, 0f, 9.5f),
					new Vector3(95f, 0f, 9.5f)
				}, LaneOffset, RoadY, 4.0f, 0.60f)
			};

			// 4. Arteri Utara - Selatan via Alun-Alun (X=95, Z=-18 <-> X=95, Z=122)
			var routeNorthSouth = new AmbientWaypointRoute
			{
				routeName = "Arteri Utara-Selatan (X=95)",
				category = AmbientRouteCategory.AllVehicles,
				closedLoop = true,
				waypoints = BuildLeftLaneClosedLoop(new[]
				{
					new Vector3(95f, 0f, -18f),
					new Vector3(95f, 0f, 9.5f),
					new Vector3(57f, 0f, 9.5f),
					new Vector3(57f, 0f, 85.5f),
					new Vector3(95f, 0f, 85.5f),
					new Vector3(95f, 0f, 122f),
					new Vector3(95f, 0f, 85.5f),
					new Vector3(133f, 0f, 85.5f),
					new Vector3(133f, 0f, 9.5f),
					new Vector3(95f, 0f, 9.5f)
				}, LaneOffset, RoadY, 4.0f, 0.62f)
			};

			// 5. Rute Khusus Motor Jalan Barat (X=19, Z=-26 <-> Z=93, melambat di persimpangan Z=47.5)
			var routeMotoAlley = new AmbientWaypointRoute
			{
				routeName = "Rute Khusus Motor (Jalan Barat X=19)",
				category = AmbientRouteCategory.MotorcycleOnly,
				closedLoop = true,
				waypoints = new[]
				{
					new AmbientWaypoint(new Vector3(19f + 1.85f, RoadY, -24f), 0.70f),
					new AmbientWaypoint(new Vector3(19f + 1.85f, RoadY, 15f), 1.00f),
					new AmbientWaypoint(new Vector3(19f + 1.85f, RoadY, 47.5f), 0.55f),
					new AmbientWaypoint(new Vector3(19f + 1.85f, RoadY, 92f), 0.65f),
					new AmbientWaypoint(new Vector3(19f - 1.85f, RoadY, 92f), 0.65f),
					new AmbientWaypoint(new Vector3(19f - 1.85f, RoadY, 47.5f), 0.55f),
					new AmbientWaypoint(new Vector3(19f - 1.85f, RoadY, 15f), 1.00f),
					new AmbientWaypoint(new Vector3(19f - 1.85f, RoadY, -24f), 0.70f)
				}
			};

			return new[] { routeCw, routeCcw, routeArteriWest, routeNorthSouth, routeMotoAlley };
		}

		private static AmbientWaypointRoute[] BuildPedestrianRoutes()
		{
			const float SidewalkY = 0.29f;

			// 1. Trotoar Warung Kelontong & Kosan (X=25.5..26.5, Z=-7..100)
			var pedWarungKosan = new AmbientWaypointRoute
			{
				routeName = "Trotoar Warung & Kosan",
				category = AmbientRouteCategory.Pedestrian,
				closedLoop = true,
				waypoints = new[]
				{
					new AmbientWaypoint(new Vector3(25.8f, SidewalkY, -6.5f), 1f, 0.20f),
					new AmbientWaypoint(new Vector3(25.8f, SidewalkY, 13.5f), 1f, 0.25f), // Depan Warung Kelontong
					new AmbientWaypoint(new Vector3(25.8f, SidewalkY, 36.8f), 1f, 0.20f), // Depan Kosan
					new AmbientWaypoint(new Vector3(25.8f, SidewalkY, 47.5f), 0.85f, 0f),  // Crosswalk Z=47.5
					new AmbientWaypoint(new Vector3(25.8f, SidewalkY, 72.0f), 1f, 0.15f),
					new AmbientWaypoint(new Vector3(25.8f, SidewalkY, 98.0f), 1f, 0.20f),
					new AmbientWaypoint(new Vector3(24.8f, SidewalkY, 98.0f), 1f, 0f),
					new AmbientWaypoint(new Vector3(24.8f, SidewalkY, 36.8f), 1f, 0.15f),
					new AmbientWaypoint(new Vector3(24.8f, SidewalkY, -6.5f), 1f, 0f)
				}
			};

			// 2. Trotoar Kios & Kopdes (area barat X=-5..12)
			var pedKiosKopdes = new AmbientWaypointRoute
			{
				routeName = "Trotoar Kios & Kopdes",
				category = AmbientRouteCategory.Pedestrian,
				closedLoop = true,
				waypoints = new[]
				{
					new AmbientWaypoint(new Vector3(12.2f, SidewalkY, -2.5f), 1f, 0.20f), // Depan Kios
					new AmbientWaypoint(new Vector3(12.2f, SidewalkY, 13.5f), 1f, 0.10f),
					new AmbientWaypoint(new Vector3(12.2f, SidewalkY, 40.0f), 1f, 0.20f),
					new AmbientWaypoint(new Vector3(3.2f, SidewalkY, 40.0f), 1f, 0.15f),
					new AmbientWaypoint(new Vector3(-5.8f, SidewalkY, 14.5f), 1f, 0.25f), // Dekat Kopdes
					new AmbientWaypoint(new Vector3(11.6f, SidewalkY, 14.5f), 1f, 0f),
					new AmbientWaypoint(new Vector3(11.6f, SidewalkY, -2.5f), 1f, 0f)
				}
			};

			// 3. Trotoar Alun-Alun Barat (X=49.8, Z=5..95)
			var pedAlunBarat = new AmbientWaypointRoute
			{
				routeName = "Trotoar Alun-Alun Barat",
				category = AmbientRouteCategory.Pedestrian,
				closedLoop = true,
				waypoints = new[]
				{
					new AmbientWaypoint(new Vector3(49.8f, SidewalkY, 5.0f), 1f, 0.20f),
					new AmbientWaypoint(new Vector3(49.8f, SidewalkY, 24.0f), 1f, 0.15f),
					new AmbientWaypoint(new Vector3(49.8f, SidewalkY, 40.5f), 1f, 0.20f),
					new AmbientWaypoint(new Vector3(49.8f, SidewalkY, 62.0f), 1f, 0.15f),
					new AmbientWaypoint(new Vector3(49.8f, SidewalkY, 92.0f), 1f, 0.20f),
					new AmbientWaypoint(new Vector3(48.8f, SidewalkY, 92.0f), 1f, 0f),
					new AmbientWaypoint(new Vector3(48.8f, SidewalkY, 40.5f), 1f, 0f),
					new AmbientWaypoint(new Vector3(48.8f, SidewalkY, 5.0f), 1f, 0f)
				}
			};

			// 4. Trotoar Sayur 24 Jam (Timur Alun-Alun X=139.8, Z=8..92)
			var pedSayurTimur = new AmbientWaypointRoute
			{
				routeName = "Trotoar Sayur 24 Jam (Timur)",
				category = AmbientRouteCategory.Pedestrian,
				closedLoop = true,
				waypoints = new[]
				{
					new AmbientWaypoint(new Vector3(139.5f, SidewalkY, 8.0f), 1f, 0.20f),
					new AmbientWaypoint(new Vector3(139.5f, SidewalkY, 23.8f), 1f, 0.25f), // Depan Sayur 24 Jam
					new AmbientWaypoint(new Vector3(139.5f, SidewalkY, 56.0f), 1f, 0.15f),
					new AmbientWaypoint(new Vector3(139.5f, SidewalkY, 91.5f), 1f, 0.20f),
					new AmbientWaypoint(new Vector3(140.5f, SidewalkY, 91.5f), 1f, 0f),
					new AmbientWaypoint(new Vector3(140.5f, SidewalkY, 23.8f), 1f, 0.15f),
					new AmbientWaypoint(new Vector3(140.5f, SidewalkY, 8.0f), 1f, 0f)
				}
			};

			// 5. Trotoar Utara & Minimarket (Z=91..118, X=56..139)
			var pedMinimarketUtara = new AmbientWaypointRoute
			{
				routeName = "Trotoar Utara & Minimarket",
				category = AmbientRouteCategory.Pedestrian,
				closedLoop = true,
				waypoints = new[]
				{
					new AmbientWaypoint(new Vector3(56.0f, SidewalkY, 92.0f), 1f, 0.20f),
					new AmbientWaypoint(new Vector3(102.0f, SidewalkY, 92.0f), 1f, 0.15f),
					new AmbientWaypoint(new Vector3(102.0f, SidewalkY, 104.0f), 1f, 0.25f), // Depan Minimarket
					new AmbientWaypoint(new Vector3(102.0f, SidewalkY, 118.0f), 1f, 0.15f),
					new AmbientWaypoint(new Vector3(138.0f, SidewalkY, 118.0f), 1f, 0.20f),
					new AmbientWaypoint(new Vector3(138.0f, SidewalkY, 92.0f), 1f, 0.15f),
					new AmbientWaypoint(new Vector3(102.0f, SidewalkY, 91.0f), 1f, 0f),
					new AmbientWaypoint(new Vector3(56.0f, SidewalkY, 91.0f), 1f, 0f)
				}
			};

			return new[] { pedWarungKosan, pedKiosKopdes, pedAlunBarat, pedSayurTimur, pedMinimarketUtara };
		}

		private static AmbientWaypoint[] BuildLeftLaneClosedLoop(
			Vector3[] centerPoints,
			float laneOffset,
			float yHeight,
			float cornerChamfer,
			float cornerSpeedMult)
		{
			List<AmbientWaypoint> result = new List<AmbientWaypoint>(centerPoints.Length * 2);
			int n = centerPoints.Length;
			for (int i = 0; i < n; i++)
			{
				Vector3 a = centerPoints[i];
				Vector3 b = centerPoints[(i + 1) % n];
				Vector3 seg = b - a;
				seg.y = 0f;
				float len = seg.magnitude;
				if (len < 0.5f) continue;

				Vector3 dir = seg / len;
				Vector3 left = new Vector3(-dir.z, 0f, dir.x);
				float chamfer = Mathf.Min(cornerChamfer, len * 0.25f);

				Vector3 startPt = a + dir * chamfer + left * laneOffset;
				Vector3 endPt = b - dir * chamfer + left * laneOffset;
				startPt.y = yHeight;
				endPt.y = yHeight;

				result.Add(new AmbientWaypoint(startPt, cornerSpeedMult));
				if (len > chamfer * 2.5f)
				{
					Vector3 midPt = Vector3.Lerp(startPt, endPt, 0.5f);
					midPt.y = yHeight;
					result.Add(new AmbientWaypoint(midPt, 1.0f));
				}
				result.Add(new AmbientWaypoint(endPt, cornerSpeedMult));
			}

			return result.ToArray();
		}
	}
}
