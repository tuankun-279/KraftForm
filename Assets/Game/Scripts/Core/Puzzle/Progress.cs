using System;
using System.Collections.Generic;

namespace KraftForm.Core
{
    /// <summary>One batch of levels (the first has <see cref="Progress.FirstBatch"/>, the others 20): its difficulty
    /// base. Since 2026-12-23 the base no longer sets the tier of new levels (<see cref="Difficulty"/>).</summary>
    public sealed class BatchInfo
    {
        public int Base = 1;
        public bool Made = true;
    }

    /// <summary>Daily challenge state: last cleared day key, current and best streak.</summary>
    public sealed class DailyInfo
    {
        public int Last, Streak, Best;
    }

    /// <summary>
    /// Player settings. Sound (effects), music and vibration "on"/"off". Language "vi"/"en" once the player picks one
    /// in Settings; empty until then, so the game follows the phone's language (owner 2026-12-09: Vietnamese is not the default).
    /// </summary>
    public sealed class SettingsInfo
    {
        public string Sound = "on", Vibrate = "on", Lang = "", Music = "on";
    }

    /// <summary>Interstitial pacing kept between sessions (the prototype's save.ads).</summary>
    public sealed class AdsInfo
    {
        public int Left;
        public bool Rc;
    }

    /// <summary>
    /// The player's progress: the save format v1 of the HTML5 reference v9.1 (freshSave, finish, giveUp, judgeBatch,
    /// nextPlayable). Keys of the time tables are the level key: the level number, or "d" + yyyymmdd for the daily.
    /// Pure data and rules; the game layer stores it as JSON through <see cref="SafeFileStore"/>.
    /// </summary>
    public sealed class Progress
    {
        public const int Version = 1;

        public int Seed;
        public List<BatchInfo> Batches = new List<BatchInfo> { new BatchInfo() };
        /// <summary>Levels in the first batch: 50 for a new save, 20 for an old save that had already moved past it.</summary>
        public int FirstBatch = Rules.FirstBatch;
        public HashSet<string> Cleared = new HashSet<string>();
        public Dictionary<string, int> Best = new Dictionary<string, int>();
        public Dictionary<string, int> First = new Dictionary<string, int>();
        public Dictionary<string, int> GiveUps = new Dictionary<string, int>();
        public int Unlocked;
        public bool SeenHowto;
        public bool TutDone;
        public DailyInfo Daily = new DailyInfo();
        public SettingsInfo Settings = new SettingsInfo();
        public AdsInfo Ads;
        /// <summary>Features unlocked so far (<see cref="KraftForm.Core.Features"/>); each one's event was sent.</summary>
        public HashSet<string> Features = new HashSet<string>();
        /// <summary>Features whose "look here" hand was shown (or is not needed, for saves that already passed them).</summary>
        public HashSet<string> Pointed = new HashSet<string>();
        /// <summary>The first hint ever is free of the time penalty; true once it was used.</summary>
        public bool FreeHintUsed;
        /// <summary>Hints the player holds (<see cref="HintWallet"/>).</summary>
        public int Hints;
        /// <summary>The start hints were given (once, when the hint button opened or on the update for older saves).</summary>
        public bool HintStartGiven;

        /// <summary>
        /// Tier of every level opened so far, by level key, fixed at its first start: a Remote Config change or a check
        /// never moves a level the player has seen.
        /// </summary>
        public Dictionary<string, int> Tiers = new Dictionary<string, int>();
        /// <summary>The part of <see cref="GiveUps"/> that came after the level's first clear: replays never feed a check.</summary>
        public Dictionary<string, int> ReplayGiveUps = new Dictionary<string, int>();
        /// <summary>Tiers added to the ramp for this player, moved by the checks.</summary>
        public int DiffOffset;
        /// <summary>
        /// An older save's last level on the old formula (0-based) until its starting offset is settled, else -1. It
        /// waits for the next new level because Remote Config is not applied yet when the save loads.
        /// </summary>
        public int DiffStartAt = -1;

        /// <summary>The 1-based level the player has reached (the first one not yet cleared).</summary>
        public int ReachedLevel => Unlocked + 1;

        public bool Has(string feature) => Features.Contains(feature);

        /// <summary>The feature is open and its hand has not been shown yet.</summary>
        public bool NeedsPointer(string feature) => Features.Contains(feature) && !Pointed.Contains(feature);

        public void MarkPointed(string feature) => Pointed.Add(feature);

        /// <summary>Unlock every feature whose level the player has reached. Returns the new ones (send one event each).</summary>
        public List<string> CheckUnlocks()
        {
            var opened = new List<string>();
            foreach (var f in KraftForm.Core.Features.All)
                if (ReachedLevel >= KraftForm.Core.Features.LevelOf(f) && Features.Add(f)) opened.Add(f);
            return opened;
        }

        /// <summary>
        /// A save from before staged unlocks: features the player already passed open at once without a hand (their
        /// event is still sent once by the next <see cref="CheckUnlocks"/>).
        /// </summary>
        public void MigrateFeatures()
        {
            foreach (var f in KraftForm.Core.Features.All)
                if (ReachedLevel >= KraftForm.Core.Features.LevelOf(f)) Pointed.Add(f);
        }

