  // ---------- shapes (fixed orientation, 3-5 cells) ----------
  const N = 10, BATCH = 20;
  const RAW = [
    ["XXX"], ["X","X","X"], ["XXXX"], ["X","X","X","X"], ["XXXXX"], ["X","X","X","X","X"], ["XX","XX"],
    ["XX","X."], ["XX",".X"], ["X.","XX"], [".X","XX"],
    ["XXX","X.."], ["XXX","..X"], ["X..","XXX"], ["..X","XXX"],
    ["XX","X.","X."], ["XX",".X",".X"], ["X.","X.","XX"], [".X",".X","XX"],
    ["XXX",".X."], [".X.","XXX"], ["X.","XX","X."], [".X","XX",".X"],
    ["XX.",".XX"], [".XX","XX."], ["X.","XX",".X"], [".X","XX","X."],
    ["XXX","XX."], ["XX","XX","X."], ["X.X","XXX"], ["XXX","X.X"], [".X.","XXX",".X."], ["X..","XXX","..X"],
  ];
  const SHAPES = RAW.map(rows => {
    const cells = [];
    rows.forEach((r, y) => [...r].forEach((ch, x) => { if (ch === "X") cells.push([y, x]); }));
    return { cells, h: rows.length, w: rows[0].length };
  });

  // ---------- deterministic randomness ----------
  function mulberry32(a) { return () => { a |= 0; a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; }
  function hash2(a, b) { let h = (a ^ 0x9e3779b9) >>> 0; h = Math.imul(h ^ (b + 0x7f4a7c15), 0x85ebca6b) >>> 0; h ^= h >>> 13; h = Math.imul(h, 0xc2b2ae35) >>> 0; return (h ^ (h >>> 16)) >>> 0; }
  function shuffled(arr, rng) { const a = arr.slice(); for (let i = a.length - 1; i > 0; i--) { const j = Math.floor(rng() * (i + 1)); [a[i], a[j]] = [a[j], a[i]]; } return a; }

  // ---------- difficulty tiers ----------
  // sizes: pieces per target (super easy, easy, hard); bands: allowed solution counts; par: expected seconds.
  const TIERS = [
    // Distinct, non-rotating pieces almost always give a unique tiling (measured ~95%), so low tiers are made
    // easier with fewer pieces per silhouette (and the hint button), not with more solutions.
    { pool: 6, sizes: [2, 2, 3], bands: [[1, 99], [1, 99], [1, 99]], par: 30 },
    { pool: 6, sizes: [2, 3, 4], bands: [[1, 99], [1, 12], [1, 8]], par: 45 },
    { pool: 6, sizes: [2, 3, 5], bands: [[1, 99], [1, 8], [1, 3]], par: 60 },
    { pool: 6, sizes: [2, 4, 5], bands: [[1, 99], [1, 4], [1, 2]], par: 80 },
    { pool: 7, sizes: [3, 4, 5], bands: [[1, 99], [1, 2], [1, 1]], par: 100 },
    { pool: 7, sizes: [3, 4, 5], bands: [[1, 4], [1, 1], [1, 1]], par: 120 },
  ];
  const REGIONS = [{ r: 0, c: 0, h: 4, w: 4 }, { r: 0, c: 5, h: 4, w: 5 }, { r: 5, c: 0, h: 5, w: 10 }];
  const BASE_MIN = 1, BASE_MAX = TIERS.length - 2;
  // Batch 1 (base 1) climbs tiers 0 -> 2. Locked 2026-12-01: a later batch does NOT drop back to the bottom; it starts
  // one tier below where the previous batch ended (prev base + 1 - 1), moved by the verdict (j.next = prev base +/- 1).
  // So a later batch starts at its own base: start = b === 0 ? base - 1 : base.
  const tierFor = (base, idx, b = 0) => Math.max(0, Math.min(TIERS.length - 1, base - (b === 0 ? 1 : 0) + Math.floor(idx / 7)));

  // ---------- level generation ----------
  function assemble(sis, H, W, rng, compact) {
    for (let attempt = 0; attempt < 60; attempt++) {
      const cells = new Set(), picks = []; let ok = true;
      for (let k = 0; k < sis.length && ok; k++) {
        const sh = SHAPES[sis[k]], opts = [];
        for (let r0 = 0; r0 <= H - sh.h; r0++) for (let c0 = 0; c0 <= W - sh.w; c0++) {
          const keys = sh.cells.map(([y, x]) => (r0 + y) * 100 + (c0 + x));
          if (keys.some(q => cells.has(q))) continue;
          if (k > 0 && !keys.some(q => cells.has(q + 1) || cells.has(q - 1) || cells.has(q + 100) || cells.has(q - 100))) continue;
          // contact = shared edges with the blob so far; compact blobs have more ways to tile
          const contact = compact && k > 0 ? keys.reduce((n, q) => n + [1, -1, 100, -100].filter(d => cells.has(q + d)).length, 0) : 0;
          opts.push({ keys, r0, c0, contact });
        }
        if (!opts.length) { ok = false; break; }
        let pool = opts;
        if (compact && k > 0) { const top = Math.max(...opts.map(o => o.contact)); pool = opts.filter(o => o.contact >= top - 1); }
        const pick = k === 0 ? opts[Math.floor(rng() * opts.length)] : pool[Math.floor(rng() * pool.length)];
        pick.keys.forEach(q => cells.add(q)); picks.push([pick.r0, pick.c0]);
      }
      if (ok) return { cells: [...cells].map(q => [Math.floor(q / 100), q % 100]), picks };
    }
    return null;
  }
  function countSolutions(keys, pool, cap) {
    const target = [...keys].sort((a, b) => a - b), used = new Set(), taken = new Array(pool.length).fill(false);
    let count = 0;
    const go = () => {
      if (count >= cap) return;
      const k = target.find(q => !used.has(q));
      if (k === undefined) { count++; return; }
      const r = Math.floor(k / N), c = k % N;
      for (let i = 0; i < pool.length; i++) {
        if (taken[i]) continue;
        const sh = SHAPES[pool[i]];
        for (const [ay, ax] of sh.cells) {
          if (sh.cells.some(([, x]) => c - ax + x < 0 || c - ax + x >= N)) continue;
          const cells = sh.cells.map(([y, x]) => (r - ay + y) * N + (c - ax + x));
          if (cells.some(q => !keys.has(q) || used.has(q))) continue;
          taken[i] = true; cells.forEach(q => used.add(q));
          go();
          taken[i] = false; cells.forEach(q => used.delete(q));
          if (count >= cap) return;
        }
      }
    };
    go();
    return count;
  }
  const levelCache = new Map();
  function generateLevel(num) {
    if (levelCache.has(num)) return levelCache.get(num);
    const b = Math.floor(num / BATCH), idx = num % BATCH;
    const base = (save.batches[b] && save.batches[b].base) || 1;
    const tier = tierFor(base, idx, b), T = TIERS[tier];
    const seed = hash2(save.seed, num);
    const lv = Object.assign({ num, batch: b, idx, tier, seed, key: num }, buildLevel(seed, tier));
    levelCache.set(num, lv);
    return lv;
  }
  // The daily level is the same for everyone on that calendar day; its tier follows the player's current base.
  function dayKey(d) { return d.getFullYear() * 10000 + (d.getMonth() + 1) * 100 + d.getDate(); }
  const todayKey = () => dayKey(new Date());
  const yesterdayKey = () => { const d = new Date(); d.setDate(d.getDate() - 1); return dayKey(d); };
  const DAILY_TIER = 2;
  function generateDaily(dk) {
    const key = "d" + dk;
    if (levelCache.has(key)) return levelCache.get(key);
    const tier = Math.min(TIERS.length - 1, DAILY_TIER); // GDD 6.x: the daily is the same tier for everyone
    const seed = hash2(dk, 0x5eed);
    const lv = Object.assign({ num: -1, batch: -1, idx: 0, tier, seed, key, daily: dk }, buildLevel(seed, tier));
    levelCache.set(key, lv);
    return lv;
  }
  function buildLevel(seed, tier) {
    const T = TIERS[tier], rng = mulberry32(seed);
    const mid = SHAPES.map((_, i) => i);
    let best = null;
    for (let round = 0; round < 300; round++) {
      const pool = shuffled(mid, rng).slice(0, T.pool);
      const targets = []; let ok = true;
      for (let t = 0; t < 3 && ok; t++) {
        const use = shuffled(pool.map((_, i) => i), rng).slice(0, T.sizes[t]);
        const reg = REGIONS[t], asm = assemble(use.map(i => pool[i]), reg.h, reg.w, rng, !!T.compact);
        if (!asm) { ok = false; break; }
        const rs = asm.cells.map(q => q[0]), cs = asm.cells.map(q => q[1]);
        const minR = Math.min(...rs), maxR = Math.max(...rs), minC = Math.min(...cs), maxC = Math.max(...cs);
        const dr = reg.r + Math.floor((reg.h - (maxR - minR + 1)) / 2) - minR, dc = reg.c + Math.floor((reg.w - (maxC - minC + 1)) / 2) - minC;
        targets.push({ keys: new Set(asm.cells.map(([r, c]) => (r + dr) * N + (c + dc))),
          sol: use.map((pid, k) => ({ pid, r: asm.picks[k][0] + dr, c: asm.picks[k][1] + dc })) });
      }
      if (!ok) continue;
      const counts = targets.map(t => countSolutions(t.keys, pool, 99));
      targets.forEach((t, i) => { t.solutions = counts[i]; });
      best = { pool, targets };
      if (counts.every((n, i) => n >= T.bands[i][0] && n <= T.bands[i][1])) break;
    }
    return { pool: best.pool, targets: best.targets };
  }

