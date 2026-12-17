using System;

namespace KraftForm.Core
{
    /// <summary>A rectangle in layout units (top-left origin, y down).</summary>
    public struct LayoutRect
    {
        public double X, Y, W, H;
        public LayoutRect(double x, double y, double w, double h) { X = x; Y = y; W = w; H = h; }
        public bool Contains(double px, double py) => px >= X && px < X + W && py >= Y && py < Y + H;
    }

    /// <summary>
    /// Where the board, its zoom and the tray slots sit inside the play stage. Port of resize(), applyZoom(), zoomAt(),
    /// inBoard(), snapAt(), slotOrigin() and the landing check of endDrag() in the HTML5 reference v9.1.
    /// Units are the reference's CSS pixels with the origin at the stage's top-left and y going down; the view converts
    /// once (see <see cref="CssPx"/>). Pure maths: no allocation after the first <see cref="Resize"/>.
    /// </summary>
    public sealed class BoardLayout
    {
        const int N = Rules.N;

        /// <summary>Reference canvas units (1080 x 1920 portrait) per CSS pixel: the canvas is 360 CSS px wide, the most
        /// common Android width (a 1080 px phone at device pixel ratio 3), so the port matches the reference at 360 px.</summary>
        public const double CssPx = 3;
        public const double ZoomMax = 2;
        public const int TrayColumns = 3;
        /// <summary>Gap between the kraft table and the tray (px).</summary>
        public const double TrayGap = 14;
        public const double MinSlotHeight = 40;
        /// <summary>Movement (px) before a press becomes a drag.</summary>
        public const double DragThreshold = 6;
        /// <summary>Touch pick-up: the piece floats this many cells above the finger (so the finger never hides it).</summary>
        public const double TouchLift = 0.7;
        /// <summary>A drop lands on the nearest fitting spot up to this many cells from where the piece was let go.</summary>
        public const double SnapRadius = 1.0;
        /// <summary>Two taps on an empty board spot within this time (ms) reset the zoom.</summary>
        public const double DoubleTapMs = 320;
        /// <summary>Wheel zoom: factor exp(-deltaY * WheelRate), deltaY in CSS px (one notch is about 100).</summary>
        public const double WheelRate = 0.0015;

        public double W { get; private set; }
        public double H { get; private set; }
        /// <summary>Cell size at 1x.</summary>
        public double Cell0 { get; private set; }
        /// <summary>Board left edge at 1x.</summary>
        public double Bx0 { get; private set; }
        /// <summary>Board top at 1x (a quarter cell under the table edge).</summary>
        public double Oy0 { get; private set; }
        /// <summary>Height of the kraft table (the board viewport; zoom happens inside it).</summary>
        public double BoardH { get; private set; }
        /// <summary>Top of the tray.</summary>
        public double Ty { get; private set; }
        /// <summary>Cell size of tray pieces.</summary>
        public double Tc { get; private set; }

        /// <summary>Zoomed cell size and board origin.</summary>
        public double Cell { get; private set; }
        public double Bx { get; private set; }
        public double Oy { get; private set; }

        public double Zoom { get; private set; } = 1;
        public double Dx { get; private set; }
        public double Dy { get; private set; }

        LayoutRect[] _slots = new LayoutRect[0];
        public int SlotCount { get; private set; }
        public LayoutRect Slot(int i) => _slots[i];

        public double Pad0 => Cell0 * 0.25;
        /// <summary>The kraft table rectangle (also the clip of everything drawn on the board).</summary>
        public LayoutRect Table => new LayoutRect(Bx0 - Pad0, 0, Cell0 * N + 2 * Pad0, BoardH);
        public bool Ready => W > 0;

