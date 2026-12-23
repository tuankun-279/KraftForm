using System;
using System.Collections.Generic;

namespace KraftForm.Core
{
    /// <summary>The outcome of one difficulty check (every <see cref="Tuning.DiffCheckEvery"/> newly cleared levels).</summary>
    public readonly struct DifficultyCheck
    {
        /// <summary>False when no check was due (the other fields are then empty).</summary>
        public readonly bool Ran;
        /// <summary>The 1-based level whose first clear ran the check.</summary>
        public readonly int Level;
        /// <summary>The verdict: +1 harder, -1 easier, 0 unchanged. The tier may already be at its limit.</summary>
        public readonly int Delta;
        /// <summary>The player's offset after the check, and the tier the next level gets with it.</summary>
        public readonly int Offset, TierNext;
        /// <summary>Median of first clear time / par over the window (1 when there are no times).</summary>
        public readonly double Ratio;
        public readonly int GiveUps;

        public DifficultyCheck(int level, int delta, int offset, int tierNext, double ratio, int giveUps)
        {
            Ran = true; Level = level; Delta = delta; Offset = offset; TierNext = tierNext; Ratio = ratio; GiveUps = giveUps;
        }
    }

    /// <summary>
    /// The difficulty of numbered levels (owner, 2026-12-23): one ramp over every level, tuned by Remote Config, plus a
    /// per-player offset that moves by at most one tier at each check. It replaces the batch base of the HTML5 reference
    /// (<see cref="Rules.TierFor"/>, <see cref="Adaptive.JudgeBatch"/>), which stays for the golden vectors, the batch
    /// summary and the migration of older saves. The daily is not part of it.
    /// </summary>
    public static class Difficulty
    {
        /// <summary>Largest useful offset either way: the whole tier range.</summary>
        public static int MaxOffset => Rules.Tiers.Length - 1;

        public static int ClampTier(int tier) => Math.Max(0, Math.Min(Rules.Tiers.Length - 1, tier));

        /// <summary>Tier of 0-based level <paramref name="num"/> before the player's offset.</summary>
        public static int Ramp(int num, Tuning t) => Math.Min(num / t.DiffStepLevels, t.DiffPeakTier - 1);

        public static int TierAt(int num, int offset, Tuning t) => ClampTier(Ramp(num, t) + offset);

        /// <summary>
        /// The starting offset of an older save: its first level on the new ramp is at most one tier above
        /// <paramref name="lastTier"/>, the old tier of the last level it had opened. Never above 0.
        /// </summary>
        public static int StartOffset(int lastTier, int nextNum, Tuning t) => Math.Min(0, lastTier + 1 - Ramp(nextNum, t));

        /// <summary>
        /// +1, 0 or -1 for a window of <paramref name="size"/> levels. The give-up limits are the reference's (at most 2
        /// per 20 levels for +1, 6 or more per 20 for -1), scaled to the window as in <see cref="Adaptive.JudgeBatch"/>.
        /// </summary>
        /// <param name="ratios">First clear time / par of each level with a time; sorted in place.</param>
        public static int Judge(List<double> ratios, int giveUps, int size, Tuning t, out double median)
        {
            ratios.Sort();
            median = ratios.Count > 0 ? ratios[ratios.Count / 2] : 1.0;
            if (median < t.DiffFastRatio && giveUps * Rules.Batch <= 2 * size) return 1;
            if (median > t.DiffSlowRatio || giveUps * Rules.Batch >= 6 * size) return -1;
            return 0;
        }
    }
}
