#if UNITY_EDITOR
using System.Collections.Generic;
using IsometricMobile.Kitchen;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.UIElements;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace IsometricMobile.Editor
{
	/// <summary>
	/// Configures KosanPlayer.unity end-to-end: registers it in Build Settings (disabling Kota.unity),
	/// creates DailyReportPanelSettings + prefab, adds Spawn_FromTown, TownHudBootstrap, EventSystem,
	/// KosanBedStation on Kosan_Kasur, colliders for Door_BackToTown, and verifies Door_Kosan link in TownStreetScene.
	/// </summary>
	public static class KosanPlayerSetupEditor
	{
		private const string KosanScenePath = "Assets/Scenes/KosanPlayer.unity";
		private const string TownScenePath = "Assets/Scenes/TownStreetScene.unity";
		private const string KotaScenePath = "Assets/Scenes/Kota.unity";
		private const string DailyReportUxmlPath = "Assets/UI/Toolkit/DailyReportModal.uxml";
		private const string DailyReportPanelSettingsPath = "Assets/UI/Toolkit/DailyReportPanelSettings.asset";
		private const string SourcePanelSettingsPath = "Assets/UI/Toolkit/SmartphoneWarungPanelSettings.asset";
		private const string DailyReportPrefabPath = "Assets/Resources/UI/DailyReportModal.prefab";

		[MenuItem("Tools/Isometric Mobile/Setup KosanPlayer Loop")]
		public static void SetupAll()
		{
			UpdateBuildSettings();
			CreateDailyReportAssets(out PanelSettings reportSettings, out VisualTreeAsset reportUxml, out GameObject reportPrefab);
			string townDoorReport = VerifyTownDoorKosan();
			string kosanReport = ConfigureKosanScene(reportSettings, reportUxml, reportPrefab);
			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
			Debug.Log($"[KosanPlayerSetup] DONE!\nBuildSettings updated.\n{townDoorReport}\n{kosanReport}");
		}

		private static void UpdateBuildSettings()
		{
			List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
			bool hasKosan = false;
			bool disabledKota = false;

			for (int i = 0; i < scenes.Count; i++)
			{
				if (scenes[i].path == KosanScenePath)
				{
					scenes[i].enabled = true;
					hasKosan = true;
				}
				else if (scenes[i].path == KotaScenePath)
				{
					scenes[i].enabled = false;
					disabledKota = true;
				}
			}

			if (!hasKosan)
			{
				scenes.Add(new EditorBuildSettingsScene(KosanScenePath, true));
			}

			EditorBuildSettings.scenes = scenes.ToArray();
			Debug.Log($"[KosanPlayerSetup] EditorBuildSettings: KosanPlayer enabled (added={!hasKosan}), Kota disabled={disabledKota}.");
		}

		private static void CreateDailyReportAssets(
			out PanelSettings reportSettings,
			out VisualTreeAsset reportUxml,
			out GameObject reportPrefab)
		{
			reportUxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(DailyReportUxmlPath);
			reportSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(DailyReportPanelSettingsPath);

			if (reportSettings == null)
			{
				PanelSettings source = AssetDatabase.LoadAssetAtPath<PanelSettings>(SourcePanelSettingsPath);
				if (source != null)
				{
					AssetDatabase.CopyAsset(SourcePanelSettingsPath, DailyReportPanelSettingsPath);
					AssetDatabase.ImportAsset(DailyReportPanelSettingsPath);
					reportSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(DailyReportPanelSettingsPath);
				}
				else
				{
					reportSettings = ScriptableObject.CreateInstance<PanelSettings>();
					AssetDatabase.CreateAsset(reportSettings, DailyReportPanelSettingsPath);
				}
			}

			if (reportSettings != null)
			{
				reportSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
				reportSettings.referenceResolution = new Vector2Int(1920, 1080);
				reportSettings.match = 0.5f;
				reportSettings.sortingOrder = 600;
				EditorUtility.SetDirty(reportSettings);
			}

			if (!AssetDatabase.IsValidFolder("Assets/Resources"))
			{
				AssetDatabase.CreateFolder("Assets", "Resources");
			}
			if (!AssetDatabase.IsValidFolder("Assets/Resources/UI"))
			{
				AssetDatabase.CreateFolder("Assets/Resources", "UI");
			}

			GameObject temp = new GameObject("DailyReportModal");
			UIDocument doc = temp.AddComponent<UIDocument>();
			doc.panelSettings = reportSettings;
			doc.visualTreeAsset = reportUxml;
			doc.sortingOrder = 600;

			DailyReportModalUI modal = temp.AddComponent<DailyReportModalUI>();
			SerializedObject so = new SerializedObject(modal);
			so.FindProperty("uiDocument").objectReferenceValue = doc;
			so.FindProperty("panelSettingsAsset").objectReferenceValue = reportSettings;
			so.FindProperty("reportUxml").objectReferenceValue = reportUxml;
			so.ApplyModifiedPropertiesWithoutUndo();

			reportPrefab = PrefabUtility.SaveAsPrefabAsset(temp, DailyReportPrefabPath);
			Object.DestroyImmediate(temp);
		}

		private static string VerifyTownDoorKosan()
		{
			Scene townScene = EditorSceneManager.OpenScene(TownScenePath, OpenSceneMode.Single);
			GameObject doorKosanGo = GameObject.Find("Door_Kosan");
			if (doorKosanGo == null)
			{
				return "Town: Door_Kosan NOT FOUND";
			}

			bool modified = false;
			SceneTransitionStation station = doorKosanGo.GetComponent<SceneTransitionStation>();
			if (station != null)
			{
				SerializedObject so = new SerializedObject(station);
				if (so.FindProperty("targetSceneName").stringValue != "KosanPlayer")
				{
					so.FindProperty("targetSceneName").stringValue = "KosanPlayer";
					modified = true;
				}
				if (so.FindProperty("targetSpawnPointId").stringValue != "InsideKosan")
				{
					so.FindProperty("targetSpawnPointId").stringValue = "InsideKosan";
					modified = true;
				}
				if (string.IsNullOrWhiteSpace(so.FindProperty("placeDisplayName").stringValue))
				{
					so.FindProperty("placeDisplayName").stringValue = "Kosan";
					modified = true;
				}
				so.FindProperty("blockWhenStoreIsOpen").boolValue = false;
				so.FindProperty("showInteractPopup").boolValue = true;
				so.ApplyModifiedPropertiesWithoutUndo();
			}

			Collider col = doorKosanGo.GetComponentInChildren<Collider>();
			if (col == null)
			{
				BoxCollider box = doorKosanGo.AddComponent<BoxCollider>();
				box.isTrigger = true;
				box.center = new Vector3(0f, 1.0f, 0f);
				box.size = new Vector3(1.8f, 2.2f, 1.8f);
				modified = true;
			}

			if (modified)
			{
				EditorUtility.SetDirty(doorKosanGo);
				EditorSceneManager.MarkSceneDirty(townScene);
				EditorSceneManager.SaveScene(townScene);
			}

			return $"Town: Door_Kosan -> KosanPlayer/InsideKosan (col={(doorKosanGo.GetComponentInChildren<Collider>() != null)}, modified={modified})";
		}

		private static string ConfigureKosanScene(
			PanelSettings reportSettings,
			VisualTreeAsset reportUxml,
			GameObject reportPrefab)
		{
			Scene kosanScene = EditorSceneManager.OpenScene(KosanScenePath, OpenSceneMode.Single);

			// 1. Ensure Door_BackToTown settings & interaction trigger collider
			GameObject doorBackGo = GameObject.Find("Door_BackToTown");
			Vector3 doorWorldPos = new Vector3(-1.5f, 0f, 0.5f);
			if (doorBackGo != null)
			{
				doorWorldPos = doorBackGo.transform.position;
				SceneTransitionStation door = doorBackGo.GetComponent<SceneTransitionStation>();
				if (door != null)
				{
					SerializedObject doorSo = new SerializedObject(door);
					doorSo.FindProperty("targetSceneName").stringValue = "TownStreetScene";
					doorSo.FindProperty("targetSpawnPointId").stringValue = "Front_Kosan";
					doorSo.FindProperty("actionLabel").stringValue = "KELUAR\nKE KOTA";
					doorSo.FindProperty("placeDisplayName").stringValue = "Kota";
					doorSo.FindProperty("blockWhenStoreIsOpen").boolValue = false;
					doorSo.FindProperty("showInteractPopup").boolValue = true;
					doorSo.ApplyModifiedPropertiesWithoutUndo();
				}

				if (doorBackGo.GetComponent<Collider>() == null)
				{
					BoxCollider box = doorBackGo.AddComponent<BoxCollider>();
					box.isTrigger = true;
					box.center = new Vector3(0f, 0.8f, 0f);
					box.size = new Vector3(1.2f, 1.8f, 1.2f);
				}
			}

			// 2. Ensure Spawn_FromTown (SceneSpawnPoint) with spawnId = "InsideKosan" matching Door_Kosan
			GameObject interiorGo = GameObject.Find("Kosan_Interior");
			Vector3 roomCenter = interiorGo != null ? interiorGo.transform.position : Vector3.zero;
			GameObject spawnGo = GameObject.Find("Spawn_FromTown");
			if (spawnGo == null)
			{
				spawnGo = new GameObject("Spawn_FromTown");
			}

			// Position just inside the door, shifted slightly toward the room center at Y=0.05
			Vector3 toCenter = roomCenter - doorWorldPos;
			toCenter.y = 0f;
			Vector3 inwardDir = toCenter.sqrMagnitude > 0.01f ? toCenter.normalized : Vector3.right;
			spawnGo.transform.position = new Vector3(doorWorldPos.x, 0.05f, doorWorldPos.z) + inwardDir * 0.9f;
			spawnGo.transform.rotation = Quaternion.LookRotation(inwardDir, Vector3.up);

			SceneSpawnPoint sp = spawnGo.GetComponent<SceneSpawnPoint>();
			if (sp == null) sp = spawnGo.AddComponent<SceneSpawnPoint>();
			SerializedObject spSo = new SerializedObject(sp);
			spSo.FindProperty("spawnId").stringValue = "InsideKosan";
			spSo.FindProperty("isDefaultSpawn").boolValue = true;
			spSo.ApplyModifiedPropertiesWithoutUndo();

			// 3. Ensure KosanBedStation on Kosan_Kasur with trigger collider sized cleanly to bed bounds
			GameObject kasurGo = GameObject.Find("Kosan_Kasur");
			bool bedWired = false;
			if (kasurGo != null)
			{
				if (kasurGo.GetComponent<KosanBedStation>() == null)
				{
					kasurGo.AddComponent<KosanBedStation>();
				}

				// Add an interaction trigger collider on Kosan_Kasur root so player approaching from any side detects it
				BoxCollider bedTrigger = kasurGo.GetComponent<BoxCollider>();
				if (bedTrigger == null)
				{
					bedTrigger = kasurGo.AddComponent<BoxCollider>();
				}
				bedTrigger.isTrigger = true;
				Renderer[] rends = kasurGo.GetComponentsInChildren<Renderer>();
				if (rends != null && rends.Length > 0)
				{
					Bounds b = rends[0].bounds;
					for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
					Vector3 localCenter = kasurGo.transform.InverseTransformPoint(b.center);
					Vector3 lossy = kasurGo.transform.lossyScale;
					float sx = Mathf.Abs(lossy.x) > 0.001f ? Mathf.Abs(lossy.x) : 1f;
					float sy = Mathf.Abs(lossy.y) > 0.001f ? Mathf.Abs(lossy.y) : 1f;
					float sz = Mathf.Abs(lossy.z) > 0.001f ? Mathf.Abs(lossy.z) : 1f;
					bedTrigger.center = localCenter;
					bedTrigger.size = new Vector3((b.size.x + 0.35f) / sx, Mathf.Max(1.0f, b.size.y) / sy, (b.size.z + 0.35f) / sz);
				}
				else
				{
					bedTrigger.center = new Vector3(0f, 0.5f, 0f);
					bedTrigger.size = new Vector3(1.6f, 1.0f, 2.2f);
				}
				bedWired = true;
			}

			// 4. Ensure Main Camera IsometricCameraFollow follows PersistentPlayer inside Kosan
			Camera mainCam = Camera.main;
			if (mainCam != null)
			{
				IsometricCameraFollow camFollow = mainCam.GetComponent<IsometricCameraFollow>();
				if (camFollow != null)
				{
					SerializedObject camSo = new SerializedObject(camFollow);
					camSo.FindProperty("followTarget").boolValue = true;
					camSo.FindProperty("allowAutoAssignTarget").boolValue = true;
					camSo.ApplyModifiedPropertiesWithoutUndo();
				}
			}

			// 5. Ensure EventSystem
			if (Object.FindAnyObjectByType<EventSystem>() == null)
			{
				GameObject esGo = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
				esGo.AddComponent<InputSystemUIInputModule>();
#else
				esGo.AddComponent<StandaloneInputModule>();
#endif
			}

			// 6. Ensure TownHudBootstrap Canvas
			TownHudBootstrap existingHud = Object.FindAnyObjectByType<TownHudBootstrap>(FindObjectsInactive.Include);
			if (existingHud == null)
			{
				GameObject hudGo = new GameObject("KosanHudCanvas", typeof(UnityEngine.Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
				UnityEngine.Canvas canvas = hudGo.GetComponent<UnityEngine.Canvas>();
				canvas.renderMode = RenderMode.ScreenSpaceOverlay;
				canvas.sortingOrder = 0;

				CanvasScaler scaler = hudGo.GetComponent<CanvasScaler>();
				scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
				scaler.referenceResolution = new Vector2(1920f, 1080f);
				scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
				scaler.matchWidthOrHeight = 0.5f;

				existingHud = hudGo.AddComponent<TownHudBootstrap>();
			}

			SerializedObject hudSo = new SerializedObject(existingHud);
			GameObject phonePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/UI/SmartphoneOverlay.prefab");
			if (phonePrefab != null)
			{
				hudSo.FindProperty("smartphoneOverlayPrefab").objectReferenceValue = phonePrefab;
			}
			AssignSprite(hudSo, "cozyCardPanelSprite", "Assets/Art/UI/CozyIcons/Cozy_CardPanel.png");
			AssignSprite(hudSo, "cozyPillBarSprite", "Assets/Art/UI/CozyIcons/Cozy_PillBar.png");
			AssignSprite(hudSo, "cozyButtonSprite", "Assets/Art/UI/CozyIcons/Cozy_Button.png");
			AssignSprite(hudSo, "cozyBarTrackSprite", "Assets/Art/UI/CozyIcons/Cozy_BarTrack.png");
			AssignSprite(hudSo, "cozyBarFillSprite", "Assets/Art/UI/CozyIcons/Cozy_BarFill.png");
			AssignSprite(hudSo, "cozyCircleSprite", "Assets/Art/UI/CozyIcons/Cozy_Circle.png");
			AssignSprite(hudSo, "cozyJoystickRingSprite", "Assets/Art/UI/CozyIcons/Cozy_JoystickRing.png");
			AssignSprite(hudSo, "cozyJoystickKnobSprite", "Assets/Art/UI/CozyIcons/Cozy_JoystickKnob.png");
			AssignSprite(hudSo, "iconCoinSprite", "Assets/Art/UI/CozyIcons/Icon_Coin.png");
			AssignSprite(hudSo, "iconPhoneSprite", "Assets/Art/UI/CozyIcons/Icon_Phone.png");
			AssignSprite(hudSo, "iconActionSprite", "Assets/Art/UI/CozyIcons/Icon_Action.png");
			AssignSprite(hudSo, "iconDoorSprite", "Assets/Art/UI/CozyIcons/Icon_Door.png");
			hudSo.ApplyModifiedPropertiesWithoutUndo();

			// 7. Ensure DailyReportModalUI in KosanPlayer.unity
			DailyReportModalUI existingModal = Object.FindAnyObjectByType<DailyReportModalUI>(FindObjectsInactive.Include);
			if (existingModal == null && reportPrefab != null)
			{
				GameObject inst = PrefabUtility.InstantiatePrefab(reportPrefab) as GameObject;
				if (inst != null)
				{
					inst.name = "DailyReportModalUI";
					existingModal = inst.GetComponent<DailyReportModalUI>();
				}
			}
			if (existingModal != null)
			{
				SerializedObject mSo = new SerializedObject(existingModal);
				mSo.FindProperty("panelSettingsAsset").objectReferenceValue = reportSettings;
				mSo.FindProperty("reportUxml").objectReferenceValue = reportUxml;
				mSo.ApplyModifiedPropertiesWithoutUndo();
			}

			EditorSceneManager.MarkSceneDirty(kosanScene);
			EditorSceneManager.SaveScene(kosanScene);
			return $"Kosan: Spawn_FromTown={spawnGo.transform.position}(InsideKosan), Bed={bedWired}, DoorBack={(doorBackGo != null)}, Hud={(existingHud != null)}, ReportModal={(existingModal != null)}";
		}

		private static void AssignSprite(SerializedObject so, string propName, string path)
		{
			Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(path);
			SerializedProperty prop = so.FindProperty(propName);
			if (prop != null && spr != null)
			{
				prop.objectReferenceValue = spr;
			}
		}
	}
}
#endif
