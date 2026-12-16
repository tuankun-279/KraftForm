using System;
using System.Collections.Generic;

namespace KraftForm.Core
{
    /// <summary>
    /// The outline of every picture number, without parts or pieces. Known pictures are used once each and never again;
    /// random shapes fill the other places. A random shape that looks like any earlier picture is thrown away, so shape n
    /// depends on all shapes before it: they are made in order once and kept.
    /// </summary>
    public static class PictureShapes
    {
        public sealed class Shape
        {
            /// <summary>Index in <see cref="PictureMasks.All"/>, or -1 for a random shape.</summary>
            public int Mask = -1;
            /// <summary>One <see cref="CellMask"/> per cell of a <see cref="PictureMasks.Size"/> square.</summary>
            public byte[] Cells;
            public int[] Eyes = new int[0];
            /// <summary>Quarter triangles covered.</summary>
            public int Area;
            internal ulong[] Bits, Mirrored;
        }

        /// <summary>Two outlines that share this much of their joint area count as the same picture to the eye.</summary>
        public const double MaxAlike = 0.75;

        const int N = PictureMasks.Size, Count = N * N, Families = 7;
        const int Tries = 400, SmoothTries = 20;
        const int Cycle = 10;

        static readonly int[] Dr = { -1, 0, 1, 0 }, Dc = { 0, 1, 0, -1 };   // N, E, S, W: the order of the quarters
        static readonly List<Shape> Made = new List<Shape>();
        static int _known, _random;

        /// <summary>The shape of a 1-based picture number.</summary>
        public static Shape Get(int number)
        {
            if (number < 1) throw new ArgumentOutOfRangeException(nameof(number));
            lock (Made)
            {
                while (Made.Count < number) Made.Add(Next(Made.Count + 1));
                return Made[number - 1];
            }
        }

        static Shape Next(int number)
        {
            int at = (number - 1) % Cycle;
            bool random = at == 0 || at == 3 || at == 6 || _known >= PictureMasks.All.Length;
            return random ? Random(number) : Known(_known++);
        }

        static Shape Known(int index)
        {
            var mask = PictureMasks.All[index];
            var cells = new byte[Count];
            var eyes = new List<int>();
            for (int k = 0; k < Count; k++)
            {
                char ch = mask.Rows[k / N][k % N];
                if (ch == 'e') { eyes.Add(k); ch = '#'; }
                cells[k] = CellMask.Parse(ch);
            }
            var s = Of(cells);
            s.Mask = index; s.Eyes = eyes.ToArray();
            return s;
        }

        static Shape Random(int number)
        {
            var rng = new Mulberry32(unchecked((int)Hash.Hash2(number, 0x73686170L + PictureGenerator.Version)));
            int family = _random++ % Families;
            Shape best = null; double bestAlike = 2;
            for (int t = 0; t < Tries; t++)
            {
                // Pictures grow with their number, like the known ones do, up to about the size of the largest.
                int want = number == 1 ? 12 : 22 + Math.Min(number, 90) * 24 / 90 + rng.NextInt(8);
                var cells = new bool[Count];
                Draw(number == 1 ? 1 : t < Tries / 4 ? family : rng.NextInt(Families), cells, want, rng);
                FillDents(cells);
                Centre(cells);
                var masks = Smooth(cells, rng);
                if (masks == null) continue;
                var s = Of(masks);
                if (number > 1 && (s.Area < (want - 6) * 4 || s.Area > 62 * 4)) continue;
                double alike = 0;
                foreach (var o in Made) { alike = Math.Max(alike, Alike(s, o)); if (alike >= bestAlike) break; }
                if (alike >= bestAlike) continue;
                foreach (var o in KnownShapes()) { alike = Math.Max(alike, Alike(s, o)); if (alike >= bestAlike) break; }
                if (alike >= bestAlike) continue;
                best = s; bestAlike = alike;
                if (alike < MaxAlike) break;
            }
            return best;
        }

        static Shape[] _knownShapes;

        static Shape[] KnownShapes()
        {
            if (_knownShapes != null) return _knownShapes;
            var all = new Shape[PictureMasks.All.Length];
            for (int i = 0; i < all.Length; i++) all[i] = Known(i);
            return _knownShapes = all;
        }

        // ---------- likeness ----------

        /// <summary>A shape from one <see cref="CellMask"/> per cell.</summary>
        public static Shape Of(byte[] cells)
        {
            var s = new Shape { Cells = cells, Bits = new ulong[N], Mirrored = new ulong[N] };
            for (int k = 0; k < Count; k++)
            {
                int m = cells[k], c = k % N;
                s.Area += CellMask.Count(m);
                s.Bits[k / N] |= (ulong)m << (c * 4);
                int flipped = (m & (CellMask.N | CellMask.S)) | ((m & CellMask.E) != 0 ? CellMask.W : 0) | ((m & CellMask.W) != 0 ? CellMask.E : 0);
                s.Mirrored[k / N] |= (ulong)flipped << ((N - 1 - c) * 4);
            }
            return s;
        }