        /// <summary>freshSave(): a new player with a random seed in [0, 2^31).</summary>
        public static Progress Fresh(int seed) => new Progress { Seed = seed & int.MaxValue };

        public static string KeyOf(int num) => num.ToString(System.Globalization.CultureInfo.InvariantCulture);
        public static string DailyKeyOf(int dayKey) => "d" + dayKey.ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>The level Play starts: the first not yet cleared, capped at the last generated level.</summary>
        public int NextPlayable() => Math.Min(Unlocked, TotalLevels - 1);

        /// <summary>Every generated level is cleared: Play opens the batch screen instead.</summary>
        public bool PendingBatch => Unlocked >= TotalLevels;

        /// <summary>Levels generated so far (every batch).</summary>
        public int TotalLevels => Rules.LevelsIn(Batches.Count, FirstBatch);

        /// <summary>The batch level <paramref name="num"/> belongs to.</summary>
        public int BatchOf(int num) => Rules.BatchOf(num, FirstBatch);

        /// <summary>Number of the first level of batch <paramref name="b"/>.</summary>
        public int BatchStart(int b) => Rules.BatchStart(b, FirstBatch);

        /// <summary>Levels in batch <paramref name="b"/>.</summary>
        public int BatchSize(int b) => Rules.BatchSize(b, FirstBatch);

        /// <summary>Numbered levels cleared (daily keys not counted).</summary>
        public int ClearedLevels()
        {
            int n = 0;
            foreach (var k in Cleared) if (k.Length > 0 && k[0] != 'd') n++;
            return n;
        }

        /// <summary>Base of batch b (1 when it has none yet, like the prototype's <c>|| 1</c>).</summary>
        public int BaseOf(int b) => b >= 0 && b < Batches.Count && Batches[b].Base > 0 ? Batches[b].Base : 1;

        // ---------- difficulty (2026-12-23) ----------

        /// <summary>The offset in use: the saved one, or the starting offset of an older save that is not settled yet.</summary>
        int OffsetNow => DiffStartAt >= 0 && Tiers.TryGetValue(KeyOf(DiffStartAt), out int last)
            ? Difficulty.StartOffset(last, DiffStartAt + 1, Tuning.Current) : DiffOffset;

        void SettleStartOffset()
        {
            DiffOffset = OffsetNow;
            DiffStartAt = -1;
        }

        /// <summary>Tier of level <paramref name="num"/>: the fixed one once it was opened, else what it would get now.</summary>
        public int TierOf(int num) => Tiers.TryGetValue(KeyOf(num), out int t) ? t : Difficulty.TierAt(num, OffsetNow, Tuning.Current);

        /// <summary>Fix the tier of level <paramref name="num"/> at its first start. True when it is new (save it).</summary>
        public bool OpenLevel(int num)
        {
            string key = KeyOf(num);
            if (Tiers.ContainsKey(key)) return false;
            SettleStartOffset();
            Tiers[key] = TierOf(num);
            return true;
        }

        /// <summary>
        /// A save from before 2026-12-23: every level up to the current one keeps the tier of the old batch formula, so
        /// best times and the level in progress do not move; the levels after it follow the new ramp.
        /// </summary>
        public void MigrateDifficulty()
        {
            int last = Math.Min(Unlocked, TotalLevels - 1);
            for (int num = 0; num <= last; num++)
            {
                int b = BatchOf(num);
                Tiers[KeyOf(num)] = Rules.TierFor(BaseOf(b), num - BatchStart(b), b);
            }
            DiffOffset = 0;
            DiffStartAt = last;
        }

        /// <summary>After the first clear of level <paramref name="num"/>: when a check is due, judge the last levels and move the offset.</summary>
        DifficultyCheck CheckDifficulty(int num)
        {
            var t = Tuning.Current;
            int every = t.DiffCheckEvery;
            if (every <= 0 || (num + 1) % every != 0) return default;
            var ratios = new List<double>(every);
            int gu = 0;
            for (int i = num + 1 - every; i <= num; i++)
            {
                string k = KeyOf(i);
                if (GiveUps.TryGetValue(k, out int g)) gu += g - (ReplayGiveUps.TryGetValue(k, out int r) ? r : 0);
                if (First.TryGetValue(k, out int ms) || Best.TryGetValue(k, out ms)) ratios.Add(ms / 1000.0 / Rules.Tiers[TierOf(i)].Par);
            }
            int delta = Difficulty.Judge(ratios, gu, every, t, out double median);
            SettleStartOffset();
            // from the clamped tier, so an offset never builds up past the top or the bottom
            int next = Difficulty.ClampTier(Difficulty.TierAt(num + 1, DiffOffset, t) + delta);
            DiffOffset = next - Difficulty.Ramp(num + 1, t);
            return new DifficultyCheck(num + 1, delta, DiffOffset, next, median, gu);
        }

