#if UNITY_EDITOR
using IsometricMobile.Kitchen;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IsometricMobile.Editor
{
    /// <summary>
    /// Creates or updates the 6 Indonesian calendar BusinessEventDefinition assets in Assets/Data/Events/
    /// and binds them to CustomerFlowEventManager in Kios.unity.
    /// </summary>
    public static class IndoCalendarEventGenerator
    {
        private const string EventsFolder = "Assets/Data/Events";
        private const string KiosScenePath = "Assets/Scenes/Kios.unity";

        [MenuItem("Tools/Isometric Mobile/Generate 6 Indo Calendar Events")]
        public static void GenerateAndBind()
        {
            EnsureFolder(EventsFolder);

            BusinessEventDefinition[] created =
            {
                UpsertEvent(
                    "Event_TanggalMuda_Gajian.asset",
                    "Tanggal Muda / Gajian",
                    "Awal bulan dompet tebal! Pelanggan +30% dan tip +25%.",
                    "GAJIAN",
                    "Stok bahan grade ★2–★3 untuk raup tip maksimal!",
                    new Color32(79, 138, 91, 255),
                    CalendarEventKind.Payday,
                    spawnMult: 0.77f, patienceMult: 1.0f, tipBonus: 0.25f),

                UpsertEvent(
                    "Event_TanggalTua.asset",
                    "Tanggal Tua",
                    "Akhir bulan dompet tipis! Pelanggan sensitif harga & cari menu murah.",
                    "HEMAT",
                    "Turunkan harga sedikit & fokus menu ekonomis (Nasgor/Mie).",
                    new Color32(184, 122, 26, 255),
                    CalendarEventKind.EndOfMonth,
                    spawnMult: 1.25f, patienceMult: 1.05f, priceSensitivity: 1.45f),

                UpsertEvent(
                    "Event_HujanDeras.asset",
                    "Hujan Deras",
                    "Pejalan kaki luar sepi, tapi pesanan menu hangat/berkuah naik.",
                    "HUJAN",
                    "Siapkan stok Mie, Bakso, & Kwetiau lebih banyak!",
                    new Color32(62, 124, 184, 255),
                    CalendarEventKind.Rain,
                    spawnMult: 1.28f, patienceMult: 1.12f, warmDishes: true),

                UpsertEvent(
                    "Event_MalamMinggu.asset",
                    "Malam Minggu",
                    "Malam Minggu! Sangat ramai di jam 18:00–22:00.",
                    "MALMING",
                    "Penuhi Chiller & Pantry sebelum sore tiba!",
                    new Color32(158, 107, 181, 255),
                    CalendarEventKind.Weekend,
                    spawnMult: 0.90f, patienceMult: 0.95f,
                    hasPeak: true, peakStart: 18f, peakEnd: 22f, peakSpawnMult: 0.58f),

                UpsertEvent(
                    "Event_JamMakanSiang.asset",
                    "Jam Makan Siang Kantoran",
                    "Rush hour pekerja kantoran jam 11:30–13:30!",
                    "RUSH HOUR",
                    "Siapkan nasi matang lebih awal agar antrean tidak kabur.",
                    new Color32(201, 74, 56, 255),
                    CalendarEventKind.LunchRush,
                    spawnMult: 0.95f, patienceMult: 0.88f,
                    hasPeak: true, peakStart: 11.5f, peakEnd: 13.5f, peakSpawnMult: 0.52f),

                UpsertEvent(
                    "Event_KerjaBakti_Pengajian.asset",
                    "Kerja Bakti / Pengajian Kampung",
                    "Acara warga pagi! Banyak pesanan borongan porsi ganda.",
                    "BORONGAN",
                    "Upgrade Rice Cooker & masak nasi pagi-pagi!",
                    new Color32(227, 155, 59, 255),
                    CalendarEventKind.CommunityWork,
                    spawnMult: 0.82f, patienceMult: 1.08f,
                    bulkMorning: true, hasPeak: true, peakStart: 6f, peakEnd: 10.5f, peakSpawnMult: 0.65f)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Bind to CustomerFlowEventManager in Kios.unity
            Scene kios = EditorSceneManager.OpenScene(KiosScenePath, OpenSceneMode.Single);
            CustomerFlowEventManager flow = Object.FindAnyObjectByType<CustomerFlowEventManager>();
            if (flow != null)
            {
                SerializedObject so = new SerializedObject(flow);
                SerializedProperty poolProp = so.FindProperty("eventPool");
                poolProp.arraySize = created.Length;
                for (int i = 0; i < created.Length; i++)
                {
                    poolProp.GetArrayElementAtIndex(i).objectReferenceValue = created[i];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(flow);
                EditorSceneManager.MarkSceneDirty(kios);
                EditorSceneManager.SaveScene(kios);
            }

            Debug.Log($"[IndoCalendarEventGenerator] Generated {created.Length} assets in {EventsFolder} and wired to Kios.unity ({flow != null}).");
        }

        private static BusinessEventDefinition UpsertEvent(
            string fileName,
            string displayName,
            string description,
            string badgeText,
            string strategyTip,
            Color accentColor,
            CalendarEventKind kind,
            float spawnMult = 1f,
            float patienceMult = 1f,
            float tipBonus = 0f,
            float priceSensitivity = 1f,
            bool warmDishes = false,
            bool bulkMorning = false,
            bool hasPeak = false,
            float peakStart = 11.5f,
            float peakEnd = 13.5f,
            float peakSpawnMult = 0.6f)
        {
            string path = $"{EventsFolder}/{fileName}";
            BusinessEventDefinition asset = AssetDatabase.LoadAssetAtPath<BusinessEventDefinition>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<BusinessEventDefinition>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.displayName = displayName;
            asset.description = description;
            asset.badgeText = badgeText;
            asset.strategyTip = strategyTip;
            asset.accentColor = accentColor;
            asset.eventKind = kind;
            asset.moneyDelta = 0;
            asset.spawnIntervalMultiplier = spawnMult;
            asset.patienceMultiplier = patienceMult;
            asset.tipBonusMultiplier = tipBonus;
            asset.priceSensitivityMultiplier = priceSensitivity;
            asset.boostWarmDishes = warmDishes;
            asset.bulkMorningOrders = bulkMorning;
            asset.hasPeakHourWindow = hasPeak;
            asset.peakStartHour = peakStart;
            asset.peakEndHour = peakEnd;
            asset.peakSpawnIntervalMultiplier = peakSpawnMult;
            asset.weight = 1f;

            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void EnsureFolder(string folderPath)
        {
            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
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
