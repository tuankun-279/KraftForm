using System;

namespace KraftForm.Core
{
    /// <summary>
    /// The board's pointer rules without any engine input: dragging pieces from the tray or the board, tap to send a
    /// piece back, two-finger pinch and pan, double tap to reset the zoom, wheel zoom. Port of the pointerdown,
    /// pointermove, endDrag, pointercancel and wheel handlers of the HTML5 reference v9.1 (owner rules 2026-12-01:
    /// one finger only drags pieces, two fingers zoom and pan, a second finger cancels the drag, the tray never zooms).
    /// Known differences from the reference (owner, 2026-12-15): a drop lands on the nearest fitting spot within
    /// <see cref="BoardLayout.SnapRadius"/>, and a touch drag of a board piece floats above the finger like a tray piece.
    /// Coordinates are <see cref="BoardLayout"/> units. The game feeds pointer events and plays sounds, toasts and
    /// haptics from the returned <see cref="Outcome"/>.
    /// </summary>
    public sealed class BoardInput
    {
        public enum Outcome
        {
            None,
            /// <summary>A piece on the board was pressed (it lifts once the finger moves).</summary>
            PressedBoardPiece,
            /// <summary>A tray piece was picked up (sound "pick").</summary>
            PickedFromTray,
            /// <summary>A board piece was tapped: back to the tray (sound "back").</summary>
            SentBack,
            /// <summary>A tray piece was tapped without dragging: show the "drag a piece" toast.</summary>
            TrayTap,
            Placed,
            Swapped,
            /// <summary>Dropped where it does not fit: the piece returns to the tray (sound "back").</summary>
            Returned,
            ZoomReset,
        }

        /// <summary>The piece being dragged. Ox/Oy: the pointer's offset from the piece's top-left.</summary>
        public struct DragState
        {
            public int Pid;
            public bool FromBoard;
            public double X, Y, Sx, Sy, Ox, Oy;
            public bool Moved, Lifted, Touch;
        }

        struct Pinch { public double D, Z, Cx, Cy; }

        /// <summary>One-finger pan of a zoomed board (owner, 2026-12-02): started on empty board space, moves after the drag threshold.</summary>
        struct PanState { public int Id; public double Sx, Sy, X, Y; public bool Moved; }

        const int MaxPointers = 4;

        readonly LevelSession _session;
        readonly BoardLayout _layout;

        readonly int[] _ids = new int[MaxPointers];
        readonly double[] _px = new double[MaxPointers], _py = new double[MaxPointers];
        int _count;
        Pinch? _pinch;
        double _lastTap = double.NegativeInfinity;

        public DragState? Drag { get; private set; }
        public bool Pinching => _pinch != null;
        PanState? _pan;
        /// <summary>A one-finger pan of the zoomed board is in progress (past the drag threshold).</summary>
        public bool Panning => _pan != null && _pan.Value.Moved;
        /// <summary>The piece of the last drop (for the game's feedback).</summary>
        public int LastPid { get; private set; } = -1;

        public BoardInput(LevelSession session, BoardLayout layout)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
        }

        /// <summary>Forget every pointer, drag and pinch (new level, layout change).</summary>
        public void Reset()
        {
            Drag = null; _pinch = null; _pan = null; _count = 0; _lastTap = double.NegativeInfinity;
        }

        /// <summary>Drop the drag without placing (pause): pieces stay where they were.</summary>
        public void CancelDrag() { Drag = null; _pan = null; }

