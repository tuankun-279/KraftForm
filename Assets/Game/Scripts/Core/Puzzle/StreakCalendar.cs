using System;

namespace KraftForm.Core
{
    /// <summary>
    /// What the streak fan and the cycle strip show (owner pick N5 fan + N1 strip, 2026-12-08): the seven days of
    /// this week (Monday first), the streak shown on Home, today's day of the 30-day cycle and the next reward.
    /// Pure rules: the UI only draws <see cref="View"/>.
    /// </summary>
    public static class StreakCalendar
    {
        public enum Day { Played, Missed, Today, Future }

        public struct View
        {
            /// <summary>Monday .. Sunday of the week that holds today.</summary>
            public Day[] Week;
            /// <summary>0 = Monday .. 6 = Sunday.</summary>
            public int TodayIndex;
            /// <summary>The streak as shown: kept while today or yesterday was cleared, else 0.</summary>
            public int Streak;
            public int Best;
            public bool DoneToday;
            /// <summary>There was a streak and it ended (no clear yesterday or today).</summary>
            public bool Broken;
            /// <summary>Day of the reward cycle, 0..cycle length (<see cref="HintWallet.CycleDay"/>).</summary>
            public int Cycle;
            public int CycleLength;
            /// <summary>Days until the next reward day and the hints it gives.</summary>
            public int NextIn, NextReward;
            /// <summary>Hints of the last cycle day (the gold tag at the end of the strip).</summary>
            public int CycleReward;
        }

        /// <summary>Day key yyyymmdd of a date.</summary>
        public static int KeyOf(DateTime d) => Rules.DayKey(d.Year, d.Month, d.Day);

        /// <summary>The date of a day key, or null when it is no real date (0 for "never").</summary>
        public static DateTime? DateOf(int key)
        {
            int y = key / 10000, m = key / 100 % 100, d = key % 100;
            if (y < 1 || m < 1 || m > 12 || d < 1 || d > DateTime.DaysInMonth(y, m)) return null;
            return new DateTime(y, m, d);
        }

        /// <summary>Monday = 0 .. Sunday = 6.</summary>
        public static int WeekIndex(DateTime d) => ((int)d.DayOfWeek + 6) % 7;

        public static View Build(DateTime today, int last, int streak, int best)
        {
            today = today.Date;
            int todayKey = KeyOf(today), yesterdayKey = KeyOf(today.AddDays(-1));
            int shown = DailyStreak.Shown(last, streak, todayKey, yesterdayKey);
            var v = new View
            {
                Week = new Day[7],
                TodayIndex = WeekIndex(today),
                Streak = shown,
                Best = best,
                DoneToday = last == todayKey,
                Broken = shown == 0 && best > 0,
                Cycle = HintWallet.CycleDay(shown),
                CycleLength = Tuning.Current.StreakMonthDays,
                CycleReward = Tuning.Current.StreakMonthReward,
            };
            var lastDate = shown > 0 ? DateOf(last) : null;
            var monday = today.AddDays(-v.TodayIndex);
            for (int i = 0; i < 7; i++)
            {
                var d = monday.AddDays(i);
                bool played = lastDate.HasValue && d <= lastDate.Value && d > lastDate.Value.AddDays(-shown);
                v.Week[i] = played ? Day.Played : d > today ? Day.Future : d == today ? Day.Today : Day.Missed;
            }
            Next(v.Cycle, out v.NextIn, out v.NextReward);
            return v;
        }

        /// <summary>
        /// From cycle day <paramref name="cycle"/> (0 = no streak): days to the next day that gives hints and how many.
        /// Week days are multiples of streak_week_days below the cycle length; the last day gives the cycle reward.
        /// </summary>
        public static void Next(int cycle, out int days, out int reward)
        {
            var t = Tuning.Current;
            int len = t.StreakMonthDays, from = cycle >= len ? 0 : cycle;
            for (int d = from + 1; d <= len; d++)
            {
                int week = d < len && d % t.StreakWeekDays == 0 ? t.StreakWeekReward : 0;
                int month = d == len ? t.StreakMonthReward : 0;
                if (week + month <= 0) continue;
                days = d - from;
                reward = week + month;
                return;
            }
            days = len - from;
            reward = 0;
        }
    }
}
