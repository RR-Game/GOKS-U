using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IsometricMobile.Editor
{
	/// <summary>
	/// Deterministically populates residential houses in TownStreetScene.unity
	/// along roads and sidewalks while respecting sample zones, avoiding collisions
	/// with shops/doors/roads, and keeping Android performance lightweight.
	/// </summary>
	public static class TownHousePopulator
	{
		private const string TownScenePath = "Assets/Scenes/TownStreetScene.unity";
		private const string RegularHouseFolder = "Assets/Data/Asset/indonesian_voxel_houses_obj";
		private const string RichHouseFolder = "Assets/Data/Asset/indonesian_rich_houses_v2_clean_obj";
		private const string RegularRootName = "Rumah Biasa";
		private const string RichRootName = "Rumah Orkay";
		private const string GeneratedContainerName = "GeneratedHouses";

		private struct StreetRowSpec
		{
			public string Label;
			public bool AlongZ;          // true = row extends along Z; false = row extends along X
			public float FixedCoord;     // X when AlongZ, Z when AlongX
			public float Y;
			public float RotY;
			public float RangeMin;
			public float RangeMax;
			public float Pitch;
			public bool AllowSidewalkOverlap; // true only when continuing user's sample column
			public bool CheckRoadProximity;   // ensures lot fronts onto walkable road/sidewalk
		}

		private struct OccupiedBox
		{
			public Rect RectXZ;
			public string Label;
			public string SourceModelKey;
			public bool IsRoad;
			public bool IsSidewalk;
			public bool IsHouse;
		}

		[MenuItem("Tools/Isometric Mobile/Populate Town Houses")]
		public static void PopulateTownHousesMenu()
		{
			PopulateTownHouses(saveScene: true);
		}

		[MenuItem("Tools/Isometric Mobile/Clear Generated Town Houses")]
		public static void ClearGeneratedTownHousesMenu()
		{
			Scene scene = EnsureTownSceneOpen();
			if (!scene.IsValid()) return;

			int removed = 0;
			Undo.IncrementCurrentGroup();
			int undoGroup = Undo.GetCurrentGroup();
			Undo.SetCurrentGroupName("Clear Generated Town Houses");

			removed += ClearGeneratedUnder(FindRootByName(scene, RegularRootName));
			removed += ClearGeneratedUnder(FindRootByName(scene, RichRootName));

			Undo.CollapseUndoOperations(undoGroup);
			EditorSceneManager.MarkSceneDirty(scene);
			EditorSceneManager.SaveScene(scene);
			Debug.Log($"[TownHousePopulator] Dihapus {removed} rumah dari '{GeneratedContainerName}' (sampel asli aman).");
		}

		public static string PopulateTownHouses(bool saveScene = true)
		{
			Scene scene = EnsureTownSceneOpen();
			if (!scene.IsValid())
			{
				return "Failed to open TownStreetScene.unity";
			}

			GameObject regularRoot = FindRootByName(scene, RegularRootName);
			GameObject richRoot = FindRootByName(scene, RichRootName);
			if (regularRoot == null || richRoot == null)
			{
				Debug.LogError("[TownHousePopulator] Parent 'Rumah Biasa' atau 'Rumah Orkay' tidak ditemukan di scene.");
				return "Missing parent root";
			}

			List<GameObject> regularAssets = LoadHouseAssets(RegularHouseFolder, "House_");
			List<GameObject> richAssets = LoadHouseAssets(RichHouseFolder, "RichHouse_");
			if (regularAssets.Count == 0 || richAssets.Count == 0)
			{
				Debug.LogError("[TownHousePopulator] Asset rumah tidak ditemukan di folder OBJ.");
				return "Missing house assets";
			}

			Undo.IncrementCurrentGroup();
			int undoGroup = Undo.GetCurrentGroup();
			Undo.SetCurrentGroupName("Populate Town Houses");

			// Hapus hasil generate sebelumnya (tidak pernah menyentuh sampel asli).
			ClearGeneratedUnder(regularRoot);
			ClearGeneratedUnder(richRoot);

			Transform regularGen = GetOrCreateGeneratedParent(regularRoot.transform);
			Transform richGen = GetOrCreateGeneratedParent(richRoot.transform);

			List<OccupiedBox> occupied = CollectForbiddenAndSampleBoxes(scene, regularRoot, richRoot);

			// Hitung metrik sampel (skala parent & elevasi)
			float regularSampleY = ComputeSampleElevation(regularRoot.transform, fallbackY: 0.50f);
			float richEastY = 0.29f;
			float richWestY = 0.27f;
			ComputeRichSampleElevations(richRoot.transform, ref richEastY, ref richWestY);

			// Baris kavling Zona Rumah Orkay (Sektor Utara, Z >= 52.25)
			var richRows = new List<StreetRowSpec>
			{
				new StreetRowSpec
				{
					Label = "Orkay_Ave1_West_Continue",
					AlongZ = true, FixedCoord = 6.59f, Y = richWestY, RotY = 270f,
					RangeMin = 79.0f, RangeMax = 104.5f, Pitch = 11.38f, AllowSidewalkOverlap = true
				},
				new StreetRowSpec
				{
					Label = "Orkay_Ave1_East_Continue",
					AlongZ = true, FixedCoord = 32.50f, Y = richEastY, RotY = 90f,
					RangeMin = 90.0f, RangeMax = 104.5f, Pitch = 11.38f, AllowSidewalkOverlap = true
				},
				new StreetRowSpec
				{
					Label = "Orkay_AlunAlun_WestNorth",
					AlongZ = true, FixedCoord = 42.65f, Y = richEastY, RotY = 270f,
					RangeMin = 58.0f, RangeMax = 104.0f, Pitch = 11.50f, AllowSidewalkOverlap = false
				},
				new StreetRowSpec
				{
					Label = "Orkay_CrossNorthWest",
					AlongZ = false, FixedCoord = 61.90f, Y = richWestY, RotY = 0f,
					RangeMin = -24.0f, RangeMax = 1.5f, Pitch = 11.50f, AllowSidewalkOverlap = false
				},
				new StreetRowSpec
				{
					Label = "Orkay_AlunAlun_NorthWest",
					AlongZ = false, FixedCoord = 99.90f, Y = richEastY, RotY = 0f,
					RangeMin = 53.0f, RangeMax = 85.0f, Pitch = 11.50f, AllowSidewalkOverlap = false
				},
				new StreetRowSpec
				{
					Label = "Orkay_AlunAlun_NorthEast",
					AlongZ = false, FixedCoord = 99.90f, Y = richEastY, RotY = 0f,
					RangeMin = 115.0f, RangeMax = 142.0f, Pitch = 11.50f, AllowSidewalkOverlap = false
				},
				new StreetRowSpec
				{
					Label = "Orkay_Ave2_NorthWest",
					AlongZ = true, FixedCoord = 80.60f, Y = richEastY, RotY = 270f,
					RangeMin = 106.0f, RangeMax = 123.5f, Pitch = 11.50f, AllowSidewalkOverlap = false
				},
			};

			// Baris kavling Zona Rumah Biasa (Sektor Selatan & Timur)
			var regularRows = new List<StreetRowSpec>
			{
				new StreetRowSpec
				{
					Label = "Biasa_Ave1_West_NorthOfSample",
					AlongZ = true, FixedCoord = 8.50f, Y = 0.50f, RotY = 270f,
					RangeMin = 30.2f, RangeMax = 37.8f, Pitch = 7.35f, AllowSidewalkOverlap = true
				},
				new StreetRowSpec
				{
					Label = "Biasa_AlunAlun_WestSouth",
					AlongZ = true, FixedCoord = 43.90f, Y = 0.29f, RotY = 270f,
					RangeMin = 5.5f, RangeMax = 37.5f, Pitch = 7.40f, AllowSidewalkOverlap = false
				},
				new StreetRowSpec
				{
					Label = "Biasa_AlunAlun_SouthWest",
					AlongZ = false, FixedCoord = -3.50f, Y = 0.29f, RotY = 180f,
					RangeMin = 48.0f, RangeMax = 89.5f, Pitch = 7.40f, AllowSidewalkOverlap = false
				},
				new StreetRowSpec
				{
					Label = "Biasa_AlunAlun_SouthEast",
					AlongZ = false, FixedCoord = -3.50f, Y = 0.29f, RotY = 180f,
					RangeMin = 110.5f, RangeMax = 142.0f, Pitch = 7.40f, AllowSidewalkOverlap = false
				},
				new StreetRowSpec
				{
					Label = "Biasa_AlunAlun_EastSouth",
					AlongZ = true, FixedCoord = 146.10f, Y = 0.29f, RotY = 90f,
					RangeMin = 5.5f, RangeMax = 21.0f, Pitch = 7.40f, AllowSidewalkOverlap = false
				},
				new StreetRowSpec
				{
					Label = "Biasa_AlunAlun_EastNorth",
					AlongZ = true, FixedCoord = 146.10f, Y = 0.29f, RotY = 90f,
					RangeMin = 44.0f, RangeMax = 94.0f, Pitch = 7.40f, AllowSidewalkOverlap = false
				},
			};

			int richCount = PopulateZone(richGen, richRows, richAssets, occupied, startIndex: 0, minHouseGap: 0.02f);
			int regularCount = PopulateZone(regularGen, regularRows, regularAssets, occupied, startIndex: 0, minHouseGap: 0.25f);

			Undo.CollapseUndoOperations(undoGroup);
			EditorSceneManager.MarkSceneDirty(scene);
			if (saveScene)
			{
				EditorSceneManager.SaveScene(scene);
			}

			string summary = $"[TownHousePopulator] Selesai: Rumah Biasa +{regularCount}, Rumah Orkay +{richCount} (Total baru={regularCount + richCount}) di {scene.path}";
			Debug.Log(summary);
			return summary;
		}

		private static int PopulateZone(
			Transform generatedParent,
			List<StreetRowSpec> rows,
			List<GameObject> assets,
			List<OccupiedBox> occupied,
			int startIndex,
			float minHouseGap)
		{
			int placedCount = 0;
			int assetCursor = startIndex;
			Vector3 parentScale = generatedParent.lossyScale;

			for (int r = 0; r < rows.Count; r++)
			{
				StreetRowSpec row = rows[r];
				// Mulai setengah lebar kavling masuk dari RangeMin agar ujung rumah tetap inside [RangeMin, RangeMax]
				float firstCenter = row.RangeMin + row.Pitch * 0.5f;
				if (row.Pitch > 10f && row.AllowSidewalkOverlap)
				{
					// Untuk kelanjutan langsung di sebelah rumah Orkay (11.33m), snap ke sampel terdekat + margin aman
					firstCenter = FindAlignedStartForOrkay(row, occupied, row.Pitch, minHouseGap + 0.03f);
				}

				for (float along = firstCenter; along <= row.RangeMax - row.Pitch * 0.42f; along += row.Pitch)
				{
					Vector3 worldPos = row.AlongZ
						? new Vector3(row.FixedCoord, row.Y, along)
						: new Vector3(along, row.Y, row.FixedCoord);

					// Pilih variasi asset deterministik & hindari kembaran bersebelahan
					int chosenIdx = ChooseNonAdjacentAssetIndex(assets, assetCursor, worldPos, occupied, Mathf.Max(row.Pitch * 1.25f, 12f));
					GameObject assetPrefab = assets[chosenIdx];
					assetCursor = (chosenIdx + 1) % assets.Count;

					Bounds localBounds = GetLocalMeshBounds(assetPrefab);
					Rect houseRect = ComputeWorldFootprintXZ(localBounds, worldPos, row.RotY, parentScale);

					if (!CanPlaceHouse(houseRect, occupied, row.AllowSidewalkOverlap, minHouseGap))
					{
						continue;
					}

					GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(assetPrefab, generatedParent);
					if (instance == null)
					{
						instance = UnityEngine.Object.Instantiate(assetPrefab, generatedParent);
					}

					instance.name = $"{assetPrefab.name}_Gen_{placedCount + 1:00}";
					instance.transform.position = worldPos;
					instance.transform.rotation = Quaternion.Euler(0f, row.RotY, 0f);
					instance.transform.localScale = Vector3.one;

					ConfigureNonInteractiveHouse(instance, localBounds);
					Undo.RegisterCreatedObjectUndo(instance, "Populate Town House");

					occupied.Add(new OccupiedBox
					{
						RectXZ = houseRect,
						Label = instance.name,
						SourceModelKey = GetBaseModelKey(assetPrefab.name),
						IsHouse = true
					});
					placedCount++;
				}
			}

			return placedCount;
		}

		private static float FindAlignedStartForOrkay(StreetRowSpec row, List<OccupiedBox> occupied, float pitch, float gap)
		{
			float bestEdge = row.RangeMin;
			bool found = false;
			for (int i = 0; i < occupied.Count; i++)
			{
				if (!occupied[i].IsHouse) continue;
				Rect rect = occupied[i].RectXZ;
				if (Mathf.Abs(rect.center.x - row.FixedCoord) < 2.5f && rect.yMax <= row.RangeMax)
				{
					if (!found || rect.yMax > bestEdge)
					{
						bestEdge = rect.yMax;
						found = true;
					}
				}
			}
			return found ? bestEdge + gap + pitch * 0.5f : row.RangeMin + pitch * 0.5f;
		}

		private static int ChooseNonAdjacentAssetIndex(
			List<GameObject> assets,
			int startCursor,
			Vector3 candidatePos,
			List<OccupiedBox> occupied,
			float neighborRadius)
		{
			float rSq = neighborRadius * neighborRadius;
			for (int step = 0; step < assets.Count; step++)
			{
				int idx = (startCursor + step) % assets.Count;
				string key = GetBaseModelKey(assets[idx].name);
				bool hasAdjacentMatch = false;

				for (int i = 0; i < occupied.Count; i++)
				{
					if (!occupied[i].IsHouse) continue;
					Vector2 c = occupied[i].RectXZ.center;
					float dx = c.x - candidatePos.x;
					float dz = c.y - candidatePos.z;
					if (dx * dx + dz * dz <= rSq && string.Equals(occupied[i].SourceModelKey, key, StringComparison.OrdinalIgnoreCase))
					{
						hasAdjacentMatch = true;
						break;
					}
				}

				if (!hasAdjacentMatch)
				{
					return idx;
				}
			}

			return startCursor % assets.Count;
		}

		private static bool CanPlaceHouse(Rect houseRect, List<OccupiedBox> occupied, bool allowSidewalkOverlap, float minHouseGap)
		{
			for (int i = 0; i < occupied.Count; i++)
			{
				OccupiedBox box = occupied[i];
				if (box.IsSidewalk && allowSidewalkOverlap)
				{
					// Saat melanjutkan baris sampel, tetap pastikan tidak menutup lebih dari setengah trotoar
					if (RectOverlaps(houseRect, box.RectXZ, out Rect intersection))
					{
						if (intersection.width > 2.4f && intersection.height > 2.4f)
						{
							return false;
						}
					}
					continue;
				}

				float pad = box.IsHouse ? minHouseGap : 0f;
				Rect padded = ExpandRect(box.RectXZ, pad);
				if (houseRect.Overlaps(padded))
				{
					return false;
				}
			}

			return true;
		}

		private static void ConfigureNonInteractiveHouse(GameObject houseRoot, Bounds localMeshBounds)
		{
			// Pastikan tidak ada MeshCollider berat di child, ganti 1 BoxCollider di root.
			foreach (Collider col in houseRoot.GetComponentsInChildren<Collider>(true))
			{
				UnityEngine.Object.DestroyImmediate(col);
			}

			BoxCollider box = houseRoot.AddComponent<BoxCollider>();
			box.center = localMeshBounds.center;
			box.size = localMeshBounds.size;

			// Pastikan material valid (tidak hilang / pink)
			foreach (MeshRenderer mr in houseRoot.GetComponentsInChildren<MeshRenderer>(true))
			{
				Material[] mats = mr.sharedMaterials;
				for (int i = 0; i < mats.Length; i++)
				{
					if (mats[i] == null)
					{
						Debug.LogWarning($"[TownHousePopulator] Material null pada {houseRoot.name}");
					}
				}
			}

			// Set Static flags ramah Android (BatchingStatic + OccluderStatic + OccludeeStatic)
			const StaticEditorFlags flags =
				StaticEditorFlags.BatchingStatic |
				StaticEditorFlags.OccluderStatic |
				StaticEditorFlags.OccludeeStatic;

			GameObjectUtility.SetStaticEditorFlags(houseRoot, flags);
			foreach (Transform child in houseRoot.GetComponentsInChildren<Transform>(true))
			{
				GameObjectUtility.SetStaticEditorFlags(child.gameObject, flags);
			}
		}

		private static List<OccupiedBox> CollectForbiddenAndSampleBoxes(Scene scene, GameObject regularRoot, GameObject richRoot)
		{
			var list = new List<OccupiedBox>();

			// 1. RoadLayoutGenerated: bedakan Road asphalt vs Sidewalk tiles; abaikan Plane ground lots
			GameObject roadLayout = FindRootByName(scene, "RoadLayoutGenerated");
			if (roadLayout != null)
			{
				foreach (Transform t in roadLayout.GetComponentsInChildren<Transform>(true))
				{
					if (!t.name.StartsWith("Road_", StringComparison.Ordinal)) continue;
					Bounds b = GetWorldBounds(t.gameObject);
					if (b.size.x < 0.1f || b.size.z < 0.1f) continue;

					bool isSidewalk = t.name.Contains("Sidewalk");
					list.Add(new OccupiedBox
					{
						RectXZ = BoundsToRectXZ(b),
						Label = t.name,
						IsRoad = !isSidewalk,
						IsSidewalk = isSidewalk
					});
				}
			}

			// 2. Sampel rumah asli (Rumah Biasa & Rumah Orkay selain GeneratedHouses)
			CollectSampleChildren(regularRoot.transform, list);
			CollectSampleChildren(richRoot.transform, list);

			// 3. Kendaraan dekor
			GameObject cars = FindRootByName(scene, "Mobil Dekor");
			if (cars != null)
			{
				for (int i = 0; i < cars.transform.childCount; i++)
				{
					Bounds b = GetWorldBounds(cars.transform.GetChild(i).gameObject);
					list.Add(new OccupiedBox
					{
						RectXZ = ExpandRect(BoundsToRectXZ(b), 0.75f),
						Label = cars.transform.GetChild(i).name
					});
				}
			}

			// 4. Seluruh Toko Interak + pintu/spawn di seluruh scene (jarak aman >= 1.5m - 2.0m)
			GameObject tokoRoot = FindRootByName(scene, "Toko Interak");
			if (tokoRoot != null)
			{
				for (int i = 0; i < tokoRoot.transform.childCount; i++)
				{
					Transform shop = tokoRoot.transform.GetChild(i);
					Bounds b = GetWorldBounds(shop.gameObject);
					list.Add(new OccupiedBox
					{
						RectXZ = ExpandRect(BoundsToRectXZ(b), 1.5f),
						Label = shop.name
					});
				}
			}

			foreach (GameObject root in scene.GetRootGameObjects())
			{
				foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
				{
					if (t.name.StartsWith("Door_", StringComparison.Ordinal) ||
						t.name.StartsWith("Front_", StringComparison.Ordinal) ||
						t.name.StartsWith("Spawn_", StringComparison.Ordinal))
					{
						Bounds b = GetWorldBounds(t.gameObject);
						Rect r = b.size.x > 0.05f ? BoundsToRectXZ(b) : new Rect(t.position.x - 0.5f, t.position.z - 0.5f, 1f, 1f);
						list.Add(new OccupiedBox
						{
							RectXZ = ExpandRect(r, 2.0f),
							Label = t.name
						});
					}
				}
			}

			return list;
		}

		private static void CollectSampleChildren(Transform root, List<OccupiedBox> list)
		{
			if (root == null) return;
			for (int i = 0; i < root.childCount; i++)
			{
				Transform ch = root.GetChild(i);
				if (ch.name == GeneratedContainerName) continue;

				Bounds b = GetWorldBounds(ch.gameObject);
				if (b.size.x < 0.1f || b.size.z < 0.1f) continue;

				list.Add(new OccupiedBox
				{
					RectXZ = BoundsToRectXZ(b),
					Label = ch.name,
					SourceModelKey = GetBaseModelKey(ch.name),
					IsHouse = true
				});
			}
		}

		private static float ComputeSampleElevation(Transform root, float fallbackY)
		{
			if (root == null || root.childCount == 0) return fallbackY;
			float sum = 0f;
			int count = 0;
			for (int i = 0; i < root.childCount; i++)
			{
				Transform ch = root.GetChild(i);
				if (ch.name == GeneratedContainerName) continue;
				Bounds b = GetWorldBounds(ch.gameObject);
				sum += b.min.y;
				count++;
			}
			return count > 0 ? Mathf.Round((sum / count) * 100f) / 100f : fallbackY;
		}

		private static void ComputeRichSampleElevations(Transform root, ref float eastY, ref float westY)
		{
			if (root == null) return;
			for (int i = 0; i < root.childCount; i++)
			{
				Transform ch = root.GetChild(i);
				if (ch.name == GeneratedContainerName) continue;
				Bounds b = GetWorldBounds(ch.gameObject);
				if (b.center.x > 20f) eastY = Mathf.Round(b.min.y * 100f) / 100f;
				else westY = Mathf.Round(b.min.y * 100f) / 100f;
			}
		}

		private static List<GameObject> LoadHouseAssets(string folder, string prefix)
		{
			var result = new List<GameObject>();
			string[] guids = AssetDatabase.FindAssets("t:GameObject", new[] { folder });
			Array.Sort(guids, (a, b) => string.Compare(AssetDatabase.GUIDToAssetPath(a), AssetDatabase.GUIDToAssetPath(b), StringComparison.Ordinal));
			for (int i = 0; i < guids.Length; i++)
			{
				string path = AssetDatabase.GUIDToAssetPath(guids[i]);
				string fileName = Path.GetFileName(path);
				if (!fileName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || !fileName.EndsWith(".obj", StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
				if (asset != null)
				{
					result.Add(asset);
				}
			}
			return result;
		}

		private static Bounds GetLocalMeshBounds(GameObject prefab)
		{
			MeshFilter mf = prefab.GetComponentInChildren<MeshFilter>(true);
			if (mf != null && mf.sharedMesh != null)
			{
				return mf.sharedMesh.bounds;
			}
			return new Bounds(new Vector3(0f, 2f, 0f), new Vector3(4.5f, 4f, 4.5f));
		}

		private static Rect ComputeWorldFootprintXZ(Bounds localBounds, Vector3 worldPos, float rotY, Vector3 scale)
		{
			Vector3 c = Vector3.Scale(localBounds.center, scale);
			Vector3 half = Vector3.Scale(localBounds.extents, scale);

			Quaternion rot = Quaternion.Euler(0f, rotY, 0f);
			Vector3 worldCenter = worldPos + rot * c;

			// Axis-aligned extent in XZ for 90-degree rotations
			bool swapXZ = Mathf.Abs(Mathf.Sin(rotY * Mathf.Deg2Rad)) > 0.7f;
			float extX = swapXZ ? half.z : half.x;
			float extZ = swapXZ ? half.x : half.z;

			return new Rect(worldCenter.x - extX, worldCenter.z - extZ, extX * 2f, extZ * 2f);
		}

		private static Bounds GetWorldBounds(GameObject go)
		{
			Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
			if (rs.Length > 0)
			{
				Bounds b = rs[0].bounds;
				for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
				return b;
			}
			Collider[] cols = go.GetComponentsInChildren<Collider>(true);
			if (cols.Length > 0)
			{
				Bounds b = cols[0].bounds;
				for (int i = 1; i < cols.Length; i++) b.Encapsulate(cols[i].bounds);
				return b;
			}
			return new Bounds(go.transform.position, Vector3.zero);
		}

		private static Rect BoundsToRectXZ(Bounds b) => new Rect(b.min.x, b.min.z, b.size.x, b.size.z);

		private static Rect ExpandRect(Rect r, float pad)
		{
			return new Rect(r.xMin - pad, r.yMin - pad, r.width + pad * 2f, r.height + pad * 2f);
		}

		private static bool RectOverlaps(Rect a, Rect b, out Rect overlap)
		{
			float xMin = Mathf.Max(a.xMin, b.xMin);
			float xMax = Mathf.Min(a.xMax, b.xMax);
			float yMin = Mathf.Max(a.yMin, b.yMin);
			float yMax = Mathf.Min(a.yMax, b.yMax);
			if (xMax > xMin && yMax > yMin)
			{
				overlap = new Rect(xMin, yMin, xMax - xMin, yMax - yMin);
				return true;
			}
			overlap = default;
			return false;
		}

		private static string GetBaseModelKey(string name)
		{
			if (string.IsNullOrEmpty(name)) return string.Empty;
			int genIdx = name.IndexOf("_Gen_", StringComparison.Ordinal);
			if (genIdx > 0) return name.Substring(0, genIdx);
			int parenIdx = name.IndexOf(" (", StringComparison.Ordinal);
			if (parenIdx > 0) return name.Substring(0, parenIdx);
			return name;
		}

		private static int ClearGeneratedUnder(GameObject root)
		{
			if (root == null) return 0;
			Transform gen = root.transform.Find(GeneratedContainerName);
			if (gen == null) return 0;
			int count = gen.childCount;
			Undo.DestroyObjectImmediate(gen.gameObject);
			return count;
		}

		private static Transform GetOrCreateGeneratedParent(Transform zoneRoot)
		{
			Transform existing = zoneRoot.Find(GeneratedContainerName);
			if (existing != null) return existing;

			GameObject go = new GameObject(GeneratedContainerName);
			go.transform.SetParent(zoneRoot, false);
			go.transform.localPosition = Vector3.zero;
			go.transform.localRotation = Quaternion.identity;
			go.transform.localScale = Vector3.one;
			Undo.RegisterCreatedObjectUndo(go, "Create GeneratedHouses Container");
			return go.transform;
		}

		private static Scene EnsureTownSceneOpen()
		{
			Scene active = EditorSceneManager.GetActiveScene();
			if (active.IsValid() && string.Equals(active.path, TownScenePath, StringComparison.OrdinalIgnoreCase))
			{
				return active;
			}
			return EditorSceneManager.OpenScene(TownScenePath, OpenSceneMode.Single);
		}

		private static GameObject FindRootByName(Scene scene, string rootName)
		{
			foreach (GameObject go in scene.GetRootGameObjects())
			{
				if (string.Equals(go.name, rootName, StringComparison.Ordinal))
				{
					return go;
				}
			}
			return null;
		}
	}
}
