using System;

namespace KraftForm.Core
{
    /// <summary>
    /// The tiles of the screen transition (owner pick "E, triangle tiles", 2026-12-07): a <see cref="Cols"/> x
    /// <see cref="Rows"/> grid over a rectangle, each cell split on one diagonal, the diagonal alternating per cell like
    /// a checkerboard, so <see cref="Count"/> triangles. For each triangle: its three corners, its centroid, the unit
    /// direction of its cell's diagonal and the cell's centre (the tile flips around that diagonal line and scales about
    /// that point), and its start delay, which grows with the distance from the wave origin to the centroid through the
    /// pacing curve. Coordinates are y-up. Pure C#, no allocation after construction.
    /// </summary>
    public sealed class TriangleTiles
    {
        public const int Cols = 8, Rows = 14, Count = Cols * Rows * 2;
        /// <summary>The farthest tile starts this long after the nearest (ms, already at the 0.75x speed).</summary>
        public const float SpreadMs = 373f;

        /// <summary>Corner k of triangle i is (Vx[i*3+k], Vy[i*3+k]).</summary>
        public readonly float[] Vx = new float[Count * 3], Vy = new float[Count * 3];
        public readonly float[] Cx = new float[Count], Cy = new float[Count];
        /// <summary>Unit direction of the diagonal the triangle shares with its cell neighbour.</summary>
        public readonly float[] Ax = new float[Count], Ay = new float[Count];
        /// <summary>The cell's centre: the middle of the diagonal, the pivot of the flip and the scale.</summary>
        public readonly float[] Px = new float[Count], Py = new float[Count];
        /// <summary>Start delay of each triangle in ms, 0..<see cref="SpreadMs"/>.</summary>
        public readonly float[] DelayMs = new float[Count];

        public float X { get; private set; }
        public float Y { get; private set; }
        public float W { get; private set; }
        public float H { get; private set; }

        /// <summary>Cut the rectangle (x, y, w, h) into triangles.</summary>
        public void Layout(float x, float y, float w, float h)
        {
            X = x; Y = y; W = w; H = h;
            float cw = w / Cols, ch = h / Rows;
            float len = (float)Math.Sqrt(cw * cw + ch * ch);
            int i = 0;
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                {
                    float x0 = x + c * cw, x1 = x0 + cw, y0 = y + r * ch, y1 = y0 + ch;
                    if (((r + c) & 1) == 0)
                    {
                        // diagonal from (x0,y0) to (x1,y1)
                        Tri(i++, x0, y0, x1, y0, x1, y1, cw / len, ch / len);
                        Tri(i++, x0, y0, x1, y1, x0, y1, cw / len, ch / len);
                    }
                    else
                    {
                        // diagonal from (x0,y1) to (x1,y0)
                        Tri(i++, x0, y0, x1, y0, x0, y1, cw / len, -ch / len);
                        Tri(i++, x1, y0, x1, y1, x0, y1, cw / len, -ch / len);
                    }
                }
        }

        void Tri(int i, float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy)
        {
            int k = i * 3;
            Vx[k] = ax; Vy[k] = ay; Vx[k + 1] = bx; Vy[k + 1] = by; Vx[k + 2] = cx; Vy[k + 2] = cy;
            Cx[i] = (ax + bx + cx) / 3f; Cy[i] = (ay + by + cy) / 3f;
            Ax[i] = dx; Ay[i] = dy;
            // the diagonal is the long side: its middle is the middle of the side opposite the right angle
            float d0 = (ax - bx) * (ax - bx) + (ay - by) * (ay - by), d1 = (bx - cx) * (bx - cx) + (by - cy) * (by - cy), d2 = (cx - ax) * (cx - ax) + (cy - ay) * (cy - ay);
            if (d0 >= d1 && d0 >= d2) { Px[i] = (ax + bx) / 2; Py[i] = (ay + by) / 2; }
            else if (d1 >= d2) { Px[i] = (bx + cx) / 2; Py[i] = (by + cy) / 2; }
            else { Px[i] = (cx + ax) / 2; Py[i] = (cy + ay) / 2; }
        }

        /// <summary>
        /// Delays for a wave from (ox, oy): pacing(distance to the centroid / the largest such distance) x
        /// <paramref name="spreadMs"/>.
        /// </summary>
        public void SetOrigin(float ox, float oy, float spreadMs = SpreadMs) => SetOrigin(ox, oy, spreadMs, CubicBezierEase.Pacing);

        public void SetOrigin(float ox, float oy, float spreadMs, CubicBezierEase pacing)
        {
            float max = 0;
            for (int i = 0; i < Count; i++)
            {
                float d = Dist(i, ox, oy);
                DelayMs[i] = d;
                if (d > max) max = d;
            }
            for (int i = 0; i < Count; i++)
                DelayMs[i] = max <= 0 ? 0 : pacing.Eval(DelayMs[i] / max) * spreadMs;
        }

        float Dist(int i, float ox, float oy)
        {
            float dx = Cx[i] - ox, dy = Cy[i] - oy;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>Signed area of triangle i (positive when its corners run counter-clockwise).</summary>
        public float Area(int i)
        {
            int k = i * 3;
            return 0.5f * ((Vx[k + 1] - Vx[k]) * (Vy[k + 2] - Vy[k]) - (Vx[k + 2] - Vx[k]) * (Vy[k + 1] - Vy[k]));
        }
    }
}
