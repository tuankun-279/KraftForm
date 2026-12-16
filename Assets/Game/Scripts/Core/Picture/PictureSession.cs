using System;

namespace KraftForm.Core
{
    /// <summary>
    /// One play of a picture, without visuals: placing, lifting and swapping pieces with diagonal halves, the clock, hints
    /// and the end. It is separate from <see cref="LevelSession"/> on purpose, so the 3-shape levels cannot change. The
    /// rules follow it except that placed pieces stay on the board and the picture is done once its outline is covered.
    /// </summary>
    public sealed class PictureSession
    {
        /// <summary>On = the piece's top-left cell on the board, or (-1, -1) while it is in the tray.</summary>
        public struct Piece
        {
            public int OnR, OnC;
            public bool OnBoard => OnR >= 0;
        }

        public enum PlaceResult { Rejected, Placed, Swapped }
        public enum HintResult { Unavailable, Wait, Shown }

        public PictureLevel Level { get; private set; }
        public Piece[] Pieces { get; private set; }
        public double ElapsedMs { get; private set; }
        public bool Started { get; private set; }
        public bool Paused { get; private set; }
        public bool Finished { get; private set; }
        public int Moves { get; private set; }
        public int Hints { get; private set; }
        /// <summary>The piece a hint points at (its place is the piece's known solution), or -1.</summary>
        public int HintPid { get; private set; } = -1;

        int[] _pid = new int[0];   // the piece on each quarter triangle, or -1: cell * 4 + quarter
        int _covered;
        readonly OrderedSet<int> _kicked = new OrderedSet<int>(4);

        public void Start(PictureLevel level)
        {
            Level = level ?? throw new ArgumentNullException(nameof(level));
            _pid = new int[level.Outline.Length * CellMask.Quarters];
            for (int i = 0; i < _pid.Length; i++) _pid[i] = -1;
            Pieces = new Piece[level.Pieces.Length];
            for (int i = 0; i < Pieces.Length; i++) Pieces[i] = new Piece { OnR = -1, OnC = -1 };
            _covered = 0;
            ElapsedMs = 0; Moves = 0; Hints = 0; HintPid = -1;
            Started = Paused = Finished = false;
            _kicked.Clear();
        }

        /// <summary>The piece under a point of the board in cells (row and column, not rounded), or -1. A shared cell gives the piece whose triangle is there.</summary>
        public int PieceAt(double row, double col)
        {
            int r = (int)Math.Floor(row), c = (int)Math.Floor(col);
            if (Level == null || r < 0 || c < 0 || r >= Level.Rows || c >= Level.Cols) return -1;
            int q = CellMask.QuarterAt(col - c, row - r), i = 0;
            while (q > 1) { q >>= 1; i++; }
            return _pid[(r * Level.Cols + c) * CellMask.Quarters + i];
        }

        /// <summary>The piece stays inside the outline at (r0, c0). Other pieces may be there (they get swapped out).</summary>
        public bool Fits(int pid, int r0, int c0)
        {
            var p = Level.Pieces[pid];
            if (r0 < 0 || c0 < 0 || r0 + p.H > Level.Rows || c0 + p.W > Level.Cols) return false;
            for (int k = 0; k < p.Count; k++)
                if ((Level.Outline[Cell(p, k, r0, c0)] & p.Masks[k]) != p.Masks[k]) return false;
            return true;
        }

        /// <summary>Placed at (r0, c0), where it fits, the piece would send another one back to the tray.</summary>
        public bool Kicks(int pid, int r0, int c0)
        {
            var p = Level.Pieces[pid];
            for (int k = 0; k < p.Count; k++)
                for (int q = 0; q < CellMask.Quarters; q++)
                {
                    if ((p.Masks[k] >> q & 1) == 0) continue;
                    int v = _pid[Cell(p, k, r0, c0) * CellMask.Quarters + q];
                    if (v >= 0 && v != pid) return true;
                }
            return false;
        }

