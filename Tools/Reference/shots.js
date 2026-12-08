// Screenshots of the HTML5 reference (Reference/html5/index.html) for the side-by-side check against the Unity port.
// Drives headless Edge (or Chrome) over the DevTools protocol, no npm packages needed (Node 22+ for WebSocket).
//
//   node Tools/Reference/shots.js <out dir> [browser exe]
//
// It plays the same states as the Unity PlayShotTests on level 1 of player seed 20261201 (PlayController.PlayerSeed):
// 01 start, 02 first shape done + one piece of shape 3 + a hint, 03 a piece dragged with the snap preview, 04 zoom 1.6x.
// Sizes: 360x640 CSS px at DPR 3 (1080x1920) and 360x800 at DPR 2 (720x1600).
"use strict";
const fs = require("fs"), path = require("path"), os = require("os"), { spawn } = require("child_process");

const OUT = path.resolve(process.argv[2] || "Logs/shots");
const EXE = process.argv[3] || ["C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe", "C:/Program Files/Google/Chrome/Application/chrome.exe"].find(p => fs.existsSync(p));
const ROOT = path.resolve(__dirname, "../..");
const PAGE = "file:///" + path.join(ROOT, "Reference/html5/index.html").replace(/\\/g, "/");
const SEED = 20261201, PORT = 9333;
const SIZES = [{ w: 1080, h: 1920, cw: 360, ch: 640, dpr: 3 }, { w: 720, h: 1600, cw: 360, ch: 800, dpr: 2 }];

// level 1 from the reference's own generator (the same code the golden vectors come from)
const src = fs.readFileSync(path.join(ROOT, "Tools/Golden/core.js"), "utf8");
const M = new Function("save_", "let save = save_;" + src.replace(/\bsave\b(?=\.)/g, "save") + "\nreturn { SHAPES, N, generateLevel };")(
  { seed: SEED, batches: [{ base: 1 }], first: {}, best: {}, giveUps: {} });
const LV = M.generateLevel(0), N = M.N;

const sleep = ms => new Promise(r => setTimeout(r, ms));

async function main() {
  fs.mkdirSync(OUT, { recursive: true });
  const prof = fs.mkdtempSync(path.join(os.tmpdir(), "kf-shots-"));
  const br = spawn(EXE, ["--headless=new", `--remote-debugging-port=${PORT}`, `--user-data-dir=${prof}`, "--no-first-run", "--allow-file-access-from-files", "about:blank"], { stdio: "ignore" });
  try {
    let target;
    for (let i = 0; i < 50 && !target; i++) { await sleep(200); try { target = (await (await fetch(`http://127.0.0.1:${PORT}/json/list`)).json()).find(t => t.type === "page"); } catch (e) {} }
    if (!target) throw new Error("browser did not start");
    const ws = new WebSocket(target.webSocketDebuggerUrl);
    await new Promise((res, rej) => { ws.onopen = res; ws.onerror = rej; });
    let id = 0; const wait = new Map();
    ws.onmessage = m => { const d = JSON.parse(m.data); if (d.id && wait.has(d.id)) { wait.get(d.id)(d); wait.delete(d.id); } };
    const send = (method, params = {}) => new Promise(res => { const i = ++id; wait.set(i, res); ws.send(JSON.stringify({ id: i, method, params })); });
    const evalJs = async expr => (await send("Runtime.evaluate", { expression: expr, returnByValue: true, awaitPromise: true })).result.result.value;
    const mouse = (type, x, y, extra = {}) => send("Input.dispatchMouseEvent", Object.assign({ type, x, y, button: "left", buttons: type === "mouseReleased" ? 0 : 1, clickCount: 1, pointerType: "mouse" }, extra));
    const shot = async (name, s) => {
      const r = await send("Page.captureScreenshot", { format: "png" });
      const file = path.join(OUT, `html5-${name}-${s.w}x${s.h}.png`);
      fs.writeFileSync(file, Buffer.from(r.result.data, "base64"));
      console.log("shot", file);
    };
    await send("Page.enable"); await send("Runtime.enable");
    for (const s of SIZES) {
      await send("Emulation.setDeviceMetricsOverride", { width: s.cw, height: s.ch, deviceScaleFactor: s.dpr, mobile: true });
      await send("Page.navigate", { url: PAGE }); await sleep(1500);
      const save = { seed: SEED, batches: [{ base: 1, made: true }], cleared: {}, best: {}, first: {}, giveUps: {}, unlocked: 0, seenHowto: true, tutDone: true,
        daily: { last: 0, streak: 0, best: 0 }, settings: { sound: "off", vibrate: "off", lang: "vi" } };
      await evalJs(`localStorage.clear(); localStorage.setItem("kraftform.v1", ${JSON.stringify(JSON.stringify(save))}); true`);
      await send("Page.reload"); await sleep(2000);
      await evalJs(`document.getElementById("hPlay").click(); true`); await sleep(800);
      await shot("01-level1-start", s);

      // the reference's layout (resize()) from the canvas rectangle
      const cr = await evalJs(`(() => { const r = document.getElementById("cv").getBoundingClientRect(); return { x: r.left, y: r.top, w: r.width, h: r.height }; })()`);
      const B = Math.min(cr.w, cr.h * 0.6), cell = B / (N + 0.5), bx = (cr.w - cell * N) / 2, oy = cell * 0.25, boardH = cell * N + cell * 0.5, ty = boardH + 14;
      const n = LV.pool.length, sw = cr.w / 3, shh = Math.max(40, (cr.h - ty) / Math.ceil(n / 3));
      const slot = i => { const row = Math.floor(i / 3), inRow = Math.min(3, n - row * 3), off = (cr.w - inRow * sw) / 2; return { x: off + (i % 3) * sw + sw / 2, y: ty + row * shh + shh / 2 }; };
      const at = (x, y) => [cr.x + x, cr.y + y];
      const drag = async (st, release = true, dx = 0, dy = 0) => {
        const sh = M.SHAPES[LV.pool[st.pid]], a = slot(st.pid);
        const tx = bx + st.c * cell + sh.w * cell / 2 + dx, tyy = oy + st.r * cell + sh.h * cell / 2 + dy;
        await mouse("mousePressed", ...at(a.x, a.y)); await sleep(30);
        await mouse("mouseMoved", ...at((a.x + tx) / 2, (a.y + tyy) / 2)); await sleep(30);
        await mouse("mouseMoved", ...at(tx, tyy)); await sleep(30);
        if (release) { await mouse("mouseReleased", ...at(tx, tyy)); await sleep(60); }
      };
      for (const st of LV.targets[0].sol) await drag(st);
      await drag(LV.targets[2].sol[0]);
      await evalJs(`document.getElementById("pHint").click(); true`); await sleep(700);
      await shot("02-level1-progress-hint", s);

      await drag(LV.targets[1].sol[0], false, 4, 3); await sleep(100);
      await shot("03-drag-preview", s);
      const back = slot(0);
      await mouse("mouseMoved", ...at(back.x, back.y)); await mouse("mouseReleased", ...at(back.x, back.y)); await sleep(100);

      await send("Input.dispatchMouseEvent", { type: "mouseWheel", x: cr.x + cr.w / 2, y: cr.y + boardH / 2, deltaX: 0, deltaY: -Math.log(1.6) / 0.0015, pointerType: "mouse" });
      await sleep(300);
      await shot("04-zoom", s);
    }
    ws.close();
  } finally {
    br.kill();
  }
}
main().catch(e => { console.error(e); process.exit(1); });
