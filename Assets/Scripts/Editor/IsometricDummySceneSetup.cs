#if UNITY_EDITOR
using System.IO;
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
    /// One-click Editor menu builder that creates a complete 3D isometric mobile test scene
    /// with a dummy character, isometric camera, obstacles, and touch controls.
    /// </summary>
    public static class IsometricDummySceneSetup
    {
        private const string GeneratedFolder = "Assets/Generated/IsometricMobile";

        [MenuItem("Tools/Isometric Mobile/Setup Dummy Scene")]
        public static void SetupDummyScene()
        {
            EnsureFolders();

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material groundMat = CreateOrLoadMaterial("GroundMat", litShader, new Color(0.24f, 0.27f, 0.31f));
            Material obstacleMat = CreateOrLoadMaterial("ObstacleMat", litShader, new Color(0.45f, 0.50f, 0.56f));
            Material bodyMat = CreateOrLoadMaterial("DummyBodyMat", litShader, new Color(0.20f, 0.65f, 0.95f));
            Material visorMat = CreateOrLoadMaterial("DummyVisorMat", litShader, new Color(0.98f, 0.80f, 0.22f));

            Sprite circleSprite = CreateOrLoadCircleSprite("CircleSprite", 128);

            CreateEnvironment(groundMat, obstacleMat);
            GameObject player = CreateDummyCharacter(bodyMat, visorMat);
            Camera isoCamera = SetupIsometricCamera(player.transform);
            MobileVirtualJoystick joystick = CreateMobileHud(circleSprite, out Button jumpBtn);

            IsometricCharacterController controller = player.GetComponent<IsometricCharacterController>();
            controller.ConfigureReferences(joystick, isoCamera.transform);

            UnityEventTools.AddPersistentListener(jumpBtn.onClick, controller.TriggerJump);

            EnsureEventSystem();

            Selection.activeGameObject = player;
            Debug.Log("[IsometricDummySceneSetup] Dummy isometric mobile scene ready! Press Play to test.");
        }

        private static void CreateEnvironment(Material groundMat, Material obstacleMat)
        {
            GameObject envRoot = new GameObject("Environment");
            Undo.RegisterCreatedObjectUndo(envRoot, "Create Isometric Environment");

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(envRoot.transform);
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(4f, 1f, 4f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            Vector3[] blockPositions =
            {
                new Vector3(4f, 0.5f, 4f),
                new Vector3(-5f, 0.75f, 3f),
                new Vector3(3f, 0.5f, -5f),
                new Vector3(-4f, 1f, -4f)
            };

            Vector3[] blockScales =
            {
                new Vector3(2f, 1f, 2f),
                new Vector3(1.5f, 1.5f, 3f),
                new Vector3(3f, 1f, 1.5f),
                new Vector3(2f, 2f, 2f)
            };

            for (int i = 0; i < blockPositions.Length; i++)
            {
                GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.name = $"Obstacle_{i + 1}";
                block.transform.SetParent(envRoot.transform);
                block.transform.position = blockPositions[i];
                block.transform.localScale = blockScales[i];
                block.GetComponent<Renderer>().sharedMaterial = obstacleMat;
            }
        }

        private static GameObject CreateDummyCharacter(Material bodyMat, Material visorMat)
        {
            GameObject player = new GameObject("PlayerDummy");
            Undo.RegisterCreatedObjectUndo(player, "Create Player Dummy");
            player.transform.position = new Vector3(0f, 0.05f, 0f);

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 2f;
            cc.radius = 0.45f;
            cc.center = new Vector3(0f, 1f, 0f);
            cc.stepOffset = 0.35f;

            player.AddComponent<IsometricCharacterController>();

            GameObject visuals = new GameObject("Visuals");
            visuals.transform.SetParent(player.transform, false);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(visuals.transform, false);
            body.transform.localPosition = new Vector3(0f, 1f, 0f);
            body.GetComponent<Renderer>().sharedMaterial = bodyMat;
            Object.DestroyImmediate(body.GetComponent<Collider>());

            GameObject visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visor.name = "ForwardVisor";
            visor.transform.SetParent(visuals.transform, false);
            visor.transform.localPosition = new Vector3(0f, 1.45f, 0.38f);
            visor.transform.localScale = new Vector3(0.55f, 0.22f, 0.28f);
            visor.GetComponent<Renderer>().sharedMaterial = visorMat;
            Object.DestroyImmediate(visor.GetComponent<Collider>());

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

        private static MobileVirtualJoystick CreateMobileHud(Sprite circleSprite, out Button jumpButton)
        {
            GameObject canvasGo = new GameObject("MobileControlsCanvas");
            Undo.RegisterCreatedObjectUndo(canvasGo, "Create Mobile Controls Canvas");

            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            // Left-half touch zone for floating virtual joystick
            GameObject zoneGo = new GameObject("JoystickTouchZone", typeof(RectTransform), typeof(Image), typeof(MobileVirtualJoystick));
            zoneGo.transform.SetParent(canvasGo.transform, false);
            RectTransform zoneRect = zoneGo.GetComponent<RectTransform>();
            zoneRect.anchorMin = new Vector2(0f, 0f);
            zoneRect.anchorMax = new Vector2(0.45f, 0.65f);
            zoneRect.offsetMin = Vector2.zero;
            zoneRect.offsetMax = Vector2.zero;

            Image zoneImg = zoneGo.GetComponent<Image>();
            zoneImg.color = new Color(1f, 1f, 1f, 0.01f); // Transparent raycast target

            GameObject bgGo = new GameObject("JoystickBackground", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(zoneGo.transform, false);
            RectTransform bgRect = bgGo.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0f, 0f);
            bgRect.anchorMax = new Vector2(0f, 0f);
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
            handleImg.color = new Color(1f, 1f, 1f, 0.78f);
            handleImg.raycastTarget = false;

            MobileVirtualJoystick joystick = zoneGo.GetComponent<MobileVirtualJoystick>();
            joystick.ConfigureReferences(bgRect, handleRect, floating: true);

            jumpButton = CreateActionButton(canvasGo.transform, "JumpButton", "JUMP", circleSprite,
                new Vector2(-170f, 170f), 150f, new Color(0.22f, 0.75f, 0.45f, 0.85f));

            return joystick;
        }

        private static Button CreateActionButton(
            Transform parent, string name, string label, Sprite circleSprite,
            Vector2 anchoredPos, float size, Color color)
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
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            Text txt = textGo.GetComponent<Text>();
            Font builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (builtinFont != null)
            {
                txt.font = builtinFont;
            }
            txt.text = label;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.fontStyle = FontStyle.Bold;
            txt.fontSize = 26;
            txt.color = Color.white;
            txt.raycastTarget = false;

            return btnGo.GetComponent<Button>();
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
            if (!AssetDatabase.IsValidFolder("Assets/Generated"))
            {
                AssetDatabase.CreateFolder("Assets", "Generated");
            }

            if (!AssetDatabase.IsValidFolder(GeneratedFolder))
            {
                AssetDatabase.CreateFolder("Assets/Generated", "IsometricMobile");
            }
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
