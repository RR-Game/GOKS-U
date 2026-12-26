#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace IsometricMobile.Kitchen.CounterProto.Editor
{
    /// <summary>
    /// Standalone Editor builder for Assets/Scenes/KiosCounterPrototype.unity.
    /// Does not modify any existing scenes or legacy Kitchen/Stations scripts.
    /// </summary>
    public static class CounterPrototypeSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/KiosCounterPrototype.unity";
        private const string GeneratedMatFolder = "Assets/Scripts/Kitchen/CounterPrototype/GeneratedMaterials";

        private const string StoveObjPath = "Assets/Data/Asset/Kompor/Stove_Lv1.obj";
        private const string WokObjPath = "Assets/Data/Asset/Kompor/Wok_Pan.obj";
        private const string RiceCookerObjPath = "Assets/Data/Asset/Rice Cooker & meja/unity_obj/RiceCooker_Lv1.obj";
        private const string FoodWarmerObjPath = "Assets/Data/Asset/FoodWarmer_Rack_Empty_OBJ/FoodWarmer_Rack_Empty.obj";
        private const string TrashBinObjPath = "Assets/Data/Asset/Voxel_Kitchen_Props/unity_obj/Trash_Bin.obj";

        private const string NpcRoot = "Assets/Data/Asset/Char/NPC_Customers_OBJ";
        private const string CozyIconsRoot = "Assets/Art/UI/CozyIcons";

        private static readonly Color WoodDark = new Color32(82, 49, 27, 255);
        private static readonly Color WoodWarm = new Color32(158, 108, 66, 255);
        private static readonly Color WoodCounterTop = new Color32(198, 148, 96, 255);
        private static readonly Color CreamWall = new Color32(246, 232, 206, 255);
        private static readonly Color FloorTile = new Color32(214, 198, 174, 255);
        private static readonly Color OjolGreen = new Color32(66, 134, 82, 255);
        private static readonly Color StreetGray = new Color32(138, 142, 148, 255);
        private static readonly Color SidewalkColor = new Color32(210, 204, 192, 255);
        private static readonly Color SkyBlue = new Color32(186, 224, 245, 255);

        [MenuItem("Tools/Isometric Mobile/Build KiosCounterPrototype Scene")]
        public static void BuildSceneMenu()
        {
            string msg = BuildScene();
            Debug.Log("[CounterPrototypeSceneBuilder] " + msg);
        }

        public static string BuildScene()
        {
            EnsureFolder(GeneratedMatFolder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Load CozyIcons sprites
            Sprite cardSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{CozyIconsRoot}/Cozy_CardPanel.png");
            Sprite pillSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{CozyIconsRoot}/Cozy_PillBar.png");
            Sprite buttonSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{CozyIconsRoot}/Cozy_Button.png");
            Sprite circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{CozyIconsRoot}/Cozy_Circle.png");
            Sprite coinSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{CozyIconsRoot}/Icon_Coin.png");
            Sprite barSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{CozyIconsRoot}/Cozy_BarFill.png") ?? pillSprite;

            // 1. Camera (Perspective, static behind counter facing +Z, ~22° down, FOV 48°, NO post-processing)
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = false;
            cam.fieldOfView = 46f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = SkyBlue;
            camGo.transform.position = new Vector3(0.08f, 2.40f, -3.16f);
            camGo.transform.rotation = Quaternion.Euler(21.5f, 0f, 0f);
            camGo.AddComponent<AudioListener>();

            UniversalAdditionalCameraData camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = false;
            camData.antialiasing = AntialiasingMode.None;

            // 2. Lighting (Directional Light with NO shadows + warm cozy Trilight ambient)
            GameObject lightGo = new GameObject("Directional Light");
            Light dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(1.00f, 0.94f, 0.84f);
            dirLight.intensity = 0.88f;
            dirLight.shadows = LightShadows.None;
            lightGo.transform.rotation = Quaternion.Euler(46f, -24f, 0f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.74f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.68f, 0.60f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.46f, 0.38f, 0.32f);
            RenderSettings.fog = false;

            // 3. EventSystem
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            esGo.AddComponent<InputSystemUIInputModule>();
#else
            esGo.AddComponent<StandaloneInputModule>();
#endif

            // 4. Environment materials (URP/Simple Lit, matte, GPU instancing)
            Material matFloor = GetOrCreateSimpleLitMaterial("Mat_CP_Floor", FloorTile);
            Material matCounterTop = GetOrCreateSimpleLitMaterial("Mat_CP_CounterTop", WoodCounterTop);
            Material matWoodBase = GetOrCreateSimpleLitMaterial("Mat_CP_WoodBase", WoodWarm);
            Material matWoodDark = GetOrCreateSimpleLitMaterial("Mat_CP_WoodDark", WoodDark);
            Material matWall = GetOrCreateSimpleLitMaterial("Mat_CP_Wall", CreamWall);
            Material matOjol = GetOrCreateSimpleLitMaterial("Mat_CP_OjolGreen", OjolGreen);
            Material matStreet = GetOrCreateSimpleLitMaterial("Mat_CP_Street", StreetGray);
            Material matSidewalk = GetOrCreateSimpleLitMaterial("Mat_CP_Sidewalk", SidewalkColor);
            Material matRing = GetOrCreateUnlitTransparentMaterial("Mat_CP_HighlightRing", new Color(1f, 1f, 1f, 0.2f));

            // 5. Simple Room & Counter Backdrop
            GameObject envRoot = new GameObject("CounterEnvironment");
            BuildEnvironment(envRoot.transform, font, matFloor, matCounterTop, matWoodBase, matWoodDark, matWall, matOjol, matStreet, matSidewalk);

            // 6. Stations Root (Left -> Right)
            GameObject stationsRoot = new GameObject("Stations");

            // 6a. Rice Cooker (left, on counter Y = 0.88)
            GameObject riceGo = BuildRiceCookerStation(
                stationsRoot.transform,
                new Vector3(-1.66f, 0.88f, -0.02f),
                font,
                pillSprite,
                circleSprite,
                out Canvas riceCanvas,
                out Text riceStatusText,
                out Image riceStatusBg,
                out GameObject riceProgressRoot,
                out Image riceProgressFill);

            // 6b. Wok 1 (center-left, freestanding Stove_Lv1 at Y = 0.0 + Wok_Pan at Y = 0.96)
            CounterWokSlot wok1 = BuildWokStation(
                stationsRoot.transform,
                0,
                "Wok 1",
                new Vector3(-0.76f, 0f, 0.04f),
                font,
                pillSprite,
                circleSprite,
                buttonSprite,
                matRing);

            // 6c. Wok 2 (center)
            CounterWokSlot wok2 = BuildWokStation(
                stationsRoot.transform,
                1,
                "Wok 2",
                new Vector3(0.22f, 0f, 0.04f),
                font,
                pillSprite,
                circleSprite,
                buttonSprite,
                matRing);

            // 6d. PrepRack (right, on counter Y = 0.88, scaled compact so Ojol sightline stays clear)
            CounterPrepRack prepRack = BuildPrepRackStation(
                stationsRoot.transform,
                new Vector3(1.06f, 0.88f, 0.06f),
                font,
                pillSprite,
                matRing);

            // 6e. TrashBin (far right, seated on low wood riser so fully tappable above Lauk tray)
            BuildTrashBinStation(
                stationsRoot.transform,
                new Vector3(1.86f, 0.30f, -0.10f),
                matWoodDark);

            // 7. Customer Queue (3 regular slots at left-center window + 1 Ojol slot at right green window)
            CounterCustomerQueue queue = BuildCustomerQueue(
                font,
                pillSprite,
                barSprite,
                cam);

            // 8. HUD Canvas
            GameObject hudGo = new GameObject("CounterPrototypeHUD");
            CounterPrototypeHUD hud = hudGo.AddComponent<CounterPrototypeHUD>();
            hud.cardSprite = cardSprite;
            hud.pillSprite = pillSprite;
            hud.buttonSprite = buttonSprite;
            hud.coinSprite = coinSprite;

            // 9. Manager (wire all 10 IngredientDefinition & 14 RecipeDefinition assets)
            GameObject mgrGo = new GameObject("CounterPrototypeManager");
            CounterPrototypeManager mgr = mgrGo.AddComponent<CounterPrototypeManager>();
            mgr.mainCamera = cam;
            mgr.hud = hud;
            mgr.customerQueue = queue;
            mgr.prepRack = prepRack;
            mgr.woks = new[] { wok1, wok2 };
            mgr.riceWorldCanvas = riceCanvas;
            mgr.riceStatusText = riceStatusText;
            mgr.riceStatusBg = riceStatusBg;
            mgr.riceProgressRoot = riceProgressRoot;
            mgr.riceProgressFill = riceProgressFill;
            mgr.maxRicePortions = 5;
            mgr.riceCookDuration = 2.0f;
            mgr.defaultIngredientStock = 20;

            mgr.berasIngredient = LoadIngredient("Ing_Beras");
            mgr.nasiIngredient = LoadIngredient("Ing_Nasi");
            mgr.leftCarboIngredients = new[]
            {
                LoadIngredient("Ing_Nasi"),
                LoadIngredient("Ing_Mie"),
                LoadIngredient("Ing_Kwetiau")
            }.Where(x => x != null).ToArray();

            mgr.rightLaukIngredients = new[]
            {
                LoadIngredient("Ing_Telur"),
                LoadIngredient("Ing_Ayam"),
                LoadIngredient("Ing_Bakso"),
                LoadIngredient("Ing_Sayur"),
                LoadIngredient("Ing_Udang"),
                LoadIngredient("Ing_Sapi")
            }.Where(x => x != null).ToArray();

            mgr.allRecipes = LoadAllRecipes();

            // 10. Save scene
            EditorSceneManager.SaveScene(scene, ScenePath);

            // 11. Append to bottom of EditorBuildSettings.scenes WITHOUT modifying index 0 (KosanPlayer.unity)
            AppendToBuildSettings(ScenePath);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return $"Saved {ScenePath} | Recipes={mgr.allRecipes.Length} | Left={mgr.leftCarboIngredients.Length} | Right={mgr.rightLaukIngredients.Length} | RiceGO={riceGo.name}";
        }

        private static void BuildEnvironment(
            Transform parent,
            Font font,
            Material matFloor,
            Material matCounterTop,
            Material matWoodBase,
            Material matWoodDark,
            Material matWall,
            Material matOjol,
            Material matStreet,
            Material matSidewalk)
        {
            // Interior kitchen floor
            CreatePrimitive(parent, "KitchenFloor", PrimitiveType.Cube, new Vector3(0f, -0.05f, -0.8f), new Vector3(12f, 0.1f, 3.8f), matFloor, false);

            // Exterior sidewalk & simple road strip (no heavy city geometry)
            CreatePrimitive(parent, "ExteriorSidewalk", PrimitiveType.Cube, new Vector3(0f, -0.05f, 1.8f), new Vector3(14f, 0.1f, 2.0f), matSidewalk, false);
            CreatePrimitive(parent, "ExteriorRoad", PrimitiveType.Cube, new Vector3(0f, -0.08f, 4.8f), new Vector3(20f, 0.1f, 4.2f), matStreet, false);

            // Left workbench section (for RiceCooker)
            CreatePrimitive(parent, "WorkbenchLeft_Base", PrimitiveType.Cube, new Vector3(-1.82f, 0.40f, 0.04f), new Vector3(1.18f, 0.80f, 0.78f), matWoodBase, true);
            CreatePrimitive(parent, "WorkbenchLeft_Top", PrimitiveType.Cube, new Vector3(-1.82f, 0.84f, 0.04f), new Vector3(1.24f, 0.08f, 0.86f), matCounterTop, true);

            // Right workbench section (for PrepRack)
            CreatePrimitive(parent, "WorkbenchRight_Base", PrimitiveType.Cube, new Vector3(1.12f, 0.40f, 0.06f), new Vector3(0.84f, 0.80f, 0.78f), matWoodBase, true);
            CreatePrimitive(parent, "WorkbenchRight_Top", PrimitiveType.Cube, new Vector3(1.12f, 0.84f, 0.06f), new Vector3(0.90f, 0.08f, 0.86f), matCounterTop, true);

            // Small wooden riser under TrashBin
            CreatePrimitive(parent, "TrashBin_Riser", PrimitiveType.Cube, new Vector3(1.86f, 0.15f, -0.10f), new Vector3(0.56f, 0.30f, 0.56f), matWoodDark, false);

            // Front serving wall with 2 window openings at Z = +0.72
            CreatePrimitive(parent, "FrontWall_Lower", PrimitiveType.Cube, new Vector3(0f, 0.46f, 0.72f), new Vector3(11.6f, 0.92f, 0.22f), matWall, false);
            // Serving sill ledge across both windows
            CreatePrimitive(parent, "WindowSill_Regular", PrimitiveType.Cube, new Vector3(-0.46f, 0.94f, 0.72f), new Vector3(3.40f, 0.07f, 0.36f), matCounterTop, false);
            CreatePrimitive(parent, "WindowSill_Ojol", PrimitiveType.Cube, new Vector3(2.00f, 0.94f, 0.72f), new Vector3(1.18f, 0.07f, 0.36f), matOjol, false);

            // Side wall pillars creating the 2 window openings:
            // Regular window open X in [-2.05, +1.13] (width 3.18)
            // Ojol window open X in [+1.46, +2.54] (width 1.08)
            CreatePrimitive(parent, "FrontWall_LeftPillar", PrimitiveType.Cube, new Vector3(-3.92f, 1.85f, 0.72f), new Vector3(3.74f, 2.40f, 0.22f), matWall, false);
            CreatePrimitive(parent, "FrontWall_MidPillar", PrimitiveType.Cube, new Vector3(1.295f, 1.65f, 0.72f), new Vector3(0.33f, 1.50f, 0.24f), matWoodDark, false);
            CreatePrimitive(parent, "FrontWall_RightPillar", PrimitiveType.Cube, new Vector3(4.16f, 1.85f, 0.72f), new Vector3(3.24f, 2.40f, 0.22f), matWall, false);

            // Upper header lintel above windows
            CreatePrimitive(parent, "FrontWall_Header", PrimitiveType.Cube, new Vector3(0f, 2.58f, 0.72f), new Vector3(11.6f, 0.64f, 0.24f), matWall, false);

            // Cozy decorative wood trim over Regular Window (clean, unclipped)
            CreatePrimitive(parent, "RegularTrim_Top", PrimitiveType.Cube, new Vector3(-0.46f, 2.26f, 0.68f), new Vector3(3.40f, 0.12f, 0.30f), matWoodDark, false);
            CreatePrimitive(parent, "RegularTrim_Left", PrimitiveType.Cube, new Vector3(-2.12f, 1.59f, 0.68f), new Vector3(0.10f, 1.38f, 0.28f), matWoodDark, false);

            // Green-accented Ojol Window frame & sign
            CreatePrimitive(parent, "OjolTrim_Left", PrimitiveType.Cube, new Vector3(1.46f, 1.59f, 0.66f), new Vector3(0.08f, 1.36f, 0.30f), matOjol, false);
            CreatePrimitive(parent, "OjolTrim_Right", PrimitiveType.Cube, new Vector3(2.54f, 1.59f, 0.66f), new Vector3(0.08f, 1.36f, 0.30f), matOjol, false);
            CreatePrimitive(parent, "OjolTrim_Top", PrimitiveType.Cube, new Vector3(2.00f, 2.26f, 0.66f), new Vector3(1.18f, 0.16f, 0.32f), matOjol, false);

            // World sign "OJOL" centered cleanly on the green top window bar
            Canvas signCanvas = CreateWorldCanvas(parent, "OjolSignCanvas", new Vector3(2.00f, 2.24f, 0.44f), new Vector2(180f, 44f), 0.0040f);
            signCanvas.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
            Text signTxt = CreateWorldText(signCanvas.transform, "SignText", font, "OJOL", 26, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            Stretch(signTxt.rectTransform, 0f);
        }

        private static GameObject BuildRiceCookerStation(
            Transform parent,
            Vector3 worldPos,
            Font font,
            Sprite pillSprite,
            Sprite circleSprite,
            out Canvas worldCanvas,
            out Text statusText,
            out Image statusBg,
            out GameObject progressRoot,
            out Image progressFill)
        {
            GameObject root = new GameObject("Station_RiceCooker");
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            GameObject model = InstantiateObjAsset(RiceCookerObjPath, root.transform, Vector3.zero, Quaternion.Euler(0f, 180f, 0f), 1.15f);
            if (model == null)
            {
                CreatePrimitive(root.transform, "FallbackRice", PrimitiveType.Cylinder, new Vector3(0f, 0.22f, 0f), new Vector3(0.42f, 0.22f, 0.42f), null, false);
            }

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.26f, 0f);
            col.size = new Vector3(0.68f, 0.58f, 0.68f);

            CounterStationTarget target = root.AddComponent<CounterStationTarget>();
            target.stationType = CounterStationType.RiceCooker;

            worldCanvas = CreateWorldCanvas(root.transform, "RiceCooker_WorldUI", new Vector3(0f, 0.66f, 0f), new Vector2(170f, 82f), 0.0040f);
            Image bg = CreateUiImage(worldCanvas.transform, "StatusBg", pillSprite, new Color32(253, 246, 231, 245), false);
            SetRect(bg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(162f, 44f));
            AddOutline(bg.gameObject, WoodDark);
            statusBg = bg;
            statusText = CreateWorldText(bg.transform, "StatusText", font, "Nasi 5/5", 18, WoodDark, FontStyle.Bold, TextAnchor.MiddleCenter);
            Stretch(statusText.rectTransform, 4f);

            GameObject progGo = new GameObject("RiceProgress", typeof(RectTransform));
            progGo.transform.SetParent(worldCanvas.transform, false);
            SetRect(progGo.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 4f), new Vector2(44f, 44f));
            Image progBg = CreateUiImage(progGo.transform, "Bg", circleSprite, new Color(0.25f, 0.16f, 0.10f, 0.65f), false);
            Stretch(progBg.rectTransform, 0f);
            progressFill = CreateUiImage(progGo.transform, "Fill", circleSprite, new Color32(242, 183, 73, 255), false);
            Stretch(progressFill.rectTransform, 3f);
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Radial360;
            progressFill.fillOrigin = (int)Image.Origin360.Top;
            progressFill.fillClockwise = true;
            progressFill.fillAmount = 0f;
            progressRoot = progGo;
            progressRoot.SetActive(false);

            return root;
        }

        private static CounterWokSlot BuildWokStation(
            Transform parent,
            int wokIndex,
            string label,
            Vector3 worldPos,
            Font font,
            Sprite pillSprite,
            Sprite circleSprite,
            Sprite buttonSprite,
            Material ringMat)
        {
            GameObject root = new GameObject($"Station_Wok_{wokIndex + 1}");
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            // Freestanding Stove_Lv1 (height 0.96m, bottom at Y = 0)
            InstantiateObjAsset(StoveObjPath, root.transform, Vector3.zero, Quaternion.Euler(0f, 180f, 0f), 1.0f);

            // Wok_Pan on top of Stove (handle rotated 180° Y to face player -Z)
            InstantiateObjAsset(WokObjPath, root.transform, new Vector3(0f, 0.955f, 0.02f), Quaternion.Euler(0f, 180f, 0f), 1.0f);

            // Dish spawn point right inside the wok
            GameObject dishPoint = new GameObject("DishSpawnPoint");
            dishPoint.transform.SetParent(root.transform, false);
            dishPoint.transform.localPosition = new Vector3(0f, 1.02f, 0.02f);

            // Thin highlight ring right on the stove burner surface around the wok
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "HighlightRing";
            ring.transform.SetParent(root.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.962f, 0.02f);
            ring.transform.localScale = new Vector3(0.60f, 0.006f, 0.60f);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            Renderer ringRen = ring.GetComponent<Renderer>();
            ringRen.sharedMaterial = ringMat;
            ringRen.shadowCastingMode = ShadowCastingMode.Off;
            ringRen.receiveShadows = false;

            // BoxCollider covering stove + wok for forgiving mobile tap
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.68f, 0.0f);
            col.size = new Vector3(0.92f, 1.24f, 0.80f);

            CounterWokSlot slot = root.AddComponent<CounterWokSlot>();
            slot.wokIndex = wokIndex;
            slot.labelName = label;
            slot.highlightRingRenderer = ringRen;
            slot.dishSpawnPoint = dishPoint.transform;

            // World Billboard UI
            Canvas canvas = CreateWorldCanvas(root.transform, "Wok_WorldUI", new Vector3(0f, 1.42f, 0f), new Vector2(210f, 128f), 0.0036f);
            Image bg = CreateUiImage(canvas.transform, "StatusBg", pillSprite, new Color(0.99f, 0.96f, 0.90f, 0.92f), false);
            SetRect(bg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(204f, 56f));
            AddOutline(bg.gameObject, WoodDark);
            Text statusTxt = CreateWorldText(bg.transform, "StatusText", font, $"{label}\n(Kosong)", 16, WoodDark, FontStyle.Bold, TextAnchor.MiddleCenter);
            Stretch(statusTxt.rectTransform, 4f);

            // Radial progress ring (shown while cooking)
            GameObject progGo = new GameObject("CookProgressRing", typeof(RectTransform));
            progGo.transform.SetParent(canvas.transform, false);
            SetRect(progGo.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(56f, 56f));
            Image progBg = CreateUiImage(progGo.transform, "Bg", circleSprite, new Color(0.25f, 0.16f, 0.10f, 0.72f), false);
            Stretch(progBg.rectTransform, 0f);
            Image progFill = CreateUiImage(progGo.transform, "Fill", circleSprite, new Color32(242, 183, 73, 255), false);
            Stretch(progFill.rectTransform, 4f);
            progFill.type = Image.Type.Filled;
            progFill.fillMethod = Image.FillMethod.Radial360;
            progFill.fillOrigin = (int)Image.Origin360.Top;
            progFill.fillClockwise = true;
            progFill.fillAmount = 0f;
            progGo.SetActive(false);

            // Overlay "MASAK" button (shown when ReadyToCook)
            Image btnImg = CreateUiImage(canvas.transform, "CookBtn", buttonSprite, new Color32(79, 138, 91, 255), true);
            SetRect(btnImg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(126f, 44f));
            AddOutline(btnImg.gameObject, WoodDark);
            Button cookBtn = btnImg.gameObject.AddComponent<Button>();
            cookBtn.targetGraphic = btnImg;
            Text cookBtnTxt = CreateWorldText(btnImg.transform, "Txt", font, "MASAK!", 18, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            Stretch(cookBtnTxt.rectTransform, 2f);
            btnImg.gameObject.SetActive(false);

            slot.worldCanvas = canvas;
            slot.statusPanel = bg.gameObject;
            slot.statusText = statusTxt;
            slot.statusBg = bg;
            slot.progressRingRoot = progGo;
            slot.progressFillImage = progFill;
            slot.cookOverlayButton = cookBtn;

            CounterStationTarget target = root.AddComponent<CounterStationTarget>();
            target.stationType = CounterStationType.Wok;
            target.slotIndex = wokIndex;
            target.wokSlot = slot;

            return slot;
        }

        private static CounterPrepRack BuildPrepRackStation(
            Transform parent,
            Vector3 worldPos,
            Font font,
            Sprite pillSprite,
            Material ringMat)
        {
            GameObject root = new GameObject("Station_PrepRack");
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            InstantiateObjAsset(FoodWarmerObjPath, root.transform, Vector3.zero, Quaternion.Euler(0f, -15f, 0f), 0.42f);

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "HighlightRing";
            ring.transform.SetParent(root.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            ring.transform.localScale = new Vector3(0.64f, 0.008f, 0.44f);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            Renderer ringRen = ring.GetComponent<Renderer>();
            ringRen.sharedMaterial = ringMat;
            ringRen.shadowCastingMode = ShadowCastingMode.Off;
            ringRen.receiveShadows = false;

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.36f, 0f);
            col.size = new Vector3(0.72f, 0.78f, 0.56f);

            CounterPrepRack rack = root.AddComponent<CounterPrepRack>();
            rack.highlightRingRenderer = ringRen;
            rack.slotAnchors = new Transform[2];
            rack.slotBadges = new GameObject[2];
            rack.slotLabels = new Text[2];

            Vector3[] anchorOffsets =
            {
                new Vector3(-0.14f, 0.36f, -0.02f),
                new Vector3(0.14f, 0.36f, -0.02f)
            };

            for (int i = 0; i < 2; i++)
            {
                GameObject anchor = new GameObject($"RackSlot_{i}");
                anchor.transform.SetParent(root.transform, false);
                anchor.transform.localPosition = anchorOffsets[i];
                rack.slotAnchors[i] = anchor.transform;

                Canvas c = CreateWorldCanvas(root.transform, $"RackBadge_{i}", new Vector3(i == 0 ? -0.18f : 0.18f, 0.80f + i * 0.22f, -0.08f), new Vector2(146f, 44f), 0.0034f);
                Image bg = CreateUiImage(c.transform, "Bg", pillSprite, new Color32(236, 248, 232, 245), false);
                Stretch(bg.rectTransform, 0f);
                AddOutline(bg.gameObject, WoodDark);
                Text lbl = CreateWorldText(bg.transform, "Text", font, "", 14, WoodDark, FontStyle.Bold, TextAnchor.MiddleCenter);
                Stretch(lbl.rectTransform, 3f);
                c.gameObject.SetActive(false);

                rack.slotBadges[i] = c.gameObject;
                rack.slotLabels[i] = lbl;
            }

            CounterStationTarget target = root.AddComponent<CounterStationTarget>();
            target.stationType = CounterStationType.PrepRack;

            return rack;
        }

        private static void BuildTrashBinStation(Transform parent, Vector3 worldPos, Material matWoodDark)
        {
            GameObject root = new GameObject("Station_TrashBin");
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            GameObject model = InstantiateObjAsset(TrashBinObjPath, root.transform, Vector3.zero, Quaternion.Euler(0f, 180f, 0f), 0.82f);
            if (model == null)
            {
                CreatePrimitive(root.transform, "FallbackTrash", PrimitiveType.Cube, new Vector3(0f, 0.30f, 0f), new Vector3(0.45f, 0.60f, 0.45f), matWoodDark, false);
            }

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.34f, 0f);
            col.size = new Vector3(0.66f, 0.78f, 0.66f);

            CounterStationTarget target = root.AddComponent<CounterStationTarget>();
            target.stationType = CounterStationType.TrashBin;
        }

        private static CounterCustomerQueue BuildCustomerQueue(Font font, Sprite pillSprite, Sprite barSprite, Camera cam)
        {
            GameObject root = new GameObject("CounterCustomerQueue");
            CounterCustomerQueue queue = root.AddComponent<CounterCustomerQueue>();

            // Load IndoSkins materials
            List<Material> regMats = new List<Material>();
            string[] regMatFiles =
            {
                "Mat_NPC_01_Karyawan_Kantoran.mat",
                "Mat_NPC_02_Bapak_Batik.mat",
                "Mat_NPC_03_Ibu_Daster_Coral.mat",
                "Mat_NPC_04_Ibu_Daster_Kuning.mat",
                "Mat_NPC_06_Kurir_Oranye.mat",
                "Mat_NPC_07_Pelajar_SMA.mat",
                "Mat_NPC_08_Mba_Pastel_Mint.mat",
                "Mat_NPC_09_Mba_Dusty_Pink.mat",
                "Mat_NPC_10_Mas_Hoodie_Denim.mat"
            };
            foreach (string f in regMatFiles)
            {
                Material m = AssetDatabase.LoadAssetAtPath<Material>($"{NpcRoot}/IndoSkins/{f}");
                if (m != null) regMats.Add(m);
            }
            queue.regularSkinMaterials = regMats.ToArray();
            queue.ojolSkinMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{NpcRoot}/IndoSkins/Mat_NPC_05_Ojol_Hijau.mat");

            float[] regX = { -1.16f, -0.34f, 0.48f };
            string[] archetypes = { "NPC_Karyawan", "NPC_Karyawan", "NPC_Karyawan" };

            queue.regularSlots = new CounterCustomerEntry[3];
            queue.regularVisualParents = new Transform[3];

            for (int i = 0; i < 3; i++)
            {
                Material initMat = regMats.Count > 0 ? regMats[i % regMats.Count] : null;
                CounterCustomerEntry e = BuildCustomerSlot(
                    root.transform,
                    $"Customer_Slot_{i}",
                    new Vector3(regX[i], 0.16f, 1.38f),
                    archetypes[i],
                    initMat,
                    false,
                    i,
                    font,
                    pillSprite,
                    barSprite,
                    cam);
                queue.regularSlots[i] = e;
                queue.regularVisualParents[i] = e.visualRoot;
            }

            queue.ojolSlot = BuildCustomerSlot(
                root.transform,
                "Customer_Ojol",
                new Vector3(2.00f, 0.16f, 1.38f),
                "NPC_Ojol",
                queue.ojolSkinMaterial,
                true,
                99,
                font,
                pillSprite,
                barSprite,
                cam);
            queue.ojolVisualParent = queue.ojolSlot.visualRoot;

            return queue;
        }

        private static CounterCustomerEntry BuildCustomerSlot(
            Transform parent,
            string name,
            Vector3 worldPos,
            string archetypeFolder,
            Material skinMat,
            bool isOjol,
            int slotIndex,
            Font font,
            Sprite pillSprite,
            Sprite barSprite,
            Camera cam)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;

            GameObject visual = BuildNpcVoxelRig(go.transform, archetypeFolder, skinMat);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // Face player (-Z)
            visual.transform.localScale = Vector3.one * 1.05f;

            // Tap collider covering upper body + order bubble area
            BoxCollider col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.32f, 0f);
            col.size = new Vector3(0.84f, 1.56f, 0.65f);

            // Overhead order bubble positioned ABOVE customer heads, clear of TopLeftPill & front window header
            Canvas bubble = CreateWorldCanvas(go.transform, "OrderBubble", new Vector3(0f, 1.96f, -0.96f), new Vector2(236f, 80f), 0.0032f);
            Image bg = CreateUiImage(bubble.transform, "Bg", pillSprite, isOjol ? new Color32(236, 248, 232, 250) : new Color32(253, 246, 231, 250), false);
            Stretch(bg.rectTransform, 0f);
            AddOutline(bg.gameObject, isOjol ? OjolGreen : WoodDark);

            Text orderTxt = CreateWorldText(bg.transform, "OrderText", font, "Nasi Goreng\n<size=14>(Nasi+Telur)</size>", 18, WoodDark, FontStyle.Bold, TextAnchor.MiddleCenter);
            orderTxt.rectTransform.anchorMin = new Vector2(0f, 0.24f);
            orderTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            orderTxt.rectTransform.offsetMin = new Vector2(8f, 0f);
            orderTxt.rectTransform.offsetMax = new Vector2(-8f, -4f);

            Image patTrack = CreateUiImage(bg.transform, "PatienceTrack", barSprite, new Color(0.25f, 0.16f, 0.10f, 0.28f), false);
            patTrack.rectTransform.anchorMin = new Vector2(0.08f, 0.08f);
            patTrack.rectTransform.anchorMax = new Vector2(0.92f, 0.20f);
            patTrack.rectTransform.offsetMin = Vector2.zero;
            patTrack.rectTransform.offsetMax = Vector2.zero;

            Image patFill = CreateUiImage(patTrack.transform, "PatienceFill", barSprite, OjolGreen, false);
            Stretch(patFill.rectTransform, 0f);
            patFill.type = Image.Type.Filled;
            patFill.fillMethod = Image.FillMethod.Horizontal;
            patFill.fillAmount = 1f;

            CounterCustomerEntry entry = go.AddComponent<CounterCustomerEntry>();
            entry.isOjol = isOjol;
            entry.windowSlotIndex = slotIndex;
            entry.bubbleRoot = bubble.gameObject;
            entry.bubbleBg = bg;
            entry.orderText = orderTxt;
            entry.patienceFill = patFill;
            entry.visualRoot = visual.transform;
            entry.baseLocalY = 0f;
            entry.cachedCam = cam;

            CounterStationTarget target = go.AddComponent<CounterStationTarget>();
            target.stationType = isOjol ? CounterStationType.Ojol : CounterStationType.Customer;
            target.slotIndex = slotIndex;
            target.customerEntry = entry;

            return entry;
        }

        private static GameObject BuildNpcVoxelRig(Transform parent, string archetypeFolder, Material skinMat)
        {
            GameObject root = new GameObject($"{archetypeFolder}_Visual");
            root.transform.SetParent(parent, false);

            string dir = $"{NpcRoot}/{archetypeFolder}";

            GameObject torso = InstantiateObjAsset($"{dir}/Torso.obj", root.transform, new Vector3(0f, 0.72f, 0f), Quaternion.identity, 1f);
            Transform torsoT = torso != null ? torso.transform : root.transform;

            InstantiateObjAsset($"{dir}/Head.obj", torsoT, new Vector3(0f, 0.60f, 0f), Quaternion.identity, 1f);
            InstantiateObjAsset($"{dir}/Arm_L.obj", torsoT, new Vector3(-0.20f, 0.52f, 0f), Quaternion.identity, 1f);
            InstantiateObjAsset($"{dir}/Arm_R.obj", torsoT, new Vector3(0.20f, 0.52f, 0f), Quaternion.identity, 1f);

            GameObject legLU = InstantiateObjAsset($"{dir}/Leg_L_Upper.obj", torsoT, new Vector3(-0.08f, 0f, 0f), Quaternion.identity, 1f);
            if (legLU != null) InstantiateObjAsset($"{dir}/Leg_L_Lower.obj", legLU.transform, new Vector3(0f, -0.36f, 0f), Quaternion.identity, 1f);

            GameObject legRU = InstantiateObjAsset($"{dir}/Leg_R_Upper.obj", torsoT, new Vector3(0.08f, 0f, 0f), Quaternion.identity, 1f);
            if (legRU != null) InstantiateObjAsset($"{dir}/Leg_R_Lower.obj", legRU.transform, new Vector3(0f, -0.36f, 0f), Quaternion.identity, 1f);

            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (skinMat != null) r.sharedMaterial = skinMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return root;
        }

        private static GameObject InstantiateObjAsset(string path, Transform parent, Vector3 localPos, Quaternion localRot, float scale)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogWarning($"[CounterPrototypeSceneBuilder] Missing OBJ asset: {path}");
                return null;
            }

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (inst == null) inst = Object.Instantiate(prefab, parent);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = localRot;
            inst.transform.localScale = Vector3.one * scale;
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return inst;
        }

        private static GameObject CreatePrimitive(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, bool batchStatic)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                if (mat != null) r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            if (batchStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        private static Canvas CreateWorldCanvas(Transform parent, string name, Vector3 localPos, Vector2 sizeDelta, float scale)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * scale;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = sizeDelta;
            Canvas c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            c.sortingOrder = 5;
            return c;
        }

        private static Image CreateUiImage(Transform parent, string name, Sprite sprite, Color color, bool raycast)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = (sprite != null && sprite.border != Vector4.zero) ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        private static Text CreateWorldText(Transform parent, string name, Font font, string content, int size, Color color, FontStyle style, TextAnchor align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text t = go.GetComponent<Text>();
            t.font = font;
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.fontStyle = style;
            t.alignment = align;
            t.supportRichText = true;
            t.raycastTarget = false;
            return t;
        }

        private static void AddOutline(GameObject go, Color color)
        {
            Outline o = go.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(1.5f, -1.5f);
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt, float pad)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }

        private static Material GetOrCreateSimpleLitMaterial(string name, Color color)
        {
            string path = $"{GeneratedMatFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/Simple Lit") ?? Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = sh;
            mat.SetColor("_BaseColor", color);
            mat.SetColor("_Color", color);
            mat.SetFloat("_Smoothness", 0.12f);
            mat.SetFloat("_SpecularHighlights", 0f);
            mat.SetFloat("_EnvironmentReflections", 0f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateUnlitTransparentMaterial(string name, Color color)
        {
            string path = $"{GeneratedMatFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = sh;
            mat.SetColor("_BaseColor", color);
            mat.SetColor("_Color", color);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static IngredientDefinition LoadIngredient(string assetName)
        {
            return AssetDatabase.LoadAssetAtPath<IngredientDefinition>($"Assets/Data/Ingredients/{assetName}.asset");
        }

        private static RecipeDefinition[] LoadAllRecipes()
        {
            string[] guids = AssetDatabase.FindAssets("t:RecipeDefinition", new[] { "Assets/Data/Recipes" });
            List<RecipeDefinition> list = new List<RecipeDefinition>();
            foreach (string g in guids)
            {
                RecipeDefinition r = AssetDatabase.LoadAssetAtPath<RecipeDefinition>(AssetDatabase.GUIDToAssetPath(g));
                if (r != null) list.Add(r);
            }
            return list.OrderBy(r => r.DisplayName).ToArray();
        }

        private static void AppendToBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> list = EditorBuildSettings.scenes.ToList();
            int existing = list.FindIndex(s => s.path == scenePath);
            if (existing >= 0)
            {
                list[existing].enabled = true;
            }
            else
            {
                list.Add(new EditorBuildSettingsScene(scenePath, true));
            }
            EditorBuildSettings.scenes = list.ToArray();
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            string folderName = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
#endif
