using System;
using System.Collections.Generic;

namespace KraftForm.Core
{
    /// <summary>
    /// One play of a level, without visuals: the board, the tray, placing, lifting and swapping pieces, finished
    /// silhouettes, the clock, hints and the end. Ported from the HTML5 reference v9.1 (startLevel, fits, lift, place,
    /// checkTargets, finish, hint, hintPending, startClock, the rAF clock). The game layer draws <see cref="Board"/>,
    /// feeds input and time, and reacts to the returned results (sounds, toasts, analytics, saving).
    /// </summary>
    public sealed class LevelSession
    {
        /// <summary>One board cell. Hole = target index (0..2) or -1 for a wall; Pid = piece on it or -1; Lit = finished.</summary>
        public struct Cell
        {
            public int Hole;
            public int Pid;
            public bool Lit;
            public bool Wall => Hole < 0;
        }

        /// <summary>A piece of the tray. On = top-left on the board, or (-1, -1) while in the tray.</summary>
        public struct Piece
        {
            public int Si;
            public int OnR, OnC;
            public bool OnBoard => OnR >= 0;
        }

        public struct HintInfo
        {
            public int Pid, R, C, Target;
        }

        public enum PlaceResult { Rejected, Placed, Swapped }

        const int N = Rules.N;

        public Level Level { get; private set; }
        public readonly Cell[] Board = new Cell[N * N];
        public Piece[] Pieces { get; private set; }
        public readonly bool[] Done = new bool[3];
        /// <summary>Clock value (ms) when each target was finished.</summary>
        public readonly double[] Split = new double[3];
        public double ElapsedMs { get; private set; }
        public bool Started { get; private set; }
        public bool Paused { get; private set; }
        public bool Finished { get; private set; }
        public int Moves { get; private set; }
        public int Hints { get; private set; }
        /// <summary>Set while the level-1 guided tutorial runs: the clock does not start and hints are off.</summary>
        public bool Tutorial { get; set; }
        public HintInfo? Hint { get; private set; }
        /// <summary>Rewarded ads watched for a hint in this attempt (a restart is a new attempt; see <see cref="HintWallet.CanWatchAd"/>).</summary>
        public int AdHints { get; set; }

        /// <summary>Targets finished by the last <see cref="Place"/> call, in target order.</summary>
        public readonly List<int> JustDone = new List<int>(3);

        readonly OrderedSet<int> _kicked = new OrderedSet<int>(4);

        public void Start(Level level, bool tutorial)
        {
            Level = level ?? throw new ArgumentNullException(nameof(level));
            Array.Clear(Done, 0, 3);
            Array.Clear(Split, 0, 3);
            ElapsedMs = 0; Moves = 0; Hints = 0; Hint = null; AdHints = 0;
            Finished = false; Paused = false; Started = false; Tutorial = tutorial;
            for (int i = 0; i < Board.Length; i++) Board[i] = new Cell { Hole = -1, Pid = -1 };
            for (int ti = 0; ti < level.Targets.Length; ti++)
                foreach (int k in level.Targets[ti].Keys) Board[k] = new Cell { Hole = ti, Pid = -1 };
            Pieces = new Piece[level.Pool.Length];
            for (int i = 0; i < Pieces.Length; i++) Pieces[i] = new Piece { Si = level.Pool[i], OnR = -1, OnC = -1 };
            JustDone.Clear();
        }

        public Cell At(int r, int c) => Board[r * N + c];

        /// <summary>The shape fits at (r0, c0): inside the board, on silhouette cells, not on finished ones. Other pieces may be there (they get swapped out).</summary>
        public bool Fits(int si, int r0, int c0)
        {
            var sh = Shapes.All[si];
            for (int i = 0; i < sh.Count; i++)
            {
                int r = r0 + sh.Ys[i], c = c0 + sh.Xs[i];
                if (r < 0 || c < 0 || r >= N || c >= N) return false;
                var cell = Board[r * N + c];
                if (cell.Wall || cell.Lit) return false;
            }
            return true;
        }

        /// <summary>Piece <paramref name="pid"/> placed at (r0, c0), where it fits, would send another piece back to the tray.</summary>
        public bool Kicks(int pid, int r0, int c0)
        {
            var sh = Shapes.All[Pieces[pid].Si];
            for (int i = 0; i < sh.Count; i++)
            {
                int v = Board[(r0 + sh.Ys[i]) * N + (c0 + sh.Xs[i])].Pid;
                if (v >= 0 && v != pid) return true;
            }
            return false;
        }

        /// <summary>Take a piece off the board back to the tray.</summary>
        public void Lift(int pid)
        {
            var p = Pieces[pid];
            if (!p.OnBoard) return;
            var sh = Shapes.All[p.Si];
            for (int i = 0; i < sh.Count; i++)
            {
                int k = (p.OnR + sh.Ys[i]) * N + (p.OnC + sh.Xs[i]);
                Board[k] = new Cell { Hole = Board[k].Hole, Pid = -1 };
            }
            p.OnR = -1; p.OnC = -1;
            Pieces[pid] = p;
        }