        /// <summary>The outcome of <see cref="RecordClear"/>, for the result popup.</summary>
        public readonly struct ClearResult
        {
            public readonly int Ms;
            /// <summary>Previous best (ms), or -1 when there was none.</summary>
            public readonly int PrevBest;
            public readonly bool IsBest, FirstClear, EndOfBatch;
            /// <summary>
            /// Daily clears that reached a streak reward day: hints earned by the week and the month reward (before the
            /// cap) and how many of them were added (the rest was over <see cref="Tuning.HintMax"/>).
            /// </summary>
            public readonly int StreakWeekHints, StreakMonthHints, StreakHintsAdded;
            /// <summary>The difficulty check this clear ran, if one was due.</summary>
            public readonly DifficultyCheck Check;
            public ClearResult(int ms, int prev, bool isBest, bool first, bool endOfBatch, int week = 0, int month = 0, int added = 0,
                DifficultyCheck check = default)
            {
                Check = check;
                Ms = ms; PrevBest = prev; IsBest = isBest; FirstClear = first; EndOfBatch = endOfBatch;
                StreakWeekHints = week; StreakMonthHints = month; StreakHintsAdded = added;
            }
            /// <summary>This clear hit a streak reward day.</summary>
            public bool StreakReward => StreakWeekHints + StreakMonthHints > 0;
            /// <summary>The "new best" ribbon shows only when there was an earlier time to beat.</summary>
            public bool ShowNewBest => IsBest && PrevBest >= 0;
        }

        /// <summary>finish(): store best and first times, mark cleared, unlock the next level or count the daily streak.</summary>
        public ClearResult RecordClear(Level lv, int ms, int todayKey, int yesterdayKey)
        {
            string key = lv.Key;
            bool hadPrev = Best.TryGetValue(key, out int prev);
            bool isBest = !hadPrev || ms < prev;
            if (isBest) Best[key] = ms;
            if (!First.ContainsKey(key)) First[key] = ms;
            bool firstClear = !Cleared.Contains(key);
            Cleared.Add(key);
            int week = 0, month = 0, added = 0;
            if (lv.IsDaily)
            {
                int lastBefore = Daily.Last;
                DailyStreak.OnClear(ref Daily.Last, ref Daily.Streak, ref Daily.Best, lv.DailyKey, yesterdayKey);
                // only the clear that moves the streak to a new day can earn its reward (a replay the same day cannot)
                if (Daily.Last != lastBefore)
                {
                    HintWallet.StreakReward(Daily.Streak, out week, out month);
                    added = HintWallet.Grant(this, week + month);
                }
            }
            else if (lv.Num >= Unlocked) Unlocked = lv.Num + 1;
            var check = firstClear && !lv.IsDaily ? CheckDifficulty(lv.Num) : default;
            bool endOfBatch = !lv.IsDaily && lv.Num == TotalLevels - 1 && firstClear;
            return new ClearResult(ms, hadPrev ? prev : -1, isBest, firstClear, endOfBatch, week, month, added, check);
        }

        public void RecordGiveUp(Level lv)
        {
            GiveUps.TryGetValue(lv.Key, out int n);
            GiveUps[lv.Key] = n + 1;
            if (lv.IsDaily || !Cleared.Contains(lv.Key)) return;
            ReplayGiveUps.TryGetValue(lv.Key, out int r);
            ReplayGiveUps[lv.Key] = r + 1;
        }

        /// <summary>judgeBatch(b) from this save.</summary>
        public BatchVerdict Judge(int b)
        {
            var first = new Dictionary<int, long>();
            var best = new Dictionary<int, long>();
            var gu = new Dictionary<int, int>();
            for (int i = 0, start = BatchStart(b), size = BatchSize(b); i < size; i++)
            {
                int num = start + i;
                string k = KeyOf(num);
                if (First.TryGetValue(k, out int f)) first[num] = f;
                if (Best.TryGetValue(k, out int bs)) best[num] = bs;
                if (GiveUps.TryGetValue(k, out int g)) gu[num] = g;
            }
            return Adaptive.JudgeBatch(b, BaseOf(b), first, best, gu, FirstBatch);
        }

        /// <summary>Open batch b + 1 with the verdict's base (once).</summary>
        public void AddBatchAfter(int b, int nextBase)
        {
            if (Batches.Count == b + 1) Batches.Add(new BatchInfo { Base = nextBase, Made = true });
        }

        /// <summary>Settings are kept; everything else starts over (Settings > Reset progress).</summary>
        public static Progress ResetKeepingSettings(Progress old, int newSeed)
        {
            var p = Fresh(newSeed);
            if (old != null) p.Settings = old.Settings;   // features lock again: the player starts over at level 1
            return p;
        }

        /// <summary>rateOf(): 3 stars at or under 0.6 par, 2 under par, 1 under 1.6 par, else 0 (shown as 1 star).</summary>
        public static int Rate(int ms, int tier)
        {
            double r = ms / 1000.0 / Rules.Tiers[tier].Par;
            return r <= 0.6 ? 3 : r <= 1 ? 2 : r <= 1.6 ? 1 : 0;
        }
    }
}
