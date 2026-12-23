using System;

namespace KraftForm.Core
{
    /// <summary>
    /// Game rules that can change without an app update: the game layer fills <see cref="Current"/> from Remote Config
    /// (keys below) at start and after every fetch. Defaults are today's behaviour; bad values are clamped, so a typo in
    /// the console cannot break a session or a save. Raising an unlock level never locks a feature a player already has
    /// (<see cref="Progress.CheckUnlocks"/> only adds); lowering it opens the feature at the next check.
    /// </summary>
    public sealed class Tuning
    {
        public const string KeyHintLevel = "feature_hint_level", KeyDailyLevel = "feature_daily_level";
        public const string KeyHintFirstFree = "hint_first_free", KeyHintPenaltySec = "hint_penalty_sec";
        public const string KeyTutorialEnabled = "tutorial_enabled";

        public const int DefaultHintLevel = 6, DefaultDailyLevel = 1, MinLevel = 1, MaxLevel = 999;
        public const double DefaultHintPenaltySec = 10, MaxHintPenaltySec = 60;

        /// <summary>The rules in use. Replace it (never edit it in place) when Remote Config changes.</summary>
        public static Tuning Current = new Tuning();

        /// <summary>The 1-based level the player must reach for the hint button.</summary>
        public int HintLevel { get; private set; } = DefaultHintLevel;
        /// <summary>The 1-based level the player must reach for the daily challenge and its streak.</summary>
        public int DailyLevel { get; private set; } = DefaultDailyLevel;
        /// <summary>The player's first hint ever has no time penalty.</summary>
        public bool HintFirstFree { get; private set; } = true;
        /// <summary>Time added to the clock per hint.</summary>
        public int HintPenaltyMs { get; private set; } = (int)(DefaultHintPenaltySec * 1000);
        /// <summary>The text-free level-1 guide runs for new players.</summary>
        public bool TutorialEnabled { get; private set; } = true;

        /// <summary>Whole seconds of <see cref="HintPenaltyMs"/>, rounded, for the button and toast texts.</summary>
        public int HintPenaltySeconds => (int)Math.Round(HintPenaltyMs / 1000.0);

        /// <summary>Rules from raw Remote Config values; out-of-range or non-finite values are clamped.</summary>
        public static Tuning From(long hintLevel, long dailyLevel, bool hintFirstFree, double hintPenaltySec, bool tutorialEnabled)
        {
            if (double.IsNaN(hintPenaltySec) || double.IsInfinity(hintPenaltySec)) hintPenaltySec = DefaultHintPenaltySec;
            return new Tuning
            {
                HintLevel = ClampLevel(hintLevel),
                DailyLevel = ClampLevel(dailyLevel),
                HintFirstFree = hintFirstFree,
                HintPenaltyMs = (int)Math.Round(Math.Max(0, Math.Min(MaxHintPenaltySec, hintPenaltySec)) * 1000),
                TutorialEnabled = tutorialEnabled,
            };
        }

        static int ClampLevel(long v) => (int)Math.Max(MinLevel, Math.Min(MaxLevel, v));

        static int Clamp(long v, int min, int max) => (int)Math.Max(min, Math.Min(max, v));

        // ---------- hint wallet (2026-12-08): see HintWallet ----------

        public const string KeyHintStart = "hint_start", KeyHintMax = "hint_max", KeyHintAdPerLevel = "hint_ad_per_level";
        public const string KeyStreakWeekDays = "streak_week_days", KeyStreakWeekReward = "streak_week_reward";
        public const string KeyStreakMonthDays = "streak_month_days", KeyStreakMonthReward = "streak_month_reward";

        public const int DefaultHintStart = 3, DefaultHintMax = 10, DefaultHintAdPerLevel = 1;
        public const int DefaultStreakWeekDays = 7, DefaultStreakWeekReward = 1, DefaultStreakMonthDays = 30, DefaultStreakMonthReward = 3;
        public const int MaxHintMax = 99, MaxHintAdPerLevel = 5, MaxStreakReward = 10, MaxStreakDays = 365;

        /// <summary>Hints a player gets once, when the hint button unlocks (or at once for a save already past it).</summary>
        public int HintStart { get; private set; } = DefaultHintStart;
        /// <summary>Most hints a player can hold; rewards above it are lost.</summary>
        public int HintMax { get; private set; } = DefaultHintMax;
        /// <summary>Rewarded ads for a hint allowed per level attempt when the player has none (0 = never).</summary>
        public int HintAdPerLevel { get; private set; } = DefaultHintAdPerLevel;
        /// <summary>Every this many days of daily streak gives <see cref="StreakWeekReward"/> hints.</summary>
        public int StreakWeekDays { get; private set; } = DefaultStreakWeekDays;
        public int StreakWeekReward { get; private set; } = DefaultStreakWeekReward;
        /// <summary>Every this many days of daily streak gives <see cref="StreakMonthReward"/> hints (with the week one when both hit).</summary>
        public int StreakMonthDays { get; private set; } = DefaultStreakMonthDays;
        public int StreakMonthReward { get; private set; } = DefaultStreakMonthReward;

