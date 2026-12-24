#if UNITY_EDITOR
using IsometricMobile.Kitchen;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace IsometricMobile.Editor
{
    /// <summary>
    /// Optimizes all 26 SFX_*.wav assets for Android, creates/wires AudioManager in the active scene,
    /// and routes AudioManager to an existing AudioMixer's SFX/Wok groups if present.
    /// </summary>
    public static class AudioSetupEditor
    {
        private const string SfxFolder = "Assets/Data/Asset/SFX/goks_u_sfx_pack";

        [MenuItem("Tools/Isometric Mobile/Setup Audio & Optimize SFX")]
        public static void SetupAll()
        {
            OptimizeAllSfxClips();
            SetupAudioManagerInActiveScene();
            AssetDatabase.SaveAssets();
        }

        public static void OptimizeAllSfxClips()
        {
            string[] guids = AssetDatabase.FindAssets("SFX_ t:AudioClip", new[] { SfxFolder });
            int count = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;

                bool isLoop = path.EndsWith("SFX_Wok_Burner_Loop.wav");
                importer.forceToMono = true;
                importer.loadInBackground = isLoop;

                AudioImporterSampleSettings settings = new AudioImporterSampleSettings
                {
                    loadType = isLoop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad,
                    compressionFormat = isLoop ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM,
                    quality = 0.7f,
                    sampleRateSetting = AudioSampleRateSetting.OptimizeSampleRate
                };

                importer.defaultSampleSettings = settings;
                importer.SetOverrideSampleSettings("Android", settings);
                importer.SaveAndReimport();
                count++;
            }

            Debug.Log($"[AudioSetupEditor] Optimized {count} SFX_*.wav clips (Mono + Android sample settings).");
        }

        public static void SetupAudioManagerInActiveScene()
        {
            AudioManager mgr = Object.FindAnyObjectByType<AudioManager>();
            if (mgr == null)
            {
                GameObject go = new GameObject("AudioManager");
                Undo.RegisterCreatedObjectUndo(go, "Create AudioManager");
                mgr = go.AddComponent<AudioManager>();
            }

            SerializedObject so = new SerializedObject(mgr);
            AssignClip(so, "wokIgniteWhoosh", "SFX_Wok_Ignite_Whoosh");
            AssignClip(so, "wokBurnerLoop", "SFX_Wok_Burner_Loop");
            AssignClip(so, "wokFlareBurst", "SFX_Wok_Flare_Burst");
            AssignClip(so, "dishReady", "SFX_Dish_Ready");
            AssignClip(so, "burnWarning", "SFX_Burn_Warning");
            AssignClip(so, "dishBurned", "SFX_Dish_Burned");
            AssignClip(so, "prepCombine", "SFX_Prep_Combine");
            AssignClip(so, "riceCookerDone", "SFX_RiceCooker_Done");
            AssignClip(so, "storageOpen", "SFX_Storage_Open");
            AssignClip(so, "trashDump", "SFX_Trash_Dump");

            AssignClip(so, "itemPickup", "SFX_Item_Pickup");
            AssignClip(so, "itemPlace", "SFX_Item_Place");
            AssignClip(so, "eatBite", "SFX_Eat_Bite");
            AssignClip(so, "storeOpenClose", "SFX_Store_OpenClose");
            AssignClip(so, "riceCookerStart", "SFX_RiceCooker_Start");
            AssignClip(so, "footstepSoft", "SFX_Footstep_Soft");

            AssignClip(so, "customerBell", "SFX_Customer_Bell");
            AssignClip(so, "cashRegister", "SFX_Cash_Register");
            AssignClip(so, "customerHappy", "SFX_Customer_Happy");
            AssignClip(so, "customerAngry", "SFX_Customer_Angry");
            AssignClip(so, "uiClick", "SFX_UI_Click");
            AssignClip(so, "uiPageFlip", "SFX_UI_PageFlip");
            AssignClip(so, "uiError", "SFX_UI_Error");
            AssignClip(so, "upgradeChime", "SFX_Upgrade_Chime");
            AssignClip(so, "editPlace", "SFX_Edit_Place");
            AssignClip(so, "doorTransition", "SFX_Door_Transition");

            AudioClip bgmDay = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Data/Asset/BGM/BGM_Cozy_Day.wav");
            AudioClip bgmNight = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Data/Asset/BGM/BGM_Cozy_Night.wav");
            SerializedProperty bgmDayProp = so.FindProperty("bgmDay");
            SerializedProperty bgmNightProp = so.FindProperty("bgmNight");
            if (bgmDayProp != null && bgmDay != null) bgmDayProp.objectReferenceValue = bgmDay;
            if (bgmNightProp != null && bgmNight != null) bgmNightProp.objectReferenceValue = bgmNight;

            SerializedProperty wokVolProp = so.FindProperty("wokLoopVolume");
            if (wokVolProp != null) wokVolProp.floatValue = 0.32f;

            SerializedProperty cooldownProp = so.FindProperty("clipCooldownSeconds");
            if (cooldownProp != null) cooldownProp.floatValue = 0.045f;

            SerializedProperty lowPassProp = so.FindProperty("wokLowPassCutoff");
            if (lowPassProp != null) lowPassProp.floatValue = 6500f;

            // Route to existing AudioMixer SFX / Wok groups if present
            string[] mixerGuids = AssetDatabase.FindAssets("t:AudioMixer");
            if (mixerGuids != null && mixerGuids.Length > 0)
            {
                AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(AssetDatabase.GUIDToAssetPath(mixerGuids[0]));
                if (mixer != null)
                {
                    AudioMixerGroup[] sfxGroups = mixer.FindMatchingGroups("SFX");
                    AudioMixerGroup[] wokGroups = mixer.FindMatchingGroups("Wok");
                    AudioMixerGroup[] bgmGroups = mixer.FindMatchingGroups("BGM");
                    if (sfxGroups != null && sfxGroups.Length > 0)
                    {
                        so.FindProperty("sfxMixerGroup").objectReferenceValue = sfxGroups[0];
                    }
                    if (wokGroups != null && wokGroups.Length > 0)
                    {
                        so.FindProperty("wokMixerGroup").objectReferenceValue = wokGroups[0];
                    }
                    if (bgmGroups != null && bgmGroups.Length > 0 && so.FindProperty("bgmMixerGroup") != null)
                    {
                        so.FindProperty("bgmMixerGroup").objectReferenceValue = bgmGroups[0];
                    }
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(mgr);
            Debug.Log("[AudioSetupEditor] AudioManager configured with all 26 SFX clips in active scene.");
        }

        private static void AssignClip(SerializedObject so, string propName, string fileNameNoExt)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{SfxFolder}/{fileNameNoExt}.wav");
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null && clip != null)
            {
                prop.objectReferenceValue = clip;
            }
        }
    }
}
#endif
