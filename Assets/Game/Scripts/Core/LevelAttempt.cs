namespace KraftForm.Core
{
    /// <summary>
    /// When an unfinished attempt ends with <c>level_quit</c> (studio player-tracking rules): the player leaves the level,
    /// the app stays in the background for <see cref="BackgroundLimitSeconds"/> or more, or the app is killed in the
    /// background (sent at the next launch). Only attempts with at least one move, at most once per attempt; a win or a
    /// restart ends the attempt without a quit. Pure: the caller gives the clock, the move count and whether it finished.
    /// </summary>
    public sealed class LevelAttempt
    {
        public const double BackgroundLimitSeconds = 60;

        bool _open;
        double _backgroundAt = -1;

        /// <summary>An attempt is running and has not been closed yet.</summary>
        public bool Open => _open;

        /// <summary>A level (or a restart of it) started: a new attempt.</summary>
        public void Begin() { _open = true; _backgroundAt = -1; }

        /// <summary>The level was won or restarted: the attempt ends without a quit.</summary>
        public void Close() { _open = false; _backgroundAt = -1; }

        /// <summary>The player leaves the level. True when <c>level_quit</c> must be sent now.</summary>
        public bool Leave(bool finished, int moves) => End(finished, moves);

        /// <summary>The app went to the background. True when a quit should be kept for the next launch, in case the
        /// app is killed (the caller stores it and clears it in <see cref="Foreground"/>).</summary>
        public bool Background(double now, bool finished, int moves)
        {
            if (!_open || finished || moves <= 0) return false;
            _backgroundAt = now;
            return true;
        }

        /// <summary>The app came back. True when it was away long enough that <c>level_quit</c> must be sent now.</summary>
        public bool Foreground(double now, bool finished, int moves)
        {
            if (_backgroundAt < 0) return false;
            double away = now - _backgroundAt;
            _backgroundAt = -1;
            return away >= BackgroundLimitSeconds && End(finished, moves);
        }

        bool End(bool finished, int moves)
        {
            if (!_open) return false;
            _open = false;
            _backgroundAt = -1;
            return !finished && moves > 0;
        }
    }
}