        /// <summary>Shared area / joint area (0 to 1) at the best fit: as it is or mirrored, moved by up to one cell.</summary>
        public static double Alike(Shape a, Shape b)
        {
            int most = 0;
            for (int dr = -1; dr <= 1; dr++)
                for (int dc = -1; dc <= 1; dc++)
                    most = Math.Max(most, Math.Max(Shared(a.Bits, b.Bits, dr, dc), Shared(a.Bits, b.Mirrored, dr, dc)));
            return most / (double)(a.Area + b.Area - most);
        }

        static int Shared(ulong[] a, ulong[] b, int dr, int dc)
        {
            int n = 0;
            for (int r = 0; r < N; r++)
            {
                int o = r + dr;
                if (o < 0 || o >= N) continue;
                ulong row = dc < 0 ? b[o] >> 4 : dc > 0 ? b[o] << 4 : b[o];
                n += Bits(a[r] & row);
            }
            return n;
        }

        static int Bits(ulong v)
        {
            v -= v >> 1 & 0x5555555555555555UL;
            v = (v & 0x3333333333333333UL) + (v >> 2 & 0x3333333333333333UL);
            return (int)(unchecked((v + (v >> 4) & 0x0F0F0F0F0F0F0F0FUL) * 0x0101010101010101UL) >> 56);
        }

        // ---------- families of random shapes ----------

        static bool Inside(int r, int c) => r >= 0 && c >= 0 && r < N && c < N;

        static bool Has(bool[] cells, int r, int c) => Inside(r, c) && cells[r * N + c];

        static void Draw(int family, bool[] cells, int want, Mulberry32 rng)
        {
            switch (family)
            {
                case 0: Grow(cells, want, rng, N, N, false, false); break;
                case 1: Grow(cells, want, rng, N, N, true, false); break;
                case 2: Grow(cells, want, rng, N, N, true, true); break;
                case 3: Ring(cells, rng); break;
                case 4: Stack(cells, rng); break;
                case 5:
                    bool tall = rng.Next() < 0.5;
                    Grow(cells, want, rng, tall ? N : 5, tall ? 5 : N, rng.Next() < 0.5, false);
                    break;
                default: Arms(cells, rng); break;
            }
        }

        /// <summary>A shape grown cell by cell inside a box, mirrored left-right or both ways if asked.</summary>
        static void Grow(bool[] cells, int want, Mulberry32 rng, int rows, int cols, bool mirror, bool both)
        {
            var list = new List<int>();
            void One(int r, int c) { if (!cells[r * N + c]) { cells[r * N + c] = true; list.Add(r * N + c); } }
            void Add(int r, int c)
            {
                One(r, c);
                if (mirror) One(r, cols - 1 - c);
                if (both) One(rows - 1 - r, c);
                if (mirror && both) One(rows - 1 - r, cols - 1 - c);
            }
            Add(rows / 2, cols / 2);
            want = Math.Min(want, rows * cols * 4 / 5);
            for (int guard = 0; list.Count < want && guard < 5000; guard++)
            {
                int k = list[rng.NextInt(list.Count)], d = rng.NextInt(4);
                int r = k / N + Dr[d], c = k % N + Dc[d];
                if (r >= 0 && c >= 0 && r < rows && c < cols) Add(r, c);
            }
        }

        static void Box(bool[] cells, int r0, int c0, int h, int w, bool on)
        {
            for (int r = r0; r < r0 + h; r++) for (int c = c0; c < c0 + w; c++) if (Inside(r, c)) cells[r * N + c] = on;
        }

        /// <summary>A frame with a hole, an arch when the hole reaches the bottom, or a "C" when it reaches a side.</summary>
        static void Ring(bool[] cells, Mulberry32 rng)
        {
            int h = 6 + rng.NextInt(5), w = 6 + rng.NextInt(5);
            int top = 2 + rng.NextInt(2), left = 2 + rng.NextInt(2), hh = Math.Max(2, h - top - 2), hw = Math.Max(2, w - left - 2);
            Box(cells, 0, 0, h, w, true);
            if (rng.Next() < 0.5) cells[0] = cells[w - 1] = false;
            if (rng.Next() < 0.5) cells[(h - 1) * N] = cells[(h - 1) * N + w - 1] = false;
            int open = rng.NextInt(3);
            Box(cells, top, left, open == 1 ? N : hh, open == 2 ? N : hw, false);
        }

        /// <summary>Three to five blocks on top of each other, centred or shifted.</summary>
        static void Stack(bool[] cells, Mulberry32 rng)
        {
            int c = N / 2, w = 0;
            bool centred = rng.Next() < 0.5;
            for (int r = 0; r < N - 1;)
            {
                int h = 1 + rng.NextInt(3), nw = 2 + rng.NextInt(centred ? 4 : 6);
                if (centred) nw *= 2;
                int nc = centred ? (N - nw) / 2 : r == 0 ? rng.NextInt(N - nw + 1) : c - nw + 2 + rng.NextInt(w + nw - 3);
                nc = Math.Max(0, Math.Min(N - nw, nc));
                Box(cells, r, nc, h, nw, true);
                c = nc; w = nw; r += h;
                if (r >= 6 && rng.Next() < 0.4) break;
            }
        }

