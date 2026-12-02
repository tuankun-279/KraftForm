using System.Collections.Generic;

namespace KraftForm.Core
{
    /// <summary>The prototype's hash2 and shuffled, bit for bit (golden vectors in PuzzleGoldenTests).</summary>
    public static class Hash
    {
        /// <summary>
        /// JS: <c>let h = (a ^ 0x9e3779b9) &gt;&gt;&gt; 0; h = Math.imul(h ^ (b + 0x7f4a7c15), 0x85ebca6b) &gt;&gt;&gt; 0;
        /// h ^= h &gt;&gt;&gt; 13; h = Math.imul(h, 0xc2b2ae35) &gt;&gt;&gt; 0; return (h ^ (h &gt;&gt;&gt; 16)) &gt;&gt;&gt; 0;</c>
        /// <c>b + 0x7f4a7c15</c> is a double add in JS that ToInt32 wraps, hence the long add.
        /// </summary>
        public static uint Hash2(long a, long b)
        {
            unchecked
            {
                uint h = (uint)((int)a ^ (int)0x9e3779b9);
                h = (uint)((int)h ^ (int)(b + 0x7f4a7c15L)) * 0x85ebca6bu;
                h ^= h >> 13;
                h *= 0xc2b2ae35u;
                return h ^ (h >> 16);
            }
        }

        /// <summary>JS <c>shuffled(arr, rng)</c>: Fisher-Yates from the end on a copy, j = floor(rng() * (i + 1)).</summary>
        public static void ShuffleInPlace(List<int> a, Mulberry32 rng)
        {
            for (int i = a.Count - 1; i > 0; i--)
            {
                int j = rng.NextInt(i + 1);
                int t = a[i]; a[i] = a[j]; a[j] = t;
            }
        }
    }
}
