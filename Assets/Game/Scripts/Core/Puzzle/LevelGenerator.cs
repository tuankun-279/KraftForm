using System;
using System.Collections.Generic;

namespace KraftForm.Core
{
    /// <summary>
    /// Level generation and the solution counter, ported from the HTML5 reference v9.1 (assemble, countSolutions,
    /// buildLevel, generateLevel, generateDaily). Same seed → same level, checked against golden vectors exported with
    /// Node (Tests/Golden/kraftform-v91.json). Keep every random call in the same order as the JS.
    /// Not thread safe (reuses buffers); call from one thread.
    /// </summary>
    public sealed class LevelGenerator
    {
        const int N = Rules.N;
        const int MaxRounds = 300;
        const int AssembleAttempts = 60;

        // assemble buffers: keys use r * 100 + c like the prototype, inside a region of at most 5 x 10
        readonly OrderedSet<int> _cells = new OrderedSet<int>(64);
        readonly List<int[]> _opts = new List<int[]>(128);
        readonly List<int> _optR = new List<int>(128), _optC = new List<int>(128);
        // countSolutions buffers
        readonly bool[] _inTarget = new bool[N * N];
        readonly bool[] _used = new bool[N * N];
        readonly int[] _sorted = new int[N * N];
        readonly int[] _place = new int[5];
        bool[] _taken = new bool[8];

        /// <summary>Level <paramref name="num"/> (0-based) of a player. <paramref name="batchBase"/> gives the base of
        /// batch b, or 0 when that batch has none yet (treated as 1, like the prototype's <c>|| 1</c>).
        /// <paramref name="firstBatch"/> is the size of the player's first batch (the reference's 20 by default).</summary>
        public Level Generate(int playerSeed, int num, Func<int, int> batchBase, int firstBatch = Rules.Batch)
        {
            int b = Rules.BatchOf(num, firstBatch), idx = num - Rules.BatchStart(b, firstBatch);
            int baseTier = batchBase != null ? batchBase(b) : 0;
            if (baseTier == 0) baseTier = 1;
            int tier = Rules.TierFor(baseTier, idx, b);
            uint seed = Hash.Hash2(playerSeed, num);
            var lv = Build(seed, tier);
            lv.Num = num; lv.Batch = b; lv.Idx = idx;
            return lv;
        }

        /// <summary>
        /// Level <paramref name="num"/> (0-based) of a player at a given tier (<see cref="Progress.TierOf"/>): the same
        /// seed as <see cref="Generate"/>, without the batch base.
        /// </summary>
        public Level GenerateAt(int playerSeed, int num, int tier, int firstBatch)
        {
            var lv = Build(Hash.Hash2(playerSeed, num), tier);
            lv.Num = num; lv.Batch = Rules.BatchOf(num, firstBatch); lv.Idx = num - Rules.BatchStart(lv.Batch, firstBatch);
            return lv;
        }

        /// <summary>The daily level for day key yyyymmdd: same for everyone, fixed tier.</summary>
        public Level GenerateDaily(int dayKey)
        {
            int tier = Math.Min(Rules.Tiers.Length - 1, Rules.DailyTier);
            uint seed = Hash.Hash2(dayKey, Rules.DailySalt);
            var lv = Build(seed, tier);
            lv.Num = -1; lv.Batch = -1; lv.Idx = 0; lv.DailyKey = dayKey;
            return lv;
        }

