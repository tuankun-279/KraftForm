  // ---------- adaptive difficulty ----------
  function judgeBatch(b) {
    const base = save.batches[b].base, ratios = [], times = [];
    let gu = 0;
    for (let i = 0; i < BATCH; i++) {
      const num = b * BATCH + i, ms = save.first[num] != null ? save.first[num] : save.best[num];
      gu += save.giveUps[num] || 0;
      if (ms != null) { times.push(ms); ratios.push(ms / 1000 / TIERS[tierFor(base, i, b)].par); }
    }
    ratios.sort((a, c) => a - c); times.sort((a, c) => a - c);
    const med = ratios.length ? ratios[Math.floor(ratios.length / 2)] : 1;
    let delta = 0;
    if (med < 0.75 && gu <= 2) delta = 1; else if (med > 1.5 || gu >= 6) delta = -1;
    const next = Math.max(BASE_MIN, Math.min(BASE_MAX, base + delta));
    return { base, next, delta: next - base, gu, total: times.reduce((s, x) => s + x, 0), median: times.length ? times[Math.floor(times.length / 2)] : 0 };
  }
