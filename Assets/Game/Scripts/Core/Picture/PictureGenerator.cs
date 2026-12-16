using System;
using System.Collections.Generic;

namespace KraftForm.Core
{
    /// <summary>
    /// Makes picture number n by itself: a coarse mask or a random shape, stair corners turned into diagonals, a split into
    /// coloured parts, and each part cut into pieces. A cut is kept only when <see cref="PictureSolver"/> finds exactly one
    /// solution. The same number and version always give the same picture. It allocates, so build a picture while loading.
    /// </summary>
    public static class PictureGenerator
    {
        /// <summary>Raise it when any change here or in <see cref="PictureMasks"/> alters a picture.</summary>
        public const int Version = 1;

        public const int MinParts = 2, MaxParts = 5;
        /// <summary>Piece limits in quarter triangles (2.5 to 5 cells) and in cells per side.</summary>
        public const int MinPieceArea = 10, MaxPieceArea = 20, MaxPieceSide = 4;

        const int N = PictureMasks.Size, Cells = N * N, Q = CellMask.Quarters;
        const int PictureTries = 400, PlainAfter = 200, CutTries = 60, SmoothTries = 20;
        /// <summary>Known pictures and random shapes alternate; no known picture comes twice within one cycle.</summary>
        const int Cycle = 10;

        static readonly int[] Dr = { -1, 0, 1, 0 }, Dc = { 0, 1, 0, -1 };   // N, E, S, W: the order of the quarters

        /// <summary>Picture <paramref name="number"/> (1-based). Number 1 teaches: one part, 3-4 pieces, one shared cell.</summary>
        public static PicturePuzzle Build(int number)
        {
            if (number < 1) throw new ArgumentOutOfRangeException(nameof(number));
            var rng = new Mulberry32(unchecked((int)Hash.Hash2(number, 0x70696300L + Version)));
            int mask = MaskOf(number);
            for (int t = 0; t < PictureTries; t++)
            {
                var p = Try(number, mask, rng, t < PlainAfter ? 0.25 : 0.08);
                if (p != null) return p;
            }
            return Fallback(number);
        }

        /// <summary>The index in <see cref="PictureMasks.All"/> for a picture number, or -1 for a random shape.</summary>
        public static int MaskOf(int number)
        {
            int at = (number - 1) % Cycle;
            if (at % 2 == 0) return -1;
            var order = new List<int>();
            for (int i = 0; i < PictureMasks.All.Length; i++) order.Add(i);
            Hash.ShuffleInPlace(order, new Mulberry32(unchecked((int)Hash.Hash2((number - 1) / Cycle, 0x6d61736bL + Version))));
            return order[at / 2 % order.Count];
        }

        static PicturePuzzle Try(int number, int maskIndex, Mulberry32 rng, double splitChance)
        {
            bool teach = number == 1;
            var cells = new bool[Cells];
            var eyes = new List<int>();
            if (maskIndex >= 0) ReadMask(PictureMasks.All[maskIndex], cells, eyes);
            else Blob(cells, teach ? 12 : number < Cycle ? 24 + rng.NextInt(8) : 30 + rng.NextInt(16), rng);

            var masks = Smooth(cells, eyes, rng);
            if (masks == null) return null;
            int area = 0;
            foreach (byte m in masks) area += CellMask.Count(m);

            int count = teach ? 1 : Math.Max(MinParts, Math.Min(MaxParts, (int)Math.Round(area / (double)(Q * 13), MidpointRounding.AwayFromZero)));
            var owner = Split(masks, count, rng);
            if (owner == null) return null;

            var order = PartOrder(masks, owner, count);
            var parts = new PictureLevel[count];
            for (int i = 0; i < count; i++)
            {
                parts[i] = Cut("p" + Version + "-" + number + "-" + (i + 1), masks, owner, order[i], splitChance, rng, teach);
                if (parts[i] == null) return null;
            }
            return new PicturePuzzle
            {
                Number = number, GeneratorVersion = Version, MaskIndex = maskIndex, Rows = N, Cols = N, Parts = parts,
                PartColours = Colour(masks, owner, order, maskIndex, rng), EyeCells = eyes.ToArray(),
            };
        }

