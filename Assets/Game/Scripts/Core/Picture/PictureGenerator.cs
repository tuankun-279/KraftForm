using System;
using System.Collections.Generic;

namespace KraftForm.Core
{
    /// <summary>
    /// Makes picture number n by itself: takes its outline from <see cref="PictureShapes"/>, splits it into coloured parts
    /// and cuts each part into pieces. A cut is kept only when <see cref="PictureSolver"/> finds exactly one
    /// solution. The same number and version always give the same picture. It allocates, so build a picture while loading.
    /// </summary>
    public static class PictureGenerator
    {
        /// <summary>Raise it when any change here, in <see cref="PictureShapes"/> or in <see cref="PictureMasks"/> alters a picture.</summary>
        public const int Version = 2;

        public const int MinParts = 2, MaxParts = 5;
        /// <summary>Piece limits in quarter triangles (2.5 to 5 cells) and in cells per side.</summary>
        public const int MinPieceArea = 10, MaxPieceArea = 20, MaxPieceSide = 4;

        const int N = PictureMasks.Size, Cells = N * N, Q = CellMask.Quarters;
        const int PictureTries = 400, PlainAfter = 200, CutTries = 60;

        static readonly int[] Dr = { -1, 0, 1, 0 }, Dc = { 0, 1, 0, -1 };   // N, E, S, W: the order of the quarters

        /// <summary>Picture <paramref name="number"/> (1-based). Number 1 teaches: one part, 3 pieces, one shared cell.</summary>
        public static PicturePuzzle Build(int number)
        {
            if (number < 1) throw new ArgumentOutOfRangeException(nameof(number));
            var rng = new Mulberry32(unchecked((int)Hash.Hash2(number, 0x70696300L + Version)));
            var shape = PictureShapes.Get(number);
            for (int t = 0; t < PictureTries; t++)
            {
                var p = Try(number, shape, rng, t < PlainAfter ? 0.25 : 0.08);
                if (p != null) return p;
            }
            return Fallback(number);
        }

        static PicturePuzzle Try(int number, PictureShapes.Shape shape, Mulberry32 rng, double splitChance)
        {
            bool teach = number == 1;
            var masks = shape.Cells;
            int count = teach ? 1 : Math.Max(MinParts, Math.Min(MaxParts, (int)Math.Round(shape.Area / (double)(Q * 13), MidpointRounding.AwayFromZero)));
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
                Number = number, GeneratorVersion = Version, MaskIndex = shape.Mask, Rows = N, Cols = N, Parts = parts,
                PartColours = Colour(masks, owner, order, shape.Mask, rng), EyeCells = shape.Eyes,
            };
        }

        static bool Inside(int r, int c) => r >= 0 && c >= 0 && r < N && c < N;

        static bool Touch(int maskA, int maskB, int dir) => CellMask.Touch(maskA, maskB, dir);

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
                if (pieces == null || (teach && (pieces.Length != 3 || SharedCells(pieces) != 1))) continue;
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
