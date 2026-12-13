using System.IO;
using UnityEditor;
using UnityEngine;

namespace IsometricMobile.EditorTools
{
	/// <summary>
	/// Merakit otomatis 9 model .obj Kosan + Material URP + BoxCollider menjadi 1 Prefab siap drag & drop.
	/// </summary>
	public static class KosanPrefabBuilder
	{
		private const string PrefabOutputPath = "Assets/Prefabs/Kosan_Interior.prefab";

		private struct PropPlacement
		{
			public string ObjName;
			public Vector3 Position;
			public float RotationY;
			public bool AddBoxCollider;

			public PropPlacement(string objName, Vector3 pos, float rotY, bool addCollider = true)
			{
				ObjName = objName;
				Position = pos;
				RotationY = rotY;
				AddBoxCollider = addCollider;
			}
		}

		private static readonly PropPlacement[] Layout =
		{
			new PropPlacement("Kosan_Room_Shell",    new Vector3( 0.00f, 0.00f,  0.00f),   0f, false),
			new PropPlacement("Kosan_Pintu",         new Vector3( 1.90f, 0.10f, -1.10f),  90f, true),
			new PropPlacement("Kosan_Kasur",         new Vector3(-1.25f, 0.10f,  0.80f),   0f, true),
			new PropPlacement("Kosan_LemariPlastik", new Vector3( 1.45f, 0.10f,  1.25f),  90f, true),
			new PropPlacement("Kosan_KulkasKecil",   new Vector3( 1.45f, 0.10f,  0.15f),  90f, true),
			new PropPlacement("Kosan_MejaBelajar",   new Vector3( 0.15f, 0.10f,  1.45f),   0f, true),
			new PropPlacement("Kosan_KursiPlastik",  new Vector3( 0.15f, 0.10f,  0.75f), 180f, true),
			new PropPlacement("Kosan_RakSepatu",     new Vector3( 1.25f, 0.10f, -1.65f), 180f, true),
			new PropPlacement("Kosan_TongSampah",    new Vector3(-0.55f, 0.10f,  1.50f),   0f, true),
		};

		[MenuItem("Tools/Isometric Mobile/Build Kosan Interior Prefab")]
		public static void BuildPrefab()
		{
			Texture2D atlas = FindAndConfigureAtlas();
			if (atlas == null)
			{
				EditorUtility.DisplayDialog(
					"Kosan_Atlas.png Tidak Ditemukan",
					"Ekstrak dulu isi goks_u_kosan_interior_3d_pack.zip ke dalam folder Assets/ sebelum menjalankan menu ini.",
					"OK");
				return;
			}

			string atlasDir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(atlas))?.Replace("\\", "/") ?? "Assets";
			Material mat = CreateOrLoadMaterial(atlas, $"{atlasDir}/Mat_Kosan.mat");

			GameObject root = new GameObject("Kosan_Interior");

			int placedCount = 0;
			foreach (PropPlacement item in Layout)
			{
				GameObject modelAsset = FindModelByName(item.ObjName);
				if (modelAsset == null)
				{
					Debug.LogWarning($"[KosanPrefabBuilder] Model '{item.ObjName}.obj' tidak ditemukan di Assets/.");
					continue;
				}

				GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
				inst.name = item.ObjName;
				inst.transform.SetParent(root.transform, false);
				inst.transform.localPosition = item.Position;
				inst.transform.localRotation = Quaternion.Euler(0f, item.RotationY, 0f);

				ApplyMaterialRecursively(inst, mat);

				if (item.AddBoxCollider)
				{
					AddFittedBoxCollider(inst);
				}

				placedCount++;
			}

			// Tambahkan collider lantai + 4 batas dinding kamar agar player bisa berjalan & tidak tembus
			AddRoomCollisionBounds(root.transform);

			// Tambahkan marker siap pakai untuk Spawn Player & NPC Penyewa/Ibu Kos
			CreateMarker(root.transform, "Spawn_KosanStart",  new Vector3(-0.20f, 0.10f, -0.35f), Quaternion.Euler(0f, 110f, 0f));
			CreateMarker(root.transform, "Spawn_FromTown",    new Vector3( 1.20f, 0.10f, -1.05f), Quaternion.Euler(0f, -90f, 0f));
			CreateMarker(root.transform, "NPC_PenyewaSpot",   new Vector3( 0.80f, 0.10f, -0.85f), Quaternion.Euler(0f, -65f, 0f));

			EnsureDirectory("Assets/Prefabs");
			GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabOutputPath);
			Object.DestroyImmediate(root);

			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
			Selection.activeObject = savedPrefab;
			EditorGUIUtility.PingObject(savedPrefab);

