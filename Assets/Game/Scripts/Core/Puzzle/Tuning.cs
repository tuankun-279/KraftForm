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

        public const int DefaultHintLevel = 6, DefaultDailyLevel = 7, MinLevel = 1, MaxLevel = 999;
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

        /// <summary>The 1-based level that opens <paramref name="feature"/> (int.MaxValue for an unknown one).</summary>
        public int LevelOf(string feature) =>
            feature == Features.Hint ? HintLevel : feature == Features.Daily ? DailyLevel : int.MaxValue;
    }
}
