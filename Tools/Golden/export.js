const fs = require("fs");
let save = { seed: 0, batches: [{ base: 1 }], first: {}, best: {}, giveUps: {} };
const src = fs.readFileSync(__dirname + "/core.js", "utf8") + "\n" + fs.readFileSync(__dirname + "/judge.js", "utf8") +
  "\nreturn { SHAPES, TIERS, REGIONS, N, BATCH, mulberry32, hash2, shuffled, tierFor, buildLevel, generateLevel, generateDaily, countSolutions, judgeBatch, levelCache, setSave: s => { save = s; levelCache.clear(); } };";
const M = new Function("save_", "let save = save_;" + src.replace(/\bsave\b(?=\.)/g, "save"))(save);
// note: core functions read `save` from the closure; setSave swaps it
const ser = lv => ({ pool: lv.pool, targets: lv.targets.map(t => ({ keys: [...t.keys], solutions: t.solutions, sol: t.sol.map(s => [s.pid, s.r, s.c]) })) });
const out = {};
// PRNG and hash
out.prng = [0, 1, 42, 123456789, -7, 2147483647, 305419896].map(seed => { const r = M.mulberry32(seed); const v = []; for (let i = 0; i < 8; i++) v.push(Math.round(r() * 4294967296)); return { seed, values: v }; });
out.hash2 = [[0,0],[1,2],[42,7],[123456789,987654321],[2147483647,-1],[-5,3],[1234567,19],[20261202,0x5eed],[20991231,0x5eed]].map(([a,b]) => ({ a, b, h: M.hash2(a, b) }));
out.shuffle = [11, 99].map(seed => { const r = M.mulberry32(seed); return { seed, n: 33, result: M.shuffled([...Array(33).keys()], r) }; });
out.tierFor = []; for (const b of [0, 1, 2]) for (const base of [1, 2, 3, 4]) for (const idx of [0, 6, 7, 13, 14, 19]) out.tierFor.push({ base, idx, b, tier: M.tierFor(base, idx, b) });
// buildLevel by seed and tier
out.build = [];
for (let tier = 0; tier < M.TIERS.length; tier++) for (const s of [1, 77, 4242, 900001, 2147483000, 31337, 555, 8080, 123]) out.build.push({ seed: s, tier, level: ser(M.buildLevel(s, tier)) });
// generateLevel through a save (seed, batch bases)
out.generate = [];
for (const ps of [12345, 987654321]) {
  M.setSave({ seed: ps, batches: [{ base: 1 }, { base: 2 }, { base: 4 }], first: {}, best: {}, giveUps: {} });
  for (const num of [0, 5, 7, 14, 19, 20, 33, 40, 59]) { const lv = M.generateLevel(num); out.generate.push({ playerSeed: ps, bases: [1, 2, 4], num, tier: lv.tier, seed: lv.seed, level: ser(lv) }); }
}
out.daily = [20261201, 20261202, 20261231, 20270101, 20270615].map(dk => { const lv = M.generateDaily(dk); return { dayKey: dk, tier: lv.tier, seed: lv.seed, level: ser(lv) }; });
// countSolutions on hand-picked keys
out.count = out.build.slice(0, 6).map(b => ({ keys: b.level.targets[2].keys, pool: b.level.pool, cap: 99, count: M.countSolutions(new Set(b.level.targets[2].keys), b.level.pool, 99) }));
// judgeBatch: synthetic histories
out.judge = [];
const cases = [
  { name: "fast", base: 1, ratio: 0.5, gu: 0 }, { name: "slow", base: 2, ratio: 2.0, gu: 0 }, { name: "manyGiveUps", base: 3, ratio: 1.0, gu: 6 },
  { name: "ok", base: 2, ratio: 1.0, gu: 1 }, { name: "fastButGiveUps", base: 2, ratio: 0.5, gu: 3 }, { name: "topCap", base: 4, ratio: 0.3, gu: 0 }, { name: "bottomCap", base: 1, ratio: 3, gu: 9 },
];
for (const c of cases) for (const b of [0, 1]) {
  const s = { seed: 1, batches: [{ base: 1 }, { base: 1 }], first: {}, best: {}, giveUps: {} };
  s.batches[b].base = c.base;
  const r = M.mulberry32(c.base * 100 + b);
  for (let i = 0; i < 20; i++) { const num = b * 20 + i; const par = M.TIERS[M.tierFor(c.base, i, b)].par; const ms = Math.round(par * 1000 * c.ratio * (0.6 + r() * 0.8)); if (i % 5 === 3) s.best[num] = ms; else s.first[num] = ms; if (i % 4 === 1) s.best[num] = ms + 999; }
  for (let g = 0; g < c.gu; g++) s.giveUps[b * 20 + (g * 3) % 20] = (s.giveUps[b * 20 + (g * 3) % 20] || 0) + 1;
  M.setSave(s);
  out.judge.push({ name: c.name, batch: b, save: { batches: s.batches, first: s.first, best: s.best, giveUps: s.giveUps }, result: M.judgeBatch(b) });
}
out.meta = { source: "KraftForm HTML5 v9.1 (/mnt/project-files/lumi-blocks-html5/index.html)", made: "2026-12-02", node: process.version };
fs.writeFileSync(process.argv[2], JSON.stringify(out));
console.log(Object.fromEntries(Object.entries(out).map(([k, v]) => [k, Array.isArray(v) ? v.length : "-"])));
