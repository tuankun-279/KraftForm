namespace StudioTemplate.Core
{
    /// <summary>
    /// When an interstitial may show, as pure rules so they can be tested and tuned from remote config. Same rules as
    /// the KraftForm HTML5 reference (Ads.afterClear):
    /// none before level <see cref="FirstLevel"/>; one every <see cref="EveryMin"/>..<see cref="EveryMax"/> eligible
    /// level ends (rolled again after each ad, the countdown is kept in the save through <see cref="Left"/>); at most
    /// <see cref="MaxPerSession"/> per session; at least <see cref="MinGapSeconds"/> after the last ad or the session
    /// start, and when an ad is due but too soon it stays due for the next eligible end.
    /// The game decides which ends are eligible (for example: a first clear of a numbered level, never after a daily,
    /// a give-up or a replay) and calls <see cref="OnEligibleEnd"/> only for those.
    /// </summary>
    public sealed class AdPacing
    {
        public bool Enabled;
        public int FirstLevel = 10;
        public int EveryMin = 2;
        public int EveryMax = 3;
        public double MinGapSeconds = 90;
        public int MaxPerSession = 6;

        /// <summary>Eligible ends left before the next ad. Save it with the player's progress; 0 means "roll on first use".</summary>
        public int Left;

        int _shown;
        double _lastAt;

        public int ShownThisSession => _shown;

        /// <summary>Start a session (cold start). The start counts as the last ad for the gap rule.</summary>
        public void StartSession(double nowSeconds)
        {
            _shown = 0;
            _lastAt = nowSeconds;
        }

        /// <summary>
        /// A level that may be followed by an ad has ended. <paramref name="levelNumber"/> is the 1-based number of the
        /// level just played; <paramref name="random01"/> is a value in [0, 1) for the next interval.
        /// Returns true when the game should show an interstitial now (the counters are already updated).
        /// </summary>
        public bool OnEligibleEnd(int levelNumber, double nowSeconds, double random01)
        {
            if (!Enabled || levelNumber < FirstLevel) return false;
            if (Left <= 0) Left = Roll(random01);   // first use: like the prototype's initial save.ads.left = roll()
            Left--;
            if (Left > 0) return false;
            if (_shown >= MaxPerSession) return false;
            if (nowSeconds - _lastAt < MinGapSeconds) { Left = 1; return false; }   // due but too soon: try at the next end
            Left = Roll(random01);
            _shown++;
            _lastAt = nowSeconds;
            return true;
        }

        /// <summary>A new interval, as the prototype's roll(): EveryMin + floor(r * (EveryMax - EveryMin + 1)).</summary>
        public int Roll(double random01)
        {
            int lo = EveryMin < 1 ? 1 : EveryMin;
            int hi = EveryMax < lo ? lo : EveryMax;
            int n = lo + (int)System.Math.Floor(random01 * (hi - lo + 1));
            return n > hi ? hi : n;
        }
    }
}
