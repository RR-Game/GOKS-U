#if UNITY_EDITOR
using System.IO;
using System.Text;
using IsometricMobile.Kitchen;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace IsometricMobile.Editor
{
    /// <summary>
    /// Mobile-safe (60 FPS Android) visual upgrade tool for GOKS-U:
    /// 1) Creates CozyWarungVolumeProfile.asset (ACES, Bloom, Vignette, ColorAdjustments, WhiteBalance, SplitToning)
    /// 2) Creates BlobShadow radial texture, unlit transparent material, and Resources/Prefabs/BlobShadow.prefab
    /// 3) Adds float parameter 'Speed' to Base Char.controller without disturbing existing states/transitions
    /// 4) Lowers Smoothness to 0.14 (matte voxel) on MasWarung and IndoSkins/Mat_NPC_*.mat
    /// 5) Enables renderPostProcessing=true and installs Global Volume across all 7 active Build Settings scenes
    /// </summary>
    public static class CozyVisualUpgradeEditor
    {
        private const string VolumeProfilePath = "Assets/Settings/CozyWarungVolumeProfile.asset";
        private const string BlobTexPath = "Assets/Data/Asset/Char/BlobShadow_Radial.png";
        private const string BlobMatPath = "Assets/Data/Asset/Char/Mat_BlobShadow.mat";
        private const string BlobPrefabPath = "Assets/Resources/Prefabs/BlobShadow.prefab";
        private const string BaseCharControllerPath = "Assets/Data/Asset/Char/VoxelHumanoid_Unity_Model_Walk/Base Char.controller";
        private const string NpcSkinsFolder = "Assets/Data/Asset/Char/NPC_Customers_OBJ/IndoSkins";

        [MenuItem("Tools/Isometric Mobile/Apply Cozy Visual Upgrade (All 7 Scenes)")]
        public static void ApplyAllMenu()
        {
            Debug.Log(ApplyAll());
        }

        public static string ApplyAll()
        {
            var sb = new StringBuilder();
            VolumeProfile profile = CreateOrUpdateVolumeProfile();
            sb.AppendLine($"VOLUME_PROFILE: {(profile != null ? VolumeProfilePath : "FAIL")}");

            GameObject blobPrefab = CreateOrUpdateBlobShadowPrefab();
            sb.AppendLine($"BLOB_SHADOW: {(blobPrefab != null ? BlobPrefabPath : "FAIL")}");

            sb.AppendLine($"BASE_CHAR_CTRL: {PolishBaseCharController()}");
            sb.AppendLine($"MATTE_MATERIALS: {ApplyMatteCharacterMaterials()}");
            sb.AppendLine(ApplyPostProcessingToActiveScenes(profile));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return sb.ToString();
        }

        private static VolumeProfile CreateOrUpdateVolumeProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            // Tonemapping: ACES
            Tonemapping tone = EnsureComponent<Tonemapping>(profile);
            tone.active = true;
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;

            // Bloom: subtle mobile-safe bloom
            Bloom bloom = EnsureComponent<Bloom>(profile);
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.1f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.22f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.58f;
            bloom.highQualityFiltering.overrideState = true;
            bloom.highQualityFiltering.value = false; // Android 60 FPS safe

            // Vignette: gentle cozy framing
            Vignette vig = EnsureComponent<Vignette>(profile);
            vig.active = true;
            vig.intensity.overrideState = true;
            vig.intensity.value = 0.18f;
            vig.smoothness.overrideState = true;
            vig.smoothness.value = 0.42f;

            // ColorAdjustments
            ColorAdjustments ca = EnsureComponent<ColorAdjustments>(profile);
            ca.active = true;
            ca.postExposure.overrideState = true;
            ca.postExposure.value = 0.15f;
            ca.contrast.overrideState = true;
            ca.contrast.value = 8f;
            ca.saturation.overrideState = true;
            ca.saturation.value = 12f;

            // WhiteBalance
            WhiteBalance wb = EnsureComponent<WhiteBalance>(profile);
            wb.active = true;
            wb.temperature.overrideState = true;
            wb.temperature.value = 6f;
            wb.tint.overrideState = true;
            wb.tint.value = 0f;

            // SplitToning: soft cool shadows, warm cream highlights
            SplitToning st = EnsureComponent<SplitToning>(profile);
            st.active = true;
            st.shadows.overrideState = true;
            st.shadows.value = new Color(0.46f, 0.50f, 0.57f, 1f);
            st.highlights.overrideState = true;
            st.highlights.value = new Color(0.58f, 0.54f, 0.46f, 1f);
            st.balance.overrideState = true;
            st.balance.value = -5f;

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static T EnsureComponent<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet(out T comp) || comp == null)
            {
                profile.components.RemoveAll(c => c == null);
                comp = profile.Add<T>(true);
            }
            if (!AssetDatabase.IsSubAsset(comp))
            {
                AssetDatabase.AddObjectToAsset(comp, profile);
            }
            EditorUtility.SetDirty(comp);
            return comp;
        }

        private static GameObject CreateOrUpdateBlobShadowPrefab()
        {
            // 1) Radial gradient texture (64x64)
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float maxR = size * 0.48f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center) / maxR;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a) * 0.42f;
                    tex.SetPixel(x, y, new Color(0.14f, 0.09f, 0.06f, a));
                }
            }
            tex.Apply();
            File.WriteAllBytes(BlobTexPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(BlobTexPath, ImportAssetOptions.ForceSynchronousImport);

            TextureImporter ti = AssetImporter.GetAtPath(BlobTexPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Default;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.filterMode = FilterMode.Bilinear;
                ti.maxTextureSize = 64;
                ti.SaveAndReimport();
            }

            Texture2D loadedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(BlobTexPath);

            // 2) Unlit Transparent Material
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(BlobMatPath);
            if (mat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent");
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, BlobMatPath);
            }

            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f);   // Alpha
            mat.SetFloat("_ZWrite", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent - 10;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", loadedTex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", loadedTex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            EditorUtility.SetDirty(mat);

            // 3) Prefab in Resources/Prefabs/BlobShadow.prefab
            EnsureFolder("Assets/Resources");
            EnsureFolder("Assets/Resources/Prefabs");

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "BlobShadow";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(0.95f, 0.95f, 1f);

            Renderer rend = quad.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.sharedMaterial = mat;
                rend.shadowCastingMode = ShadowCastingMode.Off;
                rend.receiveShadows = false;
                rend.lightProbeUsage = LightProbeUsage.Off;
                rend.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            PrefabUtility.SaveAsPrefabAsset(quad, BlobPrefabPath, out bool ok);
            Object.DestroyImmediate(quad);
            return ok ? AssetDatabase.LoadAssetAtPath<GameObject>(BlobPrefabPath) : null;
        }

        private static string PolishBaseCharController()
        {
            AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(BaseCharControllerPath);
            if (ctrl == null) return "MISSING";

            bool hasSpeed = false;
            for (int i = 0; i < ctrl.parameters.Length; i++)
            {
                if (ctrl.parameters[i].name == "Speed")
                {
                    hasSpeed = true;
                    break;
                }
            }

            if (!hasSpeed)
            {
                ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            }

            int tunedStates = 0;
            if (ctrl.layers != null && ctrl.layers.Length > 0)
            {
                AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
                foreach (ChildAnimatorState child in sm.states)
                {
                    if (child.state.name == "Walk" || child.state.name == "Carry_Walk")
                    {
                        child.state.speed = 1.08f;
                        tunedStates++;
                    }
                }
            }

            EditorUtility.SetDirty(ctrl);
            return $"OK (SpeedAdded={!hasSpeed}, tunedWalkStates={tunedStates})";
        }

        private static string ApplyMatteCharacterMaterials()
        {
            int count = 0;
            const float targetSmoothness = 0.14f;

            // 1) IndoSkins/Mat_NPC_*.mat
            string[] npcGuids = AssetDatabase.FindAssets("Mat_NPC_ t:Material", new[] { NpcSkinsFolder });
            foreach (string guid in npcGuids)
            {
                Material m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (m == null) continue;
                SetMatte(m, targetSmoothness);
                count++;
            }

            // 2) MasWarung material(s)
            string[] masGuids = AssetDatabase.FindAssets("MasWarung t:Material");
            int masCount = 0;
            foreach (string guid in masGuids)
            {
                Material m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (m == null) continue;
                SetMatte(m, targetSmoothness);
                masCount++;
                count++;
            }

            return $"OK (total={count}, npc={npcGuids.Length}, masWarung={masCount}, smoothness={targetSmoothness:F2})";
        }

        private static void SetMatte(Material m, float smoothness)
        {
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
        }

        private static string ApplyPostProcessingToActiveScenes(VolumeProfile profile)
        {
            var sb = new StringBuilder();
            string originalScene = SceneManager.GetActiveScene().path;
            int updated = 0;

            foreach (EditorBuildSettingsScene buildScene in EditorBuildSettings.scenes)
            {
                if (!buildScene.enabled) continue;
                if (!File.Exists(buildScene.path)) continue;

                Scene scene = EditorSceneManager.OpenScene(buildScene.path, OpenSceneMode.Single);
                bool camPostOn = false;

                // Enable post-processing on Main Camera (fallback: any enabled Camera)
                Camera cam = Camera.main;
                if (cam == null)
                {
                    foreach (GameObject root in scene.GetRootGameObjects())
                    {
                        Camera found = root.GetComponentInChildren<Camera>(true);
                        if (found != null) { cam = found; break; }
                    }
                }
                if (cam != null)
                {
                    UniversalAdditionalCameraData uac = cam.GetComponent<UniversalAdditionalCameraData>();
                    if (uac == null) uac = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                    uac.renderPostProcessing = true;
                    EditorUtility.SetDirty(uac);
                    camPostOn = true;
                }

                // Ensure Global Volume exists & uses CozyWarungVolumeProfile
                Volume globalVol = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (Volume v in root.GetComponentsInChildren<Volume>(true))
                    {
                        if (v.isGlobal) { globalVol = v; break; }
                    }
                    if (globalVol != null) break;
                }

                if (globalVol == null)
                {
                    GameObject go = new GameObject("Global Volume");
                    SceneManager.MoveGameObjectToScene(go, scene);
                    globalVol = go.AddComponent<Volume>();
                    globalVol.isGlobal = true;
                    globalVol.priority = 1f;
                }
                globalVol.isGlobal = true;
                globalVol.sharedProfile = profile;
                EditorUtility.SetDirty(globalVol);

                // Wire DayNightLightingController.globalVolume if present in this scene
                DayNightLightingController dn = Object.FindAnyObjectByType<DayNightLightingController>(FindObjectsInactive.Include);
                if (dn != null)
                {
                    SerializedObject so = new SerializedObject(dn);
                    so.Update();
                    SerializedProperty volProp = so.FindProperty("globalVolume");
                    if (volProp != null) volProp.objectReferenceValue = globalVol;
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(dn);
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                updated++;
                sb.AppendLine($"  SCENE {Path.GetFileNameWithoutExtension(buildScene.path)}: camPost={camPostOn}, globalVol=True, dayNightWired={dn != null}");
            }

            if (!string.IsNullOrEmpty(originalScene) && File.Exists(originalScene))
            {
                EditorSceneManager.OpenScene(originalScene, OpenSceneMode.Single);
            }

            sb.Insert(0, $"SCENES_UPDATED: {updated}\n");
            return sb.ToString();
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string[] parts = assetPath.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(cur, parts[i]);
                }
                cur = next;
            }
        }
    }
}
#endif