        /// <summary>JS buildLevel(seed, tier).</summary>
        public Level Build(uint seed, int tier)
        {
            var T = Rules.Tiers[tier];
            var rng = new Mulberry32(unchecked((int)seed));
            var mid = new List<int>(Shapes.Count);
            var idxs = new List<int>(8);
            int[] bestPool = null;
            Target[] bestTargets = null;
            for (int round = 0; round < MaxRounds; round++)
            {
                mid.Clear();
                for (int i = 0; i < Shapes.Count; i++) mid.Add(i);
                Hash.ShuffleInPlace(mid, rng);
                var pool = new int[T.Pool];
                for (int i = 0; i < T.Pool; i++) pool[i] = mid[i];
                var targets = new List<Target>(3);
                bool ok = true;
                for (int t = 0; t < 3 && ok; t++)
                {
                    idxs.Clear();
                    for (int i = 0; i < pool.Length; i++) idxs.Add(i);
                    Hash.ShuffleInPlace(idxs, rng);
                    var use = new int[T.Sizes[t]];
                    for (int i = 0; i < use.Length; i++) use[i] = idxs[i];
                    var sis = new int[use.Length];
                    for (int i = 0; i < use.Length; i++) sis[i] = pool[use[i]];
                    var reg = Rules.Regions[t];
                    if (!Assemble(sis, reg.H, reg.W, rng, out int[] cellKeys, out int[] pickR, out int[] pickC)) { ok = false; break; }
                    int minR = int.MaxValue, maxR = int.MinValue, minC = int.MaxValue, maxC = int.MinValue;
                    foreach (int q in cellKeys)
                    {
                        int r = q / 100, c = q % 100;
                        if (r < minR) minR = r; if (r > maxR) maxR = r;
                        if (c < minC) minC = c; if (c > maxC) maxC = c;
                    }
                    int dr = reg.R + JsFloorHalf(reg.H - (maxR - minR + 1)) - minR;
                    int dc = reg.C + JsFloorHalf(reg.W - (maxC - minC + 1)) - minC;
                    var keys = new int[cellKeys.Length];
                    for (int i = 0; i < cellKeys.Length; i++) keys[i] = (cellKeys[i] / 100 + dr) * N + (cellKeys[i] % 100 + dc);
                    var sol = new Placement[use.Length];
                    for (int k = 0; k < use.Length; k++) sol[k] = new Placement(use[k], pickR[k] + dr, pickC[k] + dc);
                    targets.Add(new Target { Keys = keys, Sol = sol });
                }
                if (!ok) continue;
                bool inBands = true;
                for (int i = 0; i < targets.Count; i++)
                {
                    int n = CountSolutions(targets[i].Keys, pool, 99);
                    targets[i].Solutions = n;
                    if (n < T.BandMin[i] || n > T.BandMax[i]) inBands = false;
                }
                bestPool = pool;
                bestTargets = targets.ToArray();
                if (inBands) break;
            }
            if (bestPool == null) throw new InvalidOperationException("level generation failed for seed " + seed + ", tier " + tier);
            return new Level { Seed = seed, Tier = tier, Pool = bestPool, Targets = bestTargets };
        }

        static int JsFloorHalf(int x) => (int)Math.Floor(x / 2.0);

        /// <summary>
        /// JS assemble(sis, H, W, rng, compact) with compact = false (no tier sets compact in v9.1): place the shapes one
        /// by one in an H x W box, each touching the blob so far, picking uniformly among the legal spots.
        /// Returns the cell keys (r * 100 + c) in insertion order and each shape's top-left.
        /// </summary>
        bool Assemble(int[] sis, int h, int w, Mulberry32 rng, out int[] cells, out int[] pickR, out int[] pickC)
        {
            pickR = new int[sis.Length];
            pickC = new int[sis.Length];
            for (int attempt = 0; attempt < AssembleAttempts; attempt++)
            {
                _cells.Clear();
                bool ok = true;
                for (int k = 0; k < sis.Length && ok; k++)
                {
                    var sh = Shapes.All[sis[k]];
                    _opts.Clear(); _optR.Clear(); _optC.Clear();
                    for (int r0 = 0; r0 <= h - sh.H; r0++)
                        for (int c0 = 0; c0 <= w - sh.W; c0++)
                        {
                            var keys = new int[sh.Count];
                            bool hit = false;
                            for (int i = 0; i < sh.Count; i++)
                            {
                                int q = (r0 + sh.Ys[i]) * 100 + (c0 + sh.Xs[i]);
                                keys[i] = q;
                                if (_cells.Contains(q)) hit = true;
                            }
                            if (hit) continue;
                            if (k > 0)
                            {
                                bool touches = false;
                                foreach (int q in keys)
                                    if (_cells.Contains(q + 1) || _cells.Contains(q - 1) || _cells.Contains(q + 100) || _cells.Contains(q - 100)) { touches = true; break; }
                                if (!touches) continue;
                            }
                            _opts.Add(keys); _optR.Add(r0); _optC.Add(c0);
                        }
                    if (_opts.Count == 0) { ok = false; break; }
                    int pick = rng.NextInt(_opts.Count);
                    foreach (int q in _opts[pick]) _cells.Add(q);
                    pickR[k] = _optR[pick];
                    pickC[k] = _optC[pick];
                }
                if (ok)
                {
                    cells = new int[_cells.Count];
                    for (int i = 0; i < cells.Length; i++) cells[i] = _cells[i];
                    return true;
                }
            }
            cells = null;
            return false;
        }

