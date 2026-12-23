using System;
using System.Collections.Generic;
using KraftForm.Core;
using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>
    /// Progress to and from JSON (Unity JsonUtility, so dictionaries are stored as key/value lists). The shape follows
    /// the reference's save v1; <see cref="IsValid"/> is its validSave().
    /// </summary>
    public static class SaveCodec
    {
        [Serializable] sealed class Entry { public string k; public int v; }
        [Serializable] sealed class BatchDto { public int @base = 1; public bool made = true; }
        [Serializable] sealed class DailyDto { public int last, streak, best; }
        // music "" = a save from before the music switch (2026-12-10): it follows sound
        [Serializable] sealed class SettingsDto { public string sound = "on", vibrate = "on", lang = "", music = ""; }
        [Serializable] sealed class AdsDto { public int left; public bool rc; }

        [Serializable]
        sealed class Dto
        {
            public int v = Progress.Version;
            public int seed = -1;
            public BatchDto[] batches;
            /// <summary>Levels in the first batch; 0 in saves written before it existed (see <see cref="FirstBatchOf"/>).</summary>
            public int firstBatch;
            public string[] cleared;
            public Entry[] best, first, giveUps;
            public int unlocked = -1;
            public bool seenHowto, tutDone;
            public DailyDto daily;
            public SettingsDto settings;
            public bool hasAds;
            public AdsDto ads;
            /// <summary>Staged unlocks format: 0 in saves written before them (see <see cref="Progress.MigrateFeatures"/>).</summary>
            public int featuresV;
            public string[] features, pointed;
            public bool freeHintUsed;
            /// <summary>Hint wallet (2026-12-08): 0 and false in older saves, which get the start hints once.</summary>
            public int hints;
            public bool hintStartGiven;
            /// <summary>Difficulty format: 0 in saves written before 2026-12-23 (see <see cref="Progress.MigrateDifficulty"/>).</summary>
            public int diffV;
            public int diffOffset, diffStartAt = -1;
            public Entry[] tiers, replayGiveUps;
        }

        /// <summary>Current version of the staged-unlock fields.</summary>
        const int FeaturesVersion = 1;
        /// <summary>Current version of the difficulty fields.</summary>
        const int DifficultyVersion = 1;

        public static string ToJson(Progress p)
        {
            var d = new Dto
            {
                seed = p.Seed,
                batches = new BatchDto[p.Batches.Count],
                firstBatch = p.FirstBatch,
                cleared = new string[p.Cleared.Count],
                best = Entries(p.Best), first = Entries(p.First), giveUps = Entries(p.GiveUps),
                unlocked = p.Unlocked, seenHowto = p.SeenHowto, tutDone = p.TutDone,
                daily = new DailyDto { last = p.Daily.Last, streak = p.Daily.Streak, best = p.Daily.Best },
                settings = new SettingsDto { sound = p.Settings.Sound, vibrate = p.Settings.Vibrate, lang = p.Settings.Lang, music = p.Settings.Music },
                hasAds = p.Ads != null,
                ads = p.Ads != null ? new AdsDto { left = p.Ads.Left, rc = p.Ads.Rc } : new AdsDto(),
                featuresV = FeaturesVersion,
                features = Sorted(p.Features), pointed = Sorted(p.Pointed),
                freeHintUsed = p.FreeHintUsed,
                hints = p.Hints, hintStartGiven = p.HintStartGiven,
                diffV = DifficultyVersion, diffOffset = p.DiffOffset, diffStartAt = p.DiffStartAt,
                tiers = Entries(p.Tiers), replayGiveUps = Entries(p.ReplayGiveUps),
            };
            for (int i = 0; i < p.Batches.Count; i++) d.batches[i] = new BatchDto { @base = p.Batches[i].Base, made = p.Batches[i].Made };
            p.Cleared.CopyTo(d.cleared);
            Array.Sort(d.cleared, StringComparer.Ordinal);   // stable files, easy diffs
            return JsonUtility.ToJson(d);
        }

        static string[] Sorted(HashSet<string> set)
        {
            var a = new string[set.Count];
            set.CopyTo(a);
            Array.Sort(a, StringComparer.Ordinal);
            return a;
        }

        static Entry[] Entries(Dictionary<string, int> map)
        {
            var list = new List<Entry>(map.Count);
            foreach (var kv in map) list.Add(new Entry { k = kv.Key, v = kv.Value });
            list.Sort((a, b) => string.CompareOrdinal(a.k, b.k));
            return list.ToArray();
        }

        static Dto Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try { return JsonUtility.FromJson<Dto>(json); }
            catch (Exception) { return null; }
        }

        /// <summary>validSave(): a seed, at least one batch with a base, the unlocked count and the time tables.</summary>
        public static bool IsValid(string json)
        {
            var d = Parse(json);
            if (d == null || d.seed < 0 || d.unlocked < 0 || d.batches == null || d.batches.Length == 0) return false;
            foreach (var b in d.batches) if (b == null || b.@base < Rules.BaseMin || b.@base > Rules.Tiers.Length) return false;
            return d.cleared != null && d.best != null && d.first != null && d.giveUps != null;
        }

        /// <summary>The progress in <paramref name="json"/>, or null when it is not a valid save.</summary>
        public static Progress FromJson(string json)
        {
            if (!IsValid(json)) return null;
            var d = Parse(json);
            var p = Progress.Fresh(d.seed);
            p.Batches.Clear();
            foreach (var b in d.batches) p.Batches.Add(new BatchInfo { Base = b.@base, Made = b.made });
            p.FirstBatch = FirstBatchOf(d);
            foreach (var k in d.cleared) if (!string.IsNullOrEmpty(k)) p.Cleared.Add(k);
            Fill(p.Best, d.best); Fill(p.First, d.first); Fill(p.GiveUps, d.giveUps);
            p.Unlocked = d.unlocked;
            p.SeenHowto = d.seenHowto;
            p.TutDone = d.tutDone;
            if (d.daily != null) { p.Daily.Last = d.daily.last; p.Daily.Streak = d.daily.streak; p.Daily.Best = d.daily.best; }
            if (d.settings != null)
            {
                p.Settings.Sound = d.settings.sound == "off" ? "off" : "on";
                p.Settings.Vibrate = d.settings.vibrate == "off" ? "off" : "on";
                // no music field yet: a player who had sound off keeps the music off too
                p.Settings.Music = string.IsNullOrEmpty(d.settings.music) ? p.Settings.Sound : d.settings.music == "off" ? "off" : "on";
                // "vi"/"en" as saved; anything else (none yet) follows the phone. Saves from before 2026-12-09 always
                // hold "vi" or "en" and cannot tell a pick from the old default, so they keep their language.
                p.Settings.Lang = d.settings.lang == "en" || d.settings.lang == "vi" ? d.settings.lang : "";
            }
            if (d.hasAds && d.ads != null) p.Ads = new AdsInfo { Left = d.ads.left, Rc = d.ads.rc };
            if (d.features != null) foreach (var f in d.features) if (!string.IsNullOrEmpty(f)) p.Features.Add(f);
            if (d.pointed != null) foreach (var f in d.pointed) if (!string.IsNullOrEmpty(f)) p.Pointed.Add(f);
            p.FreeHintUsed = d.freeHintUsed;
            p.Hints = Math.Max(0, d.hints);
            p.HintStartGiven = d.hintStartGiven;
            if (d.featuresV < FeaturesVersion) p.MigrateFeatures();   // older save: what it already passed opens without a hand
            ReadDifficulty(p, d);
            return p;
        }

        /// <summary>The opened levels' tiers and the offset, or the migration of an older save. Bad values are clamped or dropped.</summary>
        static void ReadDifficulty(Progress p, Dto d)
        {
            if (d.diffV < DifficultyVersion) { p.MigrateDifficulty(); return; }
            if (d.tiers != null)
                foreach (var e in d.tiers)
                    if (e != null && int.TryParse(e.k, out int num) && num >= 0 && num < p.TotalLevels && Progress.KeyOf(num) == e.k)
                        p.Tiers[e.k] = Difficulty.ClampTier(e.v);
            if (d.replayGiveUps != null) Fill(p.ReplayGiveUps, d.replayGiveUps);
            p.DiffOffset = Math.Max(-Difficulty.MaxOffset, Math.Min(Difficulty.MaxOffset, d.diffOffset));
            p.DiffStartAt = d.diffStartAt >= 0 && p.Tiers.ContainsKey(Progress.KeyOf(d.diffStartAt)) ? d.diffStartAt : -1;
        }

        /// <summary>
        /// The first batch's size. Saves from before 2026-12-07 have none: one still in its first batch is topped up to
        /// <see cref="Rules.FirstBatch"/> (its levels 21-50 come from the same seed, progress kept); one that already
        /// made a second batch keeps 20, so its later levels do not move.
        /// </summary>
        static int FirstBatchOf(Dto d)
        {
            if (d.firstBatch >= Rules.Batch && d.firstBatch <= Rules.FirstBatch) return d.firstBatch;
            return d.batches.Length <= 1 ? Rules.FirstBatch : Rules.Batch;
        }

        static void Fill(Dictionary<string, int> map, Entry[] entries)
        {
            foreach (var e in entries) if (e != null && !string.IsNullOrEmpty(e.k)) map[e.k] = e.v;
        }
    }
}
