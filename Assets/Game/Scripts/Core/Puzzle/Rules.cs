namespace KraftForm.Core
{
    /// <summary>One difficulty tier, as TIERS in the HTML5 reference v9.1.</summary>
    public sealed class Tier
    {
        /// <summary>Pieces in the shared tray.</summary>
        public readonly int Pool;
        /// <summary>Pieces per target: super easy, easy, hard.</summary>
        public readonly int[] Sizes;
        /// <summary>Allowed solution counts per target, inclusive [min, max].</summary>
        public readonly int[] BandMin, BandMax;
        /// <summary>Expected seconds for the level (stars and adaptive difficulty).</summary>
        public readonly int Par;

        public Tier(int pool, int[] sizes, int[] bandMin, int[] bandMax, int par)
        {
            Pool = pool; Sizes = sizes; BandMin = bandMin; BandMax = bandMax; Par = par;
        }
    }

    /// <summary>A rectangle of the 10x10 board that holds one target silhouette.</summary>
    public readonly struct Region
    {
        public readonly int R, C, H, W;
        public Region(int r, int c, int h, int w) { R = r; C = c; H = h; W = w; }
    }

    /// <summary>Board size, batches, tiers and regions. Values are locked in the HTML5 reference v9.1 (B-rules GDD).</summary>
    public static class Rules
    {
        public const int N = 10;
        /// <summary>Levels in every batch after the first.</summary>
        public const int Batch = 20;
        /// <summary>Levels in the first batch of a new save (owner, 2026-12-07: 50 base levels; the reference has 20).</summary>
        public const int FirstBatch = 50;
        /// <summary>Past level 20 the first batch keeps climbing one tier every 7 levels, up to this tier.</summary>
        public const int FirstBatchPeakTier = 3;
        /// <summary>Lowest and highest batch base (the base moves by the batch verdict).</summary>
        public const int BaseMin = 1;
        public static int BaseMax => Tiers.Length - 2;
        /// <summary>The daily level is the same tier for everyone (GDD 6.x).</summary>
        public const int DailyTier = 2;
        /// <summary>Second argument of hash2 for the daily seed.</summary>
        public const int DailySalt = 0x5eed;
        /// <summary>Default time added to the clock by one hint (Remote Config <c>hint_penalty_sec</c> can change it, see <see cref="Tuning"/>).</summary>
        public const int HintPenaltyMs = 10000;
        /// <summary>The clock is capped here (59:59.9).</summary>
        public const int MaxTimeMs = 3599900;

        // Distinct, non-rotating pieces almost always give a unique tiling (measured ~95%), so low tiers are made easier
        // with fewer pieces per silhouette (and the hint button), not with more solutions.
        public static readonly Tier[] Tiers =
        {
            new Tier(6, new[] { 2, 2, 3 }, new[] { 1, 1, 1 }, new[] { 99, 99, 99 }, 30),
            new Tier(6, new[] { 2, 3, 4 }, new[] { 1, 1, 1 }, new[] { 99, 12, 8 }, 45),
            new Tier(6, new[] { 2, 3, 5 }, new[] { 1, 1, 1 }, new[] { 99, 8, 3 }, 60),
            new Tier(6, new[] { 2, 4, 5 }, new[] { 1, 1, 1 }, new[] { 99, 4, 2 }, 80),
            new Tier(7, new[] { 3, 4, 5 }, new[] { 1, 1, 1 }, new[] { 99, 2, 1 }, 100),
            new Tier(7, new[] { 3, 4, 5 }, new[] { 1, 1, 1 }, new[] { 4, 1, 1 }, 120),
        };

        public static readonly Region[] Regions = { new Region(0, 0, 4, 4), new Region(0, 5, 4, 5), new Region(5, 0, 5, 10) };

        /// <summary>
        /// Tier of level <paramref name="idx"/> (0-based in its batch) in batch <paramref name="b"/> with batch base
        /// <paramref name="baseTier"/>. Batch 1 (base 1) climbs tiers 0 → 2 over its first 20 levels, then on to
        /// <see cref="FirstBatchPeakTier"/> when it has 50. Locked 2026-12-01: a later batch does not drop back to the
        /// bottom; it starts at its own base. One tier up every 7 levels.
        /// </summary>
        public static int TierFor(int baseTier, int idx, int b = 0)
        {
            int t = baseTier - (b == 0 ? 1 : 0) + idx / 7;
            if (b == 0 && idx >= Batch && t > FirstBatchPeakTier) t = FirstBatchPeakTier;
            if (t < 0) return 0;
            int max = Tiers.Length - 1;
            return t > max ? max : t;
        }

        /// <summary>Levels in batch <paramref name="b"/> when the first batch has <paramref name="first"/>.</summary>
        public static int BatchSize(int b, int first) => b == 0 ? first : Batch;

        /// <summary>Number of the first level of batch <paramref name="b"/>.</summary>
        public static int BatchStart(int b, int first) => b <= 0 ? 0 : first + (b - 1) * Batch;

        /// <summary>The batch of level <paramref name="num"/>.</summary>
        public static int BatchOf(int num, int first) => num < first ? 0 : 1 + (num - first) / Batch;

        /// <summary>Levels in the first <paramref name="batches"/> batches.</summary>
        public static int LevelsIn(int batches, int first) => batches <= 0 ? 0 : BatchStart(batches, first);

        /// <summary>Calendar day key yyyymmdd from the device's local date (as the prototype's dayKey).</summary>
        public static int DayKey(int year, int month, int day) => year * 10000 + month * 100 + day;
    }
}