        /// <summary>
        /// JS countSolutions(keys, pool, cap): number of ways to tile the target with distinct pool pieces (no
        /// rotation), stopping at <paramref name="cap"/>. Always fills the lowest free key first.
        /// </summary>
        public int CountSolutions(int[] keys, int[] pool, int cap)
        {
            Array.Clear(_inTarget, 0, _inTarget.Length);
            Array.Clear(_used, 0, _used.Length);
            for (int i = 0; i < keys.Length; i++) { _inTarget[keys[i]] = true; _sorted[i] = keys[i]; }
            Array.Sort(_sorted, 0, keys.Length);   // distinct ints: stability does not matter
            if (_taken.Length < pool.Length) _taken = new bool[pool.Length];
            Array.Clear(_taken, 0, _taken.Length);
            int count = 0;
            Go(keys.Length, pool, cap, ref count);
            return count;
        }

        void Go(int n, int[] pool, int cap, ref int count)
        {
            if (count >= cap) return;
            int k = -1;
            for (int i = 0; i < n; i++) if (!_used[_sorted[i]]) { k = _sorted[i]; break; }
            if (k < 0) { count++; return; }
            int r = k / N, c = k % N;
            for (int i = 0; i < pool.Length; i++)
            {
                if (_taken[i]) continue;
                var sh = Shapes.All[pool[i]];
                for (int a = 0; a < sh.Count; a++)
                {
                    int ay = sh.Ys[a], ax = sh.Xs[a];
                    bool outside = false;
                    for (int j = 0; j < sh.Count; j++)
                    {
                        int cc = c - ax + sh.Xs[j];
                        if (cc < 0 || cc >= N) { outside = true; break; }
                    }
                    if (outside) continue;
                    bool fits = true;
                    for (int j = 0; j < sh.Count; j++)
                    {
                        int q = (r - ay + sh.Ys[j]) * N + (c - ax + sh.Xs[j]);
                        _place[j] = q;
                        if (q < 0 || q >= N * N || !_inTarget[q] || _used[q]) { fits = false; break; }
                    }
                    if (!fits) continue;
                    _taken[i] = true;
                    for (int j = 0; j < sh.Count; j++) _used[_place[j]] = true;
                    // _place is overwritten by deeper calls: remember this placement's cells before recursing
                    int p0 = _place[0], p1 = _place[1], p2 = _place[2], p3 = sh.Count > 3 ? _place[3] : -1, p4 = sh.Count > 4 ? _place[4] : -1;
                    Go(n, pool, cap, ref count);
                    _taken[i] = false;
                    _used[p0] = false; _used[p1] = false; _used[p2] = false;
                    if (p3 >= 0) _used[p3] = false;
                    if (p4 >= 0) _used[p4] = false;
                    if (count >= cap) return;
                }
            }
        }
    }
}
