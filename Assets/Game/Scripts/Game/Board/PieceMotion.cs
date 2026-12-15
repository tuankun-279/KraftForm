using System;
using KraftForm.Core;

namespace KraftForm.Game
{
    /// <summary>Timings and sizes of the drag motion, in one place (real time, ms).</summary>
    public static class DragFeel
    {
        /// <summary>Picked up: tray size to board size, and up above the finger.</summary>
        public const double PickMs = 120;
        /// <summary>Placed or swapped in: from where it was released into its cells.</summary>
        public const double DropMs = 100;
        /// <summary>Back to the tray slot: a miss, a swap, a tap, a finished silhouette.</summary>
        public const double ReturnMs = 180;
        /// <summary>A placed piece starts this much bigger and settles to 1.</summary>
        public const double DropScale = 1.06;
        /// <summary>At most one haptic tick per this time while the snap preview moves.</summary>
        public const double TickGapMs = 80;
        /// <summary>Shadow of a held piece, in cells: blur and offset down; and its strength.</summary>
        public const double ShadowBlur = 0.16, ShadowOffset = 0.14;
        public const float ShadowStrength = 0.8f;
        /// <summary>Opacity of a held piece (the preview shows through).</summary>
        public const float HeldAlpha = 0.92f;
    }

    /// <summary>
    /// Where each piece is drawn while it is picked up, dropped or sent back. Visual only: the session changes at once
    /// and this follows it. Every frame it compares each piece's place (held, on the board, in the tray) with the last
    /// frame; when that changed, the piece moves from where it was last drawn to its new place. So every way a piece can
    /// move is covered, and a new drag simply replaces the running motion. No allocation after the level's first frame.
    /// </summary>
    public sealed class PieceMotion
    {
        /// <summary>A drawn piece: top-left and cell size in layout units; Lift 1 = held, 0 = lying on the paper.</summary>
        public struct Pose { public double X, Y, S, Lift; }

        struct State
        {
            public bool Held, Moving;
            public int R, C;
            public Pose From, Now;
            public double T0, Ms;
        }

        State[] _st = new State[0];
        int _count;
        bool _fresh = true;

        /// <summary>The held piece, or -1.</summary>
        public int HeldPid { get; private set; } = -1;

        /// <summary>New level: the next frame shows every piece in its place, without motion.</summary>
        public void Reset() { _fresh = true; HeldPid = -1; }

        /// <summary>The piece lies in its cells or its tray slot (not held, not moving).</summary>
        public bool AtRest(int pid) => !_st[pid].Held && !_st[pid].Moving;

        /// <summary>Where the piece was drawn in the last frame.</summary>
        public Pose At(int pid) => _st[pid].Now;

        public void Update(LevelSession session, BoardLayout L, BoardInput.DragState? drag, double nowMs, BoardView.Guide guide)
        {
            var pieces = session.Pieces;
            if (_count != pieces.Length)
            {
                if (_st.Length < pieces.Length) _st = new State[pieces.Length];
                _count = pieces.Length;
                _fresh = true;
            }
            HeldPid = drag != null && drag.Value.Lifted ? drag.Value.Pid : -1;
            bool guideFlies = guide.Flying(nowMs);
            for (int i = 0; i < pieces.Length; i++)
            {
                var p = pieces[i];
                var sh = Shapes.All[p.Si];
                bool held = i == HeldPid;
                Pose to;
                if (held)
                {
                    var d = drag.Value;
                    to = new Pose { X = d.X - d.Ox, Y = d.Y - d.Oy, S = L.Cell, Lift = 1 };
                }
                else if (p.OnBoard) to = new Pose { X = L.Bx + p.OnC * L.Cell, Y = L.Oy + p.OnR * L.Cell, S = L.Cell };
                else
                {
                    L.SlotOrigin(i, sh, out double sx, out double sy);
                    to = new Pose { X = sx, Y = sy, S = L.Tc };
                }

                ref var st = ref _st[i];
                if (_fresh) st.Moving = false;
                else if (held != st.Held || p.OnR != st.R || p.OnC != st.C)
                {
                    st.From = st.Now;
                    if (!st.Held && st.R >= 0) KeepOnTable(ref st.From, sh, L.Table);
                    st.T0 = nowMs;
                    st.Ms = held ? DragFeel.PickMs : p.OnBoard ? DragFeel.DropMs
                        : guideFlies && guide.IsReturned(i) ? guide.FlyMs : DragFeel.ReturnMs;
                    st.Moving = true;
                }
                st.Held = held; st.R = p.OnR; st.C = p.OnC;

                double t = st.Moving ? (nowMs - st.T0) / st.Ms : 1;
                if (t >= 1) { st.Moving = false; st.Now = to; continue; }
                if (t < 0) t = 0;
                // into the hand or the cells: fast, then easing out; back to the tray: smoothstep
                double e = held || p.OnBoard ? 1 - (1 - t) * (1 - t) * (1 - t) : t * t * (3 - 2 * t);
                var f = st.From;
                var now = new Pose
                {
                    X = f.X + (to.X - f.X) * e, Y = f.Y + (to.Y - f.Y) * e,
                    S = f.S + (to.S - f.S) * e, Lift = f.Lift + (to.Lift - f.Lift) * e,
                };
                if (!held && p.OnBoard)
                {
                    double grow = now.S * (DragFeel.DropScale - 1) * (1 - e);   // around the piece's centre
                    now.X -= grow * sh.W / 2; now.Y -= grow * sh.H / 2; now.S += grow;
                }
                st.Now = now;
            }
            _fresh = false;
        }

        /// <summary>A piece outside the visible table (zoomed in) starts its flight at the table's edge, not over the tray or the HUD.</summary>
        static void KeepOnTable(ref Pose p, Shape sh, LayoutRect t)
        {
            double w = sh.W * p.S, h = sh.H * p.S;
            if (p.X + w > t.X && p.X < t.X + t.W && p.Y + h > t.Y && p.Y < t.Y + t.H) return;
            p.X = Math.Max(t.X, Math.Min(t.X + t.W - w, p.X));
            p.Y = Math.Max(t.Y, Math.Min(t.Y + t.H - h, p.Y));
        }
    }

    /// <summary>When the snap preview moves to another spot, say so (a light haptic tick), at most once per <see cref="DragFeel.TickGapMs"/>.</summary>
    public struct SnapTick
    {
        bool _has;
        int _r, _c;
        double _lastMs;

        /// <summary>True when a tick should play now. A spot reached within the gap ticks later, if the preview is still there.</summary>
        public bool Step(bool dragging, bool valid, int r, int c, double nowMs)
        {
            if (!dragging) { _has = false; return false; }
            if (!valid || (_has && r == _r && c == _c)) return false;
            if (nowMs - _lastMs < DragFeel.TickGapMs) return false;
            _has = true; _r = r; _c = c; _lastMs = nowMs;
            return true;
        }
    }
}
