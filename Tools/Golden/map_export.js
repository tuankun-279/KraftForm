// Golden vectors for the level map: the region order and lengths of Map2.build() in Reference/html5/index.html
// (lines ~885-896), which the C# MapModel must reproduce exactly.
//   node Tools/Golden/map_export.js Assets/Game/Tests/Golden/kraftform-v91-map.json
"use strict";
const fs = require("fs");
const src = fs.readFileSync(__dirname + "/core.js", "utf8");
const M = new Function("save_", "let save = save_;" + src.replace(/\bsave\b(?=\.)/g, "save") + "\nreturn { mulberry32, hash2, shuffled };")({ seed: 0, batches: [{ base: 1 }] });

// copied from Map2 in the reference (KINDS lengths, ORDER, nodeD and the zone loop of build())
const KINDS = { village: [380, 460], farm: [380, 460], river: [330, 400], pasture: [380, 440], forest: [380, 460], mountain: [520, 600] };
const ORDER = ["farm", "river", "pasture", "forest", "mountain", "village"];
const STEP = 125, D0 = 150, nodeD = i => D0 + i * STEP;
function zones(total, seed) {
  const R = M.mulberry32(M.hash2(seed, 0x6d61)), rr = (a, b) => a + R() * (b - a);
  const topD = nodeD(total - 1) + 700;
  const out = []; let d = -260, bag = [], prev = "";
  while (d < topD) {
    let id;
    if (!out.length) id = "village";
    else { if (!bag.length) bag = M.shuffled(ORDER, R); let j = bag.findIndex(k => k !== prev); if (j < 0) j = 0; id = bag.splice(j, 1)[0]; }
    const K = KINDS[id], len = id === "village" && !out.length ? 690 : rr(K[0], K[1]);
    out.push({ id, a: d, b: d + len }); d += len; prev = id;
  }
  return out;
}
const cases = [];
for (const seed of [20261201, 12345, 987654321, 0, 2147483647]) for (const total of [20, 40, 100]) cases.push({ seed, total, zones: zones(total, seed) });
fs.writeFileSync(process.argv[2], JSON.stringify({ meta: { source: "Reference/html5/index.html v9.1 Map2.build", note: "never edit by hand" }, cases }, null, 1));
console.log("wrote", cases.length, "cases");
