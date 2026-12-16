using System;
using System.Collections.Generic;

namespace KraftForm.Core
{
    /// <summary>One piece of a picture in its fixed orientation (pieces never rotate): cells with masks from the top left.</summary>
    public sealed class PicturePiece
    {
        public readonly int H, W;
        public readonly int[] Ys, Xs;
        public readonly byte[] Masks;
        /// <summary>Where the piece goes in the known solution (its top-left cell).</summary>
        public readonly int SolR, SolC;
        public int Count => Masks.Length;

        public PicturePiece(int solR, int solC, params string[] rows)
        {
            if (rows == null || rows.Length == 0) throw new ArgumentException("A piece needs rows", nameof(rows));
            SolR = solR; SolC = solC;
            H = rows.Length; W = rows[0].Length;
            var ys = new List<int>(); var xs = new List<int>(); var masks = new List<byte>();
            for (int r = 0; r < H; r++)
            {
                if (rows[r].Length != W) throw new FormatException("Piece rows have different lengths");
                for (int c = 0; c < W; c++)
                {
                    byte m = CellMask.Parse(rows[r][c]);
                    if (m == CellMask.None) continue;
                    ys.Add(r); xs.Add(c); masks.Add(m);
                }
            }
            Ys = ys.ToArray(); Xs = xs.ToArray(); Masks = masks.ToArray();
        }

        /// <summary>The same cells and masks, wherever they go.</summary>
        public bool SameShape(PicturePiece o)
        {
            if (o.H != H || o.W != W || o.Count != Count) return false;
            for (int i = 0; i < Count; i++) if (Ys[i] != o.Ys[i] || Xs[i] != o.Xs[i] || Masks[i] != o.Masks[i]) return false;
            return true;
        }
    }

    /// <summary>One outline to fill and its pieces, in tray order. Every piece is used exactly once.</summary>
    public sealed class PictureLevel
    {
        /// <summary>Stable id for saves and analytics; never reused for another outline.</summary>
        public readonly string Id;
        public readonly int Rows, Cols;
        /// <summary>The outline: one <see cref="CellMask"/> per cell, at r * <see cref="Cols"/> + c.</summary>
        public readonly byte[] Outline;
        public readonly PicturePiece[] Pieces;
        /// <summary>Quarter triangles in the outline.</summary>
        public readonly int Area;

        public PictureLevel(string id, string[] rows, PicturePiece[] pieces)
        {
            if (rows == null || rows.Length == 0) throw new ArgumentException("A picture needs rows", nameof(rows));
            Id = id;
            Pieces = pieces ?? throw new ArgumentNullException(nameof(pieces));
            Rows = rows.Length; Cols = rows[0].Length;
            Outline = new byte[Rows * Cols];
            for (int r = 0; r < Rows; r++)
            {
                if (rows[r].Length != Cols) throw new FormatException("Picture rows have different lengths");
                for (int c = 0; c < Cols; c++)
                {
                    byte m = CellMask.Parse(rows[r][c]);
                    Outline[r * Cols + c] = m;
                    Area += CellMask.Count(m);
                }
            }
        }

        /// <summary>Null when the known solution covers the outline exactly, otherwise what is wrong.</summary>
        public string Problem()
        {
            if (Pieces.Length == 0) return "no pieces";
            var left = (byte[])Outline.Clone();
            for (int i = 0; i < Pieces.Length; i++)
            {
                var p = Pieces[i];
                if (p.Count == 0) return "piece " + i + " is empty";
                for (int k = 0; k < p.Count; k++)
                {
                    int r = p.SolR + p.Ys[k], c = p.SolC + p.Xs[k];
                    if (r < 0 || c < 0 || r >= Rows || c >= Cols) return "piece " + i + " is off the picture";
                    if ((left[r * Cols + c] & p.Masks[k]) != p.Masks[k]) return "piece " + i + " overlaps or leaves the outline at " + r + "," + c;
                    left[r * Cols + c] -= p.Masks[k];
                }
            }
            foreach (byte m in left) if (m != 0) return "the pieces leave a gap";
            return null;
        }
    }
}
