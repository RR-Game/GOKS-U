using System.Collections.Generic;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>Category of a calendar-driven day event, used by gameplay systems.</summary>
    public enum CalendarEventKind
    {
        Normal,
        Weekend,
        Holiday,
        Payday,
        EndOfMonth,
        TaxDay,
        ThugVisit,
        BeggarVisit,
        Rain,
        LunchRush,
        CommunityWork
    }

    /// <summary>One resolved in-game date: day number, month, weekday, weekend and red-date flags.</summary>
    public struct CalendarDate
    {
        public int DayNumber;
        public int Year;
        public int Month;
        public int DayOfMonth;
        public int DayOfWeek;
        public int DayOfYear;
        public int WeekOfMonth;
        public bool IsWeekend;
        public bool IsRedDate;
        public string RedDateName;
        public string DayName;
        public string ShortDayName;
        public string MonthName;
        public string ShortMonthName;

        public string ShortLabel => $"{ShortDayName}, {DayOfMonth} {ShortMonthName}";
        public string FullLabel => $"{DayName}, {DayOfMonth} {MonthName} {Year}";
    }

    /// <summary>
    /// Deterministic 12-month Indonesian game calendar. Every date resolves to a predictable
    /// business event using ScriptableObject assets registered from Assets/Data/Events/ (with safe fallbacks).
    /// </summary>
    public static class BusinessCalendar
    {
        public const int DaysPerYear = 365;
        public const int StartYear = 2026;

        private static readonly string[] MonthNames =
        {
            "Januari", "Februari", "Maret", "April", "Mei", "Juni",
            "Juli", "Agustus", "September", "Oktober", "November", "Desember"
        };

        private static readonly string[] ShortMonthNames =
        {
            "Jan", "Feb", "Mar", "Apr", "Mei", "Jun",
            "Jul", "Agu", "Sep", "Okt", "Nov", "Des"
        };

        private static readonly int[] MonthLengths = { 31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 };

        private static readonly string[] DayNames =
        {
            "Senin", "Selasa", "Rabu", "Kamis", "Jumat", "Sabtu", "Minggu"
        };

        private static readonly string[] ShortDayNames =
        {
            "Sen", "Sel", "Rab", "Kam", "Jum", "Sab", "Min"
        };

        private static readonly int[] HolidayMonths = { 1, 2, 3, 4, 5, 5, 6, 8, 11, 12, 12, 12 };
        private static readonly int[] HolidayDays = { 1, 10, 3, 2, 1, 9, 1, 17, 10, 22, 24, 25 };
        private static readonly string[] HolidayNames =
        {
            "Tahun Baru",
            "Tahun Baru Imlek",
            "Hari Raya Nyepi",
            "Wafat Isa Almasih",
            "Hari Buruh",
            "Kenaikan Isa Almasih",
            "Hari Lahir Pancasila",
            "Hari Kemerdekaan",
            "Hari Pahlawan",
            "Hari Ibu",
            "Malam Natal",
            "Hari Natal"
        };

        private static readonly Dictionary<CalendarEventKind, BusinessEventDefinition> RegisteredAssets =
            new Dictionary<CalendarEventKind, BusinessEventDefinition>();

        private static readonly Dictionary<CalendarEventKind, BusinessEventDefinition> FallbackCache =
            new Dictionary<CalendarEventKind, BusinessEventDefinition>();

        /// <summary>Registers ScriptableObject event assets loaded from Assets/Data/Events/.</summary>
        public static void RegisterEvents(BusinessEventDefinition[] assets)
        {
            if (assets == null) return;
            for (int i = 0; i < assets.Length; i++)
            {
                BusinessEventDefinition def = assets[i];
                if (def != null)
                {
                    RegisteredAssets[def.eventKind] = def;
                }
            }
        }

        private static BusinessEventDefinition GetOrFallback(CalendarEventKind kind)
        {
            if (RegisteredAssets.TryGetValue(kind, out BusinessEventDefinition registered) && registered != null)
            {
                return registered;
            }

            if (FallbackCache.TryGetValue(kind, out BusinessEventDefinition cached) && cached != null)
            {
                return cached;
            }

            BusinessEventDefinition created = BuildFallback(kind);
            FallbackCache[kind] = created;
            return created;
        }

        private static BusinessEventDefinition BuildFallback(CalendarEventKind kind)
        {
            switch (kind)
            {
                case CalendarEventKind.Payday:
                    return BusinessEventDefinition.CreateRuntime(
                        "Tanggal Muda / Gajian",
                        "Awal bulan dompet tebal! Pelanggan +30% dan tip +25%.",
                        CalendarEventKind.Payday,
                        spawnMult: 0.77f, patienceMult: 1.0f, badge: "GAJIAN",
                        tip: "Stok bahan grade ★2–★3 untuk raup tip maksimal!",
                        tipBonus: 0.25f);
                case CalendarEventKind.EndOfMonth:
                    return BusinessEventDefinition.CreateRuntime(
                        "Tanggal Tua",
                        "Akhir bulan dompet tipis! Pelanggan sensitif harga & cari menu murah.",
                        CalendarEventKind.EndOfMonth,
                        spawnMult: 1.25f, patienceMult: 1.05f, badge: "HEMAT",
                        tip: "Turunkan harga sedikit & fokus menu ekonomis (Nasgor/Mie).",
                        priceSensitivity: 1.45f);
                case CalendarEventKind.Rain:
                    return BusinessEventDefinition.CreateRuntime(
                        "Hujan Deras",
                        "Hujan deras! Pejalan kaki sepi, tapi pesanan menu hangat/berkuah naik.",
                        CalendarEventKind.Rain,
                        spawnMult: 1.28f, patienceMult: 1.12f, badge: "HUJAN",
                        tip: "Siapkan stok Mie, Bakso, & Kwetiau lebih banyak!",
                        warmDishes: true);
                case CalendarEventKind.Weekend:
                    return BusinessEventDefinition.CreateRuntime(
                        "Malam Minggu",
                        "Malam Minggu! Sangat ramai di jam 18:00–22:00.",
                        CalendarEventKind.Weekend,
                        spawnMult: 0.90f, patienceMult: 0.95f, badge: "MALMING",
                        tip: "Penuhi Chiller & Pantry sebelum sore tiba!",
                        hasPeak: true, peakStart: 18f, peakEnd: 22f, peakSpawnMult: 0.58f);
                case CalendarEventKind.LunchRush:
                    return BusinessEventDefinition.CreateRuntime(
                        "Jam Makan Siang Kantoran",
                        "Rush hour pekerja kantoran jam 11:30–13:30!",
                        CalendarEventKind.LunchRush,
                        spawnMult: 0.95f, patienceMult: 0.88f, badge: "RUSH HOUR",
                        tip: "Siapkan nasi matang lebih awal agar antrean tidak kabur.",
                        hasPeak: true, peakStart: 11.5f, peakEnd: 13.5f, peakSpawnMult: 0.52f);
                case CalendarEventKind.CommunityWork:
                    return BusinessEventDefinition.CreateRuntime(
                        "Kerja Bakti / Pengajian Kampung",
                        "Acara warga pagi! Banyak pesanan borongan porsi ganda.",
                        CalendarEventKind.CommunityWork,
                        spawnMult: 0.82f, patienceMult: 1.08f, badge: "BORONGAN",
                        tip: "Upgrade Rice Cooker & masak nasi pagi-pagi!",
                        bulkMorning: true, hasPeak: true, peakStart: 6f, peakEnd: 10.5f, peakSpawnMult: 0.65f);
                case CalendarEventKind.TaxDay:
                    return BusinessEventDefinition.CreateRuntime(
                        "Pajak Bulanan",
                        "Setoran pajak ruko jatuh tempo. Rp 25.000 dipotong dari kas.",
                        CalendarEventKind.TaxDay, spawnMult: 1.05f, patienceMult: 1f, money: -25000, badge: "PAJAK",
                        tip: "Pastikan saldo kas cukup untuk iuran bulanan.");
                case CalendarEventKind.ThugVisit:
                    return BusinessEventDefinition.CreateRuntime(
                        "Preman Minta Uang",
                        "Preman pasar menagih 'keamanan'. Rp 15.000 melayang.",
                        CalendarEventKind.ThugVisit, spawnMult: 1.12f, patienceMult: 0.95f, money: -15000, badge: "KEAMANAN",
                        tip: "Tetap tenang dan kejar omzet hari ini!");
                case CalendarEventKind.BeggarVisit:
                    return BusinessEventDefinition.CreateRuntime(
                        "Pengemis Datang",
                        "Seorang pengemis mampir. Memberi Rp 5.000 membuat hati tenang.",
                        CalendarEventKind.BeggarVisit, spawnMult: 1f, patienceMult: 1f, money: -5000, badge: "BERBAGI",
                        tip: "Sedekah sedikit semoga warung makin laris.");
                default:
                    return BusinessEventDefinition.CreateRuntime(
                        "Hari Biasa",
                        "Pelanggan datang seperti biasa.",
                        CalendarEventKind.Normal, spawnMult: 1f, patienceMult: 1f, badge: "NORMAL",
                        tip: "Cek stok Chiller & Pantry sebelum buka kios.");
            }
        }

        /// <summary>Resolves a 1-based day number into month, weekday and red-date metadata.</summary>
        public static CalendarDate GetDate(int dayNumber)
        {
            int safeDay = Mathf.Max(1, dayNumber);
            int zeroBased = safeDay - 1;

            int yearOffset = zeroBased / DaysPerYear;
            int dayOfYearIndex = zeroBased % DaysPerYear;

            int monthIndex = 0;
            int remaining = dayOfYearIndex;
            while (monthIndex < MonthLengths.Length - 1 && remaining >= MonthLengths[monthIndex])
            {
                remaining -= MonthLengths[monthIndex];
                monthIndex++;
            }

            int month = monthIndex + 1;
            int dayOfMonth = remaining + 1;
            int dayOfWeek = zeroBased % 7;
            bool isWeekend = dayOfWeek >= 5;

            string holidayName = FindHolidayName(month, dayOfMonth);

            return new CalendarDate
            {
                DayNumber = safeDay,
                Year = StartYear + yearOffset,
                Month = month,
                DayOfMonth = dayOfMonth,
                DayOfWeek = dayOfWeek,
                DayOfYear = dayOfYearIndex + 1,
                WeekOfMonth = (dayOfMonth - 1) / 7 + 1,
                IsWeekend = isWeekend,
                IsRedDate = !string.IsNullOrEmpty(holidayName),
                RedDateName = holidayName,
                DayName = DayNames[dayOfWeek],
                ShortDayName = ShortDayNames[dayOfWeek],
                MonthName = MonthNames[monthIndex],
                ShortMonthName = ShortMonthNames[monthIndex]
            };
        }

        /// <summary>
        /// Deterministically selects the business event for a day so players can plan stock ahead.
        /// </summary>
        public static BusinessEventDefinition ResolveEvent(int dayNumber)
        {
            CalendarDate date = GetDate(dayNumber);

            if (date.DayOfMonth == 15) return GetOrFallback(CalendarEventKind.TaxDay);
            if (date.DayOfMonth == 8) return GetOrFallback(CalendarEventKind.ThugVisit);
            if (date.DayOfMonth == 13) return GetOrFallback(CalendarEventKind.BeggarVisit);

            if (date.IsRedDate)
            {
                return BusinessEventDefinition.CreateRuntime(
                    $"Libur: {date.RedDateName}",
                    "Tanggal merah. Keluarga jalan-jalan dan banyak yang mampir makan.",
                    CalendarEventKind.Holiday,
                    spawnMult: 0.65f,
                    patienceMult: 0.94f,
                    badge: "LIBUR",
                    tip: "Hari libur ramai! Siapkan stok menu favorit lebih banyak.",
                    tipBonus: 0.10f);
            }

            // Tanggal Muda / Gajian (tgl 1–3)
            if (date.DayOfMonth <= 3) return GetOrFallback(CalendarEventKind.Payday);

            // Kerja Bakti / Pengajian Kampung (Minggu pagi)
            if (date.DayOfWeek == 6) return GetOrFallback(CalendarEventKind.CommunityWork);

            // Malam Minggu (Sabtu)
            if (date.DayOfWeek == 5) return GetOrFallback(CalendarEventKind.Weekend);

            // Jam Makan Siang Kantoran (Senin/Kamis/Jumat)
            if (date.DayOfWeek == 0 || date.DayOfWeek == 3 || date.DayOfWeek == 4)
            {
                return GetOrFallback(CalendarEventKind.LunchRush);
            }

            // Hujan Deras (siklus deterministik)
            if (date.DayOfYear % 5 == 2) return GetOrFallback(CalendarEventKind.Rain);

            // Tanggal Tua (tgl 24–31)
            if (date.DayOfMonth >= 24) return GetOrFallback(CalendarEventKind.EndOfMonth);

            return GetOrFallback(CalendarEventKind.Normal);
        }

        public static bool IsRedDate(int dayNumber)
        {
            return GetDate(dayNumber).IsRedDate;
        }

        private static string FindHolidayName(int month, int day)
        {
            for (int i = 0; i < HolidayMonths.Length; i++)
            {
                if (HolidayMonths[i] == month && HolidayDays[i] == day)
                {
                    return HolidayNames[i];
                }
            }

            return string.Empty;
        }
    }
}
