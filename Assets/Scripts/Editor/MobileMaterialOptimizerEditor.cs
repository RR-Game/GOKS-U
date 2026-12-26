#if UNITY_EDITOR
using System.Text;
using IsometricMobile.Kitchen;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace IsometricMobile.Editor
{
    /// <summary>
    /// Aggressive low-end mobile optimizer for Vivo Y30 (Helio P35 / PowerVR GE8320):
    /// 1) Converts URP/Lit materials in Assets/Data/Asset/ -> URP/Simple Lit (matte, GPU instancing ON, no specular/env reflections)
    /// 2) Sets Mesh Compression = Medium & Read/Write = false on static .obj/.fbx models in Assets/Data/Asset/
    /// 3) Disables renderPostProcessing on Main Camera, applies warm Trilight ambient, and marks static environment as BatchingStatic across all 7 active scenes
    /// </summary>
    public static class MobileMaterialOptimizerEditor
    {
        private const string AssetRoot = "Assets/Data/Asset";

        [MenuItem("Tools/Isometric Mobile/Apply Aggressive Mobile Optimization (Vivo Y30)")]
        public static void ApplyAllMenu()
        {
            Debug.Log(ApplyAll());
        }

        public static string ApplyAll()
        {
            var sb = new StringBuilder();
            Shader simpleLit = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (simpleLit == null)
            {
                return "ERR: Shader 'Universal Render Pipeline/Simple Lit' not found!";
            }

            // 1. Convert URP/Lit -> URP/Simple Lit
            int matConverted = 0;
            int matAlreadySimple = 0;
            int matSkippedOther = 0;
            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { AssetRoot });
            for (int i = 0; i < matGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(matGuids[i]);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == null) continue;

                string shaderName = mat.shader.name;
                bool isLit = shaderName == "Universal Render Pipeline/Lit";
                bool isSimple = shaderName == "Universal Render Pipeline/Simple Lit";
                if (!isLit && !isSimple)
                {
                    matSkippedOther++;
                    continue;
                }

                // Preserve albedo / base map / color / emission before swapping shader
                Texture baseMap = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
                Vector2 baseScale = mat.HasProperty("_BaseMap") ? mat.GetTextureScale("_BaseMap") : Vector2.one;
                Vector2 baseOffset = mat.HasProperty("_BaseMap") ? mat.GetTextureOffset("_BaseMap") : Vector2.zero;
                Color baseColor = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
                float surface = mat.HasProperty("_Surface") ? mat.GetFloat("_Surface") : 0f;
                float alphaClip = mat.HasProperty("_AlphaClip") ? mat.GetFloat("_AlphaClip") : 0f;
                float cutoff = mat.HasProperty("_Cutoff") ? mat.GetFloat("_Cutoff") : 0.5f;
                bool hadEmission = mat.IsKeywordEnabled("_EMISSION");
                Texture emMap = mat.HasProperty("_EmissionMap") ? mat.GetTexture("_EmissionMap") : null;
                Color emColor = mat.HasProperty("_EmissionColor") ? mat.GetColor("_EmissionColor") : Color.black;

                if (isLit)
                {
                    mat.shader = simpleLit;
                    matConverted++;
                }
                else
                {
                    matAlreadySimple++;
                }

                if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", baseMap);
                    mat.SetTextureScale("_BaseMap", baseScale);
                    mat.SetTextureOffset("_BaseMap", baseOffset);
                }
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", surface);
                if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", alphaClip);
                if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", cutoff);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.10f);
                if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 0f);
                if (mat.HasProperty("_EnvironmentReflections")) mat.SetFloat("_EnvironmentReflections", 0f);
                mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                mat.enableInstancing = true;

                if (hadEmission)
                {
                    mat.EnableKeyword("_EMISSION");
                    if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", emMap);
                    if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emColor);
                }

                EditorUtility.SetDirty(mat);
            }
            sb.AppendLine($"MATERIALS: converted={matConverted} alreadySimple={matAlreadySimple} skippedOther={matSkippedOther} total={matGuids.Length}");

            // 2. Compress static .obj/.fbx models & disable Read/Write Enabled
            int modelsUpdated = 0;
            string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { AssetRoot });
            for (int i = 0; i < modelGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(modelGuids[i]);
                if (!path.EndsWith(".obj", System.StringComparison.OrdinalIgnoreCase) &&
                    !path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                ModelImporter mi = AssetImporter.GetAtPath(path) as ModelImporter;
                if (mi == null) continue;

                bool changed = false;
                if (mi.meshCompression != ModelImporterMeshCompression.Medium)
                {
                    mi.meshCompression = ModelImporterMeshCompression.Medium;
                    changed = true;
                }
                if (mi.isReadable)
                {
                    mi.isReadable = false;
                    changed = true;
                }
                if (changed)
                {
                    mi.SaveAndReimport();
                    modelsUpdated++;
                }
            }
            sb.AppendLine($"MODELS_OPTIMIZED: updated={modelsUpdated}/{modelGuids.Length} (MeshCompression=Medium, ReadWrite=false)");

            // 3. Optimize all 7 active Build Settings scenes
            int scenesUpdated = 0;
            int totalBatchingStatic = 0;
            Color warmSky = new Color(0.86f, 0.83f, 0.78f, 1f);
            Color warmEquator = new Color(0.92f, 0.86f, 0.77f, 1f);
            Color warmGround = new Color(0.58f, 0.48f, 0.40f, 1f);

            foreach (EditorBuildSettingsScene bs in EditorBuildSettings.scenes)
            {
                if (!bs.enabled) continue;
                Scene scene = EditorSceneManager.OpenScene(bs.path, OpenSceneMode.Single);
                bool dirty = false;

                // Disable post-processing on Main Camera (and any active cameras)
                bool camPostOff = false;
                foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    var ucd = cam.GetComponent<UniversalAdditionalCameraData>();
                    if (ucd != null && ucd.renderPostProcessing)
                    {
                        ucd.renderPostProcessing = false;
                        EditorUtility.SetDirty(ucd);
                        dirty = true;
                    }
                    if (cam.CompareTag("MainCamera") || cam == Camera.main)
                    {
                        camPostOff = ucd == null || !ucd.renderPostProcessing;
                    }
                }

                // Set warm cozy Trilight ambient (0 ms GPU cost replacement for color grading)
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = warmSky;
                RenderSettings.ambientEquatorColor = warmEquator;
                RenderSettings.ambientGroundColor = warmGround;
                dirty = true;

                // Mark static environment MeshRenderers as BatchingStatic
                int staticCount = 0;
                foreach (MeshRenderer mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    if (mr == null) continue;
                    GameObject go = mr.gameObject;
                    if (!IsSafeForBatchingStatic(go)) continue;

                    StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(go);
                    if ((flags & StaticEditorFlags.BatchingStatic) == 0)
                    {
                        GameObjectUtility.SetStaticEditorFlags(go, flags | StaticEditorFlags.BatchingStatic);
                        staticCount++;
                        dirty = true;
                    }
                }
                totalBatchingStatic += staticCount;

                if (dirty)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }

                scenesUpdated++;
                sb.AppendLine($"  SCENE {scene.name}: postProcOff={camPostOff} newlyBatchingStatic={staticCount}");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            sb.AppendLine($"TOTAL_SCENES={scenesUpdated} NEW_BATCHING_STATIC={totalBatchingStatic}");
            return sb.ToString();
        }

        private static bool IsSafeForBatchingStatic(GameObject go)
        {
            if (go == null) return false;
            if (go.GetComponentInParent<PlaceableEquipment>() != null) return false;
            if (go.GetComponentInParent<PersistentPlayer>() != null) return false;
            if (go.GetComponentInParent<IsometricCharacterController>() != null) return false;
            if (go.GetComponentInParent<CustomerAgent>() != null) return false;
            if (go.GetComponentInParent<OjolDriverAgent>() != null) return false;
            if (go.GetComponentInParent<KosanPrologActorController>() != null) return false;
            if (go.GetComponentInParent<TownAmbientSceneBinder>() != null) return false;
            if (go.GetComponentInParent<RiceCookerStation>() != null) return false;
            if (go.GetComponentInParent<WokCookingStation>() != null) return false;
            if (go.GetComponentInParent<ChillerStorageStation>() != null) return false;
            if (go.GetComponentInParent<PantryStorageStation>() != null) return false;
            if (go.GetComponentInParent<CashierCounterStation>() != null) return false;
            if (go.GetComponentInParent<OjolPickupCounterStation>() != null) return false;
            if (go.GetComponentInParent<PrepStation>() != null) return false;
            if (go.GetComponentInParent<PrepRackStation>() != null) return false;
            if (go.GetComponentInParent<TrashBinStation>() != null) return false;
            if (go.GetComponentInParent<Animator>() != null) return false;
            if (go.GetComponentInParent<Rigidbody>() != null) return false;
            if (go.GetComponentInParent<Canvas>() != null) return false;
            if (go.GetComponent<Light>() != null || go.GetComponent<Camera>() != null) return false;

            string n = go.name;
            if (n.Contains("BlobShadow") || n.Contains("Beacon") || n.Contains("Highlight") || n.Contains("Preview")) return false;
            return true;
        }
    }
}
#endif
