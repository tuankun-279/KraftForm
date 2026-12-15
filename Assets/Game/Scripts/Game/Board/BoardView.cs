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
        readonly PieceMotion _motion = new PieceMotion();
        BoardPalette _pal;

        // stage frame: screen px of the stage's top-left and px per layout unit
        float _left, _top, _k;

        public BoardBatch Batch => _batch;
        /// <summary>Pieces on their way (picked up, dropped, sent back).</summary>
        public PieceMotion Motion => _motion;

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

        /// <summary>A held or moving piece, with a stronger shadow the higher it is lifted (all shadows first, so no cell darkens its neighbour).</summary>
        void FloatingPiece(int si, int pid)
        {
            var m = _motion.At(pid);
            float lift = (float)m.Lift;
            if (lift > 0)
            {
                var sh = Shapes.All[si];
                for (int i = 0; i < sh.Count; i++)
                    Shadow(m.X + sh.Xs[i] * m.S, m.Y + sh.Ys[i] * m.S, m.S, m.S, m.S * DragFeel.ShadowBlur, m.S * DragFeel.ShadowOffset, DragFeel.ShadowStrength * lift);
            }
            Piece(si, pid, m.X, m.Y, m.S, 1 - (1 - DragFeel.HeldAlpha) * lift);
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

        /// <summary>What the text-free level-1 guide shows this frame (<see cref="TutorialGuide"/>). Default: nothing.</summary>
        public struct Guide
        {
            public bool On;
            /// <summary>0: hand glides <see cref="Target"/>; 1: outline pulses on it; 2: <see cref="Returned"/> fly back (drawn by <see cref="PieceMotion"/>), then the hand glides <see cref="Target"/>.</summary>
            public int Step;
            public Placement Target;
            /// <summary>Real time (ms) the step began.</summary>
            public double StepAtMs;
            public double FlyMs;
            /// <summary>Where the pieces of the finished shape were (step 2 flies them from there to the tray).</summary>
            public Placement[] Returned;

            public bool Flying(double nowMs) => On && Step == 2 && Returned != null && nowMs - StepAtMs < FlyMs;

            public bool IsReturned(int pid)
            {
                if (Returned == null) return false;
                for (int i = 0; i < Returned.Length; i++) if (Returned[i].Pid == pid) return true;
                return false;
            }
        }

        /// <summary>Draw one frame. <paramref name="nowMs"/> is real time; <paramref name="doneAtMs"/> when each silhouette was finished; <paramref name="hintT0"/> when the hint was shown.</summary>
        public void Draw(LevelSession session, BoardLayout L, BoardInput input, double nowMs, double[] doneAtMs, double hintT0, Guide guide = default)
        {
            _batch.Begin();
            if (_pal == null || session.Level == null || !L.Ready) { _batch.End(); return; }
            double s = L.Cell;
            var drag = input.Drag;
            _motion.Update(session, L, drag, nowMs, guide);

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
                if (!p.OnBoard || !_motion.AtRest(i)) continue;
                Piece(p.Si, i, L.Bx + p.OnC * s, L.Oy + p.OnR * s, s);
            }
            _batch.Clip = BoardBatch.NoClip;

            // tray
            for (int i = 0; i < pieces.Length && i < L.SlotCount; i++)
            {
                var p = pieces[i];
                if (p.OnBoard || !_motion.AtRest(i)) continue;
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

            if (guide.On) DrawGuide(session, L, guide, nowMs, table);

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

            // pieces on their way, then the held one on top of everything
            int held = _motion.HeldPid;
            for (int i = 0; i < pieces.Length; i++)
                if (i != held && !_motion.AtRest(i)) FloatingPiece(pieces[i].Si, i);
            if (held >= 0) FloatingPiece(pieces[held].Si, held);
            _batch.End();
        }

        /// <summary>The text-free level-1 guide: only the existing outline, hand and pieces, moved and faded.</summary>
        void DrawGuide(LevelSession session, BoardLayout L, Guide g, double nowMs, LayoutRect table)
        {
            double s = L.Cell;
            if (g.Step == 0) { Tutorial(session, L, g.Target, nowMs, table); return; }
            if (g.Step == 1)
            {
                // pulse the outline around the remaining piece and its empty cells (no hand)
                var p = session.Pieces[g.Target.Pid];
                var sh = Shapes.All[p.Si];
                var col = A(_pal.Piece(g.Target.Pid), (float)(0.45 + 0.4 * System.Math.Sin((nowMs - g.StepAtMs) / 140)));
                var lw = new Color(3 * _k, 0, 0, 0);
                SetClip(table);
                ShapeOutline(p.Si, L.Bx + g.Target.C * s, L.Oy + g.Target.R * s, s, col);
                if (p.OnBoard) ShapeOutline(p.Si, L.Bx + p.OnC * s, L.Oy + p.OnR * s, s, col);
                _batch.Clip = BoardBatch.NoClip;
                if (!p.OnBoard && g.Target.Pid < L.SlotCount)
                {
                    L.SlotOrigin(g.Target.Pid, sh, out double ox, out double oy);
                    Quad(BoardBatch.Kind.RoundOutline, ox - 6, oy - 6, sh.W * L.Tc + 12, sh.H * L.Tc + 12, col, lw, 10, true);
                }
                return;
            }
            double since = nowMs - g.StepAtMs;
            if (since < g.FlyMs && g.Returned != null) return;   // the pieces of the finished shape fly back first
            // then the hand drags one of them to the second shape (its cycle starts when the flight ends)
            Tutorial(session, L, g.Target, since - g.FlyMs, table);
        }

        /// <summary>
        /// The level-1 guide hand (tutorial hand of the reference): outline the cells, then a faded piece glides from its
        /// slot (or board spot) to them every 2 s with a hand on it.
        /// </summary>
        void Tutorial(LevelSession session, BoardLayout L, Placement ts, double nowMs, LayoutRect table)
        {
            double s = L.Cell;
            var p = session.Pieces[ts.Pid];
            var sh = Shapes.All[p.Si];
            var col = A(_pal.Piece(ts.Pid), (float)(0.5 + 0.3 * System.Math.Sin(nowMs / 160)));
            SetClip(table);
            ShapeOutline(p.Si, L.Bx + ts.C * s, L.Oy + ts.R * s, s, col);
            _batch.Clip = BoardBatch.NoClip;
            double fx, fy, fk;
            if (p.OnBoard) { fx = L.Bx + p.OnC * s; fy = L.Oy + p.OnR * s; fk = s; }
            else { L.SlotOrigin(ts.Pid, sh, out fx, out fy); fk = L.Tc; }
            double tx = L.Bx + ts.C * s, ty = L.Oy + ts.R * s;
            double t = (nowMs % 2000) / 2000, m = System.Math.Min(1, System.Math.Max(0, (t - 0.15) / 0.6)), e = m * m * (3 - 2 * m);
            double gx = fx + (tx - fx) * e, gy = fy + (ty - fy) * e, gk = fk + (s - fk) * e;
            float fade = (float)(t > 0.85 ? 1 - (t - 0.85) / 0.15 : 1);
            Piece(p.Si, ts.Pid, gx, gy, gk, 0.45f * fade);
            // fingertip on the piece centre; the hand leans 0.35 rad
            double hx = gx + gk * sh.W * 0.5, hy = gy + gk * sh.H * 0.5 + 6;
            var pivot = ToScreen(hx, hy);
            const float lean = 20.05f;   // canvas rotate(-0.35) with y down = counter-clockwise on screen
            var paper = A(_pal.Paper, fade);
            var ink = A(_pal.Ink, fade);
            var lw = new Color(2 * _k, 0, 0, 0);
            HandPart(hx - 6, hy, 12, 22, 6, paper, ink, lw, pivot, lean);       // finger
            HandPart(hx - 12, hy + 16, 26, 22, 8, paper, ink, lw, pivot, lean); // palm
            double ring = 9 + 5 * (t < 0.15 ? t / 0.15 : 1);
            var ringCol = A(_pal.Ink, 0.35f * fade);
            float rr = (float)ring * _k, rx = pivot.x - rr, ry = pivot.y - rr;
            _batch.Add(BoardBatch.Kind.RoundOutline, rx, ry, 2 * rr, 2 * rr, ringCol, lw, rr, true);
        }

        void HandPart(double x, double y, double w, double h, double r, Color fill, Color line, Color lw, Vector2 pivot, float degrees)
        {
            float sw = (float)w * _k, shh = (float)h * _k;
            float wx = _left + (float)x * _k, wy = _top - (float)y * _k - shh;
            _batch.AddRotated(BoardBatch.Kind.RoundFill, wx, wy, sw, shh, fill, default, (float)r * _k, false, pivot.x, pivot.y, degrees);
            _batch.AddRotated(BoardBatch.Kind.RoundOutline, wx, wy, sw, shh, line, lw, (float)r * _k, true, pivot.x, pivot.y, degrees);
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
