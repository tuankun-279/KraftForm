namespace KraftForm.Core
{
    /// <summary>
    /// When an interstitial may show, as pure rules so they can be tested and tuned from remote config. Same rules as
    /// the KraftForm HTML5 reference (Ads.afterClear), plus the studio rules of 2026-12-08:
    /// none before level <see cref="FirstLevel"/> (never below <see cref="MinFirstLevel"/>, whatever remote config
    /// says); one every <see cref="EveryMin"/>..<see cref="EveryMax"/> eligible level ends (rolled again after each ad,
    /// the countdown is kept in the save through <see cref="Left"/>); at most <see cref="MaxPerSession"/> per session;
    /// at least <see cref="MinGapSeconds"/> after the last ad of any kind (interstitial or rewarded, see
    /// <see cref="RewardedShown"/>) or the session start. An ad that is due but blocked by the gap stays due for the
    /// next eligible end.
    /// The game decides which ends are eligible (a first clear of a numbered level, never after a daily, a give-up or a
    /// replay) and calls <see cref="OnEligibleEnd"/> only for those. The result says whether to show an ad and, when an
    /// ad was due but is not shown, why (for the <c>ad_interstitial_skipped</c> event).
    /// </summary>
    public sealed class AdPacing
    {
        /// <summary>The first level an interstitial may follow is never lower than this (FTUE: levels 1-5 have no ads).</summary>
        public const int MinFirstLevel = 6;

        /// <summary>Why an ad that was due did not show. <see cref="None"/>: it showed, or none was due.</summary>
        public enum Skip { None, Off, Cap, Gap, AfterRewarded }

        /// <summary>The outcome of one eligible level end.</summary>
        public readonly struct Decision
        {
            /// <summary>Show an interstitial now.</summary>
            public readonly bool Show;
            /// <summary>An ad was due at this end (shown or not).</summary>
            public readonly bool Due;
            public readonly Skip Reason;
            /// <summary>Whole seconds since the last ad of any kind (or the session start).</summary>
            public readonly int GapSeconds;

            public Decision(bool show, bool due, Skip reason, int gapSeconds)
            {
                Show = show; Due = due; Reason = reason; GapSeconds = gapSeconds;
            }

            /// <summary>The <c>reason</c> parameter of <c>ad_interstitial_skipped</c>, or null when nothing was skipped.</summary>
            public string ReasonName => ReasonOf(Reason);
        }

        public static string ReasonOf(Skip s) =>
            s == Skip.Off ? "off" : s == Skip.Cap ? "cap" : s == Skip.Gap ? "gap" : s == Skip.AfterRewarded ? "after_rewarded" : null;

        public bool Enabled;
        int _firstLevel = 10;
        public int EveryMin = 2;
        public int EveryMax = 3;
        public double MinGapSeconds = 90;
        public int MaxPerSession = 6;

        /// <summary>The first level an ad may follow; values below <see cref="MinFirstLevel"/> are raised to it.</summary>
        public int FirstLevel
        {
            get => _firstLevel;
            set => _firstLevel = value < MinFirstLevel ? MinFirstLevel : value;
        }

        /// <summary>Eligible ends left before the next ad. Save it with the player's progress; 0 means "roll on first use".</summary>
        public int Left;

        int _shown;
        double _lastAt;
        bool _lastWasRewarded;

        public int ShownThisSession => _shown;

        /// <summary>Start a session (cold start). The start counts as the last ad for the gap rule.</summary>
        public void StartSession(double nowSeconds)
        {
            _shown = 0;
            _lastAt = nowSeconds;
            _lastWasRewarded = false;
        }

        /// <summary>A rewarded ad finished (watched or closed early): the gap to the next interstitial starts again.</summary>
        public void RewardedShown(double nowSeconds)
        {
            _lastAt = nowSeconds;
            _lastWasRewarded = true;
        }

        /// <summary>Whole seconds since the last ad of any kind (or the session start).</summary>
        public int SecondsSinceLastAd(double nowSeconds)
        {
            double s = nowSeconds - _lastAt;
            return s <= 0 ? 0 : (int)System.Math.Floor(s);
        }

        /// <summary>
        /// A level that may be followed by an ad has ended. <paramref name="levelNumber"/> is the 1-based number of the
        /// level just played; <paramref name="random01"/> is a value in [0, 1) for the next interval. The counters are
        /// updated. While ads are off the countdown still runs, so a due ad is reported as skipped with reason "off".
        /// </summary>
        public Decision OnEligibleEnd(int levelNumber, double nowSeconds, double random01)
        {
            int gap = SecondsSinceLastAd(nowSeconds);
            if (levelNumber < FirstLevel) return new Decision(false, false, Skip.None, gap);
            if (Left <= 0) Left = Roll(random01);   // first use: like the prototype's initial save.ads.left = roll()
            Left--;
            if (Left > 0) return new Decision(false, false, Skip.None, gap);
            if (!Enabled) { Left = Roll(random01); return new Decision(false, true, Skip.Off, gap); }
            if (_shown >= MaxPerSession) return new Decision(false, true, Skip.Cap, gap);
            if (nowSeconds - _lastAt < MinGapSeconds)
            {
                Left = 1;   // due but too soon: try at the next end
                return new Decision(false, true, _lastWasRewarded ? Skip.AfterRewarded : Skip.Gap, gap);
            }
            Left = Roll(random01);
            _shown++;
            _lastAt = nowSeconds;
            _lastWasRewarded = false;
            return new Decision(true, true, Skip.None, gap);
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
