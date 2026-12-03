// Golden vectors for the level map scenery: the whole Map2.build() of Reference/html5/index.html (cut out of the file
// itself, not copied), which the C# MapModel + MapScenery must reproduce value for value.
//   node Tools/Golden/map_scenery_export.js Assets/Game/Tests/Golden/kraftform-v91-scenery.json
"use strict";
const fs = require("fs");
const src = fs.readFileSync(__dirname + "/core.js", "utf8");
const M = new Function("save_", "let save = save_;" + src.replace(/\bsave\b(?=\.)/g, "save") + "\nreturn { mulberry32, hash2, shuffled };")({ seed: 0, batches: [{ base: 1 }] });
const html = fs.readFileSync(__dirname + "/../../Reference/html5/index.html", "utf8");
const a = html.indexOf("const VW = 400, STEP = 125"), b = html.indexOf("// ---------- drawing ----------", a);
if (a < 0 || b < 0) throw new Error("Map2 build not found in index.html");
const build = new Function("mulberry32", "hash2", "shuffled", html.slice(a, b) + "\nreturn build;")(M.mulberry32, M.hash2, M.shuffled);
const r = v => Math.round(v * 1e9) / 1e9;
const cases = [];
for (const [seed, total] of [[20261201, 20], [12345, 40], [0, 20], [987654321, 60]]) {
  const W = build(total, seed);
  cases.push({ seed, total,
    props: W.objs.map(o => [o.type, r(o.x), r(o.y), o.r, r(o.s || 1), !!o.thatch, !!o.chimney, !!o.snow]),
    animals: W.animals.map(o => [o.type, r(o.x), r(o.y), r(o.ph), !!o.flip, !!o.pen]),
    paddies: W.paddies.map(p => [r(p.x), r(p.y), !!p.ripe]),
    fences: W.fences.map(f => [r(f.x), r(f.y)]),
    patches: W.ground.map(p => [r(p.x), r(p.y), r(p.rx), r(p.ry), p.l, r(p.rot)]),
    flowers: W.flowers.map(f => [r(f.x), r(f.y), f.c]),
    waters: W.waters.map(w => [w.kind, w.w, w.pts.length, r(w.pts[0][0]), r(w.pts[0][1]), r(w.pts[w.pts.length - 1][0]), r(w.pts[w.pts.length - 1][1])]),
    ponds: W.ponds.map(p => [r(p.x), r(p.y), p.rx, p.ry, !!p.lotus, !!p.lake]),
    reeds: W.reeds.map(e => [r(e.x), r(e.y)]),
    ducks: W.ducks.map(d => [r(d.u), r(d.sp), r(d.off), r(d.ph)]),
    boats: W.boats.map(d => [r(d.u), r(d.sp), r(d.off)]),
    puffs: W.puffs.map(p => [r(p.x), r(p.y), r(p.r)]) });
}
fs.writeFileSync(process.argv[2], JSON.stringify({ meta: { source: "Reference/html5/index.html v9.1 Map2.build", note: "never edit by hand" }, cases }));
console.log("wrote", cases.length, "cases;", cases.map(c => c.props.length + " props").join(", "));
