#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using IsometricMobile.Kitchen;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IsometricMobile.Editor
{
    /// <summary>
    /// Creates Chapter 0 Quest ScriptableObject assets, wires them to PrologObjectiveHud,
    /// sets KosanPlayer as Build Settings index 0, and sets up Pak Budi's opening scene in KosanPlayer.
    /// </summary>
    public static class QuestChapter0SetupEditor
    {
        private const string QuestFolder = "Assets/Data/Quests/Chapter0_Prolog";
        private const string ChapterAssetPath = QuestFolder + "/Chapter0_Prolog.asset";
        private const string HudPrefabPath = "Assets/Resources/UI/PrologObjectiveHud.prefab";
        private const string KosanScenePath = "Assets/Scenes/KosanPlayer.unity";
        private const string KiosScenePath = "Assets/Scenes/Kios.unity";
        private const string PakBudiPrefabPath = "Assets/Data/Asset/Char/NPC_PakBudi/NPC_PakBudi.prefab";

        [MenuItem("Tools/Isometric Mobile/Setup Chapter 0 Quests & Kosan Prolog")]
        public static void ApplyAllMenu()
        {
            Debug.Log(ApplyAll());
        }

        public static string ApplyAll()
        {
            EnsureFolderHierarchy(QuestFolder);

            // 1. Create / Update the 7 Step assets + Chapter0_Prolog.asset
            var step0 = CreateOrUpdateStep(
                "Step_00_DialogPakBudi",
                "Dialog Pak Budi",
                "Dengarkan arahan Pak Budi mengenai sewa & kios barumu.",
                QuestObjectiveType.IntroDialogue,
                "",
                1,
                0,
                "Misi Baru: Buka HP Warung!",
                PrologObjectiveManager.BuildDefaultPakBudiLines());

            var step1 = CreateOrUpdateStep(
                "Step_01_BukaHP",
                "Buka HP Warung",
                "Tekan tombol HP untuk cek menu Bank & info warung.",
                QuestObjectiveType.OpenSmartphone,
                "",
                1,
                0,
                "Misi Baru: Keluar dari kos ke Kota lalu masuk ke pintu Kios!");

            var step2 = CreateOrUpdateStep(
                "Step_02_KeKios",
                "Cek Kios Barumu",
                "Keluar dari kos ke Kota lalu masuk ke pintu Kios.",
                QuestObjectiveType.EnterScene,
                "Kios",
                1,
                0,
                "Bagus! Sekarang belanja Beras dan Telur di Warung Kelontong.");

            var step3 = CreateOrUpdateStep(
                "Step_03_BeliBahan",
                "Belanja Bahan Nasgor",
                "Beli Beras dan Telur di Warung Kelontong.",
                QuestObjectiveType.BuyIngredient,
                "beras_raw,telur_raw",
                1,
                0,
                "Bahan siap! Kembali ke Kios, simpan Beras & masak Nasi.");

            var step4 = CreateOrUpdateStep(
                "Step_04_MasakNasi",
                "Masak Nasi Putih",
                "Simpan Beras lalu masak Nasi di Rice Cooker.",
                QuestObjectiveType.CookRice,
                "",
                1,
                0,
                "Nasi matang! Gabungkan Nasi & Telur lalu masak di Wok.");

            var step5 = CreateOrUpdateStep(
                "Step_05_MasakNasgor",
                "Masak Nasi Goreng",
                "Gabungkan Nasi & Telur lalu masak di Wok.",
                QuestObjectiveType.CookRecipe,
                "Recipe_NasiGoreng",
                1,
                0,
                "Nasi Goreng siap! Buka Kios dan layani pelanggan pertama.");

            var step6 = CreateOrUpdateStep(
                "Step_06_LayaniPelanggan",
                "Layani Pelanggan Pertama",
                "Buka Kios dan sajikan Nasi Goreng ke pelanggan.",
                QuestObjectiveType.ServeCustomer,
                "",
                1,
                0,
                "Prolog Selesai! Selamat berjualan di Sinarjaya!");

            QuestChapterDefinition chapter = AssetDatabase.LoadAssetAtPath<QuestChapterDefinition>(ChapterAssetPath);
            if (chapter == null)
            {
                chapter = ScriptableObject.CreateInstance<QuestChapterDefinition>();
                AssetDatabase.CreateAsset(chapter, ChapterAssetPath);
            }
            chapter.chapterId = "Chapter0_Prolog";
            chapter.chapterTitle = "Prolog: Merintis di Sinarjaya";
            chapter.steps = new List<QuestStepDefinition> { step0, step1, step2, step3, step4, step5, step6 };
            chapter.nextChapter = null;
            EditorUtility.SetDirty(chapter);

            // 2. Wire Chapter0_Prolog onto PrologObjectiveHud prefab
            bool hudWired = false;
            GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath);
            if (hudPrefab != null)
            {
                PrologObjectiveManager mgr = hudPrefab.GetComponent<PrologObjectiveManager>();
                if (mgr != null)
                {
                    SerializedObject so = new SerializedObject(mgr);
                    so.FindProperty("activeChapterAsset").objectReferenceValue = chapter;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(hudPrefab);
                    hudWired = true;
                }
            }

            // 3. Move KosanPlayer.unity to Build Settings index 0
            MoveKosanToBuildIndex0();

            // 4. Setup KosanPlayer.unity: ensure GameSessionManager + AudioManager + NPC_PakBudi + KosanPrologActorController
            string kosanResult = SetupKosanScene(chapter);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return $"QUEST_ASSETS=OK (7 steps, hudWired={hudWired})\nBUILD_INDEX_0={KosanScenePath}\n{kosanResult}";
        }

        private static QuestStepDefinition CreateOrUpdateStep(
            string stepId,
            string title,
            string desc,
            QuestObjectiveType type,
            string targetParam,
            int requiredCount,
            int rewardMoney,
            string completionToast,
            DialogueLine[] dialogue = null)
        {
            string path = $"{QuestFolder}/{stepId}.asset";
            QuestStepDefinition asset = AssetDatabase.LoadAssetAtPath<QuestStepDefinition>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<QuestStepDefinition>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.stepId = stepId;
            asset.questTitle = title;
            asset.questDescription = desc;
            asset.objectiveType = type;
            asset.targetParam = targetParam;
            asset.requiredCount = requiredCount;
            asset.rewardMoney = rewardMoney;
            asset.completionToast = completionToast;
            asset.introDialogue = dialogue ?? System.Array.Empty<DialogueLine>();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void MoveKosanToBuildIndex0()
        {
            var current = EditorBuildSettings.scenes;
            var reordered = new List<EditorBuildSettingsScene>();

            EditorBuildSettingsScene kosanEntry = null;
            foreach (var s in current)
            {
                if (s.path == KosanScenePath)
                {
                    kosanEntry = new EditorBuildSettingsScene(KosanScenePath, true);
                }
            }
            if (kosanEntry == null)
            {
                kosanEntry = new EditorBuildSettingsScene(KosanScenePath, true);
            }
            reordered.Add(kosanEntry);

            foreach (var s in current)
            {
                if (s.path != KosanScenePath)
                {
                    reordered.Add(s);
                }
            }
            EditorBuildSettings.scenes = reordered.ToArray();
        }

        private static string SetupKosanScene(QuestChapterDefinition chapter)
        {
            // Grab reference playerPrefab and AudioManager clips from Kios.unity first
            GameObject playerPrefabRef = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayerDummy.prefab");
            Scene kiosScene = EditorSceneManager.OpenScene(KiosScenePath, OpenSceneMode.Single);
            AudioManager kiosAudio = Object.FindAnyObjectByType<AudioManager>(FindObjectsInactive.Include);
            GameSessionManager kiosGsm = Object.FindAnyObjectByType<GameSessionManager>(FindObjectsInactive.Include);
            if (kiosGsm != null)
            {
                SerializedObject soGsm = new SerializedObject(kiosGsm);
                var pp = soGsm.FindProperty("playerPrefab").objectReferenceValue as GameObject;
                if (pp != null) playerPrefabRef = pp;
            }

            // Copy serialized AudioManager field values
            string audioJson = kiosAudio != null ? EditorJsonUtility.ToJson(kiosAudio) : null;

            Scene kosanScene = EditorSceneManager.OpenScene(KosanScenePath, OpenSceneMode.Single);

            // Ensure GameSessionManager exists in KosanPlayer so New Game from index 0 spawns PlayerDummy cleanly
            GameSessionManager kosanGsm = Object.FindAnyObjectByType<GameSessionManager>(FindObjectsInactive.Include);
            if (kosanGsm == null)
            {
                GameObject gsmGo = new GameObject("GameSessionManager");
                kosanGsm = gsmGo.AddComponent<GameSessionManager>();
            }
            if (playerPrefabRef != null)
            {
                SerializedObject soKosanGsm = new SerializedObject(kosanGsm);
                soKosanGsm.FindProperty("playerPrefab").objectReferenceValue = playerPrefabRef;
                soKosanGsm.ApplyModifiedPropertiesWithoutUndo();
            }

            // Ensure AudioManager exists in KosanPlayer with same clips/mixer groups
            AudioManager kosanAudio = Object.FindAnyObjectByType<AudioManager>(FindObjectsInactive.Include);
            if (kosanAudio == null && !string.IsNullOrEmpty(audioJson))
            {
                GameObject amGo = new GameObject("AudioManager");
                kosanAudio = amGo.AddComponent<AudioManager>();
                EditorJsonUtility.FromJsonOverwrite(audioJson, kosanAudio);
            }

            // Ensure Pak Budi prefab exists (built from 8 .obj parts + NPC anim.controller if needed)
            GameObject pakBudiAsset = EnsurePakBudiPrefab();
            if (pakBudiAsset == null)
            {
                return $"ERR: Failed to build/load Pak Budi prefab at {PakBudiPrefabPath}";
            }

            GameObject existingPakBudi = GameObject.Find("NPC_PakBudi");
            if (existingPakBudi != null)
            {
                Object.DestroyImmediate(existingPakBudi);
            }

            GameObject pakBudiGo = (GameObject)PrefabUtility.InstantiatePrefab(pakBudiAsset);
            pakBudiGo.name = "NPC_PakBudi";
            pakBudiGo.transform.position = new Vector3(-0.15f, 0.00f, 0.15f);
            pakBudiGo.transform.rotation = Quaternion.LookRotation(new Vector3(-0.74f, 0f, 1.13f).normalized, Vector3.up);

            // Ensure NpcSkinRandomizer is NOT present on Pak Budi
            NpcSkinRandomizer randomizer = pakBudiGo.GetComponent<NpcSkinRandomizer>();
            if (randomizer != null) Object.DestroyImmediate(randomizer);

            KosanPrologActorController actor = pakBudiGo.GetComponent<KosanPrologActorController>();
            if (actor == null) actor = pakBudiGo.AddComponent<KosanPrologActorController>();

            GameObject doorGo = GameObject.Find("Door_BackToTown");
            if (doorGo != null)
            {
                SerializedObject soActor = new SerializedObject(actor);
                soActor.FindProperty("exitDoorTarget").objectReferenceValue = doorGo.transform;
                soActor.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(kosanScene);
            EditorSceneManager.SaveScene(kosanScene);

            return $"KOSAN_SCENE=OK (PakBudi placed={pakBudiGo.transform.position}, doorWired={doorGo != null}, gsm={kosanGsm != null}, audio={kosanAudio != null})";
        }

        private static GameObject EnsurePakBudiPrefab()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PakBudiPrefabPath);
            if (existing != null) return existing;

            const string pakDir = "Assets/Data/Asset/Char/NPC_PakBudi";
            const string texPath = pakDir + "/NPC_PakBudi_Palette.png";
            const string matPath = pakDir + "/Materials/NPC_PakBudi_Palette.mat";
            const string ctrlPath = "Assets/Data/Asset/Char/VoxelHumanoid_Unity_Model_Walk/NPC anim.controller";

            TextureImporter ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (ti != null)
            {
                bool dirtyTex = false;
                if (ti.filterMode != FilterMode.Point) { ti.filterMode = FilterMode.Point; dirtyTex = true; }
                if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; dirtyTex = true; }
                if (dirtyTex) ti.SaveAndReimport();
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                EnsureFolderHierarchy(pakDir + "/Materials");
                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit");
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.10f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.10f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.0f);
            EditorUtility.SetDirty(mat);

            GameObject root = new GameObject("NPC_PakBudi");
            Animator anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ctrlPath);

            GameObject MakePart(string partName, Transform parent, Vector3 localPos)
            {
                GameObject go = new GameObject(partName);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = localPos;

                GameObject objAsset = AssetDatabase.LoadAssetAtPath<GameObject>($"{pakDir}/{partName}.obj");
                Mesh mesh = null;
                if (objAsset != null)
                {
                    MeshFilter mfSrc = objAsset.GetComponentInChildren<MeshFilter>(true);
                    if (mfSrc != null) mesh = mfSrc.sharedMesh;
                }

                if (mesh != null)
                {
                    MeshFilter mf = go.AddComponent<MeshFilter>();
                    mf.sharedMesh = mesh;
                    MeshRenderer mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = mat;
                }
                return go;
            }

            GameObject torso = MakePart("Torso", root.transform, new Vector3(0f, 0.72f, 0f));
            MakePart("Head", torso.transform, new Vector3(0f, 0.60f, 0f));
            MakePart("Arm_L", torso.transform, new Vector3(-0.20f, 0.52f, 0f));
            MakePart("Arm_R", torso.transform, new Vector3(0.20f, 0.52f, 0f));
            GameObject legLU = MakePart("Leg_L_Upper", torso.transform, new Vector3(-0.08f, 0f, 0f));
            MakePart("Leg_L_Lower", legLU.transform, new Vector3(0f, -0.36f, 0f));
            GameObject legRU = MakePart("Leg_R_Upper", torso.transform, new Vector3(0.08f, 0f, 0f));
            MakePart("Leg_R_Lower", legRU.transform, new Vector3(0f, -0.36f, 0f));

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PakBudiPrefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static void EnsureFolderHierarchy(string assetFolderPath)
        {
            string[] parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
#endif
