using System;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// One day-level business event that changes how busy the kiosk is.
    /// Values are multipliers applied on top of the base customer flow.
    /// </summary>
    [Serializable]
    public class BusinessEventDefinition
    {
        public string displayName = "Hari Biasa";

        [TextArea]
        public string description = "Pelanggan datang seperti biasa.";

        [Tooltip("Kategori event untuk logika khusus seperti pajak atau preman.")]
        public CalendarEventKind eventKind = CalendarEventKind.Normal;

        [Tooltip("Perubahan uang langsung saat hari dimulai (negatif = biaya).")]
        public int moneyDelta = 0;

        [Tooltip("Lebih kecil = pelanggan datang lebih cepat (ramai).")]
        [Range(0.3f, 2f)]
        public float spawnIntervalMultiplier = 1f;

        [Tooltip("Lebih kecil = pelanggan kurang sabar. Lebih besar = lebih sabar.")]
        [Range(0.5f, 1.5f)]
        public float patienceMultiplier = 1f;

        [Min(0.1f)]
        public float weight = 1f;
    }
}
