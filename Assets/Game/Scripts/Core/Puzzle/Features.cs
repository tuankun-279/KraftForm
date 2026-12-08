namespace KraftForm.Core
{
    /// <summary>
    /// Features revealed in steps (studio FTUE rules, 2026-12-08): levels 1-5 are the core loop only; the hint button
    /// opens when the player reaches level 6, the daily challenge and its streak when they reach level 7. Each unlock
    /// is shown once with a hand pointing at it and sends <c>feature_unlocked</c> once (kept in <see cref="Progress"/>).
    /// </summary>
    public static class Features
    {
        public const string Hint = "hint", Daily = "daily";

        /// <summary>Every feature with the 1-based level that opens it, in unlock order.</summary>
        public static readonly string[] All = { Hint, Daily };

        /// <summary>The 1-based level that opens <paramref name="id"/> (int.MaxValue for an unknown id).</summary>
        public static int LevelOf(string id) => id == Hint ? 6 : id == Daily ? 7 : int.MaxValue;
    }
}
