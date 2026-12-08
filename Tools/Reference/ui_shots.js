// Screenshots of the HTML5 reference screens and popups for the UI port (step 6), through its test hook window.__kraft.
//
//   node Tools/Reference/ui_shots.js <out dir> [state ...]
//
// Each state sets a save, reloads, runs a script on the page and captures 1080x1920 (360x640 CSS at DPR 3).
// Extra sizes: KF_SIZES="1080x1920,1080x2400,1536x2048" (16:9, 20:9, 4:3 at 360/360/384 CSS wide).
"use strict";
const fs = require("fs"), path = require("path"), os = require("os"), { spawn } = require("child_process");

const OUT = path.resolve(process.argv[2] || "Logs/shots");
const ONLY = process.argv.slice(3);
const EXE = ["C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe", "C:/Program Files/Google/Chrome/Application/chrome.exe"].find(p => fs.existsSync(p));
const ROOT = path.resolve(__dirname, "../..");
const PAGE = "file:///" + path.join(ROOT, "Reference/html5/index.html").replace(/\\/g, "/");
const PORT = 9334, SEED = 20261201;
const SIZES = (process.env.KF_SIZES || "1080x1920").split(",").map(s => { const [w, h] = s.split("x").map(Number); const cw = w === 1536 ? 384 : 360, dpr = w / cw; return { w, h, cw, ch: Math.round(h / dpr), dpr }; });

const base = over => Object.assign({ seed: SEED, batches: [{ base: 1, made: true }], cleared: {}, best: {}, first: {}, giveUps: {}, unlocked: 0, seenHowto: true, tutDone: true,
  daily: { last: 0, streak: 0, best: 0 }, settings: { sound: "off", vibrate: "off", lang: "vi" } }, over || {});
const played = () => { const s = base({ unlocked: 4, cleared: { 0: true, 1: true, 2: true, 3: true }, best: { 0: 21300, 1: 38100, 2: 45200, 3: 52000 }, first: { 0: 21300, 1: 38100, 2: 45200, 3: 52000 } }); return s; };
const batchDone = () => { const s = base({ unlocked: 20 }); for (let i = 0; i < 20; i++) { s.cleared[i] = true; s.best[i] = s.first[i] = 30000 + i * 2500; } s.giveUps = { 4: 1 }; return s; };

const STATES = {
  "home": { save: played(), js: `true` },
  "home-fresh": { save: base({ seenHowto: false, tutDone: false }), js: `true` },
  "map": { save: played(), js: `__kraft.show("levels"); __kraft.renderLevels(3); true`, wait: 300 },
  "map-fly": { save: played(), js: `__kraft.show("levels"); __kraft.renderLevels(3); true`, wait: 1600 },
  "howto": { save: played(), js: `__kraft.show("howto"); true` },
  "settings": { save: played(), js: `document.getElementById("hSet").click(); true` },
  "reset": { save: played(), js: `document.getElementById("hSet").click(); document.getElementById("sReset").click(); true` },
  "tutorial": { save: base({ seenHowto: true, tutDone: false }), js: `document.getElementById("hPlay").click(); true`, wait: 1200 },
  "play-chips": { save: played(), js: `__kraft.startLevel(4); const lv = __kraft.G.lv; lv.targets[0].sol.forEach(s => __kraft.place(s.pid, s.r, s.c)); true` },
  "pause": { save: played(), js: `__kraft.startLevel(4); __kraft.pause(); true` },
  "giveup-confirm": { save: played(), js: `__kraft.startLevel(4); __kraft.pause(); document.getElementById("confirmOv").classList.add("on"); true` },
  "giveup": { save: played(), js: `__kraft.startLevel(4); __kraft.pause(); document.getElementById("oRestart").click(); true` },
  "quit": { save: played(), js: `__kraft.startLevel(4); const s = __kraft.G.lv.targets[2].sol[0]; __kraft.place(s.pid, s.r, s.c); __kraft.pause(); document.getElementById("oHome").click(); true` },
  "result": { save: played(), js: `__kraft.startLevel(4); __kraft.G.started = true; __kraft.G.elapsed = 41300; __kraft.solveCurrent(); true`, wait: 1500 },
  "batch": { save: batchDone(), js: `__kraft.openBatch(0); true` },
  "save-restored": { raw: "{broken", js: `true`, bak: true },
};

const sleep = ms => new Promise(r => setTimeout(r, ms));

async function main() {
  fs.mkdirSync(OUT, { recursive: true });
  const prof = fs.mkdtempSync(path.join(os.tmpdir(), "kf-ui-"));
  const br = spawn(EXE, ["--headless=new", `--remote-debugging-port=${PORT}`, `--user-data-dir=${prof}`, "--no-first-run", "--allow-file-access-from-files", "about:blank"], { stdio: "ignore" });
  try {
    let target;
    for (let i = 0; i < 50 && !target; i++) { await sleep(200); try { target = (await (await fetch(`http://127.0.0.1:${PORT}/json/list`)).json()).find(t => t.type === "page"); } catch (e) {} }
    const ws = new WebSocket(target.webSocketDebuggerUrl);
    await new Promise((res, rej) => { ws.onopen = res; ws.onerror = rej; });
    let id = 0; const wait = new Map();
    ws.onmessage = m => { const d = JSON.parse(m.data); if (d.id && wait.has(d.id)) { wait.get(d.id)(d); wait.delete(d.id); } };
    const send = (method, params = {}) => new Promise(res => { const i = ++id; wait.set(i, res); ws.send(JSON.stringify({ id: i, method, params })); });
    const evalJs = async expr => { const r = await send("Runtime.evaluate", { expression: expr, returnByValue: true }); if (r.result.exceptionDetails) console.error(expr, JSON.stringify(r.result.exceptionDetails)); return r.result.result && r.result.result.value; };
    await send("Page.enable"); await send("Runtime.enable");
    for (const s of SIZES) {
      await send("Emulation.setDeviceMetricsOverride", { width: s.cw, height: s.ch, deviceScaleFactor: s.dpr, mobile: true });
      for (const [name, st] of Object.entries(STATES)) {
        if (ONLY.length && !ONLY.includes(name)) continue;
        await send("Page.navigate", { url: PAGE }); await sleep(900);
        const saveJs = st.raw ? `localStorage.setItem("kraftform.v1", ${JSON.stringify(st.raw)}); localStorage.setItem("kraftform.v1.bak", ${JSON.stringify(JSON.stringify(played()))});`
          : `localStorage.setItem("kraftform.v1", ${JSON.stringify(JSON.stringify(st.save))});`;
        await evalJs(`localStorage.clear(); ${saveJs} true`);
        await send("Page.reload"); await sleep(1600);
        await evalJs(st.js); await sleep(st.wait || 700);
        const r = await send("Page.captureScreenshot", { format: "png" });
        const file = path.join(OUT, `html5-${name}-${s.w}x${s.h}.png`);
        fs.writeFileSync(file, Buffer.from(r.result.data, "base64"));
        console.log("shot", file);
      }
    }
    ws.close();
  } finally { br.kill(); }
}
main().catch(e => { console.error(e); process.exit(1); });
