using System;

namespace KraftForm.Core
{
    /// <summary>Counts the ways to cover a picture with all its pieces, each used once and never rotated.</summary>
    public static class PictureSolver
    {
        /// <summary>
        /// Different coverings of the outline, up to <paramref name="cap"/> (the search stops there). Swapping two pieces
        /// of the same shape is not a different covering, because the player cannot tell them apart.
        /// </summary>
        public static int Count(PictureLevel level, int cap = 2)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            int area = 0;
            foreach (var p in level.Pieces) foreach (byte m in p.Masks) area += CellMask.Count(m);
            if (area != level.Area) return 0;
            var s = new Search { Level = level, Left = (byte[])level.Outline.Clone(), Used = new bool[level.Pieces.Length], Cap = cap };
            s.Twin = new int[level.Pieces.Length];
            for (int i = 0; i < s.Twin.Length; i++)
            {
                s.Twin[i] = -1;
                for (int j = i - 1; j >= 0; j--) if (level.Pieces[j].SameShape(level.Pieces[i])) { s.Twin[i] = j; break; }
            }
            s.Run(0);
            return s.Found;
        }

        sealed class Search
        {
            public PictureLevel Level;
            public byte[] Left;
            public bool[] Used;
            /// <summary>The piece of the same shape before this one, or -1. Twins are used in order.</summary>
            public int[] Twin;
            public int Cap, Found;

            public void Run(int from)
            {
                if (Found >= Cap) return;
                while (from < Left.Length && Left[from] == 0) from++;
                if (from == Left.Length) { Found++; return; }
                int quarter = Left[from] & -Left[from];   // the first open quarter must be covered by some piece
                int r = from / Level.Cols, c = from % Level.Cols;
                for (int i = 0; i < Used.Length; i++)
                {
                    if (Used[i] || (Twin[i] >= 0 && !Used[Twin[i]])) continue;
                    var p = Level.Pieces[i];
                    for (int k = 0; k < p.Count; k++)
                    {
                        if ((p.Masks[k] & quarter) == 0) continue;
                        int r0 = r - p.Ys[k], c0 = c - p.Xs[k];
                        if (!Free(p, r0, c0)) continue;
                        Used[i] = true; Cover(p, r0, c0);
                        Run(from);
                        Used[i] = false; Cover(p, r0, c0);
                    }
                }
            }

            bool Free(PicturePiece p, int r0, int c0)
            {
                if (r0 < 0 || c0 < 0 || r0 + p.H > Level.Rows || c0 + p.W > Level.Cols) return false;
                for (int k = 0; k < p.Count; k++)
                    if ((Left[(r0 + p.Ys[k]) * Level.Cols + c0 + p.Xs[k]] & p.Masks[k]) != p.Masks[k]) return false;
                return true;
            }

            /// <summary>Takes the piece's quarters out, or puts them back.</summary>
            void Cover(PicturePiece p, int r0, int c0)
            {
                for (int k = 0; k < p.Count; k++) Left[(r0 + p.Ys[k]) * Level.Cols + c0 + p.Xs[k]] ^= p.Masks[k];
            }
        }
    }
}