        /// <summary>A copy with the hint wallet values from Remote Config, clamped (hint_start to 0..hint_max).</summary>
        public Tuning WithHintWallet(long hintStart, long hintMax, long adPerLevel, long weekDays, long weekReward, long monthDays, long monthReward)
        {
            var t = (Tuning)MemberwiseClone();
            t.HintMax = Clamp(hintMax, 1, MaxHintMax);
            t.HintStart = Clamp(hintStart, 0, t.HintMax);
            t.HintAdPerLevel = Clamp(adPerLevel, 0, MaxHintAdPerLevel);
            t.StreakWeekDays = Clamp(weekDays, 1, MaxStreakDays);
            t.StreakWeekReward = Clamp(weekReward, 0, MaxStreakReward);
            t.StreakMonthDays = Clamp(monthDays, 1, MaxStreakDays);
            t.StreakMonthReward = Clamp(monthReward, 0, MaxStreakReward);
            return t;
        }

        // ---------- difficulty ramp and checks (2026-12-23): see Difficulty ----------

        public const string KeyDiffStepLevels = "diff_step_levels", KeyDiffPeakTier = "diff_peak_tier", KeyDiffCheckEvery = "diff_check_every";
        public const string KeyDiffFastRatio = "diff_fast_ratio", KeyDiffSlowRatio = "diff_slow_ratio";

        public const int DefaultDiffStepLevels = 5, DefaultDiffPeakTier = 6, DefaultDiffCheckEvery = 10;
        public const double DefaultDiffFastRatio = 0.75, DefaultDiffSlowRatio = 1.5;
        public const int MaxDiffStepLevels = 50, MinDiffCheckEvery = 5, MaxDiffCheckEvery = 50;
        public const double MinDiffFastRatio = 0.1, MaxDiffFastRatio = 1.5, MinDiffSlowRatio = 0.5, MaxDiffSlowRatio = 5;

        /// <summary>Levels per tier on the ramp.</summary>
        public int DiffStepLevels { get; private set; } = DefaultDiffStepLevels;
        /// <summary>Highest tier the ramp reaches, 1-based (1..6); the player's offset may still go above it.</summary>
        public int DiffPeakTier { get; private set; } = DefaultDiffPeakTier;
        /// <summary>Newly cleared levels between two difficulty checks; 0 = no checks (the offset stays as it is).</summary>
        public int DiffCheckEvery { get; private set; } = DefaultDiffCheckEvery;
        /// <summary>A median time / par under this makes the next levels harder.</summary>
        public double DiffFastRatio { get; private set; } = DefaultDiffFastRatio;
        /// <summary>A median time / par over this makes the next levels easier. Never below <see cref="DiffFastRatio"/>.</summary>
        public double DiffSlowRatio { get; private set; } = DefaultDiffSlowRatio;

        /// <summary>A copy with the difficulty values from Remote Config, clamped.</summary>
        public Tuning WithDifficulty(long stepLevels, long peakTier, long checkEvery, double fastRatio, double slowRatio)
        {
            var t = (Tuning)MemberwiseClone();
            t.DiffStepLevels = Clamp(stepLevels, 1, MaxDiffStepLevels);
            t.DiffPeakTier = Clamp(peakTier, 1, Rules.Tiers.Length);
            t.DiffCheckEvery = checkEvery <= 0 ? 0 : Clamp(checkEvery, MinDiffCheckEvery, MaxDiffCheckEvery);
            t.DiffFastRatio = ClampRatio(fastRatio, MinDiffFastRatio, MaxDiffFastRatio, DefaultDiffFastRatio);
            t.DiffSlowRatio = Math.Max(t.DiffFastRatio, ClampRatio(slowRatio, MinDiffSlowRatio, MaxDiffSlowRatio, DefaultDiffSlowRatio));
            return t;
        }

        static double ClampRatio(double v, double min, double max, double fallback) =>
            double.IsNaN(v) || double.IsInfinity(v) ? fallback : Math.Max(min, Math.Min(max, v));

        /// <summary>The 1-based level that opens <paramref name="feature"/> (int.MaxValue for an unknown one).</summary>
        public int LevelOf(string feature) =>
            feature == Features.Hint ? HintLevel : feature == Features.Daily ? DailyLevel : int.MaxValue;
    }
}