        /// <summary>
        /// Drop piece <paramref name="pid"/> with its top-left at (r0, c0). Pieces under it go back to the tray (a swap).
        /// The first placement starts the clock (not during the tutorial). Finished targets are in <see cref="JustDone"/>.
        /// </summary>
        public PlaceResult Place(int pid, int r0, int c0)
        {
            JustDone.Clear();
            if (Finished || Paused) return PlaceResult.Rejected;
            var p = Pieces[pid];
            var sh = Shapes.All[p.Si];
            if (!Fits(p.Si, r0, c0)) return PlaceResult.Rejected;
            if (!Started && !Tutorial) Started = true;
            Lift(pid);
            _kicked.Clear();
            for (int i = 0; i < sh.Count; i++)
            {
                int v = Board[(r0 + sh.Ys[i]) * N + (c0 + sh.Xs[i])].Pid;
                if (v >= 0 && v != pid) _kicked.Add(v);
            }
            foreach (int k in _kicked) Lift(k);
            for (int i = 0; i < sh.Count; i++)
            {
                int k = (r0 + sh.Ys[i]) * N + (c0 + sh.Xs[i]);
                Board[k] = new Cell { Hole = Board[k].Hole, Pid = pid };
            }
            p = Pieces[pid];
            p.OnR = r0; p.OnC = c0;
            Pieces[pid] = p;
            Moves++;
            var result = _kicked.Count > 0 ? PlaceResult.Swapped : PlaceResult.Placed;
            CheckTargets();
            return result;
        }

        void CheckTargets()
        {
            var targets = Level.Targets;
            for (int ti = 0; ti < targets.Length; ti++)
            {
                if (Done[ti]) continue;
                bool full = true;
                foreach (int k in targets[ti].Keys) if (Board[k].Pid < 0) { full = false; break; }
                if (!full) continue;
                Done[ti] = true;
                Split[ti] = ElapsedMs;
                // the pieces go back to the tray and the silhouette lights up
                _kicked.Clear();
                foreach (int k in targets[ti].Keys) _kicked.Add(Board[k].Pid);
                foreach (int pid in _kicked) Lift(pid);
                foreach (int k in targets[ti].Keys) Board[k] = new Cell { Hole = ti, Pid = -1, Lit = true };
                JustDone.Add(ti);
            }
            if (Done[0] && Done[1] && Done[2]) Finished = true;
        }

        /// <summary>
        /// The player touched a piece: the clock starts now, not at the first placement (startClock in the reference,
        /// owner decision 2026-12-01). Not during the tutorial or once the level is over.
        /// </summary>
        public void StartClock()
        {
            if (!Started && !Tutorial && !Finished && Level != null) Started = true;
        }

        /// <summary>Advance the clock (unscaled real time). Runs only after the first placement, while not paused or finished.</summary>
        public void Tick(double dtMs)
        {
            if (Started && !Paused && !Finished && dtMs > 0) ElapsedMs += dtMs;
        }

        public void Pause() { if (!Finished) Paused = true; }
        public void Resume() { Paused = false; }

        /// <summary>The time that counts for records: rounded ms, capped at 59:59.9.</summary>
        public int FinalMs => (int)Math.Min(Rules.MaxTimeMs, JsRound(ElapsedMs));

        static double JsRound(double x) => Math.Floor(x + 0.5);

        /// <summary>A hint is still showing (and so the hint button stays locked). Clears it once the piece is where shown or its target is done.</summary>
        /// <summary>
        /// What <see cref="UseHint"/> would do now, without doing it: <see cref="HintResult.Shown"/> when a hint can be
        /// shown (the game checks this before it spends a hint or offers an ad).
        /// </summary>
        public HintResult CanHint()
        {
            if (Finished || Paused || Level == null || Tutorial) return HintResult.Unavailable;
            if (HintPending()) return HintResult.Wait;
            return Array.IndexOf(Done, false) < 0 ? HintResult.Unavailable : HintResult.Shown;
        }

        public bool HintPending()
        {
            if (Hint == null) return false;
            var h = Hint.Value;
            var p = Pieces[h.Pid];
            if (Done[h.Target] || (p.OnBoard && p.OnR == h.R && p.OnC == h.C)) { Hint = null; return false; }
            return true;
        }

        public enum HintResult { Unavailable, Wait, Shown }

        /// <summary>
        /// Show where one piece of the first unfinished target goes; costs <see cref="Tuning.HintPenaltyMs"/> (nothing
        /// when <paramref name="free"/>: the player's first hint ever) and starts the clock.
        /// </summary>
        public HintResult UseHint(bool free = false)
        {
            var can = CanHint();
            if (can != HintResult.Shown) return can;
            int ti = Array.IndexOf(Done, false);
            if (!Started) Started = true;
            foreach (var s in Level.Targets[ti].Sol)
            {
                var p = Pieces[s.Pid];
                if (p.OnBoard && p.OnR == s.R && p.OnC == s.C) continue;
                if (!free) ElapsedMs += Tuning.Current.HintPenaltyMs;
                Hints++;
                Hint = new HintInfo { Pid = s.Pid, R = s.R, C = s.C, Target = ti };
                return HintResult.Shown;
            }
            return HintResult.Unavailable;
        }

        /// <summary>Tutorial step 0: the next piece of target 0 the hand should move, or null when all are in place.</summary>
        public Placement? TutorialNext()
        {
            if (!Tutorial || Level == null) return null;
            foreach (var s in Level.Targets[0].Sol)
            {
                var p = Pieces[s.Pid];
                if (!(p.OnBoard && p.OnR == s.R && p.OnC == s.C)) return s;
            }
            return null;
        }

        /// <summary>How many pieces of target 0 are where the tutorial wants them.</summary>
        public int TutorialPlaced()
        {
            int n = 0;
            foreach (var s in Level.Targets[0].Sol)
            {
                var p = Pieces[s.Pid];
                if (p.OnBoard && p.OnR == s.R && p.OnC == s.C) n++;
            }
            return n;
        }
    }
}
