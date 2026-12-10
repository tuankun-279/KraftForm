namespace KraftForm.Core
{
    /// <summary>
    /// Features revealed in steps (studio FTUE rules, 2026-12-08): levels 1-5 are the core loop only; by default the
    /// hint button opens when the player reaches level 6; the daily challenge and its streak are open from the start (level 1, owner 2026-12-10)
    /// (Remote Config <c>feature_hint_level</c> / <c>feature_daily_level</c>, see <see cref="Tuning"/>). Each unlock is
    /// shown once with a hand pointing at it and sends <c>feature_unlocked</c> once (kept in <see cref="Progress"/>).
    /// </summary>
    public static class Features
    {
        public const string Hint = "hint", Daily = "daily";

        /// <summary>Every feature, in default unlock order.</summary>
        public static readonly string[] All = { Hint, Daily };

        /// <summary>The 1-based level that opens <paramref name="id"/> under the current rules (int.MaxValue for an unknown id).</summary>
        public static int LevelOf(string id) => Tuning.Current.LevelOf(id);
    }
}