        public Outcome Down(int id, double x, double y, bool touch, double nowMs)
        {
            var s = _session;
            if (s.Level == null || s.Paused || s.Finished || !_layout.Ready) return Outcome.None;
            Set(id, x, y);
            if (_count == 2)
            {
                // second finger: cancel the drag (pieces stay where they were) and start a pinch
                Drag = null; _pan = null;
                double d = Math.Sqrt(Sq(_px[0] - _px[1]) + Sq(_py[0] - _py[1]));
                _pinch = new Pinch { D = d > 0 ? d : 1, Z = _layout.Zoom, Cx = (_px[0] + _px[1]) / 2, Cy = (_py[0] + _py[1]) / 2 };
                return Outcome.None;
            }
            if (_count > 2) return Outcome.None;

            var L = _layout;
            double cell = L.Cell;
            bool inBoard = L.InBoard(y);
            if (inBoard)
            {
                int r0 = L.RowAt(y), c0 = L.ColAt(x);
                bool empty = !(r0 >= 0 && r0 < Rules.N && c0 >= 0 && c0 < Rules.N && s.At(r0, c0).Pid >= 0);
                if (empty && nowMs - _lastTap < BoardLayout.DoubleTapMs && L.Zoom > 1)
                {
                    L.ResetZoom();
                    _lastTap = double.NegativeInfinity;
                    return Outcome.ZoomReset;
                }
                if (empty) _lastTap = nowMs;
            }
            int r = L.RowAt(y), c = L.ColAt(x);
            if (inBoard && r >= 0 && r < Rules.N && c >= 0 && c < Rules.N && s.At(r, c).Pid >= 0)
            {
                int pid = s.At(r, c).Pid;
                var p = s.Pieces[pid];
                s.StartClock();
                Drag = new DragState
                {
                    Pid = pid, FromBoard = true, X = x, Y = y, Sx = x, Sy = y,
                    Ox = x - (L.Bx + p.OnC * cell), Oy = y - (L.Oy + p.OnR * cell), Touch = touch,
                };
                return Outcome.PressedBoardPiece;
            }
            if (inBoard)
            {
                // Known difference from the reference (owner, 2026-12-02): when zoomed in, one finger on empty board
                // space pans the board; at 1x it does nothing, as in the reference.
                if (L.Zoom > 1) _pan = new PanState { Id = id, Sx = x, Sy = y, X = x, Y = y };
                return Outcome.None;
            }
            int slot = TraySlotAt(x, y);
            if (slot < 0) return Outcome.None;
            var sh = Shapes.All[s.Pieces[slot].Si];
            s.StartClock();
            Drag = new DragState
            {
                Pid = slot, FromBoard = false, X = x, Y = y, Sx = x, Sy = y,
                Ox = sh.W * cell / 2, Oy = touch ? sh.H * cell + cell * BoardLayout.TouchLift : sh.H * cell / 2,
                Lifted = true, Touch = touch,
            };
            return Outcome.PickedFromTray;
        }

        /// <summary>The first tray slot under the point whose piece is in the tray, or -1.</summary>
        public int TraySlotAt(double x, double y)
        {
            var pieces = _session.Pieces;
            int n = Math.Min(_layout.SlotCount, pieces.Length);
            for (int k = 0; k < n; k++)
                if (!pieces[k].OnBoard && _layout.Slot(k).Contains(x, y)) return k;
            return -1;
        }

        public void Move(int id, double x, double y)
        {
            int i = IndexOf(id);
            if (i >= 0) { _px[i] = x; _py[i] = y; }
            if (_pinch != null && _count >= 2)
            {
                var p = _pinch.Value;
                double d = Math.Sqrt(Sq(_px[0] - _px[1]) + Sq(_py[0] - _py[1]));
                double cx = (_px[0] + _px[1]) / 2, cy = (_py[0] + _py[1]) / 2;
                _layout.ZoomAt(p.Z * d / p.D, p.Cx, p.Cy);
                _layout.Pan(cx - p.Cx, cy - p.Cy);
                _pinch = new Pinch { Z = _layout.Zoom, D = d > 0 ? d : 1, Cx = cx, Cy = cy };
                return;
            }
            if (_pan != null && _pan.Value.Id == id)
            {
                var pn = _pan.Value;
                if (!pn.Moved && Math.Sqrt(Sq(x - pn.Sx) + Sq(y - pn.Sy)) > BoardLayout.DragThreshold) pn.Moved = true;
                if (pn.Moved) { _layout.Pan(x - pn.X, y - pn.Y); pn.X = x; pn.Y = y; }
                _pan = pn;
                return;
            }
            if (Drag == null) return;
            var dr = Drag.Value;
            dr.X = x; dr.Y = y;
            if (!dr.Moved && Math.Sqrt(Sq(x - dr.Sx) + Sq(y - dr.Sy)) > BoardLayout.DragThreshold)
            {
                dr.Moved = true; dr.Lifted = true;
                // a touched board piece also floats above the finger, so the finger never hides it
                if (dr.FromBoard && dr.Touch) dr.Oy += _layout.Cell * BoardLayout.TouchLift;
            }
            Drag = dr;
        }

