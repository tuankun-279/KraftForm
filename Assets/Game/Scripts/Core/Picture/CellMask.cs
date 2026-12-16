using System;

namespace KraftForm.Core
{
    /// <summary>
    /// The covered part of one board cell in the picture mode, as four quarter triangles that meet in the cell's centre:
    /// N = 1, E = 2, S = 4, W = 8. Only a full cell and the four diagonal halves are allowed, so two pieces can share a
    /// cell along its diagonal. Text form: '#' full, 'a' top-left, 'b' top-right, 'c' bottom-left, 'd' bottom-right, '.' empty.
    /// </summary>
    public static class CellMask
    {
        public const byte None = 0, N = 1, E = 2, S = 4, W = 8;
        public const byte Full = 15, TopLeft = N | W, TopRight = N | E, BottomLeft = S | W, BottomRight = S | E;
        public const int Quarters = 4;

        /// <summary>A full cell or a diagonal half (not empty, not a single quarter, not two opposite ones).</summary>
        public static bool IsValid(int mask) =>
            mask == Full || mask == TopLeft || mask == TopRight || mask == BottomLeft || mask == BottomRight;

        public static byte Parse(char ch)
        {
            switch (ch)
            {
                case '#': return Full;
                case 'a': return TopLeft;
                case 'b': return TopRight;
                case 'c': return BottomLeft;
                case 'd': return BottomRight;
                case '.': return None;
                default: throw new FormatException("Unknown cell '" + ch + "'");
            }
        }

        /// <summary>The opposite of <see cref="Parse"/>.</summary>
        public static char ToChar(int mask)
        {
            switch (mask)
            {
                case Full: return '#';
                case TopLeft: return 'a';
                case TopRight: return 'b';
                case BottomLeft: return 'c';
                case BottomRight: return 'd';
                case None: return '.';
                default: throw new FormatException("Not an allowed cell mask: " + mask);
            }
        }

        /// <summary>Quarter triangles in the mask: 4 for a full cell, 2 for a half.</summary>
        public static int Count(int mask) => (mask & 1) + (mask >> 1 & 1) + (mask >> 2 & 1) + (mask >> 3 & 1);

        /// <summary>Two neighbouring cells touch when both cover the quarter at their shared edge; dir 0-3 = N, E, S, W from a to b.</summary>
        public static bool Touch(int maskA, int maskB, int dir) => (maskA >> dir & 1) != 0 && (maskB >> ((dir + 2) & 3) & 1) != 0;

        /// <summary>The quarter under a point of the cell; (0, 0) is its top-left corner and (1, 1) its bottom-right one.</summary>
        public static byte QuarterAt(double x, double y) => x + y < 1 ? (x > y ? N : W) : (x > y ? E : S);
    }
}
