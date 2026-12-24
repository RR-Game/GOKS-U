using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// ScriptableObject defining one day-level Indonesian business event that shapes customer
    /// flow, peak hours, tip bonuses, price sensitivity, dish preference, and morning bulk orders.
    /// </summary>
    [CreateAssetMenu(fileName = "Event_New", menuName = "Isometric Mobile/Business Event")]
    public class BusinessEventDefinition : ScriptableObject
    {
        public string displayName = "Hari Biasa";

        [TextArea]
        public string description = "Pelanggan datang seperti biasa.";

        [Tooltip("Badge singkat untuk ditampilkan di HP Warung.")]
        public string badgeText = "BIASA";

        [Tooltip("Saran strategi belanja & masak untuk ditampilkan di HP Warung.")]
        public string strategyTip = "Jaga stok Chiller & Pantry tetap aman.";

        public Color accentColor = new Color32(227, 155, 59, 255);

        [Tooltip("Kategori event untuk logika khusus seperti pajak, gajian, hujan, atau kerja bakti.")]
        public CalendarEventKind eventKind = CalendarEventKind.Normal;

        [Tooltip("Perubahan uang langsung saat hari dimulai (negatif = biaya).")]
        public int moneyDelta = 0;

        [Tooltip("Lebih kecil = pelanggan datang lebih cepat (ramai).")]
        [Range(0.3f, 2f)]
        public float spawnIntervalMultiplier = 1f;

        [Tooltip("Lebih kecil = pelanggan kurang sabar. Lebih besar = lebih sabar.")]
        [Range(0.5f, 1.5f)]
        public float patienceMultiplier = 1f;

        [Header("Bonus & Ekonomi Event")]
        [Tooltip("Bonus tip tambahan (0.25 = +25% tip).")]
        [Range(0f, 1f)]
        public float tipBonusMultiplier = 0f;

        [Tooltip("Pengali sensitivitas harga (>1 = sangat sensitif harga, cari menu murah).")]
        [Range(0.5f, 2f)]
        public float priceSensitivityMultiplier = 1f;

        [Tooltip("Jika aktif, pelanggan cenderung memesan menu hangat/berkuah (mie, bakso, kwetiau, sayur).")]
        public bool boostWarmDishes;

        [Tooltip("Jika aktif, pelanggan pagi hari lebih sering memesan borongan (2-3 porsi).")]
        public bool bulkMorningOrders;

        [Header("Peak Hour Window (Opsional)")]
        public bool hasPeakHourWindow;
        [Range(0f, 24f)] public float peakStartHour = 11.5f;
        [Range(0f, 24f)] public float peakEndHour = 13.5f;
        [Range(0.3f, 1.5f)] public float peakSpawnIntervalMultiplier = 0.6f;

        [Min(0.1f)]
        public float weight = 1f;

        public bool IsWithinPeakHours(float currentHour)
        {
            if (!hasPeakHourWindow) return false;
            return currentHour >= peakStartHour && currentHour <= peakEndHour;
        }

        public static BusinessEventDefinition CreateRuntime(
            string name,
            string desc,
            CalendarEventKind kind,
            float spawnMult = 1f,
            float patienceMult = 1f,
            int money = 0,
            string badge = "EVENT",
            string tip = "",
            float tipBonus = 0f,
            float priceSensitivity = 1f,
            bool warmDishes = false,
            bool bulkMorning = false,
            bool hasPeak = false,
            float peakStart = 11.5f,
            float peakEnd = 13.5f,
            float peakSpawnMult = 0.6f)
        {
            BusinessEventDefinition def = CreateInstance<BusinessEventDefinition>();
            def.name = name;
            def.displayName = name;
            def.description = desc;
            def.eventKind = kind;
            def.spawnIntervalMultiplier = spawnMult;
            def.patienceMultiplier = patienceMult;
            def.moneyDelta = money;
            def.badgeText = badge;
            def.strategyTip = tip;
            def.tipBonusMultiplier = tipBonus;
            def.priceSensitivityMultiplier = priceSensitivity;
            def.boostWarmDishes = warmDishes;
            def.bulkMorningOrders = bulkMorning;
            def.hasPeakHourWindow = hasPeak;
            def.peakStartHour = peakStart;
            def.peakEndHour = peakEnd;
            def.peakSpawnIntervalMultiplier = peakSpawnMult;
            return def;
        }
    }
}