        /// <summary>Lay out a stage of <paramref name="w"/> x <paramref name="h"/> for a tray of <paramref name="pieceCount"/> pieces. Resets the zoom.</summary>
        public void Resize(double w, double h, int pieceCount)
        {
            if (w <= 0) return;
            W = w; H = h;
            double b = Math.Min(W, H * 0.6);
            Cell0 = b / (N + 0.5);
            Bx0 = (W - Cell0 * N) / 2;
            Oy0 = Cell0 * 0.25;
            BoardH = Cell0 * N + Cell0 * 0.5;
            Ty = BoardH + TrayGap;
            Zoom = 1; Dx = 0; Dy = 0;
            ApplyZoom();
            int n = pieceCount > 0 ? pieceCount : 6, cols = TrayColumns, rows = (n + cols - 1) / cols;
            double sw = W / cols, sh = Math.Max(MinSlotHeight, (H - Ty) / rows);
            Tc = Math.Min(Math.Min(Cell * 0.8, sw / 5.3), sh / 5.3);
            if (_slots.Length < n) _slots = new LayoutRect[n];
            SlotCount = n;
            for (int i = 0; i < n; i++)
            {
                int row = i / cols, inRow = Math.Min(cols, n - row * cols);
                double off = (W - inRow * sw) / 2;
                _slots[i] = new LayoutRect(off + (i % cols) * sw, Ty + row * sh, sw, sh);
            }
        }

        /// <summary>Clamp the pan so the zoomed board always covers the 1x board area.</summary>
        public void ApplyZoom()
        {
            Cell = Cell0 * Zoom;
            double minDx = (Bx0 + Cell0 * N) - (Bx0 + Cell * N), minDy = (Oy0 + Cell0 * N) - (Oy0 + Cell * N);
            Dx = Math.Max(minDx, Math.Min(0, Dx));
            Dy = Math.Max(minDy, Math.Min(0, Dy));
            Bx = Bx0 + Dx;
            Oy = Oy0 + Dy;
        }

        /// <summary>Zoom to <paramref name="nz"/> (clamped 1..2) keeping the board point under (fx, fy) in place.</summary>
        public void ZoomAt(double nz, double fx, double fy)
        {
            nz = Math.Max(1, Math.Min(ZoomMax, nz));
            double bxp = (fx - Bx) / Cell, byp = (fy - Oy) / Cell;
            Zoom = nz;
            Cell = Cell0 * nz;
            Dx = fx - bxp * Cell - Bx0;
            Dy = fy - byp * Cell - Oy0;
            ApplyZoom();
        }

        public void Pan(double dx, double dy)
        {
            Dx += dx; Dy += dy;
            ApplyZoom();
        }

        public void ResetZoom()
        {
            Zoom = 1; Dx = 0; Dy = 0;
            ApplyZoom();
        }

        public bool InBoard(double y) => y < BoardH;

        /// <summary>Board cell under a point (floor), maybe outside 0..N-1.</summary>
        public int RowAt(double y) => (int)Math.Floor((y - Oy) / Cell);
        public int ColAt(double x) => (int)Math.Floor((x - Bx) / Cell);

        /// <summary>Top-left cell for a dragged piece drawn at (x - ox, y - oy): JS Math.round.</summary>
        public void SnapAt(double x, double y, double ox, double oy, out int r, out int c)
        {
            r = (int)JsMath.Round((y - oy - Oy) / Cell);
            c = (int)JsMath.Round((x - ox - Bx) / Cell);
        }

        /// <summary>Top-left of a dragged piece drawn at (x - ox, y - oy), in cells (not rounded).</summary>
        public void PieceCell(double x, double y, double ox, double oy, out double r, out double c)
        {
            r = (y - oy - Oy) / Cell;
            c = (x - ox - Bx) / Cell;
        }

        /// <summary>The whole piece lands inside the visible table (2 px tolerance).</summary>
        public bool Visible(Shape sh, int r, int c)
        {
            double pad0 = Pad0;
            return Oy + r * Cell >= -2 && Oy + (r + sh.H) * Cell <= BoardH + 2
                && Bx + c * Cell >= Bx0 - pad0 - 2 && Bx + (c + sh.W) * Cell <= Bx0 + Cell0 * N + pad0 + 2;
        }

        /// <summary>Top-left of a tray piece drawn centred in its slot.</summary>
        public void SlotOrigin(int i, Shape sh, out double x, out double y)
        {
            var sl = _slots[i];
            x = sl.X + (sl.W - sh.W * Tc) / 2;
            y = sl.Y + (sl.H - sh.H * Tc) / 2;
        }
    }
}