        /// <summary>Take a piece off the board back to the tray. Nothing moves once the picture is done or while paused.</summary>
        public void Lift(int pid)
        {
            if (!Finished && !Paused) TakeOff(pid);
        }

        /// <summary>Drop a piece with its top-left cell at (r0, c0). Pieces it overlaps go back to the tray (a swap).</summary>
        public PlaceResult Place(int pid, int r0, int c0)
        {
            if (Level == null || Finished || Paused || !Fits(pid, r0, c0)) return PlaceResult.Rejected;
            Started = true;
            TakeOff(pid);
            var p = Level.Pieces[pid];
            _kicked.Clear();
            for (int k = 0; k < p.Count; k++)
                for (int q = 0; q < CellMask.Quarters; q++)
                {
                    if ((p.Masks[k] >> q & 1) == 0) continue;
                    int v = _pid[Cell(p, k, r0, c0) * CellMask.Quarters + q];
                    if (v >= 0) _kicked.Add(v);
                }
            foreach (int v in _kicked) TakeOff(v);
            Fill(pid, r0, c0, pid);
            Pieces[pid] = new Piece { OnR = r0, OnC = c0 };
            Moves++;
            if (_covered == Level.Area) { Finished = true; HintPid = -1; }
            return _kicked.Count > 0 ? PlaceResult.Swapped : PlaceResult.Placed;
        }

        void TakeOff(int pid)
        {
            var on = Pieces[pid];
            if (!on.OnBoard) return;
            Fill(pid, on.OnR, on.OnC, -1);
            Pieces[pid] = new Piece { OnR = -1, OnC = -1 };
        }

        void Fill(int pid, int r0, int c0, int value)
        {
            var p = Level.Pieces[pid];
            for (int k = 0; k < p.Count; k++)
                for (int q = 0; q < CellMask.Quarters; q++)
                {
                    if ((p.Masks[k] >> q & 1) == 0) continue;
                    _pid[Cell(p, k, r0, c0) * CellMask.Quarters + q] = value;
                    _covered += value < 0 ? -1 : 1;
                }
        }

        int Cell(PicturePiece p, int k, int r0, int c0) => (r0 + p.Ys[k]) * Level.Cols + c0 + p.Xs[k];

        // ---------- clock ----------

        /// <summary>The player touched a piece: the clock starts now (the 3-shape levels do the same).</summary>
        public void StartClock() { if (Level != null && !Finished) Started = true; }

        public void Tick(double dtMs) { if (Started && !Paused && !Finished && dtMs > 0) ElapsedMs += dtMs; }

        public void Pause() { if (!Finished) Paused = true; }
        public void Resume() { Paused = false; }

        /// <summary>The time that counts for records: rounded ms, capped at 59:59.9.</summary>
        public int FinalMs => (int)Math.Min(Rules.MaxTimeMs, Math.Floor(ElapsedMs + 0.5));

        // ---------- hints ----------

        bool Home(int pid)
        {
            var on = Pieces[pid]; var p = Level.Pieces[pid];
            return on.OnBoard && on.OnR == p.SolR && on.OnC == p.SolC;
        }

        /// <summary>What <see cref="UseHint"/> would do now (the game checks it before it spends a hint or offers an ad).</summary>
        public HintResult CanHint()
        {
            if (Level == null || Finished || Paused) return HintResult.Unavailable;
            if (HintPid >= 0 && Home(HintPid)) HintPid = -1;
            return HintPid >= 0 ? HintResult.Wait : HintResult.Shown;
        }

        /// <summary>Point at the place of a piece that is not home yet; costs <see cref="Tuning.HintPenaltyMs"/> unless <paramref name="free"/>.</summary>
        public HintResult UseHint(bool free = false)
        {
            var can = CanHint();
            if (can != HintResult.Shown) return can;
            for (int i = 0; i < Pieces.Length; i++)
            {
                if (Home(i)) continue;
                Started = true;
                if (!free) ElapsedMs += Tuning.Current.HintPenaltyMs;
                Hints++;
                HintPid = i;
                return HintResult.Shown;
            }
            return HintResult.Unavailable;
        }
    }
}
