namespace KraftForm.Core
{
    /// <summary>One polyomino in its fixed orientation (pieces never rotate). Cells are (row, column) from the top left.</summary>
    public sealed class Shape
    {
        public readonly int Id;
        public readonly int H, W;
        /// <summary>Cell rows, in the prototype's order (row by row, left to right).</summary>
        public readonly int[] Ys;
        /// <summary>Cell columns, same order as <see cref="Ys"/>.</summary>
        public readonly int[] Xs;
        public int Count => Ys.Length;

        internal Shape(int id, string[] rows)
        {
            Id = id;
            H = rows.Length;
            W = rows[0].Length;
            int n = 0;
            foreach (string r in rows) foreach (char ch in r) if (ch == 'X') n++;
            Ys = new int[n];
            Xs = new int[n];
            int k = 0;
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    if (rows[y][x] == 'X') { Ys[k] = y; Xs[k] = x; k++; }
        }
    }

    /// <summary>
    /// The 33 piece shapes (3 to 5 cells), in the same order as RAW in the HTML5 reference v9.1: a shape's index is its
    /// id everywhere (levels, saves, analytics). Never reorder or insert; append only.
    /// </summary>
    public static class Shapes
    {
        static readonly string[][] Raw =
        {
            new[] { "XXX" }, new[] { "X", "X", "X" }, new[] { "XXXX" }, new[] { "X", "X", "X", "X" }, new[] { "XXXXX" },
            new[] { "X", "X", "X", "X", "X" }, new[] { "XX", "XX" },
            new[] { "XX", "X." }, new[] { "XX", ".X" }, new[] { "X.", "XX" }, new[] { ".X", "XX" },
            new[] { "XXX", "X.." }, new[] { "XXX", "..X" }, new[] { "X..", "XXX" }, new[] { "..X", "XXX" },
            new[] { "XX", "X.", "X." }, new[] { "XX", ".X", ".X" }, new[] { "X.", "X.", "XX" }, new[] { ".X", ".X", "XX" },
            new[] { "XXX", ".X." }, new[] { ".X.", "XXX" }, new[] { "X.", "XX", "X." }, new[] { ".X", "XX", ".X" },
            new[] { "XX.", ".XX" }, new[] { ".XX", "XX." }, new[] { "X.", "XX", ".X" }, new[] { ".X", "XX", "X." },
            new[] { "XXX", "XX." }, new[] { "XX", "XX", "X." }, new[] { "X.X", "XXX" }, new[] { "XXX", "X.X" },
            new[] { ".X.", "XXX", ".X." }, new[] { "X..", "XXX", "..X" },
        };

        public static readonly Shape[] All = Build();

        public static int Count => All.Length;

        static Shape[] Build()
        {
            var all = new Shape[Raw.Length];
            for (int i = 0; i < Raw.Length; i++) all[i] = new Shape(i, Raw[i]);
            return all;
        }
    }
}
