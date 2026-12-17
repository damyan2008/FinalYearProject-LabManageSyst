using Diplomna.Data.Models.Enums;

namespace Diplomna.Core.Common
{
    /// <summary>
    /// When an autobuy setting runs. Times are local to the setting's time zone; results are UTC.
    /// </summary>
    public static class AutoBuySchedule
    {
        // A monthly run is at most 31 days after any moment; one more day covers time zone shifts.
        private const int MaxDaysAhead = 32;

        public static bool TryFindTimeZone(string? timeZoneId, out TimeZoneInfo timeZone)
        {
            timeZone = TimeZoneInfo.Utc;

            if (string.IsNullOrWhiteSpace(timeZoneId))
            {
                return false;
            }

            if (TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var found))
            {
                timeZone = found;
                return true;
            }

            return false;
        }

        /// <summary>
        /// The first run strictly after <paramref name="afterUtc"/>.
        /// </summary>
        public static DateTime NextRunUtc(
            AutoBuyFrequency frequency,
            DayOfWeek? dayOfWeek,
            int? dayOfMonth,
            TimeOnly time,
            string timeZoneId,
            DateTime afterUtc)
        {
            // A time zone the server doesn't know (shouldn't happen, it is checked on save) falls back to UTC.
            TryFindTimeZone(timeZoneId, out var timeZone);

            afterUtc = DateTime.SpecifyKind(afterUtc, DateTimeKind.Utc);
            var localDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(afterUtc, timeZone));

            // Start a day early: in time zones behind UTC "today" may still have a run left.
            for (var offset = -1; offset <= MaxDaysAhead; offset++)
            {
                var date = localDate.AddDays(offset);

                if (!RunsOn(date, frequency, dayOfWeek, dayOfMonth))
                {
                    continue;
                }

                var runUtc = ToUtc(date.ToDateTime(time), timeZone);

                if (runUtc > afterUtc)
                {
                    return runUtc;
                }
            }

            throw new InvalidOperationException("The autobuy schedule has no run in the next month.");
        }

        /// <summary>
        /// Every run from <paramref name="fromUtc"/> (inclusive) up to <paramref name="toUtc"/> (exclusive).
        /// </summary>
        public static List<DateTime> RunsBetween(
            AutoBuyFrequency frequency,
            DayOfWeek? dayOfWeek,
            int? dayOfMonth,
            TimeOnly time,
            string timeZoneId,
            DateTime fromUtc,
            DateTime toUtc)
        {
            var runs = new List<DateTime>();
            var cursor = fromUtc.AddTicks(-1);

            while (true)
            {
                var next = NextRunUtc(frequency, dayOfWeek, dayOfMonth, time, timeZoneId, cursor);

                if (next >= toUtc)
                {
                    return runs;
                }

                runs.Add(next);
                cursor = next;
            }
        }

        /// <summary>
        /// "Every Monday at 09:00" or "Every month on the 15th at 09:00".
        /// </summary>
        public static string Describe(AutoBuyFrequency frequency, DayOfWeek? dayOfWeek, int? dayOfMonth, TimeOnly time)
        {
            var at = $"at {time:HH\\:mm}";

            if (frequency == AutoBuyFrequency.Weekly)
            {
                return $"Every {dayOfWeek} {at}";
            }

            var day = dayOfMonth ?? 1;
            var lastDayNote = day > 28 ? " (the last day in shorter months)" : string.Empty;
            return $"Every month on the {Ordinal(day)}{lastDayNote} {at}";
        }

        private static bool RunsOn(DateOnly date, AutoBuyFrequency frequency, DayOfWeek? dayOfWeek, int? dayOfMonth)
            => frequency == AutoBuyFrequency.Weekly
                ? date.DayOfWeek == dayOfWeek
                : date.Day == Math.Min(dayOfMonth ?? 1, DateTime.DaysInMonth(date.Year, date.Month));

        private static DateTime ToUtc(DateTime local, TimeZoneInfo timeZone)
        {
            local = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);

            // A time skipped by a daylight saving change (e.g. 03:30 on the night clocks go 03:00 -> 04:00)
            // runs an hour later instead.
            if (timeZone.IsInvalidTime(local))
            {
                local = local.AddHours(1);
            }

            return TimeZoneInfo.ConvertTimeToUtc(local, timeZone);
        }

        private static string Ordinal(int day)
            => day + ((day % 100) switch
            {
                11 or 12 or 13 => "th",
                _ => (day % 10) switch
                {
                    1 => "st",
                    2 => "nd",
                    3 => "rd",
                    _ => "th"
                }
            });
    }
}