        // ---------- shape ----------

        static bool Inside(int r, int c) => r >= 0 && c >= 0 && r < N && c < N;

        static bool Has(bool[] cells, int r, int c) => Inside(r, c) && cells[r * N + c];

        static void ReadMask(PictureMasks.Mask mask, bool[] cells, List<int> eyes)
        {
            for (int k = 0; k < Cells; k++)
            {
                char ch = mask.Rows[k / N][k % N];
                cells[k] = ch != '.';
                if (ch == 'e') eyes.Add(k);
            }
        }

        /// <summary>A random connected shape of about <paramref name="want"/> cells, often mirrored, without deep dents.</summary>
        static void Blob(bool[] cells, int want, Mulberry32 rng)
        {
            bool mirror = rng.Next() < 0.6;
            var list = new List<int>();
            void Add(int r, int c)
            {
                if (!cells[r * N + c]) { cells[r * N + c] = true; list.Add(r * N + c); }
                int m = r * N + N - 1 - c;
                if (mirror && !cells[m]) { cells[m] = true; list.Add(m); }
            }
            Add(N / 2 - rng.NextInt(2), mirror ? N / 2 : N / 2 - rng.NextInt(2));
            for (int guard = 0; list.Count < want && guard < 5000; guard++)
            {
                int k = list[rng.NextInt(list.Count)], d = rng.NextInt(4);
                int r = k / N + Dr[d], c = k % N + Dc[d];
                if (Inside(r, c)) Add(r, c);
            }
            for (int k = 0; k < Cells; k++)
            {
                if (cells[k]) continue;
                int near = 0;
                for (int d = 0; d < 4; d++) if (Has(cells, k / N + Dr[d], k % N + Dc[d])) near++;
                if (near >= 3) cells[k] = true;
            }
            Centre(cells);
        }

        static void Centre(bool[] cells)
        {
            int r0 = N, r1 = 0, c0 = N, c1 = 0;
            for (int k = 0; k < Cells; k++)
            {
                if (!cells[k]) continue;
                r0 = Math.Min(r0, k / N); r1 = Math.Max(r1, k / N);
                c0 = Math.Min(c0, k % N); c1 = Math.Max(c1, k % N);
            }
            int dr = (N - 1 - r1 - r0) / 2, dc = (N - 1 - c1 - c0) / 2;
            var from = (bool[])cells.Clone();
            for (int k = 0; k < Cells; k++) cells[k] = Has(from, k / N - dr, k % N - dc);
        }