			Debug.Log($"[KosanPrefabBuilder] Selesai! {placedCount}/9 model dirakit ke '{PrefabOutputPath}'.");
		}

		private static Texture2D FindAndConfigureAtlas()
		{
			string[] guids = AssetDatabase.FindAssets("Kosan_Atlas t:Texture2D");
			if (guids.Length == 0) return null;

			string path = AssetDatabase.GUIDToAssetPath(guids[0]);
			if (AssetImporter.GetAtPath(path) is TextureImporter importer)
			{
				bool dirty = false;
				if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; dirty = true; }
				if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
				if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
				if (dirty) importer.SaveAndReimport();
			}

			return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
		}

		private static Material CreateOrLoadMaterial(Texture2D atlas, string matPath)
		{
			Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
			if (mat == null)
			{
				Shader shader = Shader.Find("Universal Render Pipeline/Lit")
					?? Shader.Find("Universal Render Pipeline/Simple Lit")
					?? Shader.Find("Standard");
				mat = new Material(shader);
				AssetDatabase.CreateAsset(mat, matPath);
			}

			if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", atlas);
			if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", atlas);
			if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.12f);
			EditorUtility.SetDirty(mat);
			return mat;
		}

		private static GameObject FindModelByName(string objName)
		{
			string[] guids = AssetDatabase.FindAssets($"{objName} t:Model");
			foreach (string guid in guids)
			{
				string path = AssetDatabase.GUIDToAssetPath(guid);
				if (Path.GetFileNameWithoutExtension(path) == objName)
				{
					return AssetDatabase.LoadAssetAtPath<GameObject>(path);
				}
			}
			return null;
		}

		private static void ApplyMaterialRecursively(GameObject go, Material mat)
		{
			foreach (MeshRenderer mr in go.GetComponentsInChildren<MeshRenderer>(true))
			{
				Material[] mats = new Material[mr.sharedMaterials.Length];
				for (int i = 0; i < mats.Length; i++) mats[i] = mat;
				mr.sharedMaterials = mats;
			}
		}

		private static void AddFittedBoxCollider(GameObject go)
		{
			MeshRenderer[] renderers = go.GetComponentsInChildren<MeshRenderer>(true);
			if (renderers.Length == 0) return;

			Bounds worldBounds = renderers[0].bounds;
			for (int i = 1; i < renderers.Length; i++)
			{
				worldBounds.Encapsulate(renderers[i].bounds);
			}

			BoxCollider box = go.GetComponent<BoxCollider>() ?? go.AddComponent<BoxCollider>();
			box.center = go.transform.InverseTransformPoint(worldBounds.center);
			Vector3 localSize = go.transform.InverseTransformVector(worldBounds.size);
			box.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
		}

		private static void AddRoomCollisionBounds(Transform parent)
		{
			GameObject colRoot = new GameObject("RoomColliders");
			colRoot.transform.SetParent(parent, false);

			CreateBox(colRoot.transform, "FloorCollider",     new Vector3( 0.0f,  0.05f,  0.0f), new Vector3(4.0f, 0.10f, 4.0f));
			CreateBox(colRoot.transform, "WallBackZ",         new Vector3( 0.0f,  1.30f,  1.90f), new Vector3(4.0f, 2.50f, 0.20f));
			CreateBox(colRoot.transform, "WallBackX",         new Vector3( 1.90f, 1.30f,  0.0f), new Vector3(0.20f, 2.50f, 4.0f));
			CreateBox(colRoot.transform, "InvisibleFrontZ",   new Vector3( 0.0f,  1.30f, -1.98f), new Vector3(4.0f, 2.50f, 0.12f));
			CreateBox(colRoot.transform, "InvisibleFrontX",   new Vector3(-1.98f, 1.30f,  0.0f), new Vector3(0.12f, 2.50f, 4.0f));
		}

		private static void CreateBox(Transform parent, string name, Vector3 center, Vector3 size)
		{
			GameObject go = new GameObject(name);
			go.transform.SetParent(parent, false);
			go.transform.localPosition = center;
			BoxCollider bc = go.AddComponent<BoxCollider>();
			bc.size = size;
		}

		private static void CreateMarker(Transform parent, string name, Vector3 pos, Quaternion rot)
		{
			GameObject go = new GameObject(name);
			go.transform.SetParent(parent, false);
			go.transform.localPosition = pos;
			go.transform.localRotation = rot;
		}

		private static void EnsureDirectory(string folderPath)
		{
			if (!AssetDatabase.IsValidFolder(folderPath))
			{
				AssetDatabase.CreateFolder("Assets", "Prefabs");
			}
		}
	}
}