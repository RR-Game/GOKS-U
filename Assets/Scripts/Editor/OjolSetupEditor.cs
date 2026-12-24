#if UNITY_EDITOR
using IsometricMobile.Kitchen;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace IsometricMobile.Editor
{
	/// <summary>
	/// Wires OjolOrderManager, OjolPickupCounterStation (movable via Edit Mode),
	/// and Opsi 1 OrderTicketHudUI into Kios.unity without modifying any existing HUD objects.
	/// </summary>
	public static class OjolSetupEditor
	{
		private const string KiosScenePath = "Assets/Scenes/Kios.unity";
		private const string OjolSkinPath = "Assets/Data/Asset/Char/NPC_Customers_OBJ/IndoSkins/Mat_NPC_05_Ojol_Hijau.mat";
		private const string BasePanelSettingsPath = "Assets/UI/Toolkit/SmartphoneWarungPanelSettings.asset";
		private const string OrderPanelSettingsPath = "Assets/UI/Toolkit/OrderTicketPanelSettings.asset";
		private const string OrderUxmlPath = "Assets/UI/Toolkit/OrderTicketHud.uxml";

		[MenuItem("Tools/Isometric Mobile/Setup Ojol System in Kios")]
		public static void SetupInKiosMenu()
		{
			Debug.Log(SetupInKios());
		}

		public static string SetupInKios()
		{
			Scene kios = EditorSceneManager.OpenScene(KiosScenePath, OpenSceneMode.Single);
			CustomerQueueManager queue = Object.FindAnyObjectByType<CustomerQueueManager>();
			GameDayManager day = Object.FindAnyObjectByType<GameDayManager>();
			StoreRatingManager rating = Object.FindAnyObjectByType<StoreRatingManager>();
			MenuProgressionManager menu = Object.FindAnyObjectByType<MenuProgressionManager>();

			// 1) PanelSettings for OrderTicketHudUI (sortingOrder = 95)
			PanelSettings orderPs = AssetDatabase.LoadAssetAtPath<PanelSettings>(OrderPanelSettingsPath);
			if (orderPs == null)
			{
				if (AssetDatabase.LoadAssetAtPath<PanelSettings>(BasePanelSettingsPath) != null)
				{
					AssetDatabase.CopyAsset(BasePanelSettingsPath, OrderPanelSettingsPath);
					orderPs = AssetDatabase.LoadAssetAtPath<PanelSettings>(OrderPanelSettingsPath);
				}
			}
			if (orderPs != null)
			{
				orderPs.sortingOrder = 95;
				EditorUtility.SetDirty(orderPs);
			}
			VisualTreeAsset orderUxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(OrderUxmlPath);

			// 2) OjolOrderManager
			OjolOrderManager ojol = Object.FindAnyObjectByType<OjolOrderManager>(FindObjectsInactive.Include);
			if (ojol == null)
			{
				GameObject go = new GameObject("OjolOrderManager");
				Undo.RegisterCreatedObjectUndo(go, "Create OjolOrderManager");
				ojol = go.AddComponent<OjolOrderManager>();
			}

			GameObject pickupGo = GameObject.Find("OjolPickupPoint");
			if (pickupGo == null)
			{
				pickupGo = new GameObject("OjolPickupPoint");
				Undo.RegisterCreatedObjectUndo(pickupGo, "Create OjolPickupPoint");
			}

			// 3) Dedicated OjolPickupCounterStation (movable via KitchenEditModeController)
			OjolPickupCounterStation counter = Object.FindAnyObjectByType<OjolPickupCounterStation>(FindObjectsInactive.Include);
			if (counter == null)
			{
				GameObject cGo = GameObject.Find("OjolPickupCounter");
				if (cGo == null)
				{
					cGo = new GameObject("OjolPickupCounter");
					Undo.RegisterCreatedObjectUndo(cGo, "Create OjolPickupCounter");
				}
				cGo.transform.position = new Vector3(2.8f, 0f, -0.8f);

				BoxCollider col = cGo.GetComponent<BoxCollider>();
				if (col == null) col = cGo.AddComponent<BoxCollider>();
				col.center = new Vector3(0f, 0.48f, 0f);
				col.size = new Vector3(1.2f, 0.96f, 0.68f);

				// Visual root (warm wooden counter + green Ojol top strip)
				GameObject vis = new GameObject("VisualRoot");
				vis.transform.SetParent(cGo.transform, false);

				GameObject baseBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
				baseBox.name = "CounterBody";
				baseBox.transform.SetParent(vis.transform, false);
				baseBox.transform.localPosition = new Vector3(0f, 0.44f, 0f);
				baseBox.transform.localScale = new Vector3(1.18f, 0.88f, 0.62f);
				Object.DestroyImmediate(baseBox.GetComponent<Collider>());
				var bodyMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
				bodyMat.color = new Color32(142, 92, 54, 255);
				AssetDatabase.CreateAsset(bodyMat, "Assets/Data/Mat_OjolCounter_Wood.mat");
				baseBox.GetComponent<Renderer>().sharedMaterial = bodyMat;

				GameObject topBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
				topBox.name = "CounterTopGreen";
				topBox.transform.SetParent(vis.transform, false);
				topBox.transform.localPosition = new Vector3(0f, 0.91f, 0f);
				topBox.transform.localScale = new Vector3(1.24f, 0.08f, 0.68f);
				Object.DestroyImmediate(topBox.GetComponent<Collider>());
				var topMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
				topMat.color = new Color32(59, 138, 85, 255);
				AssetDatabase.CreateAsset(topMat, "Assets/Data/Mat_OjolCounter_Green.mat");
				topBox.GetComponent<Renderer>().sharedMaterial = topMat;

				// Driver stand point in front of counter
				GameObject standGo = new GameObject("DriverStandPoint");
				standGo.transform.SetParent(cGo.transform, false);
				standGo.transform.localPosition = new Vector3(0f, 0f, -0.85f);
				standGo.transform.localRotation = Quaternion.identity;

				// Highlight marker
				GameObject hl = GameObject.CreatePrimitive(PrimitiveType.Cube);
				hl.name = "HighlightMarker";
				hl.transform.SetParent(cGo.transform, false);
				hl.transform.localPosition = new Vector3(0f, 0.04f, 0f);
				hl.transform.localScale = new Vector3(1.32f, 0.04f, 0.80f);
				Object.DestroyImmediate(hl.GetComponent<Collider>());
				hl.SetActive(false);

				PlaceableEquipment pe = cGo.AddComponent<PlaceableEquipment>();
				SerializedObject peSo = new SerializedObject(pe);
				peSo.FindProperty("displayName").stringValue = "Counter Ojol";
				peSo.FindProperty("autoSnapOnStart").boolValue = true;
				peSo.ApplyModifiedProperties();

				counter = cGo.AddComponent<OjolPickupCounterStation>();
				SerializedObject cSo = new SerializedObject(counter);
				cSo.FindProperty("ojolManager").objectReferenceValue = ojol;
				cSo.FindProperty("driverStandPoint").objectReferenceValue = standGo.transform;
				cSo.FindProperty("highlightMarker").objectReferenceValue = hl;
				cSo.FindProperty("visualRoot").objectReferenceValue = vis;
				cSo.ApplyModifiedProperties();
			}

			// 4) Wire OjolOrderManager
			SerializedObject ojolSo = new SerializedObject(ojol);
			ojolSo.Update();
			ojolSo.FindProperty("queueManager").objectReferenceValue = queue;
			ojolSo.FindProperty("dayManager").objectReferenceValue = day;
			ojolSo.FindProperty("ratingManager").objectReferenceValue = rating;
			ojolSo.FindProperty("menuProgression").objectReferenceValue = menu;
			ojolSo.FindProperty("pickupCounter").objectReferenceValue = counter;

			Material ojolMat = AssetDatabase.LoadAssetAtPath<Material>(OjolSkinPath);
			if (ojolMat != null)
			{
				ojolSo.FindProperty("ojolSkinMaterial").objectReferenceValue = ojolMat;
			}

			if (queue != null)
			{
				SerializedObject qSo = new SerializedObject(queue);
				Transform sp = qSo.FindProperty("spawnPoint").objectReferenceValue as Transform;
				Transform ep = qSo.FindProperty("exitPoint").objectReferenceValue as Transform;
				ojolSo.FindProperty("spawnPoint").objectReferenceValue = sp;
				ojolSo.FindProperty("exitPoint").objectReferenceValue = ep;

				SerializedProperty slotsProp = qSo.FindProperty("queueSlots");
				if (slotsProp != null && slotsProp.arraySize > 0)
				{
					Transform slot0 = slotsProp.GetArrayElementAtIndex(0).objectReferenceValue as Transform;
					if (slot0 != null)
					{
						pickupGo.transform.position = slot0.position + slot0.right * 1.45f;
						pickupGo.transform.rotation = slot0.rotation;
					}
				}
				ojolSo.FindProperty("pickupPoint").objectReferenceValue = pickupGo.transform;

				SerializedProperty srcPrefabs = qSo.FindProperty("npcVisualPrefabs");
				SerializedProperty dstPrefabs = ojolSo.FindProperty("npcVisualPrefabs");
				if (srcPrefabs != null && dstPrefabs != null)
				{
					dstPrefabs.ClearArray();
					for (int i = 0; i < srcPrefabs.arraySize; i++)
					{
						dstPrefabs.InsertArrayElementAtIndex(i);
						dstPrefabs.GetArrayElementAtIndex(i).objectReferenceValue = srcPrefabs.GetArrayElementAtIndex(i).objectReferenceValue;
					}
				}

				ojolSo.FindProperty("overheadBubbleSprite").objectReferenceValue = qSo.FindProperty("overheadBubbleSprite").objectReferenceValue;
				ojolSo.FindProperty("overheadTrackSprite").objectReferenceValue = qSo.FindProperty("overheadTrackSprite").objectReferenceValue;
				ojolSo.FindProperty("overheadFillSprite").objectReferenceValue = qSo.FindProperty("overheadFillSprite").objectReferenceValue;
				ojolSo.FindProperty("uiFont").objectReferenceValue = qSo.FindProperty("uiFont").objectReferenceValue;
			}

			ojolSo.ApplyModifiedProperties();
			EditorUtility.SetDirty(ojol);

			// 5) Wire OrderTicketHudUI (Opsi 1 Order Ticket Rail + Slide-In Notif)
			OrderTicketHudUI ticketHud = Object.FindAnyObjectByType<OrderTicketHudUI>(FindObjectsInactive.Include);
			if (ticketHud == null)
			{
				GameObject hudGo = new GameObject("OrderTicketHudUI");
				Undo.RegisterCreatedObjectUndo(hudGo, "Create OrderTicketHudUI");
				UIDocument doc = hudGo.AddComponent<UIDocument>();
				doc.panelSettings = orderPs;
				doc.visualTreeAsset = orderUxml;
				doc.sortingOrder = 95;
				ticketHud = hudGo.AddComponent<OrderTicketHudUI>();
			}

			SerializedObject tSo = new SerializedObject(ticketHud);
			tSo.Update();
			UIDocument tDoc = ticketHud.GetComponent<UIDocument>();
			if (tDoc != null)
			{
				tDoc.panelSettings = orderPs;
				tDoc.visualTreeAsset = orderUxml;
				tDoc.sortingOrder = 95;
			}
			tSo.FindProperty("uiDocument").objectReferenceValue = tDoc;
			tSo.FindProperty("panelSettingsAsset").objectReferenceValue = orderPs;
			tSo.FindProperty("hudUxml").objectReferenceValue = orderUxml;
			tSo.ApplyModifiedProperties();
			EditorUtility.SetDirty(ticketHud);

			EditorSceneManager.MarkSceneDirty(kios);
			EditorSceneManager.SaveScene(kios);
			AssetDatabase.SaveAssets();

			return $"OjolSetup OK: manager={ojol != null}, counter={counter != null}, ticketHud={ticketHud != null}, orderPs={orderPs != null}, orderUxml={orderUxml != null}";
		}
	}
}
#endif