        /// <summary>A core with arms that may end in a wider hand, the same on both sides.</summary>
        static void Arms(bool[] cells, Mulberry32 rng)
        {
            int core = 4 + 2 * rng.NextInt(2), r0 = (N - core) / 2;
            Box(cells, r0, r0, core, core, true);
            int up = rng.NextInt(r0 + 1), down = rng.NextInt(r0 + 1), side = 1 + rng.NextInt(r0), at = r0 + rng.NextInt(core - 1);
            int wide = 2 + 2 * rng.NextInt(2), foot = 2 * (1 + rng.NextInt(3));
            Box(cells, r0 - up, (N - wide) / 2, up, wide, true);
            Box(cells, at, r0 - side, 2, side, true);
            Box(cells, at, r0 + core, 2, side, true);
            if (rng.Next() < 0.5)
            {
                int hand = rng.Next() < 0.5 ? -1 : 2;
                Box(cells, at + hand, r0 - side, 1, 1, true);
                Box(cells, at + hand, r0 + core + side - 1, 1, 1, true);
            }
            if (rng.Next() < 0.5) Box(cells, r0 + core, (N - foot) / 2, down, foot, true);
            else { Box(cells, r0 + core, r0, down, 2, true); Box(cells, r0 + core, r0 + core - 2, down, 2, true); }
        }

        static void FillDents(bool[] cells)
        {
            for (int k = 0; k < Count; k++)
            {
                if (cells[k]) continue;
                int near = 0;
                for (int d = 0; d < 4; d++) if (Has(cells, k / N + Dr[d], k % N + Dc[d])) near++;
                if (near >= 3) cells[k] = true;
            }
        }

        static void Centre(bool[] cells)
        {
            int r0 = N, r1 = 0, c0 = N, c1 = 0;
            for (int k = 0; k < Count; k++)
            {
                if (!cells[k]) continue;
                r0 = Math.Min(r0, k / N); r1 = Math.Max(r1, k / N);
                c0 = Math.Min(c0, k % N); c1 = Math.Max(c1, k % N);
            }
            int dr = (N - 1 - r1 - r0) / 2, dc = (N - 1 - c1 - c0) / 2;
            var from = (bool[])cells.Clone();
            for (int k = 0; k < Count; k++) cells[k] = Has(from, k / N - dr, k % N - dc);
        }

        /// <summary>Stair corners become diagonals: some outer corners are cut, some inner ones filled with a half cell. Null when the shape falls apart.</summary>
        static byte[] Smooth(bool[] cells, Mulberry32 rng)
        {
            for (int t = 0; t < SmoothTries; t++)
            {
                var masks = new byte[Count];
                for (int k = 0; k < Count; k++)
                {
                    if (!cells[k]) continue;
                    masks[k] = CellMask.Full;
                    int near = Near(cells, k);
                    if (IsHalf(near) && rng.Next() < 0.75) masks[k] = (byte)near;
                }
                for (int k = 0; k < Count; k++)
                {
                    if (cells[k]) continue;
                    int near = Near(cells, k);
                    if (!IsHalf(near) || rng.Next() >= 0.5) continue;
                    bool touches = true;   // both neighbours must still reach the shared edge
                    for (int d = 0; d < 4; d++)
                        if ((near >> d & 1) != 0 && (masks[(k / N + Dr[d]) * N + k % N + Dc[d]] >> ((d + 2) & 3) & 1) == 0) touches = false;
                    if (touches) masks[k] = (byte)near;
                }
                if (Connected(masks)) return masks;
            }
            return null;
        }

        /// <summary>The sides with a neighbour, as mask bits.</summary>
        static int Near(bool[] cells, int k)
        {
            int m = 0;
            for (int d = 0; d < 4; d++) if (Has(cells, k / N + Dr[d], k % N + Dc[d])) m |= 1 << d;
            return m;
        }

        static bool IsHalf(int mask) => mask != CellMask.Full && CellMask.IsValid(mask);

        static bool Connected(byte[] masks)
        {
            int total = 0, first = -1;
            for (int k = 0; k < Count; k++) if (masks[k] != 0) { total++; if (first < 0) first = k; }
            if (total == 0) return false;
            var seen = new bool[Count];
            var todo = new Stack<int>();
            seen[first] = true; todo.Push(first);
            int found = 0;
            while (todo.Count > 0)
            {
                int k = todo.Pop(); found++;
                for (int d = 0; d < 4; d++)
                {
                    int r = k / N + Dr[d], c = k % N + Dc[d], o = r * N + c;
                    if (!Inside(r, c) || seen[o] || !CellMask.Touch(masks[k], masks[o], d)) continue;
                    seen[o] = true; todo.Push(o);
                }
            }
            return found == total;
        }
    }
}
