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
        LunchRush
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
    /// Deterministic 12-month game calendar. Every date always resolves to the same
    /// business event, so taxes, thugs, beggars, weekends and holidays are predictable
    /// instead of being rolled randomly each day.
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

        // Fixed Indonesian red dates. Islamic holidays move each year, so this prototype
        // uses a stable set of civic/religious dates that fit the fictional calendar.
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

        private static readonly BusinessEventDefinition NormalEvent = new BusinessEventDefinition
        {
            displayName = "Hari Biasa",
            description = "Pelanggan datang seperti biasa.",
            eventKind = CalendarEventKind.Normal,
            spawnIntervalMultiplier = 1f,
            patienceMultiplier = 1f
        };

        private static readonly BusinessEventDefinition WeekendEvent = new BusinessEventDefinition
        {
            displayName = "Akhir Pekan Ramai",
            description = "Sabtu-Minggu, keluarga dan pekerja libur. Pelanggan berdatangan.",
            eventKind = CalendarEventKind.Weekend,
            spawnIntervalMultiplier = 0.68f,
            patienceMultiplier = 0.95f
        };

        private static readonly BusinessEventDefinition PaydayEvent = new BusinessEventDefinition
        {
            displayName = "Hari Gajian",
            description = "Awal bulan, dompet pelanggan tebal. Waktu makan ramai.",
            eventKind = CalendarEventKind.Payday,
            spawnIntervalMultiplier = 0.62f,
            patienceMultiplier = 0.90f
        };

        private static readonly BusinessEventDefinition EndOfMonthEvent = new BusinessEventDefinition
        {
            displayName = "Tanggal Tua",
            description = "Uang pelanggan menipis menjelang akhir bulan. Kios cenderung sepi.",
            eventKind = CalendarEventKind.EndOfMonth,
            spawnIntervalMultiplier = 1.30f,
            patienceMultiplier = 1.05f
        };

        private static readonly BusinessEventDefinition TaxDayEvent = new BusinessEventDefinition
        {
            displayName = "Pajak Bulanan",
            description = "Setoran pajak ruko jatuh tempo. Rp 25.000 dipotong dari kas.",
            eventKind = CalendarEventKind.TaxDay,
            moneyDelta = -25000,
            spawnIntervalMultiplier = 1.05f,
            patienceMultiplier = 1f
        };

        private static readonly BusinessEventDefinition ThugDayEvent = new BusinessEventDefinition
        {
            displayName = "Preman Minta Uang",
            description = "Preman pasar menagih 'keamanan'. Rp 15.000 melayang.",
            eventKind = CalendarEventKind.ThugVisit,
            moneyDelta = -15000,
            spawnIntervalMultiplier = 1.12f,
            patienceMultiplier = 0.95f
        };

        private static readonly BusinessEventDefinition BeggarDayEvent = new BusinessEventDefinition
        {
            displayName = "Pengemis Datang",
            description = "Seorang pengemis mampir. Memberi Rp 5.000 membuat hati tenang.",
            eventKind = CalendarEventKind.BeggarVisit,
            moneyDelta = -5000,
            spawnIntervalMultiplier = 1f,
            patienceMultiplier = 1f
        };

        private static readonly BusinessEventDefinition RainEvent = new BusinessEventDefinition
        {
            displayName = "Hujan Deras",
            description = "Jalanan basah dan sepi. Pelanggan malas keluar.",
            eventKind = CalendarEventKind.Rain,
            spawnIntervalMultiplier = 1.42f,
            patienceMultiplier = 1.12f
        };

        private static readonly BusinessEventDefinition LunchRushEvent = new BusinessEventDefinition
        {
            displayName = "Jam Makan Siang",
            description = "Karyawan kantor keluar mencari makan. Antrean lebih ramai.",
            eventKind = CalendarEventKind.LunchRush,
            spawnIntervalMultiplier = 0.78f,
            patienceMultiplier = 0.92f
        };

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
        /// Deterministically selects the business event for a day. The same day number
        /// always produces the same event, so the player can plan around the calendar.
        /// </summary>
        public static BusinessEventDefinition ResolveEvent(int dayNumber)
        {
            CalendarDate date = GetDate(dayNumber);

            // Fixed obligations are tied to the date and are never cancelled by a red date.
            if (date.DayOfMonth == 15)
            {
                return TaxDayEvent;
            }

            if (date.DayOfMonth == 8)
            {
                return ThugDayEvent;
            }

            if (date.DayOfMonth == 13)
            {
                return BeggarDayEvent;
            }

            if (date.IsRedDate)
            {
                return new BusinessEventDefinition
                {
                    displayName = $"Libur: {date.RedDateName}",
                    description = "Tanggal merah. Keluarga jalan-jalan dan banyak yang mampir makan.",
                    eventKind = CalendarEventKind.Holiday,
                    spawnIntervalMultiplier = 0.62f,
                    patienceMultiplier = 0.92f
                };
            }

            if (date.DayOfMonth == 1)
            {
                return PaydayEvent;
            }

            if (date.IsWeekend)
            {
                return WeekendEvent;
            }

            if (date.DayOfWeek == 4 && date.DayOfMonth % 2 == 0)
            {
                return LunchRushEvent;
            }

            if (date.DayOfYear % 11 == 5)
            {
                return RainEvent;
            }

            if (date.DayOfMonth >= 25)
            {
                return EndOfMonthEvent;
            }

            return NormalEvent;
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
