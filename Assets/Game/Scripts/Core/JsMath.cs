using System;

namespace StudioTemplate.Core
{
    /// <summary>
    /// JavaScript number rules in C#, for ports of the studio's HTML5 prototypes. A port must give the same levels, the
    /// same random streams and the same scores as the prototype, so every place where JS and C# differ goes through here.
    /// All methods are pure and allocation free; golden vectors in JsMathTests come from Node.
    /// </summary>
    public static class JsMath
    {
        /// <summary>JS <c>x | 0</c> on a value already in int range after wrapping: two's-complement 32-bit wrap.</summary>
        public static int ToInt32(long x) => unchecked((int)x);

        /// <summary>JS <c>x &gt;&gt;&gt; 0</c>: the same 32 bits read as unsigned.</summary>
        public static uint ToUint32(int x) => unchecked((uint)x);

        /// <summary>JS <c>Math.imul(a, b)</c>: 32-bit multiply that wraps.</summary>
        public static int Imul(int a, int b) => unchecked(a * b);

        /// <summary>JS <c>a &gt;&gt;&gt; n</c> (logical shift right) on a signed int; the result is unsigned.</summary>
        public static uint Ushr(int a, int n) => unchecked((uint)a) >> (n & 31);

        /// <summary>
        /// JS <c>Math.round</c>: halves go towards +infinity (2.5 → 3, -2.5 → -2). C# <c>Math.Round</c> rounds halves
        /// to even by default (2.5 → 2), which silently changes scores and layouts.
        /// </summary>
        public static double Round(double x) => Math.Floor(x + 0.5);

        /// <summary>JS <c>Math.floor(a / b)</c> for ints, also correct for negative a (C# <c>/</c> truncates towards 0).</summary>
        public static int FloorDiv(int a, int b)
        {
            int q = a / b;
            if ((a % b != 0) && ((a < 0) != (b < 0))) q--;
            return q;
        }

        /// <summary>
        /// Modulo that never returns a negative result for positive b (JS and C# <c>%</c> both keep the sign of a, so
        /// prototypes that wrote <c>((a % b) + b) % b</c> map here).
        /// </summary>
        public static int PosMod(int a, int b)
        {
            int m = a % b;
            return m < 0 ? m + b : m;
        }
    }

    /// <summary>
    /// The studio prototypes' seeded random generator, bit for bit:
    /// <c>function mulberry32(a) { return () =&gt; { a |= 0; a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a &gt;&gt;&gt; 15, 1 | a);
    /// t = t + Math.imul(t ^ t &gt;&gt;&gt; 7, 61 | t) ^ t; return ((t ^ t &gt;&gt;&gt; 14) &gt;&gt;&gt; 0) / 4294967296; }; }</c>.
    /// A struct-free class so it can be passed around like the JS closure; it allocates only when created.
    /// </summary>
    public sealed class Mulberry32
    {
        int _a;

        public Mulberry32(int seed) { _a = seed; }

        /// <summary>The internal state, for saving and restoring a stream.</summary>
        public int State { get => _a; set => _a = value; }

        /// <summary>The next 32 random bits (the value JS divides by 2^32).</summary>
        public uint NextUint()
        {
            unchecked
            {
                _a = _a + 0x6D2B79F5;
                int a = _a;
                int t = JsMath.Imul(a ^ (int)((uint)a >> 15), 1 | a);
                t = (t + JsMath.Imul(t ^ (int)((uint)t >> 7), 61 | t)) ^ t;
                return (uint)(t ^ (int)((uint)t >> 14));
            }
        }

        /// <summary>Same value as the JS function: a double in [0, 1).</summary>
        public double Next() => NextUint() / 4294967296.0;

        /// <summary>JS <c>Math.floor(rng() * n)</c>, the usual "pick an index" idiom, for n &gt; 0.</summary>
        public int NextInt(int n) => (int)Math.Floor(Next() * n);
    }
}