        public Outcome Up(int id)
        {
            Remove(id);
            if (_pan != null && _pan.Value.Id == id) { _pan = null; return Outcome.None; }
            if (_pinch != null) { if (_count < 2) _pinch = null; return Outcome.None; }
            if (Drag == null) return Outcome.None;
            var d = Drag.Value;
            Drag = null;
            var s = _session;
            LastPid = d.Pid;
            if (d.FromBoard && !d.Moved) { s.Lift(d.Pid); return Outcome.SentBack; }
            if (!d.Moved) return Outcome.TrayTap;
            if (ResolveDrop(d, out int r, out int c))
            {
                var result = s.Place(d.Pid, r, c);
                if (result == LevelSession.PlaceResult.Placed) return Outcome.Placed;
                if (result == LevelSession.PlaceResult.Swapped) return Outcome.Swapped;
            }
            if (s.Pieces[d.Pid].OnBoard) s.Lift(d.Pid);
            return Outcome.Returned;
        }

        public void Cancel(int id)
        {
            Drag = null; _pan = null;
            Remove(id);
            if (_count < 2) _pinch = null;
        }

        /// <summary>Desktop wheel: zoom the board around the cursor. Returns true when it zoomed.</summary>
        public bool Wheel(double x, double y, double deltaY)
        {
            if (_session.Level == null || _session.Paused || !_layout.Ready || !_layout.InBoard(y)) return false;
            _layout.ZoomAt(_layout.Zoom * Math.Exp(-deltaY * BoardLayout.WheelRate), x, y);
            return true;
        }

        /// <summary>Where the dragged piece lands when it is let go now, or false when it would go back to the tray.</summary>
        public bool PreviewSnap(out int r, out int c)
        {
            r = c = 0;
            if (Drag == null) return false;
            var d = Drag.Value;
            return d.Moved && ResolveDrop(d, out r, out c);
        }

        /// <summary>
        /// The spot a drop lands on (the preview and the drop share it): the rounded spot when the piece fits there, else
        /// the nearest fitting spot within <see cref="BoardLayout.SnapRadius"/>. On a tie: a spot that kicks no other piece
        /// out, then the first in row, column order.
        /// </summary>
        bool ResolveDrop(in DragState d, out int r, out int c)
        {
            int si = _session.Pieces[d.Pid].Si;
            _layout.SnapAt(d.X, d.Y, d.Ox, d.Oy, out r, out c);
            if (CanLand(si, r, c)) return true;

            const double radius = BoardLayout.SnapRadius, eps = 1e-9;
            _layout.PieceCell(d.X, d.Y, d.Ox, d.Oy, out double fr, out double fc);
            int r0 = (int)Math.Ceiling(fr - radius - eps), r1 = (int)Math.Floor(fr + radius + eps);
            int c0 = (int)Math.Ceiling(fc - radius - eps), c1 = (int)Math.Floor(fc + radius + eps);
            double best = double.PositiveInfinity;
            bool bestKicks = false;
            for (int rr = r0; rr <= r1; rr++)
                for (int cc = c0; cc <= c1; cc++)
                {
                    double dist = Math.Sqrt(Sq(rr - fr) + Sq(cc - fc));
                    if (dist > radius + eps || dist > best + eps || !CanLand(si, rr, cc)) continue;
                    bool kicks = _session.Kicks(d.Pid, rr, cc);
                    if (dist >= best - eps && (kicks || !bestKicks)) continue;
                    best = dist; bestKicks = kicks; r = rr; c = cc;
                }
            return best <= radius + eps;
        }

        bool CanLand(int si, int r, int c) => _session.Fits(si, r, c) && _layout.Visible(Shapes.All[si], r, c);

        static double Sq(double v) => v * v;

        int IndexOf(int id)
        {
            for (int i = 0; i < _count; i++) if (_ids[i] == id) return i;
            return -1;
        }

        // Pointers keep their insertion order, like the reference's Map.
        void Set(int id, double x, double y)
        {
            int i = IndexOf(id);
            if (i < 0)
            {
                if (_count == MaxPointers) return;
                i = _count++;
                _ids[i] = id;
            }
            _px[i] = x; _py[i] = y;
        }

        void Remove(int id)
        {
            int i = IndexOf(id);
            if (i < 0) return;
            for (int k = i; k < _count - 1; k++) { _ids[k] = _ids[k + 1]; _px[k] = _px[k + 1]; _py[k] = _py[k + 1]; }
            _count--;
        }
    }
}
