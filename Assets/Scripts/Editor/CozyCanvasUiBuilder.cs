#if UNITY_EDITOR
using IsometricMobile.Kitchen;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Editor
{
    /// <summary>
    /// Builds the manual, Inspector-editable Cozy Warung uGUI MobileControlsCanvas in the active scene
    /// (replacing runtime-instantiated UI) and saves a template prefab.
    /// </summary>
    public static class CozyCanvasUiBuilder
    {
        private static readonly Color WoodDark = new Color32(82, 49, 27, 255);      // #52311B
        private static readonly Color WoodText = new Color32(70, 42, 22, 255);      // #462A16
        private static readonly Color WoodSub = new Color32(117, 79, 52, 255);      // #754F34
        private static readonly Color CreamSoft = new Color32(250, 240, 220, 255);  // #FAF0DC
        private static readonly Color CreamLight = new Color32(255, 250, 240, 255); // #FFFAF0
        private static readonly Color MatchaGreen = new Color32(79, 138, 91, 255);  // #4F8A5B
        private static readonly Color Terracotta = new Color32(201, 74, 56, 255);   // #C94A38
        private static readonly Color GoldWarm = new Color32(242, 183, 73, 255);    // #F2B749
        private static readonly Color SkySoft = new Color32(91, 155, 213, 255);     // #5B9BD5
        private static readonly Color TealSoft = new Color32(90, 163, 158, 255);    // #5AA39E
        private static readonly Color PurpleSoft = new Color32(158, 107, 181, 255); // #9E6BB5

        [MenuItem("Tools/Isometric Mobile/Build Cozy Manual Canvas UI")]
        public static void BuildInActiveScene()
        {
            CozyUiSpriteGenerator.GenerateAll();

            Sprite cardSpr = CozyUiSpriteGenerator.LoadSprite("Cozy_CardPanel");
            Sprite btnSpr = CozyUiSpriteGenerator.LoadSprite("Cozy_Button");
            Sprite pillSpr = CozyUiSpriteGenerator.LoadSprite("Cozy_PillBar");
            Sprite barTrackSpr = CozyUiSpriteGenerator.LoadSprite("Cozy_BarTrack");
            Sprite barFillSpr = CozyUiSpriteGenerator.LoadSprite("Cozy_BarFill");
            Sprite circleSpr = CozyUiSpriteGenerator.LoadSprite("Cozy_Circle");
            Sprite joyRingSpr = CozyUiSpriteGenerator.LoadSprite("Cozy_JoystickRing");
            Sprite joyKnobSpr = CozyUiSpriteGenerator.LoadSprite("Cozy_JoystickKnob");

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject oldCanvas = GameObject.Find("MobileControlsCanvas");
            if (oldCanvas != null)
            {
                Undo.DestroyObjectImmediate(oldCanvas);
            }

            GameDayManager dayManager = Object.FindAnyObjectByType<GameDayManager>();
            CustomerQueueManager queueManager = Object.FindAnyObjectByType<CustomerQueueManager>();
            PlayerCarryInteractor interactor = Object.FindAnyObjectByType<PlayerCarryInteractor>();
            IsometricCharacterController controller = Object.FindAnyObjectByType<IsometricCharacterController>();

            MenuProgressionManager menuManager = Object.FindAnyObjectByType<MenuProgressionManager>();
            if (menuManager == null)
            {
                GameObject hostGo = queueManager != null
                    ? queueManager.gameObject
                    : (dayManager != null ? dayManager.gameObject : new GameObject("KioskSystems"));
                menuManager = hostGo.AddComponent<MenuProgressionManager>();
                if (queueManager != null)
                {
                    menuManager.Configure(queueManager, queueManager.MenuRecipes);
                }
                EditorUtility.SetDirty(hostGo);
            }

            GameObject canvasGo = new GameObject("MobileControlsCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(canvasGo, "Build Cozy MobileControlsCanvas");

            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Gameplay Controls Root (hidden automatically during Edit Mode)
            GameObject gameplayRoot = CreatePanelRect(canvasGo.transform, "GameplayControlsRoot");
            Stretch(gameplayRoot.GetComponent<RectTransform>());

            // 1. TOP-LEFT STATUS & VITALS
            Image topLeft = CreateSlicedImage(gameplayRoot.transform, "TopLeftStatusPanel", cardSpr, Color.white);
            SetRect(topLeft.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -24f), new Vector2(468f, 196f));

            Image coinImg = CreateIcon(topLeft.transform, "CoinIcon", CozyUiSpriteGenerator.LoadSprite("Icon_Coin"), new Vector2(18f, -18f), 40f);
            SetAnchorTopLeft(coinImg.rectTransform, new Vector2(18f, -18f), new Vector2(38f, 38f));

            Text moneyStatsTxt = CreateText(topLeft.transform, "StatsText", "Rp. 0", font, 21, new Color32(55, 105, 65, 255), TextAnchor.MiddleLeft);
            SetAnchorTopLeft(moneyStatsTxt.rectTransform, new Vector2(64f, -16f), new Vector2(226f, 42f));

            Image starBadge = CreateSlicedImage(topLeft.transform, "RatingBadge", pillSpr, new Color32(255, 231, 163, 255));
            SetRect(starBadge.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -18f), new Vector2(158f, 38f));
            Image starIcon = CreateIcon(starBadge.transform, "StarIcon", CozyUiSpriteGenerator.LoadSprite("Icon_Star"), Vector2.zero, 24f);
            SetRect(starIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(22f, 22f));
            Text ratingTxt = CreateText(starBadge.transform, "RatingText", "Rating: 0.5/10", font, 16, WoodText, TextAnchor.MiddleCenter);
            SetRect(ratingTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(14f, 0f), new Vector2(-34f, 0f));

            Text dayClockTxt = CreateText(topLeft.transform, "DayClockText", "HARI 1  •  Sen, 1 Jan", font, 18, WoodSub, TextAnchor.MiddleLeft);
            SetAnchorTopLeft(dayClockTxt.rectTransform, new Vector2(20f, -64f), new Vector2(300f, 30f));

            Image statusPill = CreateSlicedImage(topLeft.transform, "StoreStatusPill", pillSpr, new Color32(248, 215, 210, 255));
            SetRect(statusPill.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -62f), new Vector2(106f, 30f));
            Text statusPillTxt = CreateText(statusPill.transform, "StatusText", "TUTUP", font, 16, new Color32(143, 46, 32, 255), TextAnchor.MiddleCenter);
            Stretch(statusPillTxt.rectTransform);

            // Top-Center Cozy Clock Banner
            Image clockBanner = CreateSlicedImage(gameplayRoot.transform, "ClockBanner", cardSpr, Color.white);
            SetRect(clockBanner.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(220f, 64f));
            Text clockBannerTxt = CreateText(clockBanner.transform, "ClockBannerText", "JAM 08:00", font, 24, WoodText, TextAnchor.MiddleCenter);
            Stretch(clockBannerTxt.rectTransform, 8f);

            // Vitals Bars inside TopLeftStatusPanel
            PlayerVitalsUI vitalsUi = topLeft.gameObject.AddComponent<PlayerVitalsUI>();
            CreateCozyVitalBar(topLeft.transform, "Energi", -104f, barTrackSpr, barFillSpr, SkySoft, font, out Image energyFill, out Text energyVal);
            CreateCozyVitalBar(topLeft.transform, "Lapar", -146f, barTrackSpr, barFillSpr, new Color32(230, 138, 62, 255), font, out Image hungerFill, out Text hungerVal);
            WireSerialized(vitalsUi, so =>
            {
                so.FindProperty("energyFill").objectReferenceValue = energyFill;
                so.FindProperty("hungerFill").objectReferenceValue = hungerFill;
                so.FindProperty("energyValue").objectReferenceValue = energyVal;
                so.FindProperty("hungerValue").objectReferenceValue = hungerVal;
            });

            // 2. TOP-RIGHT STORE CONTROLS + HP WARUNG FAB
            GameObject topRight = CreatePanelRect(gameplayRoot.transform, "TopRightControls");
            SetRect(topRight.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -24f), new Vector2(490f, 100f));

            Image storeCard = CreateSlicedImage(topRight.transform, "StoreControlPanel", cardSpr, Color.white);
            SetRect(storeCard.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(368f, 92f));
            StoreControlUI storeUi = storeCard.gameObject.AddComponent<StoreControlUI>();

            Button toggleStoreBtn = CreateCozyButton(storeCard.transform, "ToggleStoreButton", "BUKA", btnSpr, MatchaGreen, font, 20, Color.white, out Text toggleLbl, CozyUiSpriteGenerator.LoadSprite("Icon_Store"));
            SetRect(toggleStoreBtn.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(162f, 64f));

            Button endDayBtn = CreateCozyButton(storeCard.transform, "EndDayButton", "AKHIRI", btnSpr, GoldWarm, font, 19, WoodText, out _, CozyUiSpriteGenerator.LoadSprite("Icon_Moon"));
            SetRect(endDayBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(166f, 64f));

            GameObject endDayConfirmGo = BuildEndDayConfirmPanel(canvasGo.transform, cardSpr, btnSpr, font, out Button confirmYesBtn, out Button confirmCancelBtn);

            WireSerialized(storeUi, so =>
            {
                so.FindProperty("dayManager").objectReferenceValue = dayManager;
                so.FindProperty("toggleButton").objectReferenceValue = toggleStoreBtn;
                so.FindProperty("toggleLabel").objectReferenceValue = toggleLbl;
                so.FindProperty("toggleImage").objectReferenceValue = toggleStoreBtn.targetGraphic;
                so.FindProperty("endDayButton").objectReferenceValue = endDayBtn;
                so.FindProperty("statusBadgeText").objectReferenceValue = statusPillTxt;
                so.FindProperty("statusBadgeImage").objectReferenceValue = statusPill;
                so.FindProperty("confirmPanel").objectReferenceValue = endDayConfirmGo;
                so.FindProperty("confirmYesButton").objectReferenceValue = confirmYesBtn;
                so.FindProperty("confirmCancelButton").objectReferenceValue = confirmCancelBtn;
            });

            Button openPhoneBtn = CreateCozyButton(topRight.transform, "OpenPhoneButton", "HP", btnSpr, Terracotta, font, 22, CreamLight, out _, CozyUiSpriteGenerator.LoadSprite("Icon_Phone"), iconOnTop: true);
            SetRect(openPhoneBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(102f, 92f));

            // 3. BOTTOM-LEFT ANDROID ANALOG JOYSTICK
            GameObject joyZone = new GameObject("JoystickTouchZone", typeof(RectTransform), typeof(Image), typeof(MobileVirtualJoystick));
            joyZone.transform.SetParent(gameplayRoot.transform, false);
            RectTransform zoneRect = joyZone.GetComponent<RectTransform>();
            zoneRect.anchorMin = new Vector2(0f, 0f);
            zoneRect.anchorMax = new Vector2(0.36f, 0.55f);
            zoneRect.offsetMin = Vector2.zero;
            zoneRect.offsetMax = Vector2.zero;
            joyZone.GetComponent<Image>().color = Color.clear;

            Image joyBg = CreateImageObj(joyZone.transform, "JoystickBackground", joyRingSpr, Color.white, false);
            SetRect(joyBg.rectTransform, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(210f, 200f), new Vector2(230f, 230f));

            Image joyKnob = CreateImageObj(joyBg.transform, "JoystickHandle", joyKnobSpr, Color.white, false);
            joyKnob.rectTransform.sizeDelta = new Vector2(104f, 104f);

            MobileVirtualJoystick joystick = joyZone.GetComponent<MobileVirtualJoystick>();
            joystick.ConfigureReferences(joyBg.rectTransform, joyKnob.rectTransform, floating: true);
            if (controller != null && Camera.main != null)
            {
                controller.ConfigureReferences(joystick, Camera.main.transform);
                EditorUtility.SetDirty(controller);
            }

            // 4. BOTTOM-CENTER COZY 1-SLOT HOTBAR
            Image hotbarCard = CreateSlicedImage(gameplayRoot.transform, "HotbarPanel", cardSpr, Color.white);
            SetRect(hotbarCard.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(460f, 112f));
            PlayerHotbarUI hotbarUi = hotbarCard.gameObject.AddComponent<PlayerHotbarUI>();

            Image slotFrame = CreateSlicedImage(hotbarCard.transform, "SlotFrame", pillSpr, new Color32(255, 231, 184, 255));
            SetRect(slotFrame.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(78f, 78f));
            Image slotIcon = CreateImageObj(slotFrame.transform, "ItemIcon", CozyUiSpriteGenerator.LoadSprite("Cozy_Circle"), new Color(0.92f, 0.85f, 0.72f, 0.9f), false);
            Stretch(slotIcon.rectTransform, 10f);

            Text hotbarName = CreateText(hotbarCard.transform, "ItemName", "Tangan Kosong", font, 22, WoodText, TextAnchor.MiddleLeft);
            SetRect(hotbarName.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(108f, -18f), new Vector2(-240f, 38f));

            Text hotbarSub = CreateText(hotbarCard.transform, "ItemSubText", "Ambil bahan di dapur", font, 17, MatchaGreen, TextAnchor.MiddleLeft);
            SetRect(hotbarSub.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(108f, 18f), new Vector2(-240f, 32f));

            Button eatBtn = CreateCozyButton(hotbarCard.transform, "EatButton", "MAKAN", btnSpr, MatchaGreen, font, 19, Color.white, out _);
            SetRect(eatBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(116f, 68f));

            WireSerialized(hotbarUi, so =>
            {
                so.FindProperty("slotIcon").objectReferenceValue = slotIcon;
                so.FindProperty("itemName").objectReferenceValue = hotbarName;
                so.FindProperty("itemSubText").objectReferenceValue = hotbarSub;
                so.FindProperty("eatButton").objectReferenceValue = eatBtn;
            });

            // 5. BOTTOM-RIGHT ICON-ONLY INTERACT BUTTON + FLOATING PROMPT PILL (NO DASH)
            Image promptPill = CreateSlicedImage(gameplayRoot.transform, "InteractPromptPill", pillSpr, CreamLight);
            SetRect(promptPill.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(-148f, 242f), new Vector2(250f, 52f));
            promptPill.raycastTarget = false;
            Text promptPillTxt = CreateText(promptPill.transform, "PromptText", string.Empty, font, 19, WoodText, TextAnchor.MiddleCenter);
            promptPillTxt.resizeTextForBestFit = true;
            promptPillTxt.resizeTextMinSize = 14;
            promptPillTxt.resizeTextMaxSize = 20;
            Stretch(promptPillTxt.rectTransform, 16f);
            promptPillTxt.raycastTarget = false;
            promptPill.gameObject.SetActive(false);

            Button interactBtn = CreateCircleActionButton(
                gameplayRoot.transform, "InteractButton", string.Empty, circleSpr, MatchaGreen, CozyUiSpriteGenerator.LoadSprite("Icon_Action"), font, out _, out Image interactIcon);
            SetRect(interactBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-56f, 44f), new Vector2(184f, 184f));
            CanvasGroup interactCg = interactBtn.gameObject.AddComponent<CanvasGroup>();
            interactCg.alpha = 0.45f;

            // 6. EDIT MODE BAR (ATUR DAPUR)
            KitchenEditModeController editCtrl = BuildEditModeBar(canvasGo.transform, gameplayRoot, cardSpr, btnSpr, font);

            // 7. HP WARUNG (SMARTPHONE UI WITH ALL APPS)
            BuildSmartphoneUi(canvasGo.transform, openPhoneBtn, cardSpr, btnSpr, pillSpr, circleSpr, font);

            // 8. ITEM LIST POPUP & DAY SUMMARY PANEL
            ItemListPopupUI popupUi = BuildItemListPopup(canvasGo.transform, cardSpr, btnSpr, font, dayManager);
            BuildDayLoopAndSummary(
                canvasGo, dayManager, queueManager, interactor,
                moneyStatsTxt, dayClockTxt, clockBannerTxt, ratingTxt,
                interactBtn, promptPill.gameObject, promptPillTxt, interactIcon, interactCg,
                cardSpr, btnSpr, font);

            // Ensure End-Day Confirm & Summary modals render above HUD and Phone
            endDayConfirmGo.transform.SetAsLastSibling();

            // Style CustomerQueueManager overhead bubble in scene to match Cozy Warung theme
            if (queueManager != null)
            {
                WireSerialized(queueManager, so =>
                {
                    so.FindProperty("menuHighlightColor").colorValue = Terracotta;
                    so.FindProperty("overheadBubbleSprite").objectReferenceValue = cardSpr;
                    so.FindProperty("overheadTrackSprite").objectReferenceValue = barTrackSpr;
                    so.FindProperty("overheadFillSprite").objectReferenceValue = barFillSpr;
                });
            }

            // Wire Popup to existing Storage Stations in Kios.unity
            foreach (var c in Object.FindObjectsByType<ChillerStorageStation>(FindObjectsSortMode.None))
            {
                c.SetPopup(popupUi);
                EditorUtility.SetDirty(c);
            }
            foreach (var p in Object.FindObjectsByType<PantryStorageStation>(FindObjectsSortMode.None))
            {
                p.SetPopup(popupUi);
                EditorUtility.SetDirty(p);
            }
            foreach (var r in Object.FindObjectsByType<PrepRackStation>(FindObjectsSortMode.None))
            {
                r.SetPopup(popupUi);
                EditorUtility.SetDirty(r);
            }

            // Save Prefab Template
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/UI")) AssetDatabase.CreateFolder("Assets/Prefabs", "UI");
            PrefabUtility.SaveAsPrefabAsset(canvasGo, "Assets/Prefabs/UI/MobileControlsCanvas.prefab");

            AssetDatabase.SaveAssets();
            Selection.activeGameObject = canvasGo;
            Debug.Log("[CozyCanvasUiBuilder] Manual Cozy MobileControlsCanvas built in scene and saved to Assets/Prefabs/UI/MobileControlsCanvas.prefab");
        }

        private static KitchenEditModeController BuildEditModeBar(
            Transform canvas, GameObject gameplayRoot, Sprite cardSpr, Sprite btnSpr, Font font)
        {
            GameObject root = CreatePanelRect(canvas, "KitchenEditModeUI");
            Stretch(root.GetComponent<RectTransform>());
            KitchenEditModeController ctrl = root.AddComponent<KitchenEditModeController>();

            Image bar = CreateSlicedImage(root.transform, "EditBottomBar", cardSpr, Color.white);
            SetRect(bar.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(680f, 134f));

            Text statusTxt = CreateText(bar.transform, "EditStatus", "Tap alat dapur yang ingin dipindah", font, 20, WoodText, TextAnchor.MiddleCenter);
            SetRect(statusTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(-24f, 34f));

            Button rotBtn = CreateCozyButton(bar.transform, "BtnRotate", "PUTAR 90°", btnSpr, SkySoft, font, 19, Color.white, out _);
            SetRect(rotBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(18f, 16f), new Vector2(154f, 64f));

            Button confBtn = CreateCozyButton(bar.transform, "BtnConfirm", "PASANG", btnSpr, MatchaGreen, font, 19, Color.white, out _);
            SetRect(confBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(184f, 16f), new Vector2(154f, 64f));

            Button cancelBtn = CreateCozyButton(bar.transform, "BtnCancel", "BATAL", btnSpr, GoldWarm, font, 19, WoodText, out _);
            SetRect(cancelBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(350f, 16f), new Vector2(142f, 64f));

            Button doneBtn = CreateCozyButton(bar.transform, "BtnDone", "SELESAI", btnSpr, Terracotta, font, 19, Color.white, out _);
            SetRect(doneBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-18f, 16f), new Vector2(150f, 64f));

            Image toast = CreateSlicedImage(root.transform, "SpaceToast", cardSpr, new Color32(248, 215, 210, 255));
            SetRect(toast.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(580f, 70f));
            Text toastTxt = CreateText(toast.transform, "ToastText", string.Empty, font, 21, new Color32(143, 46, 32, 255), TextAnchor.MiddleCenter);
            Stretch(toastTxt.rectTransform, 12f);

            WireSerialized(ctrl, so =>
            {
                so.FindProperty("editBarRoot").objectReferenceValue = bar.gameObject;
                so.FindProperty("editStatusText").objectReferenceValue = statusTxt;
                so.FindProperty("rotateButton").objectReferenceValue = rotBtn;
                so.FindProperty("confirmButton").objectReferenceValue = confBtn;
                so.FindProperty("cancelButton").objectReferenceValue = cancelBtn;
                so.FindProperty("doneButton").objectReferenceValue = doneBtn;
                so.FindProperty("toastRoot").objectReferenceValue = toast.gameObject;
                so.FindProperty("toastText").objectReferenceValue = toastTxt;
                so.FindProperty("gameplayControlsRoot").objectReferenceValue = gameplayRoot;
            });

            return ctrl;
        }

        private static void BuildSmartphoneUi(
            Transform canvas, Button openPhoneBtn, Sprite cardSpr, Sprite btnSpr, Sprite pillSpr, Sprite circleSpr, Font font)
        {
            GameObject root = CreatePanelRect(canvas, "SmartphoneUI");
            Stretch(root.GetComponent<RectTransform>());
            SmartphoneUI phone = root.AddComponent<SmartphoneUI>();

            Image dimmer = CreateImageObj(root.transform, "PhoneOverlay", CozyUiSpriteGenerator.LoadSprite("Cozy_Circle") != null ? null : null, new Color(0.17f, 0.11f, 0.06f, 0.55f), true);
            Stretch(dimmer.rectTransform);

            Image frame = CreateSlicedImage(dimmer.transform, "PhoneFrame", cardSpr, Color.white);
            SetRect(frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(490f, 760f));

            // Header Terracotta
            Image header = CreateImageObj(frame.transform, "PhoneHeader", null, Terracotta, false);
            SetRect(header.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(-16f, 84f));

            Text title = CreateText(header.transform, "HeaderTitle", "HP WARUNG", font, 26, CreamLight, TextAnchor.MiddleLeft);
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0.65f, 1f), new Vector2(0f, 1f), new Vector2(18f, -10f), new Vector2(0f, 34f));

            Text moneyTxt = CreateText(header.transform, "MoneyText", "Kas: Rp 0", font, 19, new Color32(255, 231, 163, 255), TextAnchor.MiddleLeft);
            SetRect(moneyTxt.rectTransform, new Vector2(0f, 0f), new Vector2(0.75f, 0f), new Vector2(0f, 0f), new Vector2(18f, 10f), new Vector2(0f, 28f));

            Button closeBtn = CreateCircleActionButton(header.transform, "CloseBtn", "X", circleSpr, CreamLight, null, font, out Text closeLbl);
            closeLbl.color = Terracotta;
            closeLbl.fontSize = 22;
            SetRect(closeBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(46f, 46f));

            // Middle Body (full body without redundant bottom nav bar)
            GameObject body = CreatePanelRect(frame.transform, "PhoneBody");
            RectTransform bodyRt = body.GetComponent<RectTransform>();
            bodyRt.anchorMin = Vector2.zero;
            bodyRt.anchorMax = Vector2.one;
            bodyRt.offsetMin = new Vector2(18f, 18f);
            bodyRt.offsetMax = new Vector2(-18f, -100f);

            // HOME APP GRID (6 Apps)
            GameObject homePage = CreatePanelRect(body.transform, "HomePage");
            Stretch(homePage.GetComponent<RectTransform>());
            GridLayoutGroup grid = homePage.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(138f, 138f);
            grid.spacing = new Vector2(12f, 12f);
            grid.padding = new RectOffset(8, 8, 12, 8);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;

            Button appDapur = CreatePhoneAppButton(homePage.transform, "App_AturDapur", "Atur Dapur", SkySoft, CozyUiSpriteGenerator.LoadSprite("Icon_App_Layout"), cardSpr, btnSpr, font);
            Button appHarga = CreatePhoneAppButton(homePage.transform, "App_AturHarga", "Atur Harga", MatchaGreen, CozyUiSpriteGenerator.LoadSprite("Icon_App_Price"), cardSpr, btnSpr, font);
            Button appUpgrade = CreatePhoneAppButton(homePage.transform, "App_Upgrade", "Upgrade", GoldWarm, CozyUiSpriteGenerator.LoadSprite("Icon_App_Upgrade"), cardSpr, btnSpr, font);
            Button appStok = CreatePhoneAppButton(homePage.transform, "App_Stok", "Stok", TealSoft, CozyUiSpriteGenerator.LoadSprite("Icon_App_Stock"), cardSpr, btnSpr, font);
            Button appResep = CreatePhoneAppButton(homePage.transform, "App_Resep", "Resep", new Color32(230, 148, 66, 255), CozyUiSpriteGenerator.LoadSprite("Icon_App_Recipe"), cardSpr, btnSpr, font);
            Button appStat = CreatePhoneAppButton(homePage.transform, "App_Statistik", "Statistik", PurpleSoft, CozyUiSpriteGenerator.LoadSprite("Icon_App_Stats"), cardSpr, btnSpr, font);
            Button appBank = CreatePhoneAppButton(homePage.transform, "App_Bank", "Bank", Terracotta, CozyUiSpriteGenerator.LoadSprite("Icon_App_Bank"), cardSpr, btnSpr, font);

            // SUB-PAGE CONTAINER
            GameObject subContainer = CreatePanelRect(body.transform, "SubPageContainer");
            Stretch(subContainer.GetComponent<RectTransform>());

            Button backHomeBtn = CreateCozyButton(subContainer.transform, "BackHomeBtn", "← Kembali", btnSpr, CreamSoft, font, 18, WoodText, out _);
            SetRect(backHomeBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -4f), new Vector2(132f, 44f));

            Text subTitleTxt = CreateText(subContainer.transform, "SubPageTitle", "App", font, 22, Terracotta, TextAnchor.MiddleRight);
            SetRect(subTitleTxt.rectTransform, new Vector2(0.35f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-4f, -4f), new Vector2(0f, 44f));

            GameObject subContent = CreatePanelRect(subContainer.transform, "SubContent");
            RectTransform scRt = subContent.GetComponent<RectTransform>();
            scRt.anchorMin = Vector2.zero; scRt.anchorMax = Vector2.one;
            scRt.offsetMin = Vector2.zero; scRt.offsetMax = new Vector2(0f, -56f);

            // Sub-Page 1: Atur Harga Menu (Scrollable list)
            GameObject hargaPage = CreatePanelRect(subContent.transform, "AturHargaPage");
            Stretch(hargaPage.GetComponent<RectTransform>());
            Text priceHeaderTxt = CreateText(hargaPage.transform, "PriceHeaderInfo", "Skill Masak Lv. 1", font, 17, WoodSub, TextAnchor.MiddleLeft);
            SetRect(priceHeaderTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(0f, 30f));

            GameObject priceScrollGo = CreatePanelRect(hargaPage.transform, "PriceScrollView");
            RectTransform psRt = priceScrollGo.GetComponent<RectTransform>();
            psRt.anchorMin = Vector2.zero; psRt.anchorMax = Vector2.one;
            psRt.offsetMin = Vector2.zero; psRt.offsetMax = new Vector2(0f, -36f);
            priceScrollGo.AddComponent<RectMask2D>();
            ScrollRect priceScroll = priceScrollGo.AddComponent<ScrollRect>();
            priceScroll.horizontal = false;
            priceScroll.vertical = true;
            priceScroll.movementType = ScrollRect.MovementType.Clamped;

            GameObject priceListGo = CreatePanelRect(priceScrollGo.transform, "PriceListContainer");
            RectTransform plRt = priceListGo.GetComponent<RectTransform>();
            plRt.anchorMin = new Vector2(0f, 1f);
            plRt.anchorMax = new Vector2(1f, 1f);
            plRt.pivot = new Vector2(0.5f, 1f);
            plRt.anchoredPosition = Vector2.zero;
            plRt.sizeDelta = new Vector2(0f, 0f);
            VerticalLayoutGroup vlg = priceListGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.padding = new RectOffset(2, 2, 2, 8);
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;
            ContentSizeFitter csf = priceListGo.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            priceScroll.content = plRt;

            GameObject priceTemplate = BuildPriceRowTemplate(priceListGo.transform, cardSpr, btnSpr, font);

            // Sub-Page 2: Upgrade (4 gear rows)
            GameObject upgradePage = CreatePanelRect(subContent.transform, "UpgradePage");
            Stretch(upgradePage.GetComponent<RectTransform>());
            var stoveBind = CreateManualUpgradeRow(upgradePage.transform, "StoveRow", 0f, GoldWarm, WoodText, cardSpr, btnSpr, font);
            var cookerBind = CreateManualUpgradeRow(upgradePage.transform, "CookerRow", -118f, SkySoft, Color.white, cardSpr, btnSpr, font);
            var chillerBind = CreateManualUpgradeRow(upgradePage.transform, "ChillerRow", -236f, TealSoft, Color.white, cardSpr, btnSpr, font);
            var pantryBind = CreateManualUpgradeRow(upgradePage.transform, "PantryRow", -354f, new Color32(182, 123, 72, 255), Color.white, cardSpr, btnSpr, font);

            // Sub-Page 3: Stok (Opsi 3 - Ringkasan Kapasitas Bar + Filter Cepat + Kartu Ikon, Tag Lokasi, Grade)
            GameObject stokPage = CreatePanelRect(subContent.transform, "StokPage");
            Stretch(stokPage.GetComponent<RectTransform>());

            Sprite barTrackSpr = CozyUiSpriteGenerator.LoadSprite("Cozy_BarTrack");
            Sprite barFillSpr = CozyUiSpriteGenerator.LoadSprite("Cozy_BarFill");
            Color pantryBrown = new Color32(182, 123, 72, 255);

            GameObject dualCap = CreatePanelRect(stokPage.transform, "StokDualCap");
            SetRect(dualCap.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 54f));
            CreateMiniCapCard(dualCap.transform, "ChillerCapCard", "Chiller", true, TealSoft, cardSpr, barTrackSpr, barFillSpr, font, out Text chCapVal, out Image chCapFill);
            CreateMiniCapCard(dualCap.transform, "PantryCapCard", "Pantry", false, pantryBrown, cardSpr, barTrackSpr, barFillSpr, font, out Text paCapVal, out Image paCapFill);

            GameObject filterRow = CreatePanelRect(stokPage.transform, "StokFilterRow");
            SetRect(filterRow.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -62f), new Vector2(0f, 40f));
            HorizontalLayoutGroup fhlg = filterRow.AddComponent<HorizontalLayoutGroup>();
            fhlg.spacing = 8f;
            fhlg.childControlWidth = true;
            fhlg.childControlHeight = true;
            fhlg.childForceExpandWidth = true;
            fhlg.childForceExpandHeight = true;

            Button filterAllBtn = CreateCozyButton(filterRow.transform, "FilterAllBtn", "Semua", pillSpr, WoodDark, font, 15, CreamLight, out Text filterAllLbl);
            Button filterChillerBtn = CreateCozyButton(filterRow.transform, "FilterChillerBtn", "Chiller", pillSpr, CreamSoft, font, 15, WoodText, out Text filterChillerLbl);
            Button filterPantryBtn = CreateCozyButton(filterRow.transform, "FilterPantryBtn", "Pantry", pillSpr, CreamSoft, font, 15, WoodText, out Text filterPantryLbl);

            GameObject stokScrollGo = CreatePanelRect(stokPage.transform, "StokScrollView");
            RectTransform ssRt = stokScrollGo.GetComponent<RectTransform>();
            ssRt.anchorMin = Vector2.zero; ssRt.anchorMax = Vector2.one;
            ssRt.offsetMin = Vector2.zero; ssRt.offsetMax = new Vector2(0f, -110f);
            stokScrollGo.AddComponent<RectMask2D>();
            ScrollRect stokScroll = stokScrollGo.AddComponent<ScrollRect>();
            stokScroll.horizontal = false;
            stokScroll.vertical = true;
            stokScroll.movementType = ScrollRect.MovementType.Clamped;

            GameObject stokListGo = CreatePanelRect(stokScrollGo.transform, "StokListContainer");
            RectTransform slRt = stokListGo.GetComponent<RectTransform>();
            slRt.anchorMin = new Vector2(0f, 1f);
            slRt.anchorMax = new Vector2(1f, 1f);
            slRt.pivot = new Vector2(0.5f, 1f);
            slRt.anchoredPosition = Vector2.zero;
            slRt.sizeDelta = Vector2.zero;
            VerticalLayoutGroup svlg = stokListGo.AddComponent<VerticalLayoutGroup>();
            svlg.spacing = 8f;
            svlg.padding = new RectOffset(2, 2, 2, 8);
            svlg.childControlHeight = true;
            svlg.childControlWidth = true;
            svlg.childForceExpandHeight = false;
            svlg.childForceExpandWidth = true;
            ContentSizeFitter scsf = stokListGo.AddComponent<ContentSizeFitter>();
            scsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            stokScroll.content = slRt;

            GameObject stokTemplate = BuildStockRowTemplate(stokListGo.transform, cardSpr, pillSpr, barTrackSpr, font);
            Text stokEmptyTxt = CreateText(stokScrollGo.transform, "StokEmptyText", "Stok bahan masih kosong", font, 18, WoodSub, TextAnchor.MiddleCenter);
            Stretch(stokEmptyTxt.rectTransform, 16f);
            stokEmptyTxt.gameObject.SetActive(false);

            // Sub-Page 4: Statistik (Structured card rows)
            GameObject statPage = CreatePanelRect(subContent.transform, "StatPage");
            Stretch(statPage.GetComponent<RectTransform>());
            Text statDayVal = CreateStatRowCard(statPage.transform, "StatRowDay", "Hari Operasional", "Hari ke-1", 0f, CreamLight, WoodText, cardSpr, font);
            Text statRatingVal = CreateStatRowCard(statPage.transform, "StatRowRating", "Rating Warung", "5.0 / 10", -92f, CreamLight, new Color32(194, 122, 18, 255), cardSpr, font);
            Text statServedVal = CreateStatRowCard(statPage.transform, "StatRowServed", "Pelanggan Terlayani", "0 orang", -184f, CreamLight, MatchaGreen, cardSpr, font);
            Text statLostVal = CreateStatRowCard(statPage.transform, "StatRowLost", "Pelanggan Pergi", "0 orang", -276f, CreamLight, Terracotta, cardSpr, font);
            Text statMoneyVal = CreateStatRowCard(statPage.transform, "StatRowMoney", "Total Kas Warung", "Rp 0", -368f, new Color32(255, 245, 222, 255), MatchaGreen, cardSpr, font);

            // Sub-Page 5: Bank
            GameObject bankPage = CreatePanelRect(subContent.transform, "BankPage");
            Stretch(bankPage.GetComponent<RectTransform>());
            Image bankCard = CreateSlicedImage(bankPage.transform, "BankBg", cardSpr, CreamLight);
            Stretch(bankCard.rectTransform);
            Text bankTxt = CreateText(bankCard.transform, "BankMsg", "BANK & PINJAMAN\nKUR, Koperasi, dan Pinjol akan tersedia di tahap berikutnya.", font, 21, WoodSub, TextAnchor.MiddleCenter);
            Stretch(bankTxt.rectTransform, 20f);

            // Sub-Page 6: Notice
            GameObject noticePage = CreatePanelRect(subContent.transform, "NoticePage");
            Stretch(noticePage.GetComponent<RectTransform>());
            Image noticeCard = CreateSlicedImage(noticePage.transform, "NoticeBg", cardSpr, new Color32(248, 215, 210, 255));
            Stretch(noticeCard.rectTransform);
            Text noticeTxt = CreateText(noticeCard.transform, "NoticeText", "-", font, 21, new Color32(143, 46, 32, 255), TextAnchor.MiddleCenter);
            Stretch(noticeTxt.rectTransform, 20f);

            // Sub-Page 7: Buku Resep (List 14 menu terurut + Detail Visual 3-Kotak & Toggle Jual ON/OFF)
            GameObject resepPage = CreatePanelRect(subContent.transform, "ResepPage");
            Stretch(resepPage.GetComponent<RectTransform>());

            GameObject resepListView = CreatePanelRect(resepPage.transform, "ResepListView");
            Stretch(resepListView.GetComponent<RectTransform>());

            GameObject resepListHeader = CreatePanelRect(resepListView.transform, "ResepListHeader");
            SetRect(resepListHeader.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 34f));
            Text resepHeaderLbl = CreateText(resepListHeader.transform, "HeaderLabel", "Daftar Menu Warung", font, 15, WoodSub, TextAnchor.MiddleLeft);
            SetRect(resepHeaderLbl.rectTransform, new Vector2(0f, 0f), new Vector2(0.68f, 1f), new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(-4f, 0f));
            Image resepCountBadge = CreateSlicedImage(resepListHeader.transform, "UnlockedCountBadge", pillSpr, new Color32(255, 244, 214, 255));
            SetRect(resepCountBadge.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-2f, 0f), new Vector2(92f, 28f));
            Text resepCountTxt = CreateText(resepCountBadge.transform, "CountText", "1 / 14", font, 14, WoodText, TextAnchor.MiddleCenter);
            Stretch(resepCountTxt.rectTransform, 4f);

            GameObject resepScrollGo = CreatePanelRect(resepListView.transform, "ResepScrollView");
            RectTransform rsRt = resepScrollGo.GetComponent<RectTransform>();
            rsRt.anchorMin = Vector2.zero; rsRt.anchorMax = Vector2.one;
            rsRt.offsetMin = Vector2.zero; rsRt.offsetMax = new Vector2(0f, -40f);
            resepScrollGo.AddComponent<RectMask2D>();
            ScrollRect resepScroll = resepScrollGo.AddComponent<ScrollRect>();
            resepScroll.horizontal = false;
            resepScroll.vertical = true;
            resepScroll.movementType = ScrollRect.MovementType.Clamped;

            GameObject resepListGo = CreatePanelRect(resepScrollGo.transform, "ResepListContainer");
            RectTransform rlRt = resepListGo.GetComponent<RectTransform>();
            rlRt.anchorMin = new Vector2(0f, 1f);
            rlRt.anchorMax = new Vector2(1f, 1f);
            rlRt.pivot = new Vector2(0.5f, 1f);
            rlRt.anchoredPosition = Vector2.zero;
            rlRt.sizeDelta = Vector2.zero;
            VerticalLayoutGroup rvlg = resepListGo.AddComponent<VerticalLayoutGroup>();
            rvlg.spacing = 8f;
            rvlg.padding = new RectOffset(2, 2, 2, 8);
            rvlg.childControlHeight = true;
            rvlg.childControlWidth = true;
            rvlg.childForceExpandHeight = false;
            rvlg.childForceExpandWidth = true;
            ContentSizeFitter rcsf = resepListGo.AddComponent<ContentSizeFitter>();
            rcsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            resepScroll.content = rlRt;

            GameObject resepSectionTmpl = CreatePanelRect(resepListGo.transform, "ResepSectionHeaderTemplate");
            LayoutElement secLe = resepSectionTmpl.AddComponent<LayoutElement>();
            secLe.minHeight = 26f;
            secLe.preferredHeight = 26f;
            Text secTxt = CreateText(resepSectionTmpl.transform, "Title", "MENU TERBUKA", font, 13, WoodSub, TextAnchor.MiddleLeft);
            SetRect(secTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(-4f, 0f));
            resepSectionTmpl.SetActive(false);

            GameObject resepTemplate = BuildResepRowTemplate(resepListGo.transform, cardSpr, pillSpr, barTrackSpr, font);

            // Detail View (no duplicate back button; uses header "← Kembali")
            GameObject resepDetailView = CreatePanelRect(resepPage.transform, "ResepDetailView");
            Stretch(resepDetailView.GetComponent<RectTransform>());

            // 1. Hero Card
            Image detailHeader = CreateSlicedImage(resepDetailView.transform, "DetailHeaderCard", cardSpr, CreamLight);
            SetRect(detailHeader.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 118f));
            Image detailIconFrame = CreateSlicedImage(detailHeader.transform, "IconFrame", barTrackSpr, CreamSoft);
            SetRect(detailIconFrame.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(84f, 84f));
            Image detailIcon = CreateImageObj(detailIconFrame.transform, "Icon", null, Color.white, false);
            detailIcon.preserveAspect = true;
            Stretch(detailIcon.rectTransform, 6f);
            Text detailNameTxt = CreateText(detailHeader.transform, "DetailNameText", "Menu", font, 20, WoodText, TextAnchor.MiddleLeft);
            SetRect(detailNameTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(110f, -10f), new Vector2(-120f, 32f));
            Image detailStatusBadge = CreateSlicedImage(detailHeader.transform, "DetailStatusBadge", pillSpr, new Color32(214, 240, 219, 255));
            SetRect(detailStatusBadge.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(110f, -44f), new Vector2(156f, 26f));
            Text detailStatusTxt = CreateText(detailStatusBadge.transform, "StatusText", "TERBUKA • DIJUAL", font, 12, new Color32(43, 89, 52, 255), TextAnchor.MiddleCenter);
            Stretch(detailStatusTxt.rectTransform, 4f);

            Image priceChip = CreateSlicedImage(detailHeader.transform, "PriceChip", pillSpr, new Color32(255, 244, 214, 255));
            SetRect(priceChip.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(110f, 12f), new Vector2(126f, 28f));
            Text detailPriceChipTxt = CreateText(priceChip.transform, "Text", "Rp 18,000", font, 13, WoodText, TextAnchor.MiddleCenter);
            Stretch(detailPriceChipTxt.rectTransform, 4f);

            Image cookChip = CreateSlicedImage(detailHeader.transform, "CookChip", pillSpr, CreamSoft);
            SetRect(cookChip.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(244f, 12f), new Vector2(-256f, 28f));
            Text detailCookChipTxt = CreateText(cookChip.transform, "Text", "3.5s • Gosong +4.5s", font, 12, WoodSub, TextAnchor.MiddleCenter);
            Stretch(detailCookChipTxt.rectTransform, 4f);

            // 2. Kombinasi Bahan Card (3 Visual Slots)
            Image comboCard = CreateSlicedImage(resepDetailView.transform, "DetailComboCard", cardSpr, CreamLight);
            SetRect(comboCard.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -128f), new Vector2(0f, 146f));
            Text comboHeader = CreateText(comboCard.transform, "ComboTitle", "KOMBINASI RESEP", font, 13, WoodSub, TextAnchor.MiddleLeft);
            SetRect(comboHeader.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(14f, -8f), new Vector2(-28f, 22f));

            GameObject comboRow = CreatePanelRect(comboCard.transform, "ComboRow");
            SetRect(comboRow.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(-24f, 96f));
            CreateComboBox(comboRow.transform, "Ing1Box", 0f, 114f, CreamSoft, barTrackSpr, font, out Image comboIng1Icon, out Text comboIng1Txt);
            Text plusTxt = CreateText(comboRow.transform, "Plus", "+", font, 20, WoodSub, TextAnchor.MiddleCenter);
            SetRect(plusTxt.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(114f, 0f), new Vector2(24f, 0f));
            CreateComboBox(comboRow.transform, "Ing2Box", 138f, 114f, CreamSoft, barTrackSpr, font, out Image comboIng2Icon, out Text comboIng2Txt);
            Text arrowTxt = CreateText(comboRow.transform, "Arrow", "→", font, 20, MatchaGreen, TextAnchor.MiddleCenter);
            SetRect(arrowTxt.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(252f, 0f), new Vector2(26f, 0f));
            CreateComboBox(comboRow.transform, "ResultBox", 278f, 126f, new Color32(255, 244, 214, 255), barTrackSpr, font, out Image comboResIcon, out Text comboResTxt);

            // 3. Syarat Buka Card (#FFF4D6)
            Image unlockCard = CreateSlicedImage(resepDetailView.transform, "DetailUnlockCard", cardSpr, new Color32(255, 244, 214, 255));
            SetRect(unlockCard.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -284f), new Vector2(0f, 76f));
            Text unlockTitle = CreateText(unlockCard.transform, "UnlockTitle", "SYARAT BUKA", font, 12, WoodSub, TextAnchor.MiddleLeft);
            SetRect(unlockTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(14f, -8f), new Vector2(-28f, 20f));
            Text detailUnlockTxt = CreateText(unlockCard.transform, "UnlockText", "Syarat Buka", font, 15, WoodText, TextAnchor.MiddleLeft);
            SetRect(detailUnlockTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(14f, 10f), new Vector2(-28f, 32f));

            // 4. Bottom Wide Sell Toggle + Note
            Button sellToggleBtn = CreateCozyButton(resepDetailView.transform, "SellToggleBtn", "JUAL MENU INI : ON", btnSpr, MatchaGreen, font, 18, Color.white, out Text sellToggleLbl);
            SetRect(sellToggleBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(340f, 56f));

            Text detailNoticeTxt = CreateText(resepDetailView.transform, "DetailNoticeText", "Minimal 1 menu terbuka wajib tetap ON", font, 13, WoodSub, TextAnchor.MiddleCenter);
            SetRect(detailNoticeTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(-16f, 28f));
            resepDetailView.SetActive(false);

            WireSerialized(phone, so =>
            {
                so.FindProperty("openPhoneButton").objectReferenceValue = openPhoneBtn;
                so.FindProperty("phoneOverlay").objectReferenceValue = dimmer.gameObject;
                so.FindProperty("closeButton").objectReferenceValue = closeBtn;
                so.FindProperty("moneyText").objectReferenceValue = moneyTxt;
                so.FindProperty("homePage").objectReferenceValue = homePage;
                so.FindProperty("subPageContainer").objectReferenceValue = subContainer;
                so.FindProperty("subPageTitleText").objectReferenceValue = subTitleTxt;
                so.FindProperty("backHomeButton").objectReferenceValue = backHomeBtn;
                so.FindProperty("appAturDapurButton").objectReferenceValue = appDapur;
                so.FindProperty("appAturHargaButton").objectReferenceValue = appHarga;
                so.FindProperty("appUpgradeButton").objectReferenceValue = appUpgrade;
                so.FindProperty("appStokButton").objectReferenceValue = appStok;
                so.FindProperty("appResepButton").objectReferenceValue = appResep;
                so.FindProperty("appStatButton").objectReferenceValue = appStat;
                so.FindProperty("appBankButton").objectReferenceValue = appBank;
                so.FindProperty("aturHargaPage").objectReferenceValue = hargaPage;
                so.FindProperty("priceListContainer").objectReferenceValue = priceListGo.transform;
                so.FindProperty("priceRowTemplate").objectReferenceValue = priceTemplate;
                so.FindProperty("priceHeaderInfoText").objectReferenceValue = priceHeaderTxt;
                so.FindProperty("upgradePage").objectReferenceValue = upgradePage;
                AssignUpgradeBinding(so.FindProperty("stoveBinding"), stoveBind);
                AssignUpgradeBinding(so.FindProperty("cookerBinding"), cookerBind);
                AssignUpgradeBinding(so.FindProperty("chillerBinding"), chillerBind);
                AssignUpgradeBinding(so.FindProperty("pantryBinding"), pantryBind);
                so.FindProperty("stokPage").objectReferenceValue = stokPage;
                so.FindProperty("stokChillerCapValueText").objectReferenceValue = chCapVal;
                so.FindProperty("stokChillerCapFillImage").objectReferenceValue = chCapFill;
                so.FindProperty("stokPantryCapValueText").objectReferenceValue = paCapVal;
                so.FindProperty("stokPantryCapFillImage").objectReferenceValue = paCapFill;
                so.FindProperty("stokFilterAllButton").objectReferenceValue = filterAllBtn;
                so.FindProperty("stokFilterChillerButton").objectReferenceValue = filterChillerBtn;
                so.FindProperty("stokFilterPantryButton").objectReferenceValue = filterPantryBtn;
                so.FindProperty("stokFilterAllLabel").objectReferenceValue = filterAllLbl;
                so.FindProperty("stokFilterChillerLabel").objectReferenceValue = filterChillerLbl;
                so.FindProperty("stokFilterPantryLabel").objectReferenceValue = filterPantryLbl;
                so.FindProperty("stokListContainer").objectReferenceValue = stokListGo.transform;
                so.FindProperty("stokRowTemplate").objectReferenceValue = stokTemplate;
                so.FindProperty("stokEmptyText").objectReferenceValue = stokEmptyTxt;
                so.FindProperty("resepPage").objectReferenceValue = resepPage;
                so.FindProperty("resepListView").objectReferenceValue = resepListView;
                so.FindProperty("resepUnlockedCountText").objectReferenceValue = resepCountTxt;
                so.FindProperty("resepListContainer").objectReferenceValue = resepListGo.transform;
                so.FindProperty("resepSectionHeaderTemplate").objectReferenceValue = resepSectionTmpl;
                so.FindProperty("resepRowTemplate").objectReferenceValue = resepTemplate;
                so.FindProperty("resepDetailView").objectReferenceValue = resepDetailView;
                so.FindProperty("resepDetailIcon").objectReferenceValue = detailIcon;
                so.FindProperty("resepDetailNameText").objectReferenceValue = detailNameTxt;
                so.FindProperty("resepDetailStatusBadge").objectReferenceValue = detailStatusBadge;
                so.FindProperty("resepDetailStatusText").objectReferenceValue = detailStatusTxt;
                so.FindProperty("resepDetailPriceChipText").objectReferenceValue = detailPriceChipTxt;
                so.FindProperty("resepDetailCookChipText").objectReferenceValue = detailCookChipTxt;
                so.FindProperty("resepComboIng1Icon").objectReferenceValue = comboIng1Icon;
                so.FindProperty("resepComboIng1Text").objectReferenceValue = comboIng1Txt;
                so.FindProperty("resepComboIng2Icon").objectReferenceValue = comboIng2Icon;
                so.FindProperty("resepComboIng2Text").objectReferenceValue = comboIng2Txt;
                so.FindProperty("resepComboResultIcon").objectReferenceValue = comboResIcon;
                so.FindProperty("resepComboResultText").objectReferenceValue = comboResTxt;
                so.FindProperty("resepDetailUnlockText").objectReferenceValue = detailUnlockTxt;
                so.FindProperty("resepSellToggleButton").objectReferenceValue = sellToggleBtn;
                so.FindProperty("resepSellToggleLabel").objectReferenceValue = sellToggleLbl;
                so.FindProperty("resepDetailNoticeText").objectReferenceValue = detailNoticeTxt;
                so.FindProperty("statPage").objectReferenceValue = statPage;
                so.FindProperty("statDayValueText").objectReferenceValue = statDayVal;
                so.FindProperty("statRatingValueText").objectReferenceValue = statRatingVal;
                so.FindProperty("statServedValueText").objectReferenceValue = statServedVal;
                so.FindProperty("statLostValueText").objectReferenceValue = statLostVal;
                so.FindProperty("statMoneyValueText").objectReferenceValue = statMoneyVal;
                so.FindProperty("bankPage").objectReferenceValue = bankPage;
                so.FindProperty("noticePage").objectReferenceValue = noticePage;
                so.FindProperty("noticeText").objectReferenceValue = noticeTxt;
            });

            subContainer.SetActive(false);
            hargaPage.SetActive(false);
            upgradePage.SetActive(false);
            stokPage.SetActive(false);
            resepPage.SetActive(false);
            statPage.SetActive(false);
            bankPage.SetActive(false);
            noticePage.SetActive(false);
            dimmer.gameObject.SetActive(false);
        }

        private static GameObject BuildPriceRowTemplate(Transform parent, Sprite cardSpr, Sprite btnSpr, Font font)
        {
            Image row = CreateSlicedImage(parent, "PriceRowTemplate", cardSpr, CreamLight);
            row.rectTransform.sizeDelta = new Vector2(0f, 76f);
            LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 76f;
            le.preferredHeight = 76f;

            Image icon = CreateImageObj(row.transform, "Icon", CozyUiSpriteGenerator.LoadSprite("Cozy_Circle"), Color.white, false);
            SetRect(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(44f, 44f));

            Text nameTxt = CreateText(row.transform, "NameText", "Menu", font, 16, WoodText, TextAnchor.MiddleLeft);
            SetRect(nameTxt.rectTransform, new Vector2(0f, 0f), new Vector2(0.49f, 1f), new Vector2(0f, 0.5f), new Vector2(62f, 0f), new Vector2(-62f, -8f));

            Button minusBtn = CreateCozyButton(row.transform, "MinusBtn", "-500", btnSpr, CreamSoft, font, 15, WoodText, out _);
            SetRect(minusBtn.GetComponent<RectTransform>(), new Vector2(0.56f, 0.5f), new Vector2(0.56f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(58f, 44f));

            Text priceTxt = CreateText(row.transform, "PriceText", "Rp 0", font, 16, MatchaGreen, TextAnchor.MiddleCenter);
            SetRect(priceTxt.rectTransform, new Vector2(0.64f, 0f), new Vector2(0.84f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            Button plusBtn = CreateCozyButton(row.transform, "PlusBtn", "+500", btnSpr, MatchaGreen, font, 15, Color.white, out _);
            SetRect(plusBtn.GetComponent<RectTransform>(), new Vector2(0.92f, 0.5f), new Vector2(0.92f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(58f, 44f));

            row.gameObject.SetActive(false);
            return row.gameObject;
        }

        private static void CreateMiniCapCard(
            Transform parent,
            string name,
            string label,
            bool isLeft,
            Color fillCol,
            Sprite cardSpr,
            Sprite trackSpr,
            Sprite fillSpr,
            Font font,
            out Text valTxt,
            out Image fillImg)
        {
            Image card = CreateSlicedImage(parent, name, cardSpr, CreamLight);
            SetRect(card.rectTransform,
                isLeft ? new Vector2(0f, 0f) : new Vector2(0.5f, 0f),
                isLeft ? new Vector2(0.5f, 1f) : new Vector2(1f, 1f),
                new Vector2(0.5f, 0.5f),
                isLeft ? new Vector2(-2.5f, 0f) : new Vector2(2.5f, 0f),
                new Vector2(-5f, 0f));

            Text lbl = CreateText(card.transform, "Label", label, font, 14, WoodSub, TextAnchor.MiddleLeft);
            SetRect(lbl.rectTransform, new Vector2(0f, 1f), new Vector2(0.55f, 1f), new Vector2(0f, 1f), new Vector2(10f, -6f), new Vector2(-10f, 20f));

            valTxt = CreateText(card.transform, "Value", "0/0", font, 14, WoodText, TextAnchor.MiddleRight);
            SetRect(valTxt.rectTransform, new Vector2(0.45f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-10f, -6f), new Vector2(-10f, 20f));

            Image track = CreateSlicedImage(card.transform, "Track", trackSpr, new Color32(230, 213, 184, 255));
            SetRect(track.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(-20f, 12f));
            track.gameObject.AddComponent<RectMask2D>();

            fillImg = CreateImageObj(track.transform, "Fill", fillSpr, fillCol, false);
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 0f;
            Stretch(fillImg.rectTransform, 2f);
        }

        private static GameObject BuildStockRowTemplate(
            Transform parent, Sprite cardSpr, Sprite pillSpr, Sprite trackSpr, Font font)
        {
            Image row = CreateSlicedImage(parent, "StockRowTemplate", cardSpr, CreamLight);
            row.rectTransform.sizeDelta = new Vector2(0f, 74f);
            LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 74f;
            le.preferredHeight = 74f;

            Image iconFrame = CreateSlicedImage(row.transform, "IconFrame", trackSpr, CreamSoft);
            SetRect(iconFrame.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(46f, 46f));
            iconFrame.raycastTarget = false;

            Image icon = CreateImageObj(iconFrame.transform, "Icon", null, Color.white, false);
            icon.preserveAspect = true;
            Stretch(icon.rectTransform, 5f);

            Text nameTxt = CreateText(row.transform, "NameText", "Bahan", font, 16, WoodText, TextAnchor.MiddleLeft);
            SetRect(nameTxt.rectTransform, new Vector2(0f, 1f), new Vector2(0.72f, 1f), new Vector2(0f, 1f), new Vector2(66f, -8f), new Vector2(-66f, 26f));

            Image locBadge = CreateSlicedImage(row.transform, "LocBadge", trackSpr, TealSoft);
            SetRect(locBadge.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(66f, 10f), new Vector2(72f, 22f));
            locBadge.raycastTarget = false;
            Text locTxt = CreateText(locBadge.transform, "LocText", "CHILLER", font, 11, Color.white, TextAnchor.MiddleCenter);
            Stretch(locTxt.rectTransform, 2f);

            Text gradeTxt = CreateText(row.transform, "GradeText", "Grade 1 ★", font, 13, WoodSub, TextAnchor.MiddleLeft);
            SetRect(gradeTxt.rectTransform, new Vector2(0f, 0f), new Vector2(0.74f, 0f), new Vector2(0f, 0f), new Vector2(146f, 9f), new Vector2(-146f, 24f));

            Image qtyBadge = CreateSlicedImage(row.transform, "QtyBadge", pillSpr, CreamSoft);
            SetRect(qtyBadge.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(84f, 36f));
            qtyBadge.raycastTarget = false;

            Text qtyTxt = CreateText(qtyBadge.transform, "QtyText", "0 pcs", font, 15, MatchaGreen, TextAnchor.MiddleCenter);
            Stretch(qtyTxt.rectTransform, 4f);

            row.gameObject.SetActive(false);
            return row.gameObject;
        }

        private static void CreateComboBox(
            Transform parent,
            string name,
            float xPos,
            float width,
            Color bgCol,
            Sprite trackSpr,
            Font font,
            out Image iconImg,
            out Text labelTxt)
        {
            Image box = CreateSlicedImage(parent, name, trackSpr, bgCol);
            SetRect(box.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(xPos, 0f), new Vector2(width, 0f));
            box.raycastTarget = false;

            iconImg = CreateImageObj(box.transform, "Icon", null, Color.white, false);
            iconImg.preserveAspect = true;
            SetRect(iconImg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(44f, 44f));

            labelTxt = CreateText(box.transform, "Label", "-", font, 12, WoodText, TextAnchor.MiddleCenter);
            labelTxt.resizeTextForBestFit = true;
            labelTxt.resizeTextMinSize = 10;
            labelTxt.resizeTextMaxSize = 13;
            SetRect(labelTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(-10f, 30f));
        }

        private static GameObject BuildResepRowTemplate(
            Transform parent, Sprite cardSpr, Sprite pillSpr, Sprite trackSpr, Font font)
        {
            Image row = CreateSlicedImage(parent, "ResepRowTemplate", cardSpr, CreamLight);
            row.rectTransform.sizeDelta = new Vector2(0f, 78f);
            LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 78f;
            le.preferredHeight = 78f;
            row.gameObject.AddComponent<CanvasGroup>();
            Button btn = row.gameObject.AddComponent<Button>();
            btn.targetGraphic = row;

            Image iconFrame = CreateSlicedImage(row.transform, "IconFrame", trackSpr, CreamSoft);
            SetRect(iconFrame.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(48f, 48f));
            iconFrame.raycastTarget = false;

            Image icon = CreateImageObj(iconFrame.transform, "Icon", null, Color.white, false);
            icon.preserveAspect = true;
            Stretch(icon.rectTransform, 5f);

            Text nameTxt = CreateText(row.transform, "NameText", "Menu", font, 16, WoodText, TextAnchor.MiddleLeft);
            SetRect(nameTxt.rectTransform, new Vector2(0f, 1f), new Vector2(0.66f, 1f), new Vector2(0f, 1f), new Vector2(68f, -10f), new Vector2(-68f, 26f));
            nameTxt.raycastTarget = false;

            Text subTxt = CreateText(row.transform, "SubText", "Bahan", font, 12, WoodSub, TextAnchor.MiddleLeft);
            SetRect(subTxt.rectTransform, new Vector2(0f, 0f), new Vector2(0.68f, 0f), new Vector2(0f, 0f), new Vector2(68f, 10f), new Vector2(-68f, 24f));
            subTxt.raycastTarget = false;

            Image badge = CreateSlicedImage(row.transform, "StatusBadge", pillSpr, new Color32(214, 240, 219, 255));
            SetRect(badge.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(86f, 32f));
            badge.raycastTarget = false;

            Text badgeTxt = CreateText(badge.transform, "StatusText", "DIJUAL", font, 12, new Color32(43, 89, 52, 255), TextAnchor.MiddleCenter);
            Stretch(badgeTxt.rectTransform, 4f);
            badgeTxt.raycastTarget = false;

            Text arrowTxt = CreateText(row.transform, "ArrowText", ">", font, 16, WoodSub, TextAnchor.MiddleCenter);
            SetRect(arrowTxt.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(16f, 28f));
            arrowTxt.raycastTarget = false;

            row.gameObject.SetActive(false);
            return row.gameObject;
        }

        private static Text CreateStatRowCard(
            Transform parent, string name, string label, string defaultVal, float yPos, Color bgColor, Color valColor, Sprite cardSpr, Font font)
        {
            Image card = CreateSlicedImage(parent, name, cardSpr, bgColor);
            SetRect(card.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, yPos), new Vector2(0f, 82f));

            Text lbl = CreateText(card.transform, "Label", label, font, 18, WoodSub, TextAnchor.MiddleLeft);
            SetRect(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(0.56f, 1f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(-16f, 0f));

            Text val = CreateText(card.transform, "Value", defaultVal, font, 20, valColor, TextAnchor.MiddleRight);
            SetRect(val.rectTransform, new Vector2(0.52f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(-16f, 0f));
            return val;
        }

        private static SmartphoneUI.UpgradeRowBinding CreateManualUpgradeRow(
            Transform parent, string name, float yPos, Color btnCol, Color btnTxtCol, Sprite cardSpr, Sprite btnSpr, Font font)
        {
            Image card = CreateSlicedImage(parent, name, cardSpr, CreamLight);
            SetRect(card.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, yPos), new Vector2(0f, 108f));

            Text info = CreateText(card.transform, "Info", "-", font, 17, WoodText, TextAnchor.MiddleLeft);
            SetRect(info.rectTransform, new Vector2(0f, 0f), new Vector2(0.65f, 1f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(-14f, -10f));

            Button btn = CreateCozyButton(card.transform, "Btn", "UPGRADE", btnSpr, btnCol, font, 16, btnTxtCol, out Text lbl);
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 0.98f, 0.94f, 1f);
            cb.pressedColor = new Color(0.9f, 0.86f, 0.8f, 1f);
            cb.disabledColor = new Color(0.76f, 0.72f, 0.68f, 0.9f);
            btn.colors = cb;
            SetRect(btn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(142f, 70f));

            return new SmartphoneUI.UpgradeRowBinding { infoText = info, button = btn, buttonLabel = lbl };
        }

        private static void AssignUpgradeBinding(SerializedProperty prop, SmartphoneUI.UpgradeRowBinding binding)
        {
            prop.FindPropertyRelative("infoText").objectReferenceValue = binding.infoText;
            prop.FindPropertyRelative("button").objectReferenceValue = binding.button;
            prop.FindPropertyRelative("buttonLabel").objectReferenceValue = binding.buttonLabel;
        }

        private static ItemListPopupUI BuildItemListPopup(
            Transform canvas, Sprite cardSpr, Sprite btnSpr, Font font, GameDayManager dayManager)
        {
            Image overlay = CreateImageObj(canvas, "ItemListPopup", null, new Color(0.17f, 0.11f, 0.06f, 0.55f), true);
            Stretch(overlay.rectTransform);
            ItemListPopupUI popup = overlay.gameObject.AddComponent<ItemListPopupUI>();

            Image card = CreateSlicedImage(overlay.transform, "PopupCard", cardSpr, Color.white);
            SetRect(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 560f));

            Text title = CreateText(card.transform, "Title", "PILIH ITEM", font, 26, WoodText, TextAnchor.MiddleLeft);
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(24f, -18f), new Vector2(-120f, 44f));

            Button closeBtn = CreateCozyButton(card.transform, "CloseButton", "X", btnSpr, Terracotta, font, 22, Color.white, out _);
            SetRect(closeBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -16f), new Vector2(56f, 48f));

            GameObject viewport = CreatePanelRect(card.transform, "Viewport");
            RectTransform vpRt = viewport.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero; vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(18f, 18f); vpRt.offsetMax = new Vector2(-18f, -76f);
            viewport.AddComponent<RectMask2D>();

            GameObject content = CreatePanelRect(viewport.transform, "Content");
            RectTransform cRt = content.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f); cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.sizeDelta = new Vector2(0f, 800f);

            ScrollRect scroll = viewport.AddComponent<ScrollRect>();
            scroll.content = cRt;
            scroll.horizontal = false;
            scroll.vertical = true;

            popup.Configure(overlay.gameObject, cRt, title, closeBtn, font, CozyUiSpriteGenerator.LoadSprite("Cozy_BarFill"), dayManager);
            overlay.gameObject.SetActive(false);
            return popup;
        }

        private static GameObject BuildEndDayConfirmPanel(
            Transform canvas, Sprite cardSpr, Sprite btnSpr, Font font, out Button yesBtn, out Button cancelBtn)
        {
            Image overlay = CreateImageObj(canvas, "EndDayConfirmPanel", null, new Color(0.17f, 0.11f, 0.06f, 0.62f), true);
            Stretch(overlay.rectTransform);

            Image card = CreateSlicedImage(overlay.transform, "ConfirmCard", cardSpr, Color.white);
            SetRect(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(490f, 300f));

            Image header = CreateImageObj(card.transform, "ConfirmHeader", null, Terracotta, false);
            SetRect(header.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(-16f, 68f));

            Text title = CreateText(header.transform, "ConfirmTitle", "AKHIRI HARI?", font, 24, CreamLight, TextAnchor.MiddleCenter);
            Stretch(title.rectTransform, 8f);

            Text msg = CreateText(card.transform, "ConfirmMessage", "Apakah kamu yakin ingin mengakhiri hari ini?\nRekap penjualan dan rating warung akan langsung dihitung.", font, 19, WoodText, TextAnchor.MiddleCenter);
            SetRect(msg.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(-44f, -150f));

            cancelBtn = CreateCozyButton(card.transform, "CancelEndDayButton", "BATAL", btnSpr, CreamSoft, font, 20, WoodText, out _);
            SetRect(cancelBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(6f, 20f), new Vector2(-30f, 60f));

            yesBtn = CreateCozyButton(card.transform, "ConfirmEndDayButton", "YA, AKHIRI", btnSpr, Terracotta, font, 20, Color.white, out _);
            SetRect(yesBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(-6f, 20f), new Vector2(-30f, 60f));

            overlay.gameObject.SetActive(false);
            return overlay.gameObject;
        }

        private static void BuildDayLoopAndSummary(
            GameObject canvasGo,
            GameDayManager dayManager,
            CustomerQueueManager queueManager,
            PlayerCarryInteractor interactor,
            Text statsTxt,
            Text dayClockTxt,
            Text clockBannerTxt,
            Text ratingTxt,
            Button interactBtn,
            GameObject promptPillRoot,
            Text promptPillTxt,
            Image interactIcon,
            CanvasGroup interactCg,
            Sprite cardSpr,
            Sprite btnSpr,
            Font font)
        {
            KitchenHudUI hudUi = canvasGo.AddComponent<KitchenHudUI>();
            hudUi.Configure(queueManager, interactor, statsTxt, null, interactBtn, null);
            WireSerialized(hudUi, so =>
            {
                so.FindProperty("interactPromptRoot").objectReferenceValue = promptPillRoot;
                so.FindProperty("interactPromptText").objectReferenceValue = promptPillTxt;
                so.FindProperty("interactIconImage").objectReferenceValue = interactIcon;
                so.FindProperty("interactCanvasGroup").objectReferenceValue = interactCg;
                so.FindProperty("defaultActionIcon").objectReferenceValue = CozyUiSpriteGenerator.LoadSprite("Icon_Action");
                so.FindProperty("cookActionIcon").objectReferenceValue = CozyUiSpriteGenerator.LoadSprite("Icon_Cook");
                so.FindProperty("coinActionIcon").objectReferenceValue = CozyUiSpriteGenerator.LoadSprite("Icon_Coin");
                so.FindProperty("doorActionIcon").objectReferenceValue = CozyUiSpriteGenerator.LoadSprite("Icon_Door");
            });

            Image summaryOverlay = CreateImageObj(canvasGo.transform, "DaySummaryPanel", null, new Color(0.17f, 0.11f, 0.06f, 0.65f), true);
            Stretch(summaryOverlay.rectTransform);

            Image card = CreateSlicedImage(summaryOverlay.transform, "SummaryCard", cardSpr, Color.white);
            SetRect(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 640f));

            // Cozy Terracotta Header
            Image header = CreateImageObj(card.transform, "SummaryHeader", null, Terracotta, false);
            SetRect(header.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(-16f, 84f));

            Text sumTitle = CreateText(header.transform, "SummaryTitle", "HARI 1 SELESAI", font, 26, CreamLight, TextAnchor.MiddleCenter);
            SetRect(sumTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(-24f, 36f));

            Text sumDateSub = CreateText(header.transform, "SummaryDateSubtitle", "Senin, 1 Januari 2026", font, 17, new Color32(255, 231, 163, 255), TextAnchor.MiddleCenter);
            SetRect(sumDateSub.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(-24f, 28f));

            // Structured Summary Rows
            GameObject rowsRoot = CreatePanelRect(card.transform, "SummaryRows");
            RectTransform rowsRt = rowsRoot.GetComponent<RectTransform>();
            rowsRt.anchorMin = Vector2.zero;
            rowsRt.anchorMax = Vector2.one;
            rowsRt.offsetMin = new Vector2(20f, 98f);
            rowsRt.offsetMax = new Vector2(-20f, -104f);

            VerticalLayoutGroup vlg = rowsRoot.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;

            Text sumEarningsVal = CreateSummaryRowCard(rowsRoot.transform, "SumRowEarnings", "Omzet Hari Ini", "Rp. 0", CreamLight, MatchaGreen, cardSpr, font, out _);
            Text sumMoneyVal = CreateSummaryRowCard(rowsRoot.transform, "SumRowMoney", "Total Kas Warung", "Rp. 0", new Color32(255, 245, 222, 255), MatchaGreen, cardSpr, font, out _);
            Text sumRatingVal = CreateSummaryRowCard(rowsRoot.transform, "SumRowRating", "Rating Warung", "0.5 / 10 (stabil)", CreamLight, new Color32(194, 122, 18, 255), cardSpr, font, out _);
            Text sumAttractionVal = CreateSummaryRowCard(rowsRoot.transform, "SumRowAttraction", "Daya Tarik Pelanggan", "100%", CreamLight, SkySoft, cardSpr, font, out _);
            Text sumServedVal = CreateSummaryRowCard(rowsRoot.transform, "SumRowServed", "Pelanggan Dilayani", "0 orang", CreamLight, MatchaGreen, cardSpr, font, out _);
            Text sumLostVal = CreateSummaryRowCard(rowsRoot.transform, "SumRowLost", "Pelanggan Kabur", "0 orang", CreamLight, Terracotta, cardSpr, font, out _);
            Text sumEventVal = CreateSummaryRowCard(rowsRoot.transform, "SumRowEvent", "Event Harian", "Hari Biasa", CreamLight, WoodText, cardSpr, font, out _);
            Text sumEventCostVal = CreateSummaryRowCard(rowsRoot.transform, "SumRowEventCost", "Biaya Event", "Rp. 0", new Color32(248, 215, 210, 255), Terracotta, cardSpr, font, out GameObject sumEventCostRow);
            sumEventCostRow.SetActive(false);

            Button contBtn = CreateCozyButton(card.transform, "ContinueButton", "LANJUT KE HARI 2", btnSpr, MatchaGreen, font, 21, Color.white, out Text contLbl);
            SetRect(contBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(320f, 62f));
            if (dayManager != null)
            {
                UnityEventTools.AddPersistentListener(contBtn.onClick, dayManager.ContinueFromSummary);
            }

            summaryOverlay.gameObject.SetActive(false);

            DayLoopUI dayLoop = canvasGo.AddComponent<DayLoopUI>();
            dayLoop.Configure(dayManager, dayClockTxt, null, clockBannerTxt, null, ratingTxt, null, null, null, summaryOverlay.gameObject, sumTitle, null, contLbl);
            WireSerialized(dayLoop, so =>
            {
                so.FindProperty("summaryDateSubtitle").objectReferenceValue = sumDateSub;
                so.FindProperty("sumEarningsValue").objectReferenceValue = sumEarningsVal;
                so.FindProperty("sumTotalMoneyValue").objectReferenceValue = sumMoneyVal;
                so.FindProperty("sumRatingValue").objectReferenceValue = sumRatingVal;
                so.FindProperty("sumAttractionValue").objectReferenceValue = sumAttractionVal;
                so.FindProperty("sumServedValue").objectReferenceValue = sumServedVal;
                so.FindProperty("sumLostValue").objectReferenceValue = sumLostVal;
                so.FindProperty("sumEventValue").objectReferenceValue = sumEventVal;
                so.FindProperty("sumEventCostRow").objectReferenceValue = sumEventCostRow;
                so.FindProperty("sumEventCostValue").objectReferenceValue = sumEventCostVal;
            });
        }

        private static Text CreateSummaryRowCard(
            Transform parent, string name, string label, string defaultVal, Color bgColor, Color valColor, Sprite cardSpr, Font font, out GameObject rowGo)
        {
            Image card = CreateSlicedImage(parent, name, cardSpr, bgColor);
            LayoutElement le = card.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 46f;
            le.preferredHeight = 46f;

            Text lbl = CreateText(card.transform, "Label", label, font, 17, WoodSub, TextAnchor.MiddleLeft);
            SetRect(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(0.54f, 1f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(-14f, 0f));

            Text val = CreateText(card.transform, "Value", defaultVal, font, 18, valColor, TextAnchor.MiddleRight);
            SetRect(val.rectTransform, new Vector2(0.48f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(-14f, 0f));

            rowGo = card.gameObject;
            return val;
        }

        private static Button CreatePhoneAppButton(
            Transform parent, string name, string label, Color bgCol, Sprite iconSpr, Sprite cardSpr, Sprite btnSpr, Font font)
        {
            Image tile = CreateSlicedImage(parent, name, cardSpr, CreamLight);
            Button btn = tile.gameObject.AddComponent<Button>();
            btn.targetGraphic = tile;

            Image iconBox = CreateSlicedImage(tile.transform, "IconBg", btnSpr, bgCol);
            SetRect(iconBox.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(82f, 82f));
            iconBox.raycastTarget = false;

            if (iconSpr != null)
            {
                Image ic = CreateImageObj(iconBox.transform, "Icon", iconSpr, Color.white, false);
                Stretch(ic.rectTransform, 14f);
            }

            Text txt = CreateText(tile.transform, "Label", label, font, 19, WoodText, TextAnchor.MiddleCenter);
            SetRect(txt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(-10f, 34f));
            txt.raycastTarget = false;

            return btn;
        }

        private static void CreateCozyVitalBar(
            Transform parent, string label, float yPos, Sprite trackSpr, Sprite fillSpr, Color fillColor, Font font, out Image fillImg, out Text valTxt)
        {
            Text lbl = CreateText(parent, $"{label}Label", label, font, 17, WoodText, TextAnchor.MiddleLeft);
            SetAnchorTopLeft(lbl.rectTransform, new Vector2(20f, yPos), new Vector2(82f, 28f));

            Image bg = CreateSlicedImage(parent, $"{label}Bg", trackSpr, new Color32(230, 213, 184, 255));
            SetAnchorTopLeft(bg.rectTransform, new Vector2(106f, yPos - 2f), new Vector2(280f, 24f));
            bg.gameObject.AddComponent<RectMask2D>();

            fillImg = CreateImageObj(bg.transform, $"{label}Fill", fillSpr, fillColor, false);
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 1f;
            Stretch(fillImg.rectTransform, 2f);

            valTxt = CreateText(parent, $"{label}Value", "100%", font, 16, WoodText, TextAnchor.MiddleRight);
            SetAnchorTopLeft(valTxt.rectTransform, new Vector2(392f, yPos), new Vector2(56f, 28f));
        }

        private static Button CreateCozyButton(
            Transform parent, string name, string text, Sprite btnSpr, Color tint, Font font, int fontSize, Color textCol, out Text label, Sprite icon = null, bool iconOnTop = false)
        {
            Image img = CreateSlicedImage(parent, name, btnSpr, tint);
            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            if (icon != null)
            {
                Image ic = CreateImageObj(img.transform, "Icon", icon, textCol, false);
                if (iconOnTop)
                {
                    SetRect(ic.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(40f, 40f));
                }
                else
                {
                    SetRect(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(30f, 30f));
                }
            }

            label = CreateText(img.transform, "Label", text, font, fontSize, textCol, TextAnchor.MiddleCenter);
            if (icon != null && iconOnTop)
            {
                SetRect(label.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(-8f, 28f));
            }
            else if (icon != null)
            {
                SetRect(label.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(14f, 0f), new Vector2(-34f, 0f));
            }
            else
            {
                Stretch(label.rectTransform, 6f);
            }

            label.raycastTarget = false;
            return btn;
        }

        private static Button CreateCircleActionButton(
            Transform parent, string name, string text, Sprite circleSpr, Color tint, Sprite icon, Font font, out Text label)
        {
            return CreateCircleActionButton(parent, name, text, circleSpr, tint, icon, font, out label, out _);
        }

        private static Button CreateCircleActionButton(
            Transform parent, string name, string text, Sprite circleSpr, Color tint, Sprite icon, Font font, out Text label, out Image iconImg)
        {
            Image ring = CreateImageObj(parent, name, circleSpr, WoodDark, true);
            Button btn = ring.gameObject.AddComponent<Button>();

            Image inner = CreateImageObj(ring.transform, "Inner", circleSpr, tint, false);
            Stretch(inner.rectTransform, icon != null ? 6f : 3f);
            btn.targetGraphic = inner;

            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 0.98f, 0.94f, 1f);
            cb.pressedColor = new Color(0.82f, 0.84f, 0.80f, 1f);
            cb.disabledColor = new Color(0.55f, 0.58f, 0.54f, 0.72f);
            btn.colors = cb;

            bool hasText = !string.IsNullOrEmpty(text);
            iconImg = null;
            if (icon != null)
            {
                iconImg = CreateImageObj(inner.transform, "Icon", icon, CreamLight, false);
                iconImg.preserveAspect = true;
                if (hasText)
                {
                    SetRect(iconImg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(74f, 74f));
                }
                else
                {
                    SetRect(iconImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(88f, 88f));
                }
            }

            if (hasText)
            {
                label = CreateText(inner.transform, "Label", text, font, 28, CreamLight, TextAnchor.MiddleCenter);
                if (icon != null)
                {
                    SetRect(label.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(-20f, 68f));
                }
                else
                {
                    Stretch(label.rectTransform, 2f);
                }
                label.raycastTarget = false;
            }
            else
            {
                label = null;
            }
            return btn;
        }

        private static GameObject CreatePanelRect(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static Image CreateSlicedImage(Transform parent, string name, Sprite spr, Color tint)
        {
            Image img = CreateImageObj(parent, name, spr, tint, true);
            img.type = Image.Type.Sliced;
            return img;
        }

        private static Image CreateImageObj(Transform parent, string name, Sprite spr, Color tint, bool raycast)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.sprite = spr;
            img.color = tint;
            img.raycastTarget = raycast;
            return img;
        }

        private static Image CreateIcon(Transform parent, string name, Sprite spr, Vector2 pos, float size)
        {
            Image img = CreateImageObj(parent, name, spr, Color.white, false);
            img.preserveAspect = true;
            img.rectTransform.sizeDelta = new Vector2(size, size);
            img.rectTransform.anchoredPosition = pos;
            return img;
        }

        private static Text CreateText(Transform parent, string name, string value, Font font, int size, Color color, TextAnchor align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text txt = go.GetComponent<Text>();
            if (font != null) txt.font = font;
            txt.text = value;
            txt.fontSize = size;
            txt.fontStyle = FontStyle.Bold;
            txt.color = color;
            txt.alignment = align;
            txt.raycastTarget = false;
            return txt;
        }

        private static void SetRect(RectTransform rt, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void SetAnchorTopLeft(RectTransform rt, Vector2 pos, Vector2 size)
        {
            SetRect(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size);
        }

        private static void Stretch(RectTransform rt, float pad = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }

        private static void WireSerialized(Object target, System.Action<SerializedObject> apply)
        {
            SerializedObject so = new SerializedObject(target);
            apply(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }
    }
}
#endif