        /// <summary>Stair corners become diagonals: some outer corners are cut, some inner ones filled with a half cell. Null when the shape falls apart.</summary>
        static byte[] Smooth(bool[] cells, List<int> eyes, Mulberry32 rng)
        {
            for (int t = 0; t < SmoothTries; t++)
            {
                var masks = new byte[Cells];
                for (int k = 0; k < Cells; k++)
                {
                    if (!cells[k]) continue;
                    masks[k] = CellMask.Full;
                    int near = Near(cells, k);
                    if (!eyes.Contains(k) && IsHalf(near) && rng.Next() < 0.75) masks[k] = (byte)near;
                }
                for (int k = 0; k < Cells; k++)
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

        /// <summary>Two neighbouring cells touch when both cover the quarter at their shared edge.</summary>
        static bool Touch(int maskA, int maskB, int dir) => (maskA >> dir & 1) != 0 && (maskB >> ((dir + 2) & 3) & 1) != 0;

        static bool Connected(byte[] masks)
        {
            int total = 0, first = -1;
            for (int k = 0; k < Cells; k++) if (masks[k] != 0) { total++; if (first < 0) first = k; }
            if (total == 0) return false;
            var seen = new bool[Cells];
            var todo = new Stack<int>();
            seen[first] = true; todo.Push(first);
            int found = 0;
            while (todo.Count > 0)
            {
                int k = todo.Pop(); found++;
                for (int d = 0; d < 4; d++)
                {
                    int r = k / N + Dr[d], c = k % N + Dc[d], o = r * N + c;
                    if (!Inside(r, c) || seen[o] || !Touch(masks[k], masks[o], d)) continue;
                    seen[o] = true; todo.Push(o);
                }
            }
            return found == total;
        }

        // ---------- parts ----------

        /// <summary>Grows parts of similar size from seeds that are far apart: the part of every cell (-1 = empty), or null when one cannot be reached.</summary>
        static int[] Split(byte[] masks, int count, Mulberry32 rng)
        {
            var all = new List<int>();
            var owner = new int[Cells];
            for (int k = 0; k < Cells; k++) { owner[k] = -1; if (masks[k] != 0) all.Add(k); }
            var seeds = new List<int> { all[rng.NextInt(all.Count)] };
            while (seeds.Count < count)
            {
                int best = -1; double far = -1;
                foreach (int k in all)
                {
                    double d = double.MaxValue;
                    foreach (int s in seeds) d = Math.Min(d, Math.Abs(k / N - s / N) + Math.Abs(k % N - s % N));
                    d += rng.Next() * 0.5;
                    if (d > far && !seeds.Contains(k)) { far = d; best = k; }
                }
                seeds.Add(best);
            }
            var size = new int[count];
            for (int i = 0; i < count; i++) { owner[seeds[i]] = i; size[i] = CellMask.Count(masks[seeds[i]]); }
            var open = new List<int>();
            for (int left = all.Count - count; left > 0; left--)
            {
                int part = -1;
                var tried = new bool[count];
                for (int n = 0; n < count && part < 0; n++)   // the smallest part that can still grow
                {
                    int small = -1;
                    for (int i = 0; i < count; i++) if (!tried[i] && (small < 0 || size[i] < size[small])) small = i;
                    tried[small] = true;
                    open.Clear();
                    foreach (int k in all) if (owner[k] < 0 && TouchesPart(masks, owner, k, small)) open.Add(k);
                    if (open.Count > 0) part = small;
                }
                if (part < 0) return null;
                int pick = open[rng.NextInt(open.Count)];
                owner[pick] = part; size[part] += CellMask.Count(masks[pick]);
            }
            return owner;
        }

        static bool TouchesPart(byte[] masks, int[] owner, int k, int part)
        {
            for (int d = 0; d < 4; d++)
            {
                int r = k / N + Dr[d], c = k % N + Dc[d];
                if (Inside(r, c) && owner[r * N + c] == part && Touch(masks[k], masks[r * N + c], d)) return true;
            }
            return false;
        }

        static bool PartsTouch(byte[] masks, int[] owner, int a, int b)
        {
            for (int k = 0; k < Cells; k++) if (owner[k] == a && TouchesPart(masks, owner, k, b)) return true;
            return false;
        }

        /// <summary>Every part after the first touches one that is already done, so the picture grows.</summary>
        static List<int> PartOrder(byte[] masks, int[] owner, int count)
        {
            var order = new List<int> { 0 };
            while (order.Count < count)   // ends: the picture is connected, so some open part always touches a done one
                for (int i = 1; i < count; i++)
                {
                    if (order.Contains(i)) continue;
                    bool next = false;
                    foreach (int done in order) next |= PartsTouch(masks, owner, i, done);
                    if (next) { order.Add(i); break; }
                }
            return order;
        }

        /// <summary>The picture's own colours first; a part never gets the colour of a part it touches.</summary>
        static int[] Colour(byte[] masks, int[] owner, List<int> order, int maskIndex, Mulberry32 rng)
        {
            var palette = new List<int>();
            for (int i = 0; i < PictureMasks.Colours; i++) palette.Add(i);
            Hash.ShuffleInPlace(palette, rng);
            int wanted = 4;
            if (maskIndex >= 0)
            {
                var own = PictureMasks.All[maskIndex].Palette;
                palette.RemoveAll(c => Array.IndexOf(own, c) >= 0);
                palette.InsertRange(0, own);
                wanted = own.Length;
            }
            var colours = new int[order.Count];
            for (int i = 0; i < colours.Length; i++)
                for (int n = 0; n < palette.Count; n++)
                {
                    int c = n < wanted ? palette[(i + n) % wanted] : palette[n];
                    bool clash = false;
                    for (int j = 0; j < i; j++) clash |= colours[j] == c && PartsTouch(masks, owner, order[i], order[j]);
                    if (clash) continue;
                    colours[i] = c;
                    break;
                }
            return colours;
        }

        // ---------- pieces ----------

        /// <summary>A part cut into pieces with exactly one solution, or null.</summary>
        static PictureLevel Cut(string id, byte[] masks, int[] owner, int part, double splitChance, Mulberry32 rng, bool teach)
        {
            var rows = new string[N];
            for (int r = 0; r < N; r++)
            {
                var row = new char[N];
                for (int c = 0; c < N; c++) row[c] = owner[r * N + c] == part ? CellMask.ToChar(masks[r * N + c]) : '.';
                rows[r] = new string(row);
            }
            for (int t = 0; t < CutTries; t++)
            {
                var pieces = Pieces(masks, owner, part, splitChance, rng);
                if (pieces == null || (teach && (pieces.Length < 3 || pieces.Length > 4 || SharedCells(pieces) != 1))) continue;
                var level = new PictureLevel(id, rows, pieces);
                if (PictureSolver.Count(level) == 1) return level;
            }
            return null;
        }

        static int SharedCells(PicturePiece[] pieces)
        {
            var seen = new HashSet<int>();
            int shared = 0;
            foreach (var p in pieces)
                for (int i = 0; i < p.Count; i++) if (!seen.Add((p.SolR + p.Ys[i]) * N + p.SolC + p.Xs[i])) shared++;
            return shared;
        }

        /// <summary>One random cut along cell edges and diagonals, within the piece limits, or null.</summary>
        static PicturePiece[] Pieces(byte[] masks, int[] owner, int part, double splitChance, Mulberry32 rng)
        {
            // Units: whole cells, outline halves, and the two halves of a cell that is cut along a diagonal.
            var cell = new List<int>(); var mask = new List<byte>();
            for (int k = 0; k < Cells; k++)
            {
                if (owner[k] != part) continue;
                if (masks[k] == CellMask.Full && rng.Next() < splitChance)
                {
                    bool falling = rng.Next() < 0.5;
                    cell.Add(k); mask.Add(falling ? CellMask.TopRight : CellMask.TopLeft);
                    cell.Add(k); mask.Add(falling ? CellMask.BottomLeft : CellMask.BottomRight);
                }
                else { cell.Add(k); mask.Add(masks[k]); }
            }
            int n = cell.Count;
            var near = new List<int>[n];
            for (int i = 0; i < n; i++)
            {
                near[i] = new List<int>();
                for (int j = 0; j < n; j++) if (j != i && UnitsTouch(cell[i], mask[i], cell[j], mask[j])) near[i].Add(j);
            }

            var of = new int[n];
            for (int i = 0; i < n; i++) of[i] = -1;
            var pieces = new List<List<int>>();
            var open = new List<int>();
            while (true)
            {
                int start = -1, fewest = int.MaxValue;   // dead ends first, so few scraps are left over
                for (int i = 0; i < n; i++)
                {
                    if (of[i] >= 0) continue;
                    int free = 0;
                    foreach (int j in near[i]) if (of[j] < 0) free++;
                    if (free < fewest) { fewest = free; start = i; }
                }
                if (start < 0) break;
                var piece = new List<int> { start };
                of[start] = pieces.Count;
                int area = CellMask.Count(mask[start]), want = MinPieceArea + 2 * rng.NextInt(4);
                while (area < want)
                {
                    open.Clear();
                    foreach (int i in piece)
                        foreach (int j in near[i])
                            if (of[j] < 0 && !open.Contains(j) && area + CellMask.Count(mask[j]) <= MaxPieceArea && InLimits(cell, piece, new List<int> { j })) open.Add(j);
                    if (open.Count == 0) break;
                    int pick = open[rng.NextInt(open.Count)];
                    of[pick] = pieces.Count; piece.Add(pick); area += CellMask.Count(mask[pick]);
                }
                pieces.Add(piece);
            }

            for (int i = pieces.Count - 1; i >= 0; i--)   // scraps join a neighbour that has room
            {
                if (Area(mask, pieces[i]) >= MinPieceArea) continue;
                int into = -1;
                foreach (int u in pieces[i])
                    foreach (int j in near[u])
                    {
                        int o = of[j];
                        if (into >= 0 || o == i || Area(mask, pieces[o]) + Area(mask, pieces[i]) > MaxPieceArea) continue;
                        if (InLimits(cell, pieces[o], pieces[i])) into = o;
                    }
                if (into < 0) return null;
                foreach (int u in pieces[i]) { of[u] = into; pieces[into].Add(u); }
                pieces[i].Clear();
            }

            var result = new List<PicturePiece>();
            foreach (var piece in pieces)
            {
                if (piece.Count == 0) continue;
                if (Area(mask, piece) < MinPieceArea) return null;
                result.Add(ToPiece(cell, mask, piece));
            }
            for (int i = result.Count - 1; i > 0; i--)
            {
                int j = rng.NextInt(i + 1);   // the tray order must not give the places away
                var t = result[i]; result[i] = result[j]; result[j] = t;
            }
            return result.ToArray();
        }

        static bool UnitsTouch(int a, int maskA, int b, int maskB)
        {
            if (a == b) return true;   // the two halves of one cell meet along the diagonal
            for (int d = 0; d < 4; d++)
                if (a / N + Dr[d] == b / N && a % N + Dc[d] == b % N) return Touch(maskA, maskB, d);
            return false;
        }

        static int Area(List<byte> mask, List<int> piece)
        {
            int a = 0;
            foreach (int u in piece) a += CellMask.Count(mask[u]);
            return a;
        }

        static bool InLimits(List<int> cell, List<int> a, List<int> b)
        {
            int r0 = N, r1 = 0, c0 = N, c1 = 0;
            for (int i = 0; i < a.Count + b.Count; i++)
            {
                int k = cell[i < a.Count ? a[i] : b[i - a.Count]];
                r0 = Math.Min(r0, k / N); r1 = Math.Max(r1, k / N);
                c0 = Math.Min(c0, k % N); c1 = Math.Max(c1, k % N);
            }
            return r1 - r0 < MaxPieceSide && c1 - c0 < MaxPieceSide;
        }

        static PicturePiece ToPiece(List<int> cell, List<byte> mask, List<int> piece)
        {
            int r0 = N, r1 = 0, c0 = N, c1 = 0;
            var m = new byte[Cells];
            foreach (int u in piece)
            {
                int k = cell[u];
                m[k] |= mask[u];
                r0 = Math.Min(r0, k / N); r1 = Math.Max(r1, k / N);
                c0 = Math.Min(c0, k % N); c1 = Math.Max(c1, k % N);
            }
            var rows = new string[r1 - r0 + 1];
            for (int r = r0; r <= r1; r++)
            {
                var row = new char[c1 - c0 + 1];
                for (int c = c0; c <= c1; c++) row[c - c0] = CellMask.ToChar(m[r * N + c]);
                rows[r - r0] = new string(row);
            }
            return new PicturePiece(r0, c0, rows);
        }

        // ---------- fallback ----------

        /// <summary>A heart in one part with exactly one solution, so the player always gets a fair picture.</summary>
        public static PicturePuzzle Fallback(int number)
        {
            var rows = new[] { "d#cd#c", "######", "b####a", ".b##a.", "..ba.." };
            var heart = new PictureLevel("p" + Version + "-" + number + "-1", rows, new[]
            {
                new PicturePiece(1, 0, "#...", "b###", ".b.."),
                new PicturePiece(0, 0, "d#c", ".##"),
                new PicturePiece(1, 3, ".c#", ".#a", "da."),
                new PicturePiece(0, 3, "d#c", "#b."),
                new PicturePiece(3, 2, "#a", "ba"),
            });
            return new PicturePuzzle
            {
                Number = number, GeneratorVersion = Version, Rows = heart.Rows, Cols = heart.Cols,
                Parts = new[] { heart }, PartColours = new[] { 0 }, EyeCells = new int[0], IsFallback = true,
            };
        }
    }
}
