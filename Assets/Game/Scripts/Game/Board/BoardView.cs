using KraftForm.Core;
using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>
    /// Draws the play stage like draw() of the HTML5 reference v9.1: tray paper, kraft table, walls, silhouettes with
    /// dashed outlines and glyphs, finished silhouettes with their flash, placed pieces, tray pieces, the hint, the snap
    /// preview and the dragged piece on top. No GameObject per cell: every element is an instanced quad (BoardBatch).
    /// Positions come from <see cref="BoardLayout"/> (CSS px, y down) and are mapped to screen px once per element.
    /// </summary>
    public sealed class BoardView
    {
        const int N = Rules.N;

        readonly BoardBatch _batch;
        BoardPalette _pal;

        // stage frame: screen px of the stage's top-left and px per layout unit
        float _left, _top, _k;

        public BoardBatch Batch => _batch;

        public BoardView(Material material, Camera camera)
        {
            _batch = new BoardBatch(material) { Camera = camera, Layer = camera != null ? camera.gameObject.layer : 0 };
        }

        public void SetPalette(BoardPalette palette)
        {
            _pal = palette;
            if (palette != null) _batch.Crease = palette.Crease;
        }

        /// <summary>Stage frame in screen px: left edge, top edge (y up) and px per layout unit.</summary>
        public void SetFrame(float left, float top, float pxPerUnit)
        {
            _left = left; _top = top; _k = pxPerUnit;
        }

        /// <summary>Layout point to screen px.</summary>
        public Vector2 ToScreen(double x, double y) => new Vector2(_left + (float)x * _k, _top - (float)y * _k);

        void Quad(BoardBatch.Kind kind, double x, double y, double w, double h, Color c, Color c2 = default, double radius = 0, bool raw2 = false)
        {
            float sw = (float)w * _k, sh = (float)h * _k;
            _batch.Add(kind, _left + (float)x * _k, _top - (float)y * _k - sh, sw, sh, c, c2, (float)radius * _k, raw2);
        }

        void SetClip(LayoutRect r)
        {
            float x0 = _left + (float)r.X * _k, x1 = _left + (float)(r.X + r.W) * _k;
            float y1 = _top - (float)r.Y * _k, y0 = _top - (float)(r.Y + r.H) * _k;
            _batch.Clip = new Vector4(x0, y0, x1, y1);
        }

        static Color A(Color c, float a) { c.a *= a; return c; }

        /// <summary>A soft shadow under a rectangle: blur and y offset in layout px.</summary>
        void Shadow(double x, double y, double w, double h, double blur, double offY, float strength = 1)
        {
            Quad(BoardBatch.Kind.Soft, x - blur, y - blur + offY, w + 2 * blur, h + 2 * blur, A(_pal.Shadow, strength), default, blur);
        }

        /// <summary>drawCell(): a folded paper cell with a light triangle, a crease and a small shadow.</summary>
        void Cell(double x, double y, double s, Color fill, float alpha = 1, bool flip = false)
        {
            double g = System.Math.Max(0.5, s * 0.02), x0 = x + g, y0 = y + g, w = s - 2 * g;
            Shadow(x0, y0, w, w, 1.5, 1, alpha);
            var c = A(fill, alpha);
            Quad(flip ? BoardBatch.Kind.FoldFlip : BoardBatch.Kind.Fold, x0, y0, w, w, c, _pal.Light(fill));
        }

        void Piece(int si, int colorIdx, double x, double y, double s, float alpha = 1)
        {
            var sh = Shapes.All[si];
            var fill = _pal.Piece(colorIdx);
            for (int i = 0; i < sh.Count; i++) Cell(x + sh.Xs[i] * s, y + sh.Ys[i] * s, s, fill, alpha, colorIdx % 2 == 1);
        }

        /// <summary>Hint and tutorial marks: a rounded outline around each cell of a shape.</summary>
        void ShapeOutline(int si, double x, double y, double s, Color c)
        {
            var sh = Shapes.All[si];
            var lw = new Color(3 * _k, 0, 0, 0);
            for (int i = 0; i < sh.Count; i++)
                Quad(BoardBatch.Kind.RoundOutline, x + sh.Xs[i] * s + s * 0.1, y + sh.Ys[i] * s + s * 0.1, s * 0.8, s * 0.8, c, lw, s * 0.18, true);
        }

        bool IsHole(LevelSession session, int r, int c, int ti) => r >= 0 && c >= 0 && r < N && c < N && session.At(r, c).Hole == ti;

        /// <summary>Draw one frame. <paramref name="nowMs"/> is real time; <paramref name="doneAtMs"/> when each silhouette was finished; <paramref name="hintT0"/> when the hint was shown.</summary>
        public void Draw(LevelSession session, BoardLayout L, BoardInput input, double nowMs, double[] doneAtMs, double hintT0)
        {
            _batch.Begin();
            if (_pal == null || session.Level == null || !L.Ready) { _batch.End(); return; }
            double s = L.Cell;
            var drag = input.Drag;

            // paper panel behind the tray, with a folded corner
            double ty0 = L.Ty - 6, th = L.H - ty0;
            Shadow(0, ty0, L.W, th - 2, 2, 1);
            Quad(BoardBatch.Kind.Rect, 0, ty0, L.W, th - 2, _pal.Paper);
            Quad(BoardBatch.Kind.Corner, L.W - 14, ty0, 14, 14, _pal.Fold);

            // kraft table under the board
            var table = L.Table;
            Shadow(table.X, table.Y, table.W, table.H, 6, 2);
            Quad(BoardBatch.Kind.Rect, table.X, table.Y, table.W, table.H, _pal.Table);

            SetClip(table);
            var dash = new Color(3.5f * _k, 2.5f * _k, 0, 0);
            for (int r = 0; r < N; r++)
                for (int c = 0; c < N; c++)
                {
                    var v = session.At(r, c);
                    double x = L.Bx + c * s, y = L.Oy + r * s;
                    if (v.Wall)
                    {
                        const double d = 4.2426; // a 3 px square turned 45 degrees
                        Quad(BoardBatch.Kind.Diamond, x + s / 2 - d / 2, y + s / 2 - d / 2, d, d, _pal.Dot);
                        continue;
                    }
                    if (v.Lit)
                    {
                        double age = System.Math.Min(1, (nowMs - doneAtMs[v.Hole]) / 600);
                        Cell(x, y, s, _pal.Targets[v.Hole]);
                        if (age < 1) Quad(BoardBatch.Kind.Rect, x, y, s, s, A(_pal.Flash, (float)(1 - age)));
                        continue;
                    }
                    Quad(BoardBatch.Kind.Rect, x, y, s, s, _pal.Hole);
                    // dashed outline in the silhouette's colour, on its outer edges only (2 px line, 1 px inside)
                    var o = _pal.Outlines[v.Hole];
                    if (!IsHole(session, r - 1, c, v.Hole)) Quad(BoardBatch.Kind.DashH, x, y, s, 2, o, dash, 0, true);
                    if (!IsHole(session, r + 1, c, v.Hole)) Quad(BoardBatch.Kind.DashH, x, y + s - 2, s, 2, o, dash, 0, true);
                    if (!IsHole(session, r, c - 1, v.Hole)) Quad(BoardBatch.Kind.DashV, x, y, 2, s, o, dash, 0, true);
                    if (!IsHole(session, r, c + 1, v.Hole)) Quad(BoardBatch.Kind.DashV, x + s - 2, y, 2, s, o, dash, 0, true);
                    if (v.Pid < 0) Glyph(v.Hole, x + s / 2, y + s / 2, s * 0.13);
                }

            var pieces = session.Pieces;
            for (int i = 0; i < pieces.Length; i++)
            {
                var p = pieces[i];
                if (!p.OnBoard || (drag != null && drag.Value.Pid == i && drag.Value.Lifted)) continue;
                Piece(p.Si, i, L.Bx + p.OnC * s, L.Oy + p.OnR * s, s);
            }
            _batch.Clip = BoardBatch.NoClip;

            // tray
            for (int i = 0; i < pieces.Length && i < L.SlotCount; i++)
            {
                var p = pieces[i];
                if (p.OnBoard || (drag != null && drag.Value.Pid == i)) continue;
                L.SlotOrigin(i, Shapes.All[p.Si], out double ox, out double oy);
                Piece(p.Si, i, ox, oy, L.Tc);
            }

            // hint: the cells where one piece goes, pulsing, and its tray slot
            if (session.HintPending())
            {
                var h = session.Hint.Value;
                var hp = pieces[h.Pid];
                float alpha = (float)(0.45 + 0.35 * System.Math.Sin((nowMs - hintT0) / 160));
                var col = A(_pal.Piece(h.Pid), alpha);
                SetClip(table);
                ShapeOutline(hp.Si, L.Bx + h.C * s, L.Oy + h.R * s, s, col);
                _batch.Clip = BoardBatch.NoClip;
                if (!hp.OnBoard && h.Pid < L.SlotCount)
                {
                    var sh = Shapes.All[hp.Si];
                    L.SlotOrigin(h.Pid, sh, out double ox, out double oy);
                    Quad(BoardBatch.Kind.RoundOutline, ox - 6, oy - 6, sh.W * L.Tc + 12, sh.H * L.Tc + 12, col, new Color(3 * _k, 0, 0, 0), 10, true);
                }
            }

            // snap preview under the dragged piece
            if (input.PreviewSnap(out int sr, out int sc))
            {
                var d = drag.Value;
                var sh = Shapes.All[pieces[d.Pid].Si];
                var col = A(_pal.Piece(d.Pid), 0.35f);
                SetClip(table);
                for (int i = 0; i < sh.Count; i++)
                    Quad(BoardBatch.Kind.RoundFill, L.Bx + (sc + sh.Xs[i]) * s + s * 0.05, L.Oy + (sr + sh.Ys[i]) * s + s * 0.05, s * 0.9, s * 0.9, col, default, s * 0.2);
                _batch.Clip = BoardBatch.NoClip;
            }

            if (drag != null && drag.Value.Moved)
            {
                var d = drag.Value;
                Piece(pieces[d.Pid].Si, d.Pid, d.X - d.Ox, d.Y - d.Oy, s, 0.92f);
            }
            _batch.End();
        }

        /// <summary>Each silhouette also has its own glyph (circle, triangle, square), so it never depends on colour alone.</summary>
        void Glyph(int ti, double cx, double cy, double r)
        {
            var c = A(_pal.Outlines[ti], 0.8f);
            if (ti == 0) Quad(BoardBatch.Kind.Circle, cx - r, cy - r, 2 * r, 2 * r, c);
            else if (ti == 1) Quad(BoardBatch.Kind.Triangle, cx - r * 1.1, cy - r * 1.15, r * 2.2, r * 2.0, c);
            else Quad(BoardBatch.Kind.Rect, cx - r * 0.9, cy - r * 0.9, r * 1.8, r * 1.8, c);
        }
    }
}
