using System;
using System.Collections.Generic;

namespace KraftForm.Core
{
    /// <summary>The verdict on a finished batch (JS judgeBatch).</summary>
    public readonly struct BatchVerdict
    {
        public readonly int Base, Next, Delta, GiveUps;
        /// <summary>Sum of the counted times in ms.</summary>
        public readonly long Total;
        /// <summary>Median counted time in ms (upper median, as the prototype).</summary>
        public readonly long Median;

        public BatchVerdict(int baseTier, int next, int giveUps, long total, long median)
        {
            Base = baseTier; Next = next; Delta = next - baseTier; GiveUps = giveUps; Total = total; Median = median;
        }
    }

    /// <summary>
    /// Adaptive difficulty between batches. Each level counts its first clear time (else its best). The median of
    /// time / par moves the next batch's base: under 0.75 with at most 2 give-ups → +1; over 1.5 or 6+ give-ups → -1;
    /// clamped to [<see cref="Rules.BaseMin"/>, <see cref="Rules.BaseMax"/>]. The give-up limits are for 20 levels and
    /// scale with the batch size (a 50-level first batch: at most 5, and 15 or more).
    /// </summary>
    public static class Adaptive
    {
        /// <param name="firstMs">First clear time by level number (0-based), if any.</param>
        /// <param name="bestMs">Best time by level number, if any.</param>
        /// <param name="giveUps">Give-ups by level number.</param>
        /// <param name="firstBatch">Size of the player's first batch (the reference's 20 by default).</param>
        public static BatchVerdict JudgeBatch(int b, int baseTier,
            IReadOnlyDictionary<int, long> firstMs, IReadOnlyDictionary<int, long> bestMs, IReadOnlyDictionary<int, int> giveUps,
            int firstBatch = Rules.Batch)
        {
            int size = Rules.BatchSize(b, firstBatch), start = Rules.BatchStart(b, firstBatch);
            var ratios = new List<double>(size);
            var times = new List<long>(size);
            int gu = 0;
            for (int i = 0; i < size; i++)
            {
                int num = start + i;
                if (giveUps != null && giveUps.TryGetValue(num, out int g)) gu += g;
                long ms;
                if (firstMs != null && firstMs.TryGetValue(num, out long f)) ms = f;
                else if (bestMs != null && bestMs.TryGetValue(num, out long be)) ms = be;
                else continue;
                times.Add(ms);
                ratios.Add(ms / 1000.0 / Rules.Tiers[Rules.TierFor(baseTier, i, b)].Par);
            }
            ratios.Sort();
            times.Sort();
            double med = ratios.Count > 0 ? ratios[ratios.Count / 2] : 1.0;
            int delta = 0;
            if (med < 0.75 && gu * Rules.Batch <= 2 * size) delta = 1;
            else if (med > 1.5 || gu * Rules.Batch >= 6 * size) delta = -1;
            int next = Math.Max(Rules.BaseMin, Math.Min(Rules.BaseMax, baseTier + delta));
            long total = 0;
            foreach (long t in times) total += t;
            long median = times.Count > 0 ? times[times.Count / 2] : 0;
            return new BatchVerdict(baseTier, next, gu, total, median);
        }
    }

    /// <summary>Daily challenge streak (JS finish(), daily branch).</summary>
    public static class DailyStreak
    {
        /// <summary>Update after a daily clear. Only the first clear of a day counts; yesterday's clear continues the streak.</summary>
        public static void OnClear(ref int last, ref int streak, ref int best, int dayKey, int yesterdayKey)
        {
            if (last < dayKey)
            {
                streak = last == yesterdayKey ? streak + 1 : 1;
                last = dayKey;
            }
            if (streak > best) best = streak;
        }

        /// <summary>The streak shown on Home: kept while today or yesterday was cleared, else 0.</summary>
        public static int Shown(int last, int streak, int todayKey, int yesterdayKey)
            => last == todayKey || last == yesterdayKey ? streak : 0;
    }
}
