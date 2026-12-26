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
    /// Standalone Editor builder for the upgraded 1-Wok Assets/Scenes/KiosCounterPrototype.unity.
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
        private const string BgmPath = "Assets/Data/Asset/BGM/BGM_Cozy_Day.wav";
        private const string SfxRoot = "Assets/Data/Asset/SFX/goks_u_sfx_pack";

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
            Sprite barFillSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{CozyIconsRoot}/Cozy_BarFill.png") ?? pillSprite;
            Sprite barTrackSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{CozyIconsRoot}/Cozy_BarTrack.png") ?? barFillSprite;
            Sprite coinSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{CozyIconsRoot}/Icon_Coin.png");
            Sprite cookSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{CozyIconsRoot}/Icon_Cook.png");

            // 1. Camera (Perspective, static behind counter facing +Z, NO post-processing)
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = false;
            cam.fieldOfView = 46f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = SkyBlue;
            camGo.transform.position = new Vector3(0.08f, 2.38f, -3.16f);
            camGo.transform.rotation = Quaternion.Euler(21.5f, 0f, 0f);
            camGo.AddComponent<AudioListener>();

            UniversalAdditionalCameraData camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = false;
            camData.antialiasing = AntialiasingMode.None;

            // 2. Lighting (NO real-time shadows + warm cozy Trilight ambient)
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

            // 4. Lightweight Materials (URP/Simple Lit matte + Unlit transparent)
            Material matFloor = GetOrCreateSimpleLitMaterial("Mat_CP_Floor", FloorTile);
            Material matCounterTop = GetOrCreateSimpleLitMaterial("Mat_CP_CounterTop", WoodCounterTop);
            Material matWoodBase = GetOrCreateSimpleLitMaterial("Mat_CP_WoodBase", WoodWarm);
            Material matWoodDark = GetOrCreateSimpleLitMaterial("Mat_CP_WoodDark", WoodDark);
            Material matWall = GetOrCreateSimpleLitMaterial("Mat_CP_Wall", CreamWall);
            Material matOjol = GetOrCreateSimpleLitMaterial("Mat_CP_OjolGreen", OjolGreen);
            Material matStreet = GetOrCreateSimpleLitMaterial("Mat_CP_Street", StreetGray);
            Material matSidewalk = GetOrCreateSimpleLitMaterial("Mat_CP_Sidewalk", SidewalkColor);
            Material matRing = GetOrCreateUnlitTransparentMaterial("Mat_CP_HighlightRing", new Color(1f, 1f, 1f, 0.16f));
            Texture2D circleTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{CozyIconsRoot}/Cozy_Circle.png");
            Material matParticle = GetOrCreateParticleMaterial("Mat_CP_CookSteam", circleTex);

            // 5. Simple Room & Counter Backdrop (symmetric around centered Wok_1)
            GameObject envRoot = new GameObject("CounterEnvironment");
            BuildEnvironment(envRoot.transform, font, matFloor, matCounterTop, matWoodBase, matWoodDark, matWall, matOjol, matStreet, matSidewalk);

            // 6. Stations (RiceCooker left, Wok_1 HERO center, Wok_2 disabled, PrepRack right, TrashBin far right)
            GameObject stationsRoot = new GameObject("Stations");

            // 6a. Rice Cooker (left)
            BuildRiceCookerStation(
                stationsRoot.transform,
                new Vector3(-1.32f, 0.88f, 0.02f),
                font,
                pillSprite,
                circleSprite,
                out Transform riceVisualPivot,
                out Canvas riceCanvas,
                out Text riceStatusText,
                out Image riceStatusBg,
                out GameObject riceProgressRoot,
                out Image riceProgressFill);

            // 6b. Wok_1 HERO (centered at X = 0.0, slightly larger 1.12x scale)
            CounterWokSlot wok1 = BuildWokStation(
                stationsRoot.transform,
                0,
                "Wok 1",
                new Vector3(0.0f, 0f, 0.04f),
                1.12f,
                font,
                pillSprite,
                circleSprite,
                buttonSprite,
                cookSprite,
                matRing,
                matParticle);

            // 6c. Wok_2 kept in hierarchy but disabled as requested
            CounterWokSlot wok2 = BuildWokStation(
                stationsRoot.transform,
                1,
                "Wok 2",
                new Vector3(0.68f, 0f, 0.04f),
                1.0f,
                font,
                pillSprite,
                circleSprite,
                buttonSprite,
                cookSprite,
                matRing,
                matParticle);
            wok2.gameObject.SetActive(false);

            // 6d. PrepRack (right)
            CounterPrepRack prepRack = BuildPrepRackStation(
                stationsRoot.transform,
                new Vector3(1.16f, 0.88f, 0.06f),
                font,
                pillSprite,
                matRing);

            // 6e. TrashBin (far right, raised on low wooden riser so fully tappable)
            BuildTrashBinStation(
                stationsRoot.transform,
                new Vector3(1.90f, 0.30f, -0.06f),
                matWoodDark,
                out Transform trashVisualPivot);

            // 7. Customer Queue (3 regular slots + 1 Ojol slot at green window)
            CounterCustomerQueue queue = BuildCustomerQueue(
                font,
                pillSprite,
                barTrackSprite,
                barFillSprite,
                cam);

            // 8. Audio Controller (BGM_Cozy_Day + 12 SFX clips)
            CounterPrototypeAudio audioCtrl = BuildAudioController();

            // 9. HUD Canvas
            GameObject hudGo = new GameObject("CounterPrototypeHUD");
            CounterPrototypeHUD hud = hudGo.AddComponent<CounterPrototypeHUD>();
            hud.cardSprite = cardSprite;
            hud.pillSprite = pillSprite;
            hud.buttonSprite = buttonSprite;
            hud.circleSprite = circleSprite;
            hud.coinSprite = coinSprite;

            // 10. Manager
            GameObject mgrGo = new GameObject("CounterPrototypeManager");
            CounterPrototypeManager mgr = mgrGo.AddComponent<CounterPrototypeManager>();
            mgr.mainCamera = cam;
            mgr.hud = hud;
            mgr.audioController = audioCtrl;
            mgr.customerQueue = queue;
            mgr.prepRack = prepRack;
            mgr.woks = new[] { wok1 };
            mgr.riceCookerVisualPivot = riceVisualPivot;
            mgr.trashBinVisualPivot = trashVisualPivot;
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

            // Save scene & keep index 0 KosanPlayer untouched
            EditorSceneManager.SaveScene(scene, ScenePath);
            AppendToBuildSettings(ScenePath);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return $"Saved {ScenePath} | 1-Wok Hero | Recipes={mgr.allRecipes.Length} | AudioWired={(audioCtrl.bgmCozyDay != null)}";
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
            CreatePrimitive(parent, "KitchenFloor", PrimitiveType.Cube, new Vector3(0f, -0.05f, -0.8f), new Vector3(12f, 0.1f, 3.8f), matFloor, false);
            CreatePrimitive(parent, "ExteriorSidewalk", PrimitiveType.Cube, new Vector3(0f, -0.05f, 1.8f), new Vector3(14f, 0.1f, 2.0f), matSidewalk, false);
            CreatePrimitive(parent, "ExteriorRoad", PrimitiveType.Cube, new Vector3(0f, -0.08f, 4.8f), new Vector3(20f, 0.1f, 4.2f), matStreet, false);

            // Left workbench (flanking centered Wok_1 at X=0, width 1.08)
            CreatePrimitive(parent, "WorkbenchLeft_Base", PrimitiveType.Cube, new Vector3(-1.38f, 0.40f, 0.04f), new Vector3(1.56f, 0.80f, 0.78f), matWoodBase, true);
            CreatePrimitive(parent, "WorkbenchLeft_Top", PrimitiveType.Cube, new Vector3(-1.38f, 0.84f, 0.04f), new Vector3(1.62f, 0.08f, 0.86f), matCounterTop, true);

            // Right workbench (flanking centered Wok_1)
            CreatePrimitive(parent, "WorkbenchRight_Base", PrimitiveType.Cube, new Vector3(1.12f, 0.40f, 0.06f), new Vector3(1.06f, 0.80f, 0.78f), matWoodBase, true);
            CreatePrimitive(parent, "WorkbenchRight_Top", PrimitiveType.Cube, new Vector3(1.12f, 0.84f, 0.06f), new Vector3(1.12f, 0.08f, 0.86f), matCounterTop, true);

            // Riser under TrashBin
            CreatePrimitive(parent, "TrashBin_Riser", PrimitiveType.Cube, new Vector3(1.90f, 0.15f, -0.06f), new Vector3(0.54f, 0.30f, 0.54f), matWoodDark, false);

            // Front serving wall with 2 windows at Z = +0.72
            CreatePrimitive(parent, "FrontWall_Lower", PrimitiveType.Cube, new Vector3(0f, 0.46f, 0.72f), new Vector3(11.6f, 0.92f, 0.22f), matWall, false);
            CreatePrimitive(parent, "WindowSill_Regular", PrimitiveType.Cube, new Vector3(-0.46f, 0.94f, 0.72f), new Vector3(3.40f, 0.07f, 0.36f), matCounterTop, false);
            CreatePrimitive(parent, "WindowSill_Ojol", PrimitiveType.Cube, new Vector3(2.00f, 0.94f, 0.72f), new Vector3(1.18f, 0.07f, 0.36f), matOjol, false);

            CreatePrimitive(parent, "FrontWall_LeftPillar", PrimitiveType.Cube, new Vector3(-3.92f, 1.85f, 0.72f), new Vector3(3.74f, 2.40f, 0.22f), matWall, false);
            CreatePrimitive(parent, "FrontWall_MidPillar", PrimitiveType.Cube, new Vector3(1.295f, 1.65f, 0.72f), new Vector3(0.33f, 1.50f, 0.24f), matWoodDark, false);
            CreatePrimitive(parent, "FrontWall_RightPillar", PrimitiveType.Cube, new Vector3(4.16f, 1.85f, 0.72f), new Vector3(3.24f, 2.40f, 0.22f), matWall, false);
            CreatePrimitive(parent, "FrontWall_Header", PrimitiveType.Cube, new Vector3(0f, 2.58f, 0.72f), new Vector3(11.6f, 0.64f, 0.24f), matWall, false);

            CreatePrimitive(parent, "RegularTrim_Top", PrimitiveType.Cube, new Vector3(-0.46f, 2.26f, 0.68f), new Vector3(3.40f, 0.12f, 0.30f), matWoodDark, false);
            CreatePrimitive(parent, "RegularTrim_Left", PrimitiveType.Cube, new Vector3(-2.12f, 1.59f, 0.68f), new Vector3(0.10f, 1.38f, 0.28f), matWoodDark, false);

            // Ojol green window frame & sign
            CreatePrimitive(parent, "OjolTrim_Left", PrimitiveType.Cube, new Vector3(1.46f, 1.59f, 0.66f), new Vector3(0.08f, 1.36f, 0.30f), matOjol, false);
            CreatePrimitive(parent, "OjolTrim_Right", PrimitiveType.Cube, new Vector3(2.54f, 1.59f, 0.66f), new Vector3(0.08f, 1.36f, 0.30f), matOjol, false);
            CreatePrimitive(parent, "OjolTrim_Top", PrimitiveType.Cube, new Vector3(2.00f, 2.26f, 0.66f), new Vector3(1.18f, 0.16f, 0.32f), matOjol, false);

            Canvas signCanvas = CreateWorldCanvas(parent, "OjolSignCanvas", new Vector3(2.00f, 2.24f, 0.44f), new Vector2(180f, 44f), 0.0040f);
            Text signTxt = CreateWorldText(signCanvas.transform, "SignText", font, "OJOL", 26, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            Stretch(signTxt.rectTransform, 0f);
        }

        private static void BuildRiceCookerStation(
            Transform parent,
            Vector3 worldPos,
            Font font,
            Sprite pillSprite,
            Sprite circleSprite,
            out Transform visualPivot,
            out Canvas worldCanvas,
            out Text statusText,
            out Image statusBg,
            out GameObject progressRoot,
            out Image progressFill)
        {
            GameObject root = new GameObject("Station_RiceCooker");
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            GameObject pivot = new GameObject("VisualPivot");
            pivot.transform.SetParent(root.transform, false);
            visualPivot = pivot.transform;

            GameObject model = InstantiateObjAsset(RiceCookerObjPath, pivot.transform, Vector3.zero, Quaternion.Euler(0f, 180f, 0f), 1.22f);
            if (model == null)
            {
                CreatePrimitive(pivot.transform, "FallbackRice", PrimitiveType.Cylinder, new Vector3(0f, 0.22f, 0f), new Vector3(0.42f, 0.22f, 0.42f), null, false);
            }

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.28f, 0f);
            col.size = new Vector3(0.72f, 0.62f, 0.72f);

            CounterStationTarget target = root.AddComponent<CounterStationTarget>();
            target.stationType = CounterStationType.RiceCooker;

            worldCanvas = CreateWorldCanvas(root.transform, "RiceCooker_WorldUI", new Vector3(0f, 0.68f, 0f), new Vector2(166f, 82f), 0.0040f);
            Image bg = CreateUiImage(worldCanvas.transform, "StatusBg", pillSprite, new Color32(253, 246, 231, 246), false);
            SetRect(bg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(158f, 42f));
            AddOutline(bg.gameObject, WoodDark);
            statusBg = bg;
            statusText = CreateWorldText(bg.transform, "StatusText", font, "Nasi 5/5", 17, WoodDark, FontStyle.Bold, TextAnchor.MiddleCenter);
            Stretch(statusText.rectTransform, 4f);

            GameObject progGo = new GameObject("RiceProgress", typeof(RectTransform));
            progGo.transform.SetParent(worldCanvas.transform, false);
            SetRect(progGo.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 4f), new Vector2(46f, 46f));
            Image progBg = CreateUiImage(progGo.transform, "Bg", circleSprite, new Color(0.25f, 0.16f, 0.10f, 0.68f), false);
            Stretch(progBg.rectTransform, 0f);
            progressFill = CreateUiImage(progGo.transform, "Fill", circleSprite, new Color32(244, 152, 56, 255), false);
            Stretch(progressFill.rectTransform, 3f);
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Radial360;
            progressFill.fillOrigin = (int)Image.Origin360.Top;
            progressFill.fillClockwise = true;
            progressFill.fillAmount = 0f;
            progressRoot = progGo;
            progressRoot.SetActive(false);
        }

        private static CounterWokSlot BuildWokStation(
            Transform parent,
            int wokIndex,
            string label,
            Vector3 worldPos,
            float heroScale,
            Font font,
            Sprite pillSprite,
            Sprite circleSprite,
            Sprite buttonSprite,
            Sprite cookSprite,
            Material ringMat,
            Material particleMat)
        {
            GameObject root = new GameObject($"Station_Wok_{wokIndex + 1}");
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            GameObject visualPivot = new GameObject("VisualPivot");
            visualPivot.transform.SetParent(root.transform, false);
            visualPivot.transform.localScale = Vector3.one * heroScale;

            InstantiateObjAsset(StoveObjPath, visualPivot.transform, Vector3.zero, Quaternion.Euler(0f, 180f, 0f), 1.0f);

            GameObject panPivot = new GameObject("WokPanPivot");
            panPivot.transform.SetParent(visualPivot.transform, false);
            panPivot.transform.localPosition = new Vector3(0f, 0.955f, 0.02f);
            InstantiateObjAsset(WokObjPath, panPivot.transform, Vector3.zero, Quaternion.Euler(0f, 180f, 0f), 1.0f);

            GameObject dishPoint = new GameObject("DishSpawnPoint");
            dishPoint.transform.SetParent(panPivot.transform, false);
            dishPoint.transform.localPosition = new Vector3(0f, 0.075f, 0f);

            // Lightweight steam/flame particle system (maxParticles = 16, safe for Vivo Y30)
            GameObject psGo = new GameObject("CookParticles");
            psGo.transform.SetParent(visualPivot.transform, false);
            psGo.transform.localPosition = new Vector3(0f, 1.04f, 0.02f);
            ParticleSystem ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = 16;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.78f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.72f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.72f, 0.30f, 0.85f), new Color(1f, 0.96f, 0.90f, 0.65f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 14f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.18f;
            var colOver = ps.colorOverLifetime;
            colOver.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.68f, 0.25f), 0f), new GradientColorKey(Color.white, 0.6f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
            colOver.color = grad;
            ParticleSystemRenderer psRen = psGo.GetComponent<ParticleSystemRenderer>();
            if (particleMat != null) psRen.sharedMaterial = particleMat;
            psRen.shadowCastingMode = ShadowCastingMode.Off;
            psRen.receiveShadows = false;

            // Soft highlight ring on stove burner
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "HighlightRing";
            ring.transform.SetParent(visualPivot.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.962f, 0.02f);
            ring.transform.localScale = new Vector3(0.62f, 0.006f, 0.62f);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            Renderer ringRen = ring.GetComponent<Renderer>();
            ringRen.sharedMaterial = ringMat;
            ringRen.shadowCastingMode = ShadowCastingMode.Off;
            ringRen.receiveShadows = false;

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.72f * heroScale, 0f);
            col.size = new Vector3(0.96f * heroScale, 1.28f * heroScale, 0.84f * heroScale);

            CounterWokSlot slot = root.AddComponent<CounterWokSlot>();
            slot.wokIndex = wokIndex;
            slot.labelName = label;
            slot.visualPivot = visualPivot.transform;
            slot.wokPanPivot = panPivot.transform;
            slot.highlightRingRenderer = ringRen;
            slot.dishSpawnPoint = dishPoint.transform;
            slot.cookParticles = ps;

            // World Billboard UI above hero wok
            Canvas canvas = CreateWorldCanvas(root.transform, "Wok_WorldUI", new Vector3(0f, 1.50f * heroScale, 0f), new Vector2(260f, 148f), 0.0036f);

            // 1. Ingredient icon strip while filling
            Image fillStrip = CreateUiImage(canvas.transform, "FillingStrip", pillSprite, new Color(0.99f, 0.96f, 0.90f, 0.94f), false);
            SetRect(fillStrip.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(204f, 52f));
            AddOutline(fillStrip.gameObject, WoodDark);
            HorizontalLayoutGroup fillHlg = fillStrip.gameObject.AddComponent<HorizontalLayoutGroup>();
            fillHlg.padding = new RectOffset(8, 8, 5, 5);
            fillHlg.spacing = 6f;
            fillHlg.childAlignment = TextAnchor.MiddleCenter;
            fillHlg.childControlWidth = false;
            fillHlg.childControlHeight = false;

            Image[] iconSlots = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                Image ic = CreateUiImage(fillStrip.transform, $"IngIcon_{i}", null, Color.white, false);
                ic.preserveAspect = true;
                ic.rectTransform.sizeDelta = new Vector2(38f, 38f);
                ic.gameObject.SetActive(false);
                iconSlots[i] = ic;
            }
            fillStrip.gameObject.SetActive(false);

            // 2. Big green "MASAK!" pill button with Icon_Cook when ReadyToCook
            Image cookBtnImg = CreateUiImage(canvas.transform, "CookBtn", buttonSprite, new Color32(62, 152, 78, 255), true);
            SetRect(cookBtnImg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(182f, 58f));
            AddOutline(cookBtnImg.gameObject, WoodDark);
            Button cookBtn = cookBtnImg.gameObject.AddComponent<Button>();
            cookBtn.targetGraphic = cookBtnImg;
            if (cookSprite != null)
            {
                Image ci = CreateUiImage(cookBtnImg.transform, "CookIcon", cookSprite, Color.white, false);
                ci.preserveAspect = true;
                SetRect(ci.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(34f, 34f));
            }
            Text cookTxt = CreateWorldText(cookBtnImg.transform, "Txt", font, "MASAK!", 22, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            cookTxt.rectTransform.anchorMin = Vector2.zero;
            cookTxt.rectTransform.anchorMax = Vector2.one;
            cookTxt.rectTransform.offsetMin = new Vector2(46f, 2f);
            cookTxt.rectTransform.offsetMax = new Vector2(-10f, -2f);
            cookBtnImg.gameObject.SetActive(false);

            // 3. Radial progress ring (orange -> green) while Cooking
            GameObject progGo = new GameObject("CookProgressRing", typeof(RectTransform));
            progGo.transform.SetParent(canvas.transform, false);
            SetRect(progGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(78f, 78f));
            Image progBg = CreateUiImage(progGo.transform, "Bg", circleSprite, new Color(0.24f, 0.14f, 0.08f, 0.78f), false);
            Stretch(progBg.rectTransform, 0f);
            Image progFill = CreateUiImage(progGo.transform, "Fill", circleSprite, new Color32(244, 152, 56, 255), false);
            Stretch(progFill.rectTransform, 6f);
            progFill.type = Image.Type.Filled;
            progFill.fillMethod = Image.FillMethod.Radial360;
            progFill.fillOrigin = (int)Image.Origin360.Top;
            progFill.fillClockwise = true;
            progFill.fillAmount = 0f;
            if (cookSprite != null)
            {
                Image centerIcon = CreateUiImage(progGo.transform, "CenterIcon", cookSprite, Color.white, false);
                centerIcon.preserveAspect = true;
                SetRect(centerIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f));
            }
            progGo.SetActive(false);

            // 4. Cooked badge (Recipe Icon + "TAP SAJI!")
            Image cookedBg = CreateUiImage(canvas.transform, "CookedBadge", pillSprite, new Color32(62, 152, 78, 252), false);
            SetRect(cookedBg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(226f, 68f));
            AddOutline(cookedBg.gameObject, WoodDark);
            Image cookedIcon = CreateUiImage(cookedBg.transform, "RecipeIcon", null, Color.white, false);
            cookedIcon.preserveAspect = true;
            SetRect(cookedIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(46f, 46f));
            Text cookedTxt = CreateWorldText(cookedBg.transform, "Txt", font, "<b>MATANG!</b>\nTAP SAJI!", 16, Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
            cookedTxt.resizeTextForBestFit = true;
            cookedTxt.resizeTextMinSize = 12;
            cookedTxt.resizeTextMaxSize = 16;
            cookedTxt.rectTransform.anchorMin = Vector2.zero;
            cookedTxt.rectTransform.anchorMax = Vector2.one;
            cookedTxt.rectTransform.offsetMin = new Vector2(64f, 4f);
            cookedTxt.rectTransform.offsetMax = new Vector2(-10f, -4f);
            cookedBg.gameObject.SetActive(false);

            slot.worldCanvas = canvas;
            slot.fillingStripRoot = fillStrip.gameObject;
            slot.ingredientIconSlots = iconSlots;
            slot.progressRingRoot = progGo;
            slot.progressFillImage = progFill;
            slot.cookOverlayButton = cookBtn;
            slot.cookedBadgeRoot = cookedBg.gameObject;
            slot.cookedRecipeIcon = cookedIcon;
            slot.cookedRecipeText = cookedTxt;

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

            GameObject pivot = new GameObject("VisualPivot");
            pivot.transform.SetParent(root.transform, false);
            InstantiateObjAsset(FoodWarmerObjPath, pivot.transform, Vector3.zero, Quaternion.Euler(0f, -15f, 0f), 0.42f);

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "HighlightRing";
            ring.transform.SetParent(pivot.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            ring.transform.localScale = new Vector3(0.64f, 0.008f, 0.44f);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            Renderer ringRen = ring.GetComponent<Renderer>();
            ringRen.sharedMaterial = ringMat;
            ringRen.shadowCastingMode = ShadowCastingMode.Off;
            ringRen.receiveShadows = false;

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.36f, 0f);
            col.size = new Vector3(0.74f, 0.78f, 0.56f);

            CounterPrepRack rack = root.AddComponent<CounterPrepRack>();
            rack.visualPivot = pivot.transform;
            rack.highlightRingRenderer = ringRen;
            rack.slotAnchors = new Transform[2];
            rack.slotBadges = new GameObject[2];
            rack.slotIcons = new Image[2];
            rack.slotLabels = new Text[2];
            rack.slotButtons = new Button[2];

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

                Canvas c = CreateWorldCanvas(root.transform, $"RackBadge_{i}", new Vector3(i == 0 ? -0.18f : 0.18f, 0.80f + i * 0.24f, -0.08f), new Vector2(158f, 48f), 0.0034f);
                Image bg = CreateUiImage(c.transform, "Bg", pillSprite, new Color32(236, 248, 232, 248), true);
                Stretch(bg.rectTransform, 0f);
                AddOutline(bg.gameObject, WoodDark);
                Button btn = bg.gameObject.AddComponent<Button>();
                btn.targetGraphic = bg;

                Image icon = CreateUiImage(bg.transform, "Icon", null, Color.white, false);
                icon.preserveAspect = true;
                SetRect(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(34f, 34f));

                Text lbl = CreateWorldText(bg.transform, "Text", font, "", 13, WoodDark, FontStyle.Bold, TextAnchor.MiddleLeft);
                lbl.resizeTextForBestFit = true;
                lbl.resizeTextMinSize = 10;
                lbl.resizeTextMaxSize = 13;
                lbl.rectTransform.anchorMin = Vector2.zero;
                lbl.rectTransform.anchorMax = Vector2.one;
                lbl.rectTransform.offsetMin = new Vector2(46f, 2f);
                lbl.rectTransform.offsetMax = new Vector2(-6f, -2f);
                c.gameObject.SetActive(false);

                rack.slotBadges[i] = c.gameObject;
                rack.slotIcons[i] = icon;
                rack.slotLabels[i] = lbl;
                rack.slotButtons[i] = btn;
            }

            CounterStationTarget target = root.AddComponent<CounterStationTarget>();
            target.stationType = CounterStationType.PrepRack;

            return rack;
        }

        private static void BuildTrashBinStation(Transform parent, Vector3 worldPos, Material matWoodDark, out Transform visualPivot)
        {
            GameObject root = new GameObject("Station_TrashBin");
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            GameObject pivot = new GameObject("VisualPivot");
            pivot.transform.SetParent(root.transform, false);
            visualPivot = pivot.transform;

            GameObject model = InstantiateObjAsset(TrashBinObjPath, pivot.transform, Vector3.zero, Quaternion.Euler(0f, 180f, 0f), 0.84f);
            if (model == null)
            {
                CreatePrimitive(pivot.transform, "FallbackTrash", PrimitiveType.Cube, new Vector3(0f, 0.30f, 0f), new Vector3(0.45f, 0.60f, 0.45f), matWoodDark, false);
            }

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.34f, 0f);
            col.size = new Vector3(0.66f, 0.78f, 0.66f);

            CounterStationTarget target = root.AddComponent<CounterStationTarget>();
            target.stationType = CounterStationType.TrashBin;
        }

        private static CounterCustomerQueue BuildCustomerQueue(Font font, Sprite pillSprite, Sprite barTrackSprite, Sprite barFillSprite, Camera cam)
        {
            GameObject root = new GameObject("CounterCustomerQueue");
            CounterCustomerQueue queue = root.AddComponent<CounterCustomerQueue>();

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
            queue.regularSlots = new CounterCustomerEntry[3];
            queue.regularVisualParents = new Transform[3];

            for (int i = 0; i < 3; i++)
            {
                Material initMat = regMats.Count > 0 ? regMats[i % regMats.Count] : null;
                CounterCustomerEntry e = BuildCustomerSlot(
                    root.transform,
                    $"Customer_Slot_{i}",
                    new Vector3(regX[i], 0.16f, 1.38f),
                    "NPC_Karyawan",
                    initMat,
                    false,
                    i,
                    font,
                    pillSprite,
                    barTrackSprite,
                    barFillSprite,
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
                barTrackSprite,
                barFillSprite,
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
            Sprite barTrackSprite,
            Sprite barFillSprite,
            Camera cam)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;

            GameObject visual = BuildNpcVoxelRig(go.transform, archetypeFolder, skinMat);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            visual.transform.localScale = Vector3.one * 1.05f;

            BoxCollider col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.36f, -0.18f);
            col.size = new Vector3(0.84f, 1.62f, 0.80f);

            // Icon-first Order Bubble (RecipeIcon + concise name + ingredient icon row + patience bar)
            Canvas bubble = CreateWorldCanvas(go.transform, "OrderBubble", new Vector3(0f, 1.96f, -0.96f), new Vector2(238f, 92f), 0.0032f);
            Image bg = CreateUiImage(bubble.transform, "Bg", pillSprite, isOjol ? new Color32(236, 248, 232, 248) : new Color32(253, 246, 231, 248), false);
            Stretch(bg.rectTransform, 0f);
            Outline outline = bg.gameObject.AddComponent<Outline>();
            outline.effectColor = isOjol ? OjolGreen : WoodDark;
            outline.effectDistance = new Vector2(2f, -2f);

            // Left: Large Recipe Icon (50x50)
            Image rIcon = CreateUiImage(bg.transform, "RecipeIcon", null, Color.white, false);
            rIcon.preserveAspect = true;
            SetRect(rIcon.rectTransform, new Vector2(0f, 0.54f), new Vector2(0f, 0.54f), new Vector2(0f, 0.5f), new Vector2(10f, 2f), new Vector2(52f, 52f));

            // Top-right: Concise recipe name
            Text rName = CreateWorldText(bg.transform, "RecipeName", font, "Nasi Goreng", 15, WoodDark, FontStyle.Bold, TextAnchor.MiddleLeft);
            rName.resizeTextForBestFit = true;
            rName.resizeTextMinSize = 11;
            rName.resizeTextMaxSize = 15;
            rName.rectTransform.anchorMin = new Vector2(0f, 0.52f);
            rName.rectTransform.anchorMax = new Vector2(1f, 0.94f);
            rName.rectTransform.offsetMin = new Vector2(68f, 0f);
            rName.rectTransform.offsetMax = new Vector2(-10f, 0f);

            // Middle-right: Row of small ingredient icons (pre-allocated 4 slots)
            GameObject ingRowGo = new GameObject("IngredientRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            ingRowGo.transform.SetParent(bg.transform, false);
            RectTransform ingRowRt = ingRowGo.GetComponent<RectTransform>();
            ingRowRt.anchorMin = new Vector2(0f, 0.22f);
            ingRowRt.anchorMax = new Vector2(1f, 0.54f);
            ingRowRt.offsetMin = new Vector2(68f, 0f);
            ingRowRt.offsetMax = new Vector2(-10f, 0f);
            HorizontalLayoutGroup ingHlg = ingRowGo.GetComponent<HorizontalLayoutGroup>();
            ingHlg.spacing = 4f;
            ingHlg.childAlignment = TextAnchor.MiddleLeft;
            ingHlg.childControlWidth = false;
            ingHlg.childControlHeight = false;

            Image[] ingIcons = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                Image slotImg = CreateUiImage(ingRowGo.transform, $"ReqIcon_{i}", null, Color.white, false);
                slotImg.preserveAspect = true;
                slotImg.rectTransform.sizeDelta = new Vector2(24f, 24f);
                slotImg.gameObject.SetActive(false);
                ingIcons[i] = slotImg;
            }

            // Bottom: Patience bar
            Image patTrack = CreateUiImage(bg.transform, "PatienceTrack", barTrackSprite, new Color(0.25f, 0.16f, 0.10f, 0.30f), false);
            patTrack.rectTransform.anchorMin = new Vector2(0.06f, 0.06f);
            patTrack.rectTransform.anchorMax = new Vector2(0.94f, 0.17f);
            patTrack.rectTransform.offsetMin = Vector2.zero;
            patTrack.rectTransform.offsetMax = Vector2.zero;

            Image patFill = CreateUiImage(patTrack.transform, "PatienceFill", barFillSprite, OjolGreen, false);
            Stretch(patFill.rectTransform, 0f);
            patFill.type = Image.Type.Filled;
            patFill.fillMethod = Image.FillMethod.Horizontal;
            patFill.fillAmount = 1f;

            CounterCustomerEntry entry = go.AddComponent<CounterCustomerEntry>();
            entry.isOjol = isOjol;
            entry.windowSlotIndex = slotIndex;
            entry.bubbleRoot = bubble.gameObject;
            entry.bubbleBg = bg;
            entry.bubbleOutline = outline;
            entry.recipeIconImage = rIcon;
            entry.recipeNameText = rName;
            entry.ingredientIcons = ingIcons;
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

        private static CounterPrototypeAudio BuildAudioController()
        {
            GameObject go = new GameObject("CounterPrototypeAudio");
            CounterPrototypeAudio a = go.AddComponent<CounterPrototypeAudio>();
            a.bgmCozyDay = AssetDatabase.LoadAssetAtPath<AudioClip>(BgmPath);
            a.wokBurnerLoop = LoadSfx("SFX_Wok_Burner_Loop");
            a.itemPickup = LoadSfx("SFX_Item_Pickup");
            a.prepCombine = LoadSfx("SFX_Prep_Combine");
            a.wokIgniteWhoosh = LoadSfx("SFX_Wok_Ignite_Whoosh");
            a.dishReady = LoadSfx("SFX_Dish_Ready");
            a.cashRegister = LoadSfx("SFX_Cash_Register");
            a.customerHappy = LoadSfx("SFX_Customer_Happy");
            a.customerBell = LoadSfx("SFX_Customer_Bell");
            a.trashDump = LoadSfx("SFX_Trash_Dump");
            a.riceCookerStart = LoadSfx("SFX_RiceCooker_Start");
            a.riceCookerDone = LoadSfx("SFX_RiceCooker_Done");
            a.uiClick = LoadSfx("SFX_UI_Click");
            a.uiError = LoadSfx("SFX_UI_Error");
            return a;
        }

        private static AudioClip LoadSfx(string name)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{SfxRoot}/{name}.wav");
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
            if (prefab == null) return null;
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
            go.GetComponent<RectTransform>().sizeDelta = sizeDelta;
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
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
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
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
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

        private static Material GetOrCreateParticleMaterial(string name, Texture2D mainTex)
        {
            string path = $"{GeneratedMatFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = sh;
            if (mainTex != null) mat.SetTexture("_BaseMap", mainTex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Surface", 1f);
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
            if (existing >= 0) list[existing].enabled = true;
            else list.Add(new EditorBuildSettingsScene(scenePath, true));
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
