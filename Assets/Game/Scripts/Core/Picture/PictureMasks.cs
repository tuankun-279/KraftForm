namespace KraftForm.Core
{
    /// <summary>
    /// Coarse pictures the generator starts from: '#' is a cell, 'e' a cell that shows an eye at the end. Diagonals, parts
    /// and pieces are all made by <see cref="PictureGenerator"/>. Changing a mask or the order needs a new generator version.
    /// </summary>
    public static class PictureMasks
    {
        public const int Size = Rules.N;

        /// <summary>Palette: 0 red, 1 blue, 2 yellow, 3 green, 4 purple, 5 orange, 6 teal, 7 pink.</summary>
        public const int Colours = 8;

        public sealed class Mask
        {
            public readonly string Id;
            public readonly int[] Palette;
            public readonly string[] Rows;
            public Mask(string id, int[] palette, params string[] rows) { Id = id; Palette = palette; Rows = rows; }
        }

        public static readonly Mask[] All =
        {
            new Mask("fish", new[] { 5, 2, 0, 6, 1 },
                "..........", "...###....", "..#####..#", ".#######.#", "#e#######.", "#########.", ".#######.#", "..#####..#", "...###....", ".........."),
            new Mask("cat", new[] { 5, 2, 0, 7 },
                ".#......#.", ".##....##.", ".########.", "##########", "#e####e###", "##########", ".########.", "..######..", "...####...", ".........."),
            new Mask("bird", new[] { 3, 2, 6, 0 },
                "..........", ".....##...", "....#e##..", "#...####..", "##.######.", ".#########", "..########", "...######.", ".....##...", ".........."),
            new Mask("turtle", new[] { 3, 6, 2, 1 },
                "..........", "...####...", "..######..", ".########.", "##########", "#########e", ".########.", ".#..##..#.", "..........", ".........."),
            new Mask("heart", new[] { 0, 7, 5 },
                "..........", ".###..###.", "#####.####", "##########", "##########", ".########.", "..######..", "...####...", "....##....", ".........."),
            new Mask("house", new[] { 0, 2, 1, 5 },
                "....##....", "...####...", "..######..", ".########.", "##########", ".########.", ".########.", ".########.", ".########.", ".........."),
        };
    }
}
