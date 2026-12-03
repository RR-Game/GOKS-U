#if UNITY_EDITOR
using System.IO;
using IsometricMobile.Kitchen;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace IsometricMobile.Editor
{
    /// <summary>
    /// Builds the playable 8x8 voxel-style isometric mobile F&B kiosk prototype in the active scene.
    /// </summary>
    public static class IsometricKioskPrototypeSetup
    {
        private const string GeneratedFolder = "Assets/Generated/IsometricMobile";
        private const string DataFolder = "Assets/Data/Prototype";

        [MenuItem("Tools/Isometric Mobile/Setup Kiosk Prototype")]
        public static void SetupKioskPrototype()
        {
            BuildKioskPrototype(false);
        }

        [MenuItem("Tools/Isometric Mobile/Rebuild Kiosk Prototype (Destructive)")]
        public static void RebuildKioskPrototype()
        {
            bool confirmed = EditorUtility.DisplayDialog(
                "Rebuild Kiosk Prototype",
                "This deletes Environment, PlayerDummy, MobileControlsCanvas and KioskSystems, " +
                "then regenerates them with default values. Inspector tuning will be lost.\n\nContinue?",
                "Rebuild",
                "Cancel");

            if (confirmed)
            {
                BuildKioskPrototype(true);
            }
        }

        private static void BuildKioskPrototype(bool destructive)
        {
            EnsureFolders();

            bool hasGeneratedScene =
                GameObject.Find("Environment") != null ||
                GameObject.Find("PlayerDummy") != null ||
                GameObject.Find("MobileControlsCanvas") != null ||
                GameObject.Find("KioskSystems") != null;

            if (hasGeneratedScene && !destructive)
            {
                Debug.Log(
                    "[IsometricKioskPrototypeSetup] Scene already contains generated kiosk objects. " +
                    "Setup skipped so inspector values are preserved. Use " +
                    "'Tools > Isometric Mobile > Rebuild Kiosk Prototype (Destructive)' if you really want to rebuild.");
                return;
            }

            if (destructive)
            {
                ClearPreviousObjects("Environment", "PlayerDummy", "MobileControlsCanvas", "KioskSystems");
            }

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material outerGroundMat = CreateOrLoadMaterial("OuterGroundMat", litShader, new Color(0.18f, 0.21f, 0.24f));
            Material kioskFloorMat = CreateOrLoadMaterial("KioskFloorMat", litShader, new Color(0.84f, 0.80f, 0.72f));
            Material wallMat = CreateOrLoadMaterial("WallMat", litShader, new Color(0.92f, 0.90f, 0.85f));
            Material counterMat = CreateOrLoadMaterial("CounterMat", litShader, new Color(0.55f, 0.36f, 0.22f));
            Material wokBodyMat = CreateOrLoadMaterial("WokBodyMat", litShader, new Color(0.24f, 0.26f, 0.30f));
            Material wokPanMat = CreateOrLoadMaterial("WokPanMat", litShader, new Color(0.12f, 0.12f, 0.14f));
            Material chillerMat = CreateOrLoadMaterial("ChillerMat", litShader, new Color(0.75f, 0.89f, 0.96f));
            Material trashMat = CreateOrLoadMaterial("TrashMat", litShader, new Color(0.72f, 0.22f, 0.20f));
            Material cashierMat = CreateOrLoadMaterial("CashierMat", litShader, new Color(0.22f, 0.56f, 0.42f));
            Material tableMat = CreateOrLoadMaterial("TableMat", litShader, new Color(0.68f, 0.46f, 0.26f));
            Material bodyMat = CreateOrLoadMaterial("DummyBodyMat", litShader, new Color(0.20f, 0.65f, 0.95f));
            Material visorMat = CreateOrLoadMaterial("DummyVisorMat", litShader, new Color(0.98f, 0.80f, 0.22f));
            Material customerMat = CreateOrLoadMaterial("CustomerBodyMat", litShader, new Color(0.82f, 0.38f, 0.52f));
            Material foodMat = CreateOrLoadMaterial("FoodRuntimeMat", litShader, Color.white);
            Material ringMat = CreateOrLoadMaterial("HighlightRingMat", litShader, new Color(1f, 0.88f, 0.25f));

            Sprite circleSprite = CreateOrLoadCircleSprite("CircleSprite", 128);
            Sprite whiteSprite = CreateOrLoadWhiteSprite("WhiteSprite");
            Font builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            IngredientDefinition ingNasi = CreateOrLoadIngredient(
                "Ing_Nasi", "nasi_raw", "Bahan Nasi Goreng", new Color(0.96f, 0.92f, 0.72f));
            IngredientDefinition ingMie = CreateOrLoadIngredient(
                "Ing_Mie", "mie_raw", "Bahan Mie Goreng", new Color(0.95f, 0.72f, 0.30f));
            IngredientDefinition ingTelur = CreateOrLoadIngredient(
                "Ing_Telur", "telur_raw", "Bahan Telur", new Color(0.98f, 0.90f, 0.55f));
            IngredientDefinition ingAyam = CreateOrLoadIngredient(
                "Ing_Ayam", "ayam_raw", "Bahan Ayam", new Color(0.88f, 0.58f, 0.42f));
            IngredientDefinition ingBeras = CreateOrLoadIngredient(
                "Ing_Beras", "beras_raw", "Beras (1 kg)", new Color(0.92f, 0.90f, 0.82f));
            IngredientDefinition ingNasiMatang = CreateOrLoadIngredient(
                "Ing_NasiMatang", "nasi_matang", "Nasi Matang", new Color(0.96f, 0.94f, 0.80f));

            RecipeDefinition recNasi = CreateOrLoadRecipe(
                "Recipe_NasiGoreng",
                "nasi_goreng",
                "Nasi Goreng",
                new[] { new IngredientRequirement(ingNasiMatang), new IngredientRequirement(ingTelur) },
                3.5f,
                4.5f,
                18000,
                new Color(0.85f, 0.45f, 0.16f),
                unlockedAtStart: true,
                requiredStoveLevel: 1);

            RecipeDefinition recMie = CreateOrLoadRecipe(
                "Recipe_MieGoreng",
                "mie_goreng",
                "Mie Goreng",
                new[] { new IngredientRequirement(ingMie), new IngredientRequirement(ingTelur) },
                3.0f,
                4.0f,
                15000,
                new Color(0.90f, 0.60f, 0.15f),
                unlockedAtStart: false,
                requiredStoveLevel: 2);

            RecipeDefinition recNasiAyam = CreateOrLoadRecipe(
                "Recipe_NasiAyam",
                "nasi_ayam",
                "Nasi Ayam",
                new[] { new IngredientRequirement(ingNasiMatang), new IngredientRequirement(ingAyam) },
                4.5f,
                4.0f,
                24000,
                new Color(0.72f, 0.42f, 0.20f),
                unlockedAtStart: false,
                requiredStoveLevel: 2);

            RecipeDefinition recMieAyam = CreateOrLoadRecipe(
                "Recipe_MieAyam",
                "mie_ayam",
                "Mie Ayam",
                new[] { new IngredientRequirement(ingMie), new IngredientRequirement(ingAyam) },
                4.0f,
                3.5f,
                21000,
                new Color(0.82f, 0.58f, 0.24f),
                unlockedAtStart: false,
                requiredStoveLevel: 3);

            RecipeDefinition[] allRecipes = { recNasi, recMie, recNasiAyam, recMieAyam };

            GameObject envRoot = new GameObject("Environment");
            Undo.RegisterCreatedObjectUndo(envRoot, "Create Kiosk Environment");

            BuildKioskArchitecture(envRoot.transform, outerGroundMat, kioskFloorMat, wallMat);

            GameObject systemsRoot = new GameObject("KioskSystems");
            Undo.RegisterCreatedObjectUndo(systemsRoot, "Create Kiosk Systems");
            CustomerQueueManager queueManager = systemsRoot.AddComponent<CustomerQueueManager>();
            StoreRatingManager ratingManager = systemsRoot.AddComponent<StoreRatingManager>();
            ratingManager.Configure(0.5f);
            queueManager.SetRatingManager(ratingManager);
            KitchenStockManager stockManager = systemsRoot.AddComponent<KitchenStockManager>();
#if UNITY_EDITOR
            stockManager.SetInitialSeed("chiller", new KitchenStockManager.StockEntry[]
            {
                new() { ingredient = ingNasi, quantity = 6 },
                new() { ingredient = ingMie, quantity = 6 },
                new() { ingredient = ingTelur, quantity = 6 },
                new() { ingredient = ingAyam, quantity = 6 },
            });
            stockManager.SetInitialSeed("pantry", new KitchenStockManager.StockEntry[]
            {
                new() { ingredient = ingBeras, quantity = 25 },
            });
#endif

            // One chiller with a popup ingredient list, plus rice cooker, cooking/prep/template stations.
            ChillerStorageStation chiller = CreateMultiChiller(
                envRoot.transform,
                "ChillerStorage",
                new Vector3(-2.7f, 0f, 2.8f),
                new[] { ingNasi, ingMie, ingTelur, ingAyam },
                chillerMat,
                ringMat);
            CreateRiceCookerStation(
                envRoot.transform,
                "RiceCooker",
                new Vector3(-1.7f, 0f, 2.8f),
                ingBeras,
                ingNasiMatang,
                wallMat,
                wokBodyMat,
                foodMat,
                ringMat,
                whiteSprite);
            CreateWokStation(envRoot.transform, "WokStation_1", new Vector3(-0.7f, 0f, 2.8f), allRecipes, wokBodyMat, wokPanMat, foodMat, ringMat, whiteSprite);
            CreateWokStation(envRoot.transform, "WokStation_2", new Vector3(0.35f, 0f, 2.8f), allRecipes, wokBodyMat, wokPanMat, foodMat, ringMat, whiteSprite);
            CreatePrepAssemblyStation(envRoot.transform, "PrepBoard", new Vector3(1.4f, 0f, 2.8f), allRecipes, counterMat, foodMat, ringMat);
            CreateTrashBin(envRoot.transform, "TrashBin", new Vector3(2.45f, 0f, 2.8f), trashMat, ringMat);
            PantryStorageStation pantry = CreatePantryStation(
                envRoot.transform,
                "PantryStorage",
                new Vector3(3.3f, 0f, 2.8f),
                new[] { ingBeras },
                counterMat,
                ringMat);
            PrepRackStation prepRack = CreatePrepRack(
                envRoot.transform,
                "PrepTemplateRack",
                new Vector3(3.3f, 0f, 1.6f),
                counterMat,
                foodMat,
                ringMat);

            // Service counter separating kitchen and customer area (Z = +0.4)
            CreateStaticCounterBlock(envRoot.transform, "ServiceDivider_L", new Vector3(-3.2f, 0f, 0.4f), counterMat);
            CreateCashierStation(envRoot.transform, "CashierCounter", new Vector3(-2.0f, 0f, 0.4f), queueManager, counterMat, cashierMat, ringMat);
            CreateStaticCounterBlock(envRoot.transform, "ServiceDivider_R", new Vector3(-0.8f, 0f, 0.4f), counterMat);

            // Queue slots in front of CashierCounter
            Transform[] queueSlots =
            {
                CreateMarker(envRoot.transform, "QueueSlot_0", new Vector3(-2.0f, 0f, -0.7f)),
                CreateMarker(envRoot.transform, "QueueSlot_1", new Vector3(-2.0f, 0f, -1.7f)),
                CreateMarker(envRoot.transform, "QueueSlot_2", new Vector3(-2.0f, 0f, -2.7f))
            };

            // 2 Dining Tables on the right side of the 8x8 kiosk
            DiningTable[] tables =
            {
                CreateDiningTable(envRoot.transform, "DiningTable_1", new Vector3(1.5f, 0f, -0.6f), tableMat, counterMat),
                CreateDiningTable(envRoot.transform, "DiningTable_2", new Vector3(2.3f, 0f, -2.4f), tableMat, counterMat)
            };

            Transform spawnPt = CreateMarker(envRoot.transform, "CustomerSpawn", new Vector3(0.2f, 0f, -5.8f));
            Transform exitPt = CreateMarker(envRoot.transform, "CustomerExit", new Vector3(1.8f, 0f, -5.8f));

            queueManager.Configure(allRecipes, spawnPt, exitPt, queueSlots, tables, customerMat, builtinFont);

            CustomerFlowEventManager eventManager = systemsRoot.AddComponent<CustomerFlowEventManager>();
            eventManager.Configure(queueManager, ratingManager, BuildBusinessEvents(), 6f, 1f);

            GameDayManager dayManager = systemsRoot.AddComponent<GameDayManager>();
            dayManager.Configure(queueManager, eventManager, ratingManager, 0.125f, 1);

            // Player Dummy inside kitchen aisle
            GameObject player = CreatePlayerDummy(bodyMat, visorMat, foodMat);
            Camera isoCamera = SetupIsometricCamera(player.transform);

            PlayerCarryInteractor interactor = player.GetComponent<PlayerCarryInteractor>();
            IsometricCharacterController controller = player.GetComponent<IsometricCharacterController>();

            MobileVirtualJoystick joystick = CreateMobileHud(
                circleSprite, whiteSprite, builtinFont, queueManager, dayManager, ratingManager, interactor,
                out Button interactBtn, out ItemListPopupUI popupUi);

            chiller.SetPopup(popupUi);
            pantry.SetPopup(popupUi);
            prepRack.SetPopup(popupUi);
            chiller.SetStockManager(stockManager);
            pantry.SetStockManager(stockManager);

            controller.ConfigureReferences(joystick, isoCamera.transform);

            UnityEventTools.AddPersistentListener(interactBtn.onClick, interactor.TryInteract);


            EnsureEventSystem();

            AssetDatabase.SaveAssets();
            Selection.activeGameObject = player;
            Debug.Log("[IsometricKioskPrototypeSetup] 8x8 Kiosk Prototype ready! Press Play to test.");
        }

        private static void ClearPreviousObjects(params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                GameObject existing = GameObject.Find(names[i]);
                if (existing != null)
                {
                    Undo.DestroyObjectImmediate(existing);
                }
            }
        }

        private static void BuildKioskArchitecture(Transform parent, Material outerMat, Material floorMat, Material wallMat)
        {
            GameObject outerGround = GameObject.CreatePrimitive(PrimitiveType.Plane);
            outerGround.name = "OuterGround";
            outerGround.transform.SetParent(parent, false);
            outerGround.transform.position = new Vector3(0f, -0.02f, 0f);
            outerGround.transform.localScale = new Vector3(3f, 1f, 3f);
            outerGround.GetComponent<Renderer>().sharedMaterial = outerMat;

            // 8x8 Kiosk Floor
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "KioskFloor_8x8";
            floor.transform.SetParent(parent, false);
            floor.transform.position = new Vector3(0f, -0.05f, 0f);
            floor.transform.localScale = new Vector3(8f, 0.1f, 8f);
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            // Back wall (higher), Side & Front half-height cutaway walls (DNFC style)
            CreateWallBlock(parent, "Wall_Back", new Vector3(0f, 1.1f, 4.1f), new Vector3(8.4f, 2.2f, 0.2f), wallMat);
            CreateWallBlock(parent, "Wall_Left", new Vector3(-4.1f, 0.7f, 0f), new Vector3(0.2f, 1.4f, 8.2f), wallMat);
            CreateWallBlock(parent, "Wall_Right", new Vector3(4.1f, 0.7f, 0f), new Vector3(0.2f, 1.4f, 8.2f), wallMat);
            CreateWallBlock(parent, "Wall_Front_Left", new Vector3(-2.1f, 0.45f, -4.1f), new Vector3(4.2f, 0.9f, 0.2f), wallMat);
            CreateWallBlock(parent, "Wall_Front_Right", new Vector3(3.1f, 0.45f, -4.1f), new Vector3(2.2f, 0.9f, 0.2f), wallMat);
        }

        private static void CreateWallBlock(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(parent, false);
            wall.transform.position = pos;
            wall.transform.localScale = scale;
            wall.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CreateDispenser(
            Transform parent, string name, Vector3 pos, IngredientDefinition ing,
            Material bodyMat, Color accentColor, Material ringMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            GameObject fridge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fridge.name = "Mesh";
            fridge.transform.SetParent(root.transform, false);
            fridge.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            fridge.transform.localScale = new Vector3(0.9f, 1.3f, 0.9f);
            fridge.GetComponent<Renderer>().sharedMaterial = bodyMat;

            GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.name = "Accent";
            strip.transform.SetParent(root.transform, false);
            strip.transform.localPosition = new Vector3(0f, 1.1f, -0.46f);
            strip.transform.localScale = new Vector3(0.65f, 0.22f, 0.05f);
            Material accentMat = CreateOrLoadMaterial($"{name}_AccentMat", bodyMat.shader, accentColor);
            strip.GetComponent<Renderer>().sharedMaterial = accentMat;
            Object.DestroyImmediate(strip.GetComponent<Collider>());

            GameObject ring = CreateHighlightRing(root.transform, ringMat);
            StationHighlightVisual highlight = root.AddComponent<StationHighlightVisual>();
            highlight.Configure(new[] { fridge.GetComponent<Renderer>() }, ring);

            IngredientDispenserStation station = root.AddComponent<IngredientDispenserStation>();
            station.Configure(ing, highlight);
        }

        private static ChillerStorageStation CreateMultiChiller(
            Transform parent,
            string name,
            Vector3 pos,
            IngredientDefinition[] ingredients,
            Material bodyMat,
            Material ringMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            Material trimMat = CreateOrLoadMaterial(
                $"{name}_TrimMat", bodyMat.shader, new Color(0.20f, 0.24f, 0.29f));

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "ChillerBody";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0.05f);
            body.transform.localScale = new Vector3(2.3f, 1.8f, 0.8f);
            body.GetComponent<Renderer>().sharedMaterial = bodyMat;

            GameObject baseTrim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseTrim.name = "BaseTrim";
            baseTrim.transform.SetParent(root.transform, false);
            baseTrim.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            baseTrim.transform.localScale = new Vector3(2.4f, 0.16f, 0.9f);
            baseTrim.GetComponent<Renderer>().sharedMaterial = trimMat;
            Object.DestroyImmediate(baseTrim.GetComponent<Collider>());

            GameObject topTrim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            topTrim.name = "TopTrim";
            topTrim.transform.SetParent(root.transform, false);
            topTrim.transform.localPosition = new Vector3(0f, 1.84f, 0.05f);
            topTrim.transform.localScale = new Vector3(2.32f, 0.10f, 0.86f);
            topTrim.GetComponent<Renderer>().sharedMaterial = trimMat;
            Object.DestroyImmediate(topTrim.GetComponent<Collider>());

            GameObject backPanel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backPanel.name = "InteriorPanel";
            backPanel.transform.SetParent(root.transform, false);
            backPanel.transform.localPosition = new Vector3(0f, 0.98f, 0.42f);
            backPanel.transform.localScale = new Vector3(2.16f, 1.58f, 0.04f);
            backPanel.GetComponent<Renderer>().sharedMaterial = trimMat;
            Object.DestroyImmediate(backPanel.GetComponent<Collider>());

            var highlightRenderers = new System.Collections.Generic.List<Renderer>
            {
                body.GetComponent<Renderer>(),
                baseTrim.GetComponent<Renderer>(),
                topTrim.GetComponent<Renderer>()
            };

            int count = ingredients != null ? ingredients.Length : 0;
            float spacing = 0.54f;
            float startX = -(count - 1) * spacing * 0.5f;

            for (int i = 0; i < count; i++)
            {
                IngredientDefinition ingredient = ingredients[i];
                if (ingredient == null)
                {
                    continue;
                }

                float x = startX + i * spacing;

                GameObject bin = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bin.name = $"Compartment_{ingredient.IngredientId}";
                bin.transform.SetParent(root.transform, false);
                bin.transform.localPosition = new Vector3(x, 1.02f, -0.44f);
                bin.transform.localScale = new Vector3(0.44f, 0.52f, 0.26f);

                Material binMat = CreateOrLoadMaterial(
                    $"{name}_Bin_{ingredient.IngredientId}_Mat",
                    bodyMat.shader,
                    ingredient.VisualColor);
                bin.GetComponent<Renderer>().sharedMaterial = binMat;
                Object.DestroyImmediate(bin.GetComponent<Collider>());
                highlightRenderers.Add(bin.GetComponent<Renderer>());
            }

            GameObject ring = CreateHighlightRing(root.transform, ringMat);
            StationHighlightVisual highlight = root.AddComponent<StationHighlightVisual>();
            highlight.Configure(highlightRenderers.ToArray(), ring);

            ChillerStorageStation chiller = root.AddComponent<ChillerStorageStation>();
            chiller.Configure(ingredients, highlight);
            return chiller;
        }

        private static PrepRackStation CreatePrepRack(
            Transform parent,
            string name,
            Vector3 pos,
            Material counterMat,
            Material foodMat,
            Material ringMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            GameObject baseMesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseMesh.name = "RackBase";
            baseMesh.transform.SetParent(root.transform, false);
            baseMesh.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            baseMesh.transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);
            baseMesh.GetComponent<Renderer>().sharedMaterial = counterMat;

            Material shelfMat = CreateOrLoadMaterial(
                $"{name}_ShelfMat", counterMat.shader, new Color(0.36f, 0.24f, 0.15f));

            for (int i = 0; i < 3; i++)
            {
                GameObject shelf = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shelf.name = $"Shelf_{i}";
                shelf.transform.SetParent(root.transform, false);
                shelf.transform.localPosition = new Vector3(0f, 0.58f + i * 0.26f, -0.18f);
                shelf.transform.localScale = new Vector3(0.82f, 0.05f, 0.5f);
                shelf.GetComponent<Renderer>().sharedMaterial = shelfMat;
                Object.DestroyImmediate(shelf.GetComponent<Collider>());

                for (int s = 0; s < 2; s++)
                {
                    GameObject slot = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    slot.name = $"Slot_{i}_{s}";
                    slot.transform.SetParent(root.transform, false);
                    slot.transform.localPosition = new Vector3(-0.2f + s * 0.4f, 0.66f + i * 0.26f, -0.2f);
                    slot.transform.localScale = new Vector3(0.28f, 0.08f, 0.34f);
                    slot.GetComponent<Renderer>().sharedMaterial = counterMat;
                    Object.DestroyImmediate(slot.GetComponent<Collider>());
                }
            }

            CarryItemVisual itemVisual = CreateItemVisualRig(root.transform, new Vector3(0f, 1.25f, 0f), foodMat);
            GameObject ring = CreateHighlightRing(root.transform, ringMat);
            StationHighlightVisual highlight = root.AddComponent<StationHighlightVisual>();
            highlight.Configure(
                new[]
                {
                    baseMesh.GetComponent<Renderer>(),
                    root.transform.Find("Shelf_0").GetComponent<Renderer>(),
                    root.transform.Find("Shelf_1").GetComponent<Renderer>(),
                    root.transform.Find("Shelf_2").GetComponent<Renderer>()
                },
                ring);

            PrepRackStation rack = root.AddComponent<PrepRackStation>();
            rack.Configure(6, highlight, itemVisual);
            return rack;
        }

        private static void CreateWokStation(
            Transform parent, string name, Vector3 pos, RecipeDefinition[] recipes,
            Material baseMat, Material panMat, Material foodMat, Material ringMat, Sprite whiteSprite)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            GameObject stove = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stove.name = "StoveBase";
            stove.transform.SetParent(root.transform, false);
            stove.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            stove.transform.localScale = new Vector3(0.95f, 0.9f, 0.95f);
            stove.GetComponent<Renderer>().sharedMaterial = baseMat;

            GameObject wokPan = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wokPan.name = "WokPan";
            wokPan.transform.SetParent(root.transform, false);
            wokPan.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            wokPan.transform.localScale = new Vector3(0.65f, 0.08f, 0.65f);
            wokPan.GetComponent<Renderer>().sharedMaterial = panMat;
            Object.DestroyImmediate(wokPan.GetComponent<Collider>());

            CarryItemVisual itemVisual = CreateItemVisualRig(root.transform, new Vector3(0f, 1.10f, 0f), foodMat);
            CreateWorldProgressBar(root.transform, whiteSprite, out GameObject barRoot, out Image fillImg, out Transform billboard);

            GameObject ring = CreateHighlightRing(root.transform, ringMat);
            StationHighlightVisual highlight = root.AddComponent<StationHighlightVisual>();
            highlight.Configure(new[] { stove.GetComponent<Renderer>(), wokPan.GetComponent<Renderer>() }, ring);

            WokCookingStation wok = root.AddComponent<WokCookingStation>();
            wok.Configure(recipes, highlight, itemVisual, barRoot, fillImg, billboard);
        }

        private static RiceCookerStation CreateRiceCookerStation(
            Transform parent,
            string name,
            Vector3 pos,
            IngredientDefinition beras,
            IngredientDefinition nasiMatang,
            Material bodyMat,
            Material lidMat,
            Material foodMat,
            Material ringMat,
            Sprite whiteSprite)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            GameObject counter = GameObject.CreatePrimitive(PrimitiveType.Cube);
            counter.name = "CounterBase";
            counter.transform.SetParent(root.transform, false);
            counter.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            counter.transform.localScale = new Vector3(0.9f, 0.7f, 0.9f);
            counter.GetComponent<Renderer>().sharedMaterial = bodyMat;

            GameObject pot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pot.name = "CookerPot";
            pot.transform.SetParent(root.transform, false);
            pot.transform.localPosition = new Vector3(0f, 0.88f, 0f);
            pot.transform.localScale = new Vector3(0.62f, 0.20f, 0.62f);
            pot.GetComponent<Renderer>().sharedMaterial = lidMat;
            Object.DestroyImmediate(pot.GetComponent<Collider>());

            CarryItemVisual itemVisual = CreateItemVisualRig(root.transform, new Vector3(0f, 1.15f, 0f), foodMat);
            CreateWorldProgressBar(root.transform, whiteSprite, out GameObject barRoot, out Image fillImg, out Transform billboard);

            GameObject ring = CreateHighlightRing(root.transform, ringMat);
            StationHighlightVisual highlight = root.AddComponent<StationHighlightVisual>();
            highlight.Configure(new[] { counter.GetComponent<Renderer>(), pot.GetComponent<Renderer>() }, ring);

            RiceCookerStation cooker = root.AddComponent<RiceCookerStation>();
            cooker.Configure(beras, nasiMatang, highlight, itemVisual, barRoot, fillImg, billboard, 1, new[] { 1, 2, 3 }, 5);
            return cooker;
        }

        [MenuItem("Tools/Isometric Mobile/Add Missing Rice Cooker")]
        public static void EnsureRiceCookerInScene()
        {
            EnsureFolders();
            IngredientDefinition ingBeras = CreateOrLoadIngredient(
                "Ing_Beras", "beras_raw", "Beras (1 kg)", new Color(0.92f, 0.90f, 0.82f));
            IngredientDefinition ingNasiMatang = CreateOrLoadIngredient(
                "Ing_NasiMatang", "nasi_matang", "Nasi Matang", new Color(0.96f, 0.94f, 0.80f));

            RiceCookerStation existingCooker = Object.FindAnyObjectByType<RiceCookerStation>();
            if (existingCooker != null)
            {
                StationHighlightVisual existingHl = existingCooker.GetComponent<StationHighlightVisual>();
                CarryItemVisual existingVis = existingCooker.GetComponentInChildren<CarryItemVisual>();
                Canvas progCanvas = existingCooker.GetComponentInChildren<Canvas>(true);
                Image fillImg = progCanvas != null ? progCanvas.transform.Find("Bg/Fill")?.GetComponent<Image>() : null;
                GameObject barRoot = progCanvas != null ? progCanvas.transform.Find("Bg")?.gameObject : null;
                Transform billboard = progCanvas != null ? progCanvas.transform : null;
                existingCooker.Configure(ingBeras, ingNasiMatang, existingHl, existingVis, barRoot, fillImg, billboard, 1, new[] { 1, 2, 3 }, 5);
                EditorUtility.SetDirty(existingCooker);
                AssetDatabase.SaveAssets();
                Debug.Log("[IsometricKioskPrototypeSetup] Updated existing RiceCookerStation to kg-based mechanics.");
                return;
            }

            GameObject env = GameObject.Find("Environment");
            KitchenStockManager stockManager = Object.FindAnyObjectByType<KitchenStockManager>();
            if (env == null || stockManager == null)
            {
                Debug.LogWarning("[IsometricKioskPrototypeSetup] Environment or KitchenStockManager missing. Run Setup Kiosk Prototype first.");
                return;
            }

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material bodyMat = CreateOrLoadMaterial("WallMat", litShader, new Color(0.92f, 0.90f, 0.85f));
            Material lidMat = CreateOrLoadMaterial("WokBodyMat", litShader, new Color(0.24f, 0.26f, 0.30f));
            Material foodMat = CreateOrLoadMaterial("FoodRuntimeMat", litShader, Color.white);
            Material ringMat = CreateOrLoadMaterial("HighlightRingMat", litShader, new Color(1f, 0.88f, 0.25f));
            Sprite whiteSprite = CreateOrLoadWhiteSprite("WhiteSprite");

            stockManager.SetInitialSeed("pantry", new KitchenStockManager.StockEntry[]
            {
                new() { ingredient = ingBeras, quantity = 25 },
            });
            EditorUtility.SetDirty(stockManager);

            RiceCookerStation cooker = CreateRiceCookerStation(
                env.transform,
                "RiceCooker",
                new Vector3(-1.7f, 0f, 2.8f),
                ingBeras,
                ingNasiMatang,
                bodyMat,
                lidMat,
                foodMat,
                ringMat,
                whiteSprite);

            Undo.RegisterCreatedObjectUndo(cooker.gameObject, "Add Rice Cooker Station");
            AssetDatabase.SaveAssets();
            Debug.Log("[IsometricKioskPrototypeSetup] Added RiceCookerStation to scene.");
        }

        private static void CreatePrepCounter(
            Transform parent, string name, Vector3 pos, Material counterMat, Material foodMat, Material ringMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            GameObject mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesh.name = "CounterMesh";
            mesh.transform.SetParent(root.transform, false);
            mesh.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            mesh.transform.localScale = new Vector3(0.95f, 0.9f, 0.95f);
            mesh.GetComponent<Renderer>().sharedMaterial = counterMat;

            CarryItemVisual itemVisual = CreateItemVisualRig(root.transform, new Vector3(0f, 1.05f, 0f), foodMat);
            GameObject ring = CreateHighlightRing(root.transform, ringMat);
            StationHighlightVisual highlight = root.AddComponent<StationHighlightVisual>();
            highlight.Configure(new[] { mesh.GetComponent<Renderer>() }, ring);

            CounterPrepStation prep = root.AddComponent<CounterPrepStation>();
            prep.Configure(highlight, itemVisual);
        }

        private static void CreatePrepAssemblyStation(
            Transform parent,
            string name,
            Vector3 pos,
            RecipeDefinition[] recipes,
            Material counterMat,
            Material foodMat,
            Material ringMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            GameObject mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesh.name = "BoardBase";
            mesh.transform.SetParent(root.transform, false);
            mesh.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            mesh.transform.localScale = new Vector3(0.95f, 0.9f, 0.95f);
            mesh.GetComponent<Renderer>().sharedMaterial = counterMat;

            GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "BoardTop";
            board.transform.SetParent(root.transform, false);
            board.transform.localPosition = new Vector3(0f, 0.92f, 0f);
            board.transform.localScale = new Vector3(0.9f, 0.05f, 0.9f);
            board.GetComponent<Renderer>().sharedMaterial = counterMat;
            Object.DestroyImmediate(board.GetComponent<Collider>());

            CarryItemVisual itemVisual = CreateItemVisualRig(root.transform, new Vector3(0f, 1.05f, 0f), foodMat);
            GameObject ring = CreateHighlightRing(root.transform, ringMat);
            StationHighlightVisual highlight = root.AddComponent<StationHighlightVisual>();
            highlight.Configure(new[] { mesh.GetComponent<Renderer>(), board.GetComponent<Renderer>() }, ring);

            PrepStation prep = root.AddComponent<PrepStation>();
            prep.Configure(recipes, highlight, itemVisual);
        }

        private static void CreateTrashBin(Transform parent, string name, Vector3 pos, Material trashMat, Material ringMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            GameObject bin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bin.name = "BinMesh";
            bin.transform.SetParent(root.transform, false);
            bin.transform.localPosition = new Vector3(0f, 0.42f, 0f);
            bin.transform.localScale = new Vector3(0.75f, 0.42f, 0.75f);
            bin.GetComponent<Renderer>().sharedMaterial = trashMat;

            GameObject ring = CreateHighlightRing(root.transform, ringMat);
            StationHighlightVisual highlight = root.AddComponent<StationHighlightVisual>();
            highlight.Configure(new[] { bin.GetComponent<Renderer>() }, ring);

            TrashBinStation trash = root.AddComponent<TrashBinStation>();
            trash.Configure(highlight);
        }

        private static PantryStorageStation CreatePantryStation(
            Transform parent,
            string name,
            Vector3 pos,
            IngredientDefinition[] ingredients,
            Material counterMat,
            Material ringMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "PantryBody";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            body.transform.localScale = new Vector3(1.0f, 1.1f, 0.9f);
            body.GetComponent<Renderer>().sharedMaterial = counterMat;

            GameObject ring = CreateHighlightRing(root.transform, ringMat);
            StationHighlightVisual highlight = root.AddComponent<StationHighlightVisual>();
            highlight.Configure(new[] { body.GetComponent<Renderer>() }, ring);

            PantryStorageStation pantry = root.AddComponent<PantryStorageStation>();
            pantry.Configure(ingredients, highlight);
            return pantry;
        }

        private static void CreateStaticCounterBlock(Transform parent, string name, Vector3 pos, Material counterMat)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(parent, false);
            block.transform.position = pos + new Vector3(0f, 0.45f, 0f);
            block.transform.localScale = new Vector3(1.1f, 0.9f, 0.9f);
            block.GetComponent<Renderer>().sharedMaterial = counterMat;
        }

        private static void CreateCashierStation(
            Transform parent, string name, Vector3 pos, CustomerQueueManager queueMgr,
            Material counterMat, Material registerMat, Material ringMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            GameObject baseMesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseMesh.name = "CounterBase";
            baseMesh.transform.SetParent(root.transform, false);
            baseMesh.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            baseMesh.transform.localScale = new Vector3(1.1f, 0.9f, 0.9f);
            baseMesh.GetComponent<Renderer>().sharedMaterial = counterMat;

            GameObject reg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            reg.name = "Register";
            reg.transform.SetParent(root.transform, false);
            reg.transform.localPosition = new Vector3(0.2f, 1.05f, 0f);
            reg.transform.localScale = new Vector3(0.42f, 0.30f, 0.36f);
            reg.GetComponent<Renderer>().sharedMaterial = registerMat;
            Object.DestroyImmediate(reg.GetComponent<Collider>());

            GameObject ring = CreateHighlightRing(root.transform, ringMat);
            StationHighlightVisual highlight = root.AddComponent<StationHighlightVisual>();
            highlight.Configure(new[] { baseMesh.GetComponent<Renderer>(), reg.GetComponent<Renderer>() }, ring);

            CashierCounterStation cashier = root.AddComponent<CashierCounterStation>();
            cashier.Configure(queueMgr, highlight);
        }

        private static DiningTable CreateDiningTable(
            Transform parent, string name, Vector3 pos, Material tableMat, Material seatMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            GameObject top = GameObject.CreatePrimitive(PrimitiveType.Cube);
            top.name = "TableTop";
            top.transform.SetParent(root.transform, false);
            top.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            top.transform.localScale = new Vector3(1.1f, 0.14f, 0.9f);
            top.GetComponent<Renderer>().sharedMaterial = tableMat;

            GameObject leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leg.name = "TableLeg";
            leg.transform.SetParent(root.transform, false);
            leg.transform.localPosition = new Vector3(0f, 0.27f, 0f);
            leg.transform.localScale = new Vector3(0.25f, 0.54f, 0.25f);
            leg.GetComponent<Renderer>().sharedMaterial = tableMat;
            Object.DestroyImmediate(leg.GetComponent<Collider>());

            Transform seatL = CreateSeatVisual(root.transform, "Seat_L", new Vector3(-0.9f, 0f, 0f), seatMat);
            Transform seatR = CreateSeatVisual(root.transform, "Seat_R", new Vector3(0.9f, 0f, 0f), seatMat);

            DiningTable table = root.AddComponent<DiningTable>();
            table.Configure(new[] { seatL, seatR });
            return table;
        }

        private static Transform CreateSeatVisual(Transform parent, string name, Vector3 localPos, Material mat)
        {
            GameObject chair = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chair.name = name;
            chair.transform.SetParent(parent, false);
            chair.transform.localPosition = localPos + new Vector3(0f, 0.25f, 0f);
            chair.transform.localScale = new Vector3(0.45f, 0.45f, 0.45f);
            chair.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(chair.GetComponent<Collider>());
            return chair.transform;
        }

        private static CarryItemVisual CreateItemVisualRig(Transform parent, Vector3 localPos, Material foodMat)
        {
            GameObject holder = new GameObject("ItemDisplay");
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = localPos;

            GameObject root = new GameObject("Root");
            root.transform.SetParent(holder.transform, false);

            GameObject plate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            plate.name = "Plate";
            plate.transform.SetParent(root.transform, false);
            plate.transform.localPosition = Vector3.zero;
            plate.transform.localScale = new Vector3(0.48f, 0.03f, 0.48f);
            Object.DestroyImmediate(plate.GetComponent<Collider>());

            GameObject food = GameObject.CreatePrimitive(PrimitiveType.Cube);
            food.name = "FoodChunk";
            food.transform.SetParent(root.transform, false);
            food.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            food.transform.localScale = new Vector3(0.34f, 0.22f, 0.34f);
            food.GetComponent<Renderer>().sharedMaterial = foodMat;
            Object.DestroyImmediate(food.GetComponent<Collider>());

            CarryItemVisual visual = holder.AddComponent<CarryItemVisual>();
            visual.Configure(root, food.GetComponent<Renderer>(), plate);
            return visual;
        }

        private static void CreateWorldProgressBar(
            Transform parent, Sprite whiteSprite,
            out GameObject barRoot, out Image fillImg, out Transform billboard)
        {
            GameObject canvasGo = new GameObject("ProgressCanvas", typeof(Canvas));
            canvasGo.transform.SetParent(parent, false);
            canvasGo.transform.localPosition = new Vector3(0f, 1.75f, 0f);
            canvasGo.transform.localScale = Vector3.one * 0.012f;

            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            RectTransform rect = canvasGo.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(110f, 20f);

            GameObject bg = new GameObject("Bg", typeof(Image));
            bg.transform.SetParent(canvasGo.transform, false);
            RectTransform bgRect = bg.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.1f, 0.1f, 0.12f, 0.9f);

            GameObject fill = new GameObject("Fill", typeof(Image));
            fill.transform.SetParent(bg.transform, false);
            RectTransform fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0.04f, 0.15f);
            fillRect.anchorMax = new Vector2(0.96f, 0.85f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            fillImg = fill.GetComponent<Image>();
            fillImg.sprite = whiteSprite;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;

            barRoot = bg;
            billboard = canvasGo.transform;
        }

        private static GameObject CreateHighlightRing(Transform parent, Material ringMat)
        {
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ring.name = "HighlightMarker";
            ring.transform.SetParent(parent, false);
            ring.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            ring.transform.localScale = new Vector3(1.12f, 0.04f, 1.12f);
            ring.GetComponent<Renderer>().sharedMaterial = ringMat;
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.SetActive(false);
            return ring;
        }

        private static GameObject CreatePlayerDummy(Material bodyMat, Material visorMat, Material foodMat)
        {
            GameObject player = new GameObject("PlayerDummy");
            Undo.RegisterCreatedObjectUndo(player, "Create Player Dummy");
            player.transform.position = new Vector3(0f, 0.05f, 1.5f);

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.9f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.95f, 0f);
            cc.stepOffset = 0.3f;

            player.AddComponent<IsometricCharacterController>();
            PlayerCarryInteractor interactor = player.AddComponent<PlayerCarryInteractor>();

            GameObject visuals = new GameObject("Visuals");
            visuals.transform.SetParent(player.transform, false);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(visuals.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            body.transform.localScale = new Vector3(0.75f, 0.95f, 0.75f);
            body.GetComponent<Renderer>().sharedMaterial = bodyMat;
            Object.DestroyImmediate(body.GetComponent<Collider>());

            GameObject visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visor.name = "ForwardVisor";
            visor.transform.SetParent(visuals.transform, false);
            visor.transform.localPosition = new Vector3(0f, 1.4f, 0.32f);
            visor.transform.localScale = new Vector3(0.45f, 0.18f, 0.24f);
            visor.GetComponent<Renderer>().sharedMaterial = visorMat;
            Object.DestroyImmediate(visor.GetComponent<Collider>());

            CarryItemVisual carryVisual = CreateItemVisualRig(player.transform, new Vector3(0f, 0.95f, 0.58f), foodMat);
            interactor.ConfigureVisual(carryVisual);

            return player;
        }

        private static Camera SetupIsometricCamera(Transform target)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                Undo.RegisterCreatedObjectUndo(camGo, "Create Isometric Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }

            IsometricCameraFollow follow = cam.GetComponent<IsometricCameraFollow>();
            if (follow == null)
            {
                follow = cam.gameObject.AddComponent<IsometricCameraFollow>();
            }

            follow.SetTarget(target);
            return cam;
        }

        private static MobileVirtualJoystick CreateMobileHud(
            Sprite circleSprite,
            Sprite whiteSprite,
            Font builtinFont,
            CustomerQueueManager queueManager,
            GameDayManager dayManager,
            StoreRatingManager ratingManager,
            PlayerCarryInteractor interactor,
            out Button interactButton,
            out ItemListPopupUI popupUi)
        {
            GameObject canvasGo = new GameObject("MobileControlsCanvas");
            Undo.RegisterCreatedObjectUndo(canvasGo, "Create Mobile HUD");

            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            // Left-half floating joystick touch zone
            GameObject zoneGo = new GameObject("JoystickTouchZone", typeof(RectTransform), typeof(Image), typeof(MobileVirtualJoystick));
            zoneGo.transform.SetParent(canvasGo.transform, false);
            RectTransform zoneRect = zoneGo.GetComponent<RectTransform>();
            zoneRect.anchorMin = new Vector2(0f, 0f);
            zoneRect.anchorMax = new Vector2(0.45f, 0.70f);
            zoneRect.offsetMin = Vector2.zero;
            zoneRect.offsetMax = Vector2.zero;
            zoneGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);

            GameObject bgGo = new GameObject("JoystickBackground", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(zoneGo.transform, false);
            RectTransform bgRect = bgGo.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.zero;
            bgRect.pivot = new Vector2(0.5f, 0.5f);
            bgRect.anchoredPosition = new Vector2(220f, 220f);
            bgRect.sizeDelta = new Vector2(220f, 220f);
            Image bgImg = bgGo.GetComponent<Image>();
            bgImg.sprite = circleSprite;
            bgImg.color = new Color(1f, 1f, 1f, 0.22f);
            bgImg.raycastTarget = false;

            GameObject handleGo = new GameObject("JoystickHandle", typeof(RectTransform), typeof(Image));
            handleGo.transform.SetParent(bgGo.transform, false);
            RectTransform handleRect = handleGo.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(96f, 96f);
            Image handleImg = handleGo.GetComponent<Image>();
            handleImg.sprite = circleSprite;
            handleImg.color = new Color(1f, 1f, 1f, 0.80f);
            handleImg.raycastTarget = false;

            MobileVirtualJoystick joystick = zoneGo.GetComponent<MobileVirtualJoystick>();
            joystick.ConfigureReferences(bgRect, handleRect, floating: true);

            // Right-side contextual INTERACT button
            interactButton = CreateActionButton(
                canvasGo.transform, "InteractButton", "AKSI", circleSprite, builtinFont,
                new Vector2(-180f, 180f), 190f, new Color(0.18f, 0.72f, 0.42f, 0.92f), out Text interactLabel);

            // Top-left HUD Panel
            GameObject hudPanel = new GameObject("TopHudPanel", typeof(RectTransform), typeof(Image));
            hudPanel.transform.SetParent(canvasGo.transform, false);
            RectTransform hudRect = hudPanel.GetComponent<RectTransform>();
            hudRect.anchorMin = new Vector2(0f, 1f);
            hudRect.anchorMax = new Vector2(0f, 1f);
            hudRect.pivot = new Vector2(0f, 1f);
            hudRect.anchoredPosition = new Vector2(36f, -32f);
            hudRect.sizeDelta = new Vector2(680f, 130f);
            Image hudBg = hudPanel.GetComponent<Image>();
            hudBg.sprite = whiteSprite;
            hudBg.color = new Color(0.08f, 0.10f, 0.14f, 0.78f);

            Text statsTxt = CreateHudText(hudPanel.transform, "StatsText", builtinFont,
                new Vector2(20f, -14f), new Vector2(640f, 64f), 26, Color.white);
            Text handTxt = CreateHudText(hudPanel.transform, "HandText", builtinFont,
                new Vector2(20f, -82f), new Vector2(640f, 38f), 24, new Color(1f, 0.88f, 0.45f));

            KitchenHudUI hudUi = canvasGo.AddComponent<KitchenHudUI>();
            hudUi.Configure(queueManager, interactor, statsTxt, handTxt, interactButton, interactLabel);

            CreateDayHud(canvasGo.transform, whiteSprite, builtinFont, dayManager);
            popupUi = CreateItemListPopup(canvasGo.transform, whiteSprite, builtinFont, dayManager);

            return joystick;
        }

        private static void CreateDayHud(
            Transform canvas,
            Sprite whiteSprite,
            Font font,
            GameDayManager dayManager)
        {
            // Top-right day panel
            GameObject panel = new GameObject("DayPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvas, false);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(1f, 1f);
            panelRect.anchorMax = new Vector2(1f, 1f);
            panelRect.pivot = new Vector2(1f, 1f);
            panelRect.anchoredPosition = new Vector2(-36f, -32f);
            panelRect.sizeDelta = new Vector2(470f, 268f);
            Image panelBg = panel.GetComponent<Image>();
            panelBg.sprite = whiteSprite;
            panelBg.color = new Color(0.08f, 0.10f, 0.14f, 0.78f);

            Text dayText = CreateHudText(panel.transform, "DayText", font,
                new Vector2(20f, -12f), new Vector2(430f, 34f), 30, Color.white);
            Text clockText = CreateHudText(panel.transform, "ClockText", font,
                new Vector2(20f, -44f), new Vector2(430f, 40f), 36, new Color(1f, 0.84f, 0.34f));
            Text phaseText = CreateHudText(panel.transform, "PhaseText", font,
                new Vector2(20f, -88f), new Vector2(430f, 28f), 22, new Color(0.58f, 0.90f, 1f));
            Text ratingText = CreateHudText(panel.transform, "RatingText", font,
                new Vector2(20f, -118f), new Vector2(430f, 26f), 20, new Color(1f, 0.88f, 0.45f));
            Text eventText = CreateHudText(panel.transform, "EventText", font,
                new Vector2(20f, -148f), new Vector2(430f, 26f), 20, new Color(1f, 0.78f, 0.42f));
            Text infoText = CreateHudText(panel.transform, "InfoText", font,
                new Vector2(20f, -176f), new Vector2(430f, 26f), 18, new Color(0.86f, 0.92f, 0.98f));

            GameObject barBg = new GameObject("TimeBarBg", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(panel.transform, false);
            RectTransform barBgRect = barBg.GetComponent<RectTransform>();
            barBgRect.anchorMin = new Vector2(0f, 1f);
            barBgRect.anchorMax = new Vector2(0f, 1f);
            barBgRect.pivot = new Vector2(0f, 1f);
            barBgRect.anchoredPosition = new Vector2(20f, -222f);
            barBgRect.sizeDelta = new Vector2(430f, 14f);
            barBg.GetComponent<Image>().color = new Color(0.22f, 0.24f, 0.29f, 1f);

            GameObject barFill = new GameObject("TimeBarFill", typeof(RectTransform), typeof(Image));
            barFill.transform.SetParent(barBg.transform, false);
            RectTransform barFillRect = barFill.GetComponent<RectTransform>();
            barFillRect.anchorMin = Vector2.zero;
            barFillRect.anchorMax = Vector2.one;
            barFillRect.offsetMin = new Vector2(2f, 2f);
            barFillRect.offsetMax = new Vector2(-2f, -2f);
            Image timeFill = barFill.GetComponent<Image>();
            timeFill.sprite = whiteSprite;
            timeFill.type = Image.Type.Filled;
            timeFill.fillMethod = Image.FillMethod.Horizontal;
            timeFill.color = new Color(0.28f, 0.82f, 0.42f);
            timeFill.fillAmount = 1f;

            // Large top-center clock so the in-game time is always easy to read.
            GameObject clockBanner = new GameObject("ClockBanner", typeof(RectTransform), typeof(Image));
            clockBanner.transform.SetParent(canvas, false);
            RectTransform clockBannerRect = clockBanner.GetComponent<RectTransform>();
            clockBannerRect.anchorMin = new Vector2(0.5f, 1f);
            clockBannerRect.anchorMax = new Vector2(0.5f, 1f);
            clockBannerRect.pivot = new Vector2(0.5f, 1f);
            clockBannerRect.anchoredPosition = new Vector2(0f, -24f);
            clockBannerRect.sizeDelta = new Vector2(340f, 84f);
            Image clockBannerBg = clockBanner.GetComponent<Image>();
            clockBannerBg.sprite = whiteSprite;
            clockBannerBg.color = new Color(0.08f, 0.10f, 0.14f, 0.82f);
            clockBannerBg.raycastTarget = false;

            Text clockBannerText = CreateHudText(
                clockBanner.transform,
                "ClockBannerText",
                font,
                Vector2.zero,
                new Vector2(340f, 84f),
                38,
                new Color(1f, 0.84f, 0.34f));
            clockBannerText.text = "JAM --:--";
            clockBannerText.alignment = TextAnchor.MiddleCenter;
            clockBannerText.raycastTarget = false;

            // End-of-day summary overlay
            GameObject summaryRoot = new GameObject("DaySummaryOverlay", typeof(RectTransform), typeof(Image));
            summaryRoot.transform.SetParent(canvas, false);
            RectTransform summaryRect = summaryRoot.GetComponent<RectTransform>();
            summaryRect.anchorMin = Vector2.zero;
            summaryRect.anchorMax = Vector2.one;
            summaryRect.offsetMin = Vector2.zero;
            summaryRect.offsetMax = Vector2.zero;
            summaryRoot.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);

            GameObject card = new GameObject("SummaryCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(summaryRoot.transform, false);
            RectTransform cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.anchoredPosition = Vector2.zero;
            cardRect.sizeDelta = new Vector2(760f, 480f);
            card.GetComponent<Image>().sprite = whiteSprite;
            card.GetComponent<Image>().color = new Color(0.09f, 0.11f, 0.15f, 0.98f);

            Text summaryTitle = CreateSummaryText(card.transform, "SummaryTitle", font,
                new Vector2(0f, -34f), 120f, 46, Color.white);
            Text summaryBody = CreateSummaryText(card.transform, "SummaryBody", font,
                new Vector2(0f, -150f), 210f, 26, new Color(0.88f, 0.92f, 0.97f));

            GameObject actionGo = new GameObject("SummaryActionButton", typeof(RectTransform), typeof(Image), typeof(Button));
            actionGo.transform.SetParent(card.transform, false);
            RectTransform actionRect = actionGo.GetComponent<RectTransform>();
            actionRect.anchorMin = new Vector2(0.5f, 0f);
            actionRect.anchorMax = new Vector2(0.5f, 0f);
            actionRect.pivot = new Vector2(0.5f, 0.5f);
            actionRect.anchoredPosition = new Vector2(0f, 82f);
            actionRect.sizeDelta = new Vector2(380f, 86f);
            Image actionImg = actionGo.GetComponent<Image>();
            actionImg.sprite = whiteSprite;
            actionImg.color = new Color(0.18f, 0.72f, 0.42f, 0.95f);

            GameObject actionLabelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            actionLabelGo.transform.SetParent(actionGo.transform, false);
            RectTransform actionLabelRect = actionLabelGo.GetComponent<RectTransform>();
            actionLabelRect.anchorMin = Vector2.zero;
            actionLabelRect.anchorMax = Vector2.one;
            actionLabelRect.offsetMin = new Vector2(10f, 10f);
            actionLabelRect.offsetMax = new Vector2(-10f, -10f);
            Text actionLabel = actionLabelGo.GetComponent<Text>();
            if (font != null)
            {
                actionLabel.font = font;
            }
            actionLabel.fontSize = 28;
            actionLabel.fontStyle = FontStyle.Bold;
            actionLabel.alignment = TextAnchor.MiddleCenter;
            actionLabel.color = Color.white;
            actionLabel.raycastTarget = false;

            Button actionButton = actionGo.GetComponent<Button>();
            UnityEventTools.AddPersistentListener(actionButton.onClick, dayManager.ContinueFromSummary);

            summaryRoot.SetActive(false);

            DayLoopUI dayUi = canvas.gameObject.AddComponent<DayLoopUI>();
            dayUi.Configure(
                dayManager,
                dayText,
                clockText,
                clockBannerText,
                phaseText,
                ratingText,
                eventText,
                infoText,
                timeFill,
                summaryRoot,
                summaryTitle,
                summaryBody,
                actionLabel);
        }

        private static ItemListPopupUI CreateItemListPopup(
            Transform canvas,
            Sprite whiteSprite,
            Font font,
            GameDayManager dayManager)
        {
            GameObject overlay = new GameObject("ItemListPopup", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(canvas, false);
            RectTransform overlayRect = overlay.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            overlay.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.66f);

            GameObject card = new GameObject("PopupCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(overlay.transform, false);
            RectTransform cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.anchoredPosition = Vector2.zero;
            cardRect.sizeDelta = new Vector2(740f, 680f);
            card.GetComponent<Image>().sprite = whiteSprite;
            card.GetComponent<Image>().color = new Color(0.10f, 0.12f, 0.16f, 0.99f);

            Text title = CreateSummaryText(card.transform, "Title", font,
                new Vector2(0f, -26f), 52f, 32, Color.white);
            title.alignment = TextAnchor.MiddleCenter;
            title.text = "CHILLER";

            GameObject closeGo = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
            closeGo.transform.SetParent(card.transform, false);
            RectTransform closeRect = closeGo.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 1f);
            closeRect.anchorMax = new Vector2(1f, 1f);
            closeRect.pivot = new Vector2(1f, 1f);
            closeRect.anchoredPosition = new Vector2(-18f, -18f);
            closeRect.sizeDelta = new Vector2(58f, 58f);
            Image closeImg = closeGo.GetComponent<Image>();
            closeImg.sprite = whiteSprite;
            closeImg.color = new Color(0.55f, 0.20f, 0.20f, 0.95f);

            GameObject closeLabelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            closeLabelGo.transform.SetParent(closeGo.transform, false);
            RectTransform closeLabelRect = closeLabelGo.GetComponent<RectTransform>();
            closeLabelRect.anchorMin = Vector2.zero;
            closeLabelRect.anchorMax = Vector2.one;
            closeLabelRect.offsetMin = new Vector2(4f, 4f);
            closeLabelRect.offsetMax = new Vector2(-4f, -4f);
            Text closeLabel = closeLabelGo.GetComponent<Text>();
            closeLabel.font = font;
            closeLabel.text = "X";
            closeLabel.fontSize = 30;
            closeLabel.fontStyle = FontStyle.Bold;
            closeLabel.alignment = TextAnchor.MiddleCenter;
            closeLabel.color = Color.white;
            closeLabel.raycastTarget = false;

            GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image));
            viewport.transform.SetParent(card.transform, false);
            RectTransform viewportRect = viewport.GetComponent<RectTransform>();
            viewportRect.anchorMin = new Vector2(0f, 1f);
            viewportRect.anchorMax = new Vector2(1f, 1f);
            viewportRect.pivot = new Vector2(0.5f, 1f);
            viewportRect.anchoredPosition = new Vector2(0f, -100f);
            viewportRect.sizeDelta = new Vector2(-56f, 540f);
            viewport.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);

            GameObject content = new GameObject("Content", typeof(RectTransform), typeof(Image));
            content.transform.SetParent(viewport.transform, false);
            RectTransform contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 540f);
            content.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            content.GetComponent<Image>().raycastTarget = false;

            ItemListPopupUI popup = overlay.AddComponent<ItemListPopupUI>();
            popup.Configure(
                overlay,
                contentRect,
                title,
                closeGo.GetComponent<Button>(),
                font,
                whiteSprite,
                dayManager);

            overlay.SetActive(false);
            return popup;
        }

        private static Text CreateSummaryText(
            Transform parent,
            string name,
            Font font,
            Vector2 anchoredPos,
            float height,
            int fontSize,
            Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = new Vector2(-80f, height);

            Text txt = go.GetComponent<Text>();
            if (font != null)
            {
                txt.font = font;
            }
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.raycastTarget = false;
            return txt;
        }

        private static Text CreateHudText(
            Transform parent, string name, Font font,
            Vector2 anchoredPos, Vector2 size, int fontSize, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            Text txt = go.GetComponent<Text>();
            if (font != null)
            {
                txt.font = font;
            }
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.color = color;
            txt.alignment = TextAnchor.UpperLeft;
            return txt;
        }

        private static Button CreateActionButton(
            Transform parent, string name, string label, Sprite circleSprite, Font font,
            Vector2 anchoredPos, float size, Color color, out Text labelText)
        {
            GameObject btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(parent, false);

            RectTransform rect = btnGo.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = new Vector2(size, size);

            Image img = btnGo.GetComponent<Image>();
            img.sprite = circleSprite;
            img.color = color;

            GameObject textGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(btnGo.transform, false);
            RectTransform textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(10f, 10f);
            textRect.offsetMax = new Vector2(-10f, -10f);

            labelText = textGo.GetComponent<Text>();
            if (font != null)
            {
                labelText.font = font;
            }
            labelText.text = label;
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.fontStyle = FontStyle.Bold;
            labelText.fontSize = 26;
            labelText.color = Color.white;
            labelText.raycastTarget = false;

            return btnGo.GetComponent<Button>();
        }

        private static Transform CreateMarker(Transform parent, string name, Vector3 pos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return go.transform;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            GameObject esGo = new GameObject("EventSystem", typeof(EventSystem));
            Undo.RegisterCreatedObjectUndo(esGo, "Create EventSystem");

#if ENABLE_INPUT_SYSTEM
            esGo.AddComponent<InputSystemUIInputModule>();
#else
            esGo.AddComponent<StandaloneInputModule>();
#endif
        }

        private static void EnsureFolders()
        {
            CreateFolderIfMissing("Assets", "Generated");
            CreateFolderIfMissing("Assets/Generated", "IsometricMobile");
            CreateFolderIfMissing("Assets", "Data");
            CreateFolderIfMissing("Assets/Data", "Prototype");
        }

        private static void CreateFolderIfMissing(string parent, string folderName)
        {
            string full = $"{parent}/{folderName}";
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }

        private static BusinessEventDefinition[] BuildBusinessEvents()
        {
            return new[]
            {
                new BusinessEventDefinition
                {
                    displayName = "Hari Biasa",
                    description = "Pelanggan datang seperti biasa.",
                    spawnIntervalMultiplier = 1f,
                    patienceMultiplier = 1f,
                    weight = 2.5f
                },
                new BusinessEventDefinition
                {
                    displayName = "Jam Makan Siang",
                    description = "Karyawan kantor berdatangan. Antrean lebih ramai.",
                    spawnIntervalMultiplier = 0.72f,
                    patienceMultiplier = 0.90f,
                    weight = 2f
                },
                new BusinessEventDefinition
                {
                    displayName = "Hujan Deras",
                    description = "Jalanan sepi, pelanggan malas keluar.",
                    spawnIntervalMultiplier = 1.45f,
                    patienceMultiplier = 1.15f,
                    weight = 2f
                },
                new BusinessEventDefinition
                {
                    displayName = "Promo Medsos",
                    description = "Postingan promosi viral! Pelanggan membludak.",
                    spawnIntervalMultiplier = 0.60f,
                    patienceMultiplier = 0.85f,
                    weight = 1.5f
                },
                new BusinessEventDefinition
                {
                    displayName = "Tanggal Tua",
                    description = "Uang pelanggan menipis, kios cenderung sepi.",
                    spawnIntervalMultiplier = 1.35f,
                    patienceMultiplier = 1.05f,
                    weight = 2f
                },
                new BusinessEventDefinition
                {
                    displayName = "Acara Sekolah",
                    description = "Rombongan siswa datang setelah jam pulang.",
                    spawnIntervalMultiplier = 0.70f,
                    patienceMultiplier = 0.95f,
                    weight = 1.5f
                },
                new BusinessEventDefinition
                {
                    displayName = "Libur Panjang",
                    description = "Keluarga jalan-jalan dan mampir makan.",
                    spawnIntervalMultiplier = 0.65f,
                    patienceMultiplier = 1f,
                    weight = 1.5f
                }
            };
        }

        private static IngredientDefinition CreateOrLoadIngredient(string fileName, string id, string label, Color color)
        {
            string path = $"{DataFolder}/{fileName}.asset";
            IngredientDefinition asset = AssetDatabase.LoadAssetAtPath<IngredientDefinition>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<IngredientDefinition>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.Configure(id, label, color);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static RecipeDefinition CreateOrLoadRecipe(
            string fileName,
            string id,
            string label,
            IngredientRequirement[] requirements,
            float cookTime,
            float burnGraceTime,
            int price,
            Color color,
            bool unlockedAtStart = false,
            int requiredStoveLevel = 1)
        {
            string path = $"{DataFolder}/{fileName}.asset";
            RecipeDefinition asset = AssetDatabase.LoadAssetAtPath<RecipeDefinition>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<RecipeDefinition>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.Configure(
                id,
                label,
                requirements,
                cookTime,
                burnGraceTime,
                price,
                color,
                unlockedAtStart,
                requiredStoveLevel);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static Material CreateOrLoadMaterial(string name, Shader shader, Color color)
        {
            string assetPath = $"{GeneratedFolder}/{name}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            Material mat = new Material(shader);
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }
            else
            {
                mat.color = color;
            }

            mat.EnableKeyword("_EMISSION");
            AssetDatabase.CreateAsset(mat, assetPath);
            return mat;
        }

        private static Sprite CreateOrLoadCircleSprite(string name, int size)
        {
            string assetPath = $"{GeneratedFolder}/{name}.png";
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = (size - 1) * 0.5f;
            float radius = size * 0.48f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            return ReimportAsSprite(assetPath);
        }

        private static Sprite CreateOrLoadWhiteSprite(string name)
        {
            string assetPath = $"{GeneratedFolder}/{name}.png";
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            return ReimportAsSprite(assetPath);
        }

        private static Sprite ReimportAsSprite(string assetPath)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.spritePixelsPerUnit = 100f;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }
    }
}
#endif
