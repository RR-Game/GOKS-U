#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using IsometricMobile.Kitchen;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace IsometricMobile.Editor
{
	public static class TownShopSceneGenerator
	{
		private const string ShopsFolder = "Assets/Data/Shops";

		[MenuItem("Tools/Isometric Mobile/Generate Town & Shop Scenes (Auto Setup)")]
		public static void GenerateAll()
		{
			EnsureEventSystemPrefabHelper();
			GenerateTownStreetScene();
			GenerateShopScene(
				"WarungKelontongScene",
				"Spawn_FromTown",
				"Shop_WarungKelontong",
				new Color(0.78f, 0.62f, 0.42f));
			GenerateShopScene(
				"Sayur24JamScene",
				"Spawn_FromTown",
				"Shop_Sayur24Jam",
				new Color(0.52f, 0.75f, 0.45f));
			GenerateShopScene(
				"MinimarketScene",
				"Spawn_FromTown",
				"Shop_Minimarket",
				new Color(0.45f, 0.62f, 0.85f));
			GenerateShopScene(
				"KopdesScene",
				"Spawn_FromTown",
				"Shop_Kopdes",
				new Color(0.85f, 0.75f, 0.45f));

			// Update Kios scene: add Spawn_FromTown and exit door to TownStreetScene if missing
			UpdateKiosSceneAddTownExit();

			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
			EditorSceneManager.SaveOpenScenes();
			Debug.Log("[TownShopSceneGenerator] Selesai generate scene Town + 4 Shop + update Kios (Spawn_FromTown + pintu ke TownStreetScene).");
			EditorUtility.DisplayDialog(
				"Generate Selesai",
				"Scene TownStreetScene, WarungKelontongScene, Sayur24JamScene, MinimarketScene, KopdesScene sudah dibuat/diupdate.\n" +
				"Kios.unity ditambah Spawn_FromTown dan pintu keluar ke TownStreetScene (jika belum ada).\n\n" +
				"Cek di Inspector: ShopCounterStation sudah terpasang catalog, SceneTransitionStation sudah di-set.\n" +
				"Pastikan GameSessionManager ada di scene awal (persistent).",
				"OK");
		}

		private static void EnsureEventSystemPrefabHelper()
		{
			// no-op placeholder
		}

		private static void GenerateTownStreetScene()
		{
			string path = "Assets/Scenes/TownStreetScene.unity";
			Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
			scene.name = "TownStreetScene";

			CreateDefaultLightAndCamera();

			GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
			ground.name = "Ground_Town";
			ground.transform.position = new Vector3(0f, 0f, 0f);
			ground.transform.localScale = new Vector3(6f, 1f, 6f);
			var groundMat = NewColorMat(new Color(0.35f, 0.5f, 0.35f));
			ground.GetComponent<MeshRenderer>().sharedMaterial = groundMat;

			var spawnFromKios = new GameObject("Spawn_FromKios");
			spawnFromKios.transform.position = new Vector3(0f, 0f, -8f);
			spawnFromKios.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

			var spawnFromShopReturn = new GameObject("Spawn_FromTownReturn");
			spawnFromShopReturn.transform.position = new Vector3(0f, 0f, 8f);
			spawnFromShopReturn.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

			CreatePlayerAndHud("Spawn_FromKios");

			CreateShopEntrance(scene, "Door_WarungKelontong", new Vector3(-10f, 0f, 2f), "WarungKelontongScene", "FromTown", "MASUK\nWARUNG", new Color(0.78f, 0.62f, 0.42f));
			CreateShopEntrance(scene, "Door_Sayur24Jam", new Vector3(-5f, 0f, 6f), "Sayur24JamScene", "FromTown", "MASUK\nSAYUR 24J", new Color(0.52f, 0.75f, 0.45f));
			CreateShopEntrance(scene, "Door_Minimarket", new Vector3(5f, 0f, 6f), "MinimarketScene", "FromTown", "MASUK\nMINIMARKET", new Color(0.45f, 0.62f, 0.85f));
			CreateShopEntrance(scene, "Door_Kopdes", new Vector3(10f, 0f, 2f), "KopdesScene", "FromTown", "MASUK\nKOPDES", new Color(0.85f, 0.75f, 0.45f));

			CreateDoorToScene("Door_BackToKios", new Vector3(0f, 0f, 10f), "Kios", "FromTown", "KEMBALI\nKE KIOS", false);

			EditorSceneManager.SaveScene(scene, path);
			Debug.Log("[TownShopSceneGenerator] Created/updated: " + path);
		}

		private static void CreateShopEntrance(Scene scene, string name, Vector3 pos, string targetScene, string spawnId, string label, Color tint)
		{
			CreateDoorToScene(name, pos, targetScene, spawnId, label, false, tint);
		}

		private static void CreateDoorToScene(string name, Vector3 pos, string targetScene, string spawnId, string label, bool blockWhenOpen, Color? tint = null)
		{
			GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube);
			door.name = name;
			door.transform.position = pos + new Vector3(0f, 1f, 0f);
			door.transform.localScale = new Vector3(2.2f, 2f, 0.6f);
			var mat = NewColorMat(tint ?? new Color(0.4f, 0.35f, 0.3f));
			door.GetComponent<MeshRenderer>().sharedMaterial = mat;
			// ensure collider exists
			var col = door.GetComponent<BoxCollider>();
			if (col == null) col = door.AddComponent<BoxCollider>();
			col.isTrigger = false;

			var st = door.AddComponent<SceneTransitionStation>();
			SetPrivateField(st, "targetSceneName", targetScene);
			SetPrivateField(st, "targetSpawnPointId", spawnId);
			SetPrivateField(st, "actionLabel", label);
			SetPrivateField(st, "blockWhenStoreIsOpen", blockWhenOpen);
		}

		private static void GenerateShopScene(string sceneName, string spawnId, string catalogAssetName, Color wallTint)
		{
			string path = $"Assets/Scenes/{sceneName}.unity";
			Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
			scene.name = sceneName;

			CreateDefaultLightAndCamera();

			GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
			floor.name = "Floor";
			floor.transform.position = Vector3.zero;
			floor.transform.localScale = new Vector3(4f, 1f, 4f);
			floor.GetComponent<MeshRenderer>().sharedMaterial = NewColorMat(new Color(0.9f, 0.88f, 0.82f));

			CreateWall(new Vector3(0f, 1f, 10f), new Vector3(20f, 2f, 0.5f), wallTint);
			CreateWall(new Vector3(0f, 1f, -10f), new Vector3(20f, 2f, 0.5f), wallTint);
			CreateWall(new Vector3(-10f, 1f, 0f), new Vector3(0.5f, 2f, 20f), wallTint);
			CreateWall(new Vector3(10f, 1f, 0f), new Vector3(0.5f, 2f, 20f), wallTint);

			var spawn = new GameObject($"Spawn_{spawnId}");
			spawn.transform.position = new Vector3(0f, 0f, -6f);
			spawn.transform.rotation = Quaternion.identity;

			CreatePlayerAndHud($"Spawn_{spawnId}");

			GameObject counter = GameObject.CreatePrimitive(PrimitiveType.Cube);
			counter.name = "ShopCounter";
			counter.transform.position = new Vector3(0f, 0.6f, 2f);
			counter.transform.localScale = new Vector3(4f, 1.2f, 1.5f);
			counter.GetComponent<MeshRenderer>().sharedMaterial = NewColorMat(new Color(0.55f, 0.4f, 0.25f));
			var counterCol = counter.GetComponent<BoxCollider>();
			if (counterCol != null) counterCol.isTrigger = false;

			var shopCounter = counter.AddComponent<ShopCounterStation>();
			ShopCatalogDefinition catalog = AssetDatabase.LoadAssetAtPath<ShopCatalogDefinition>($"{ShopsFolder}/{catalogAssetName}.asset");
			if (catalog != null)
			{
				SetPrivateField(shopCounter, "catalog", catalog);
			}
			else
			{
				Debug.LogWarning($"[TownShopSceneGenerator] Catalog tidak ditemukan: {ShopsFolder}/{catalogAssetName}.asset");
			}

			CreateDoorToScene("Door_BackToTown", new Vector3(0f, 0f, -9f), "TownStreetScene", "FromTownReturn", "KEMBALI\nKE JALAN", false, new Color(0.3f, 0.3f, 0.35f));

			EditorSceneManager.SaveScene(scene, path);
			Debug.Log("[TownShopSceneGenerator] Created/updated: " + path);
		}

		private static void CreateWall(Vector3 pos, Vector3 scale, Color c)
		{
			GameObject w = GameObject.CreatePrimitive(PrimitiveType.Cube);
			w.name = "Wall";
			w.transform.position = pos;
			w.transform.localScale = scale;
			w.GetComponent<MeshRenderer>().sharedMaterial = NewColorMat(c);
		}

		private static void CreateDefaultLightAndCamera()
		{
			// Directional Light
			var lightGo = new GameObject("Directional Light");
			var l = lightGo.AddComponent<Light>();
			l.type = LightType.Directional;
			l.intensity = 1.1f;
			lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

			// Camera
			var camGo = new GameObject("Main Camera");
			camGo.tag = "MainCamera";
			var cam = camGo.AddComponent<Camera>();
			cam.orthographic = true;
			cam.orthographicSize = 8f;
			camGo.transform.position = new Vector3(10f, 14f, -10f);
			camGo.transform.rotation = Quaternion.Euler(35f, -45f, 0f);
			camGo.AddComponent<AudioListener>();
		}

		private static void CreatePlayerAndHud(string spawnNameLookup)
		{
			// Player
			GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
			player.name = "PlayerDummy";
			player.transform.position = new Vector3(0f, 1f, -6f);
			player.GetComponent<MeshRenderer>().sharedMaterial = NewColorMat(new Color(0.2f, 0.6f, 0.95f));
			Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
			var cc = player.AddComponent<CharacterController>();
			cc.center = new Vector3(0f, 1f, 0f);
			cc.height = 2f;
			cc.radius = 0.35f;
			player.AddComponent<IsometricCharacterController>();
			player.AddComponent<PlayerCarryInteractor>();

			// Camera follow
			var cam = Camera.main;
			if (cam != null)
			{
				var follow = cam.gameObject.AddComponent<IsometricCameraFollow>();
				SetPrivateField(follow, "target", player.transform);
			}

			// Canvas
			var canvasGo = new GameObject("MobileControlsCanvas");
			var canvas = canvasGo.AddComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			canvasGo.AddComponent<CanvasScaler>();
			canvasGo.AddComponent<GraphicRaycaster>();
#if ENABLE_INPUT_SYSTEM
			var es = Object.FindAnyObjectByType<EventSystem>();
			if (es == null)
			{
				var esGo = new GameObject("EventSystem");
				esGo.AddComponent<EventSystem>();
				esGo.AddComponent<InputSystemUIInputModule>();
			}
#else
			var esLegacy = Object.FindAnyObjectByType<EventSystem>();
			if (esLegacy == null)
			{
				var esGo = new GameObject("EventSystem");
				esGo.AddComponent<EventSystem>();
				esGo.AddComponent<StandaloneInputModule>();
			}
#endif
			CreateMinimalPopupUI(canvasGo.transform);
		}

		private static void CreateMinimalPopupUI(Transform canvas)
		{
			// Dim (panel root)
			GameObject dim = new GameObject("ItemPopupDim");
			dim.transform.SetParent(canvas, false);
			var dimImg = dim.AddComponent<Image>();
			dimImg.color = new Color(0f, 0f, 0f, 0.45f);
			var dimRt = dim.GetComponent<RectTransform>();
			dimRt.anchorMin = Vector2.zero; dimRt.anchorMax = Vector2.one; dimRt.offsetMin = Vector2.zero; dimRt.offsetMax = Vector2.zero;

			GameObject panel = new GameObject("ItemPopupPanel");
			panel.transform.SetParent(dim.transform, false);
			var panelImg = panel.AddComponent<Image>();
			panelImg.color = new Color(0.08f, 0.1f, 0.14f, 0.98f);
			var prt = panel.GetComponent<RectTransform>();
			prt.anchorMin = new Vector2(0.5f, 0.5f); prt.anchorMax = new Vector2(0.5f, 0.5f);
			prt.pivot = new Vector2(0.5f, 0.5f); prt.sizeDelta = new Vector2(560f, 640f);

			GameObject titleGo = new GameObject("TitleText");
			titleGo.transform.SetParent(panel.transform, false);
			var title = titleGo.AddComponent<Text>();
			title.text = "DAFTAR";
			title.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			title.fontSize = 24;
			title.color = Color.white;
			title.alignment = TextAnchor.MiddleLeft;
			var trt = title.GetComponent<RectTransform>();
			trt.anchorMin = new Vector2(0f, 1f); trt.anchorMax = new Vector2(1f, 1f);
			trt.pivot = new Vector2(0.5f, 1f); trt.anchoredPosition = new Vector2(0f, -12f); trt.sizeDelta = new Vector2(-80f, 40f);

			GameObject closeGo = new GameObject("CloseBtn");
			closeGo.transform.SetParent(panel.transform, false);
			var closeImg = closeGo.AddComponent<Image>();
			closeImg.color = new Color(0.8f, 0.2f, 0.2f);
			var closeBtn = closeGo.AddComponent<Button>();
			var crt = closeGo.GetComponent<RectTransform>();
			crt.anchorMin = new Vector2(1f, 1f); crt.anchorMax = new Vector2(1f, 1f);
			crt.pivot = new Vector2(1f, 1f); crt.anchoredPosition = new Vector2(-10f, -10f); crt.sizeDelta = new Vector2(50f, 40f);
			GameObject closeTxt = new GameObject("Txt");
			closeTxt.transform.SetParent(closeGo.transform, false);
			var ct = closeTxt.AddComponent<Text>();
			ct.text = "X"; ct.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); ct.alignment = TextAnchor.MiddleCenter; ct.color = Color.white;
			ct.fontSize = 22;
			var ctrt = closeTxt.GetComponent<RectTransform>(); ctrt.anchorMin = Vector2.zero; ctrt.anchorMax = Vector2.one; ctrt.offsetMin = Vector2.zero; ctrt.offsetMax = Vector2.zero;

			GameObject listGo = new GameObject("ListRoot");
			listGo.transform.SetParent(panel.transform, false);
			var vrt = listGo.AddComponent<RectTransform>();
			vrt.anchorMin = new Vector2(0f, 0f); vrt.anchorMax = new Vector2(1f, 1f);
			vrt.offsetMin = new Vector2(10f, 10f); vrt.offsetMax = new Vector2(-10f, -60f);

			var popup = dim.AddComponent<ItemListPopupUI>();
			SetPrivateField(popup, "panelRoot", dim);
			SetPrivateField(popup, "contentRoot", vrt);
			SetPrivateField(popup, "titleText", title);
			SetPrivateField(popup, "closeButton", closeBtn);
			SetPrivateField(popup, "font", (Font)null);
			SetPrivateField(popup, "rowSprite", (Sprite)null);
			closeBtn.onClick.AddListener(() => dim.SetActive(false));
			dim.SetActive(false);
		}

		private static void UpdateKiosSceneAddTownExit()
		{
			string kiosPath = "Assets/Scenes/Kios.unity";
			if (!File.Exists(kiosPath))
			{
				Debug.LogWarning("[TownShopSceneGenerator] Kios.unity tidak ditemukan, skip update Kios.");
				return;
			}
			var kiosScene = EditorSceneManager.OpenScene(kiosPath, OpenSceneMode.Single);

			// Add Spawn_FromTown if missing
			if (GameObject.Find("Spawn_FromTown") == null)
			{
				var sp = new GameObject("Spawn_FromTown");
				sp.transform.position = new Vector3(0f, 0f, -2f); // dekat pintu masuk dari town, sesuaikan manual
				sp.transform.rotation = Quaternion.identity;
			}

			// Add door to TownStreetScene if no SceneTransitionStation with target TownStreetScene exists
			bool hasTownDoor = false;
			foreach (var st in Object.FindObjectsByType<SceneTransitionStation>(FindObjectsSortMode.None))
			{
				var so = new SerializedObject(st);
				var target = so.FindProperty("targetSceneName");
				if (target != null && target.stringValue == "TownStreetScene")
				{
					hasTownDoor = true;
					break;
				}
			}
			if (!hasTownDoor)
			{
				GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube);
				door.name = "Door_ExitToTown";
				door.transform.position = new Vector3(4.5f, 1f, 0f);
				door.transform.localScale = new Vector3(0.6f, 2f, 2.2f);
				door.GetComponent<MeshRenderer>().sharedMaterial = NewColorMat(new Color(0.35f, 0.25f, 0.2f));
				var st = door.AddComponent<SceneTransitionStation>();
				SetPrivateField(st, "targetSceneName", "TownStreetScene");
				SetPrivateField(st, "targetSpawnPointId", "FromKios");
				SetPrivateField(st, "actionLabel", "KE KOTA");
				SetPrivateField(st, "blockWhenStoreIsOpen", true);
			}

			EditorSceneManager.SaveScene(kiosScene, kiosPath);
			Debug.Log("[TownShopSceneGenerator] Updated Kios.unity: added Spawn_FromTown and/or door to TownStreetScene if missing.");
		}

		private static Material NewColorMat(Color c)
		{
			var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
			var m = new Material(sh);
			if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
			else m.color = c;
			return m;
		}

		private static void SetPrivateField(object obj, string fieldName, object value)
		{
			var f = obj.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
			if (f != null) f.SetValue(obj, value);
		}
	}
}
#endif