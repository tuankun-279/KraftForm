using System;

namespace KraftForm.Core
{
    /// <summary>
    /// The player's hints (owner rule 2026-12-08, numbers in Remote Config through <see cref="Tuning"/>): a hint costs
    /// one from <see cref="Progress.Hints"/> (its time penalty rules do not change). The player gets
    /// <see cref="Tuning.HintStart"/> once when the hint button unlocks; with none left, a rewarded ad gives one, at most
    /// <see cref="Tuning.HintAdPerLevel"/> per level attempt; a daily streak of every <see cref="Tuning.StreakWeekDays"/>
    /// days gives <see cref="Tuning.StreakWeekReward"/>, of every <see cref="Tuning.StreakMonthDays"/> days
    /// <see cref="Tuning.StreakMonthReward"/> (both when both hit). Nothing goes above <see cref="Tuning.HintMax"/>: the
    /// excess is lost (a lowered max never takes hints away).
    /// </summary>
    public static class HintWallet
    {
        public enum Source { Start, Ad, StreakWeek, StreakMonth }

        /// <summary>The <c>source</c> value of the <c>reward_granted</c> event.</summary>
        public static string NameOf(Source s) =>
            s == Source.Start ? "start" : s == Source.Ad ? "ad" : s == Source.StreakWeek ? "streak_week" : "streak_month";

        /// <summary>Add up to <paramref name="amount"/> hints, capped at the max. Returns how many were added.</summary>
        public static int Grant(Progress p, int amount)
        {
            int room = Math.Max(0, Tuning.Current.HintMax - p.Hints);
            int g = Math.Max(0, Math.Min(amount, room));
            p.Hints += g;
            return g;
        }

        /// <summary>
        /// The start hints, once, for a player who has the hint button (a new unlock, or a save from before the wallet
        /// that is already past it). Returns how many were added; the flag is set even when the max let none in.
        /// </summary>
        public static int GiveStart(Progress p)
        {
            if (p.HintStartGiven || !p.Has(Features.Hint)) return 0;
            p.HintStartGiven = true;
            return Grant(p, Tuning.Current.HintStart);
        }

        /// <summary>Take one hint. False when there is none.</summary>
        public static bool Spend(Progress p)
        {
            if (p.Hints <= 0) return false;
            p.Hints--;
            return true;
        }

        /// <summary>A rewarded ad is offered: no hints left and ads left in this attempt.</summary>
        public static bool CanWatchAd(Progress p, int adsThisAttempt) => p.Hints <= 0 && adsThisAttempt < Tuning.Current.HintAdPerLevel;

        /// <summary>
        /// Day of the current streak cycle, 1..streak_month_days (0 for no streak). The streak runs in cycles of
        /// streak_month_days: day 31 starts a new cycle at day 1 (owner rule 2026-12-08).
        /// </summary>
        public static int CycleDay(int streak)
        {
            if (streak <= 0) return 0;
            return (streak - 1) % Tuning.Current.StreakMonthDays + 1;
        }

        /// <summary>
        /// The hints a streak of <paramref name="streak"/> days earns on the day it is reached (before the cap), by the
        /// 30-day cycle: the week reward on cycle days that are multiples of streak_week_days and below the cycle length
        /// (7, 14, 21, 28), the month reward on the last cycle day (30) and nothing else that day.
        /// </summary>
        public static void StreakReward(int streak, out int week, out int month)
        {
            var t = Tuning.Current;
            int day = CycleDay(streak);
            month = day > 0 && day == t.StreakMonthDays ? t.StreakMonthReward : 0;
            week = day > 0 && day < t.StreakMonthDays && day % t.StreakWeekDays == 0 ? t.StreakWeekReward : 0;
        }
    }
}
