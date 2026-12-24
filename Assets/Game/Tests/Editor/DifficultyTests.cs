using System.Linq;
using KraftForm.Core;
using KraftForm.Game;
using NUnit.Framework;

namespace KraftForm.Tests
{
    /// <summary>The difficulty ramp, the check every N levels, the fixed tier per level and older saves (owner, 2026-12-23).</summary>
    public class DifficultyTests
    {
        [SetUp, TearDown]
        public void Restore() => Tuning.Current = new Tuning();

        static Tuning Tune(long step = 5, long peak = 6, long every = 10, double fast = 0.75, double slow = 1.5) =>
            new Tuning().WithDifficulty(step, peak, every, fast, slow);

        static Level Lv(Progress p, int num) => new Level { Num = num, Tier = p.TierOf(num), Pool = new int[0], Targets = new Target[0] };

        /// <summary>Open and clear level <paramref name="num"/> in ratio x its par.</summary>
        static Progress.ClearResult Clear(Progress p, int num, double ratio)
        {
            p.OpenLevel(num);
            return p.RecordClear(Lv(p, num), (int)(ratio * 1000 * Rules.Tiers[p.TierOf(num)].Par), 1, 0);
        }

        static DifficultyCheck ClearRange(Progress p, int from, int count, double ratio)
        {
            DifficultyCheck last = default;
            for (int i = from; i < from + count; i++) last = Clear(p, i, ratio).Check;
            return last;
        }

        static Progress RoundTrip(Progress p) => SaveCodec.FromJson(SaveCodec.ToJson(p));

        // ---------- ramp and Remote Config ----------

        [Test]
        public void Ramp_Defaults()
        {
            var p = Progress.Fresh(7);
            for (int i = 0; i < 200; i++) Assert.AreEqual(System.Math.Min(i / 5, 5), p.TierOf(i), "level " + (i + 1));
        }

        [Test]
        public void Ramp_FollowsStepAndPeak_AndTheOffsetMayPassThePeak()
        {
            var t = Tune(step: 3, peak: 4);
            Assert.AreEqual(0, Difficulty.TierAt(2, 0, t));
            Assert.AreEqual(1, Difficulty.TierAt(3, 0, t));
            Assert.AreEqual(3, Difficulty.TierAt(500, 0, t));
            Assert.AreEqual(4, Difficulty.TierAt(500, 1, t));
            Assert.AreEqual(5, Difficulty.TierAt(500, 99, t));
            Assert.AreEqual(0, Difficulty.TierAt(500, -99, t));
        }

        [TestCase(0L, 1)] [TestCase(long.MinValue, 1)] [TestCase(7L, 7)] [TestCase(long.MaxValue, 50)]
        public void Step_IsClamped(long raw, int expected) => Assert.AreEqual(expected, Tune(step: raw).DiffStepLevels);

        [TestCase(0L, 1)] [TestCase(3L, 3)] [TestCase(7L, 6)]
        public void Peak_IsClamped(long raw, int expected) => Assert.AreEqual(expected, Tune(peak: raw).DiffPeakTier);

        [TestCase(-1L, 0)] [TestCase(0L, 0)] [TestCase(1L, 5)] [TestCase(20L, 20)] [TestCase(500L, 50)]
        public void CheckEvery_IsClamped_AndZeroIsOff(long raw, int expected) => Assert.AreEqual(expected, Tune(every: raw).DiffCheckEvery);

        [TestCase(0.0, 0.0, 0.1, 0.5)]
        [TestCase(9.0, 9.0, 1.5, 5.0)]
        [TestCase(1.2, 0.6, 1.2, 1.2)]
        [TestCase(double.NaN, double.NaN, 0.75, 1.5)]
        [TestCase(double.PositiveInfinity, double.NegativeInfinity, 0.75, 1.5)]
        public void Ratios_AreClamped_AndSlowIsNeverBelowFast(double fast, double slow, double expectedFast, double expectedSlow)
        {
            var t = Tune(fast: fast, slow: slow);
            Assert.AreEqual(expectedFast, t.DiffFastRatio);
            Assert.AreEqual(expectedSlow, t.DiffSlowRatio);
        }

        [Test]
        public void RemoteDefaults_AreTheTuningDefaults()
        {
            var r = KraftServices.RemoteDefaults;
            var t = new Tuning();
            Assert.AreEqual((long)t.DiffStepLevels, r["diff_step_levels"]);
            Assert.AreEqual((long)t.DiffPeakTier, r["diff_peak_tier"]);
            Assert.AreEqual((long)t.DiffCheckEvery, r["diff_check_every"]);
            Assert.AreEqual(t.DiffFastRatio, r["diff_fast_ratio"]);
            Assert.AreEqual(t.DiffSlowRatio, r["diff_slow_ratio"]);
        }

        // ---------- fixed tier ----------

        [Test]
        public void OpenedLevel_KeepsItsTier_AfterARemoteConfigChange_AndARoundTrip()
        {
            var p = Progress.Fresh(7);
            Assert.IsTrue(p.OpenLevel(6));
            Assert.IsFalse(p.OpenLevel(6), "only once");
            Assert.AreEqual(1, p.TierOf(6));
            Tuning.Current = Tune(step: 1);
            Assert.AreEqual(1, p.TierOf(6), "opened");
            Assert.AreEqual(5, p.TierOf(7), "not opened: the new ramp");
            var q = RoundTrip(p);
            Assert.AreEqual(1, q.TierOf(6));
            Assert.IsFalse(q.OpenLevel(6));
        }

        [Test]
        public void GenerateAt_IsTheReferenceLevel_ForTheSameTier()
        {
            var gen = new LevelGenerator();
            foreach (int num in new[] { 0, 8, 30, 55 })
            {
                var a = gen.Generate(4242, num, b => 2, 50);
                var c = gen.GenerateAt(4242, num, a.Tier, 50);
                Assert.AreEqual(a.Seed, c.Seed); Assert.AreEqual(a.Tier, c.Tier);
                Assert.AreEqual(a.Num, c.Num); Assert.AreEqual(a.Batch, c.Batch); Assert.AreEqual(a.Idx, c.Idx);
                CollectionAssert.AreEqual(a.Pool, c.Pool);
            }
        }

        // ---------- checks ----------

        [TestCase(0.5, 1, 3)]
        [TestCase(1.0, 0, 2)]
        [TestCase(2.0, -1, 1)]
        public void Check_AfterTenLevels(double ratio, int delta, int tierNext)
        {
            var p = Progress.Fresh(7);
            Assert.IsFalse(ClearRange(p, 0, 9, ratio).Ran, "not before level 10");
            var c = Clear(p, 9, ratio).Check;
            Assert.IsTrue(c.Ran);
            Assert.AreEqual(10, c.Level);
            Assert.AreEqual(delta, c.Delta);
            Assert.AreEqual(delta, c.Offset);
            Assert.AreEqual(tierNext, c.TierNext);
            Assert.AreEqual(tierNext, p.TierOf(10));
            Assert.AreEqual(ratio, c.Ratio, 0.001);
        }

        [Test]
        public void Check_Off_KeepsTheOffset()
        {
            var p = Progress.Fresh(7);
            p.DiffOffset = 1;
            Tuning.Current = Tune(every: 0);
            for (int i = 0; i < 20; i++) Assert.IsFalse(Clear(p, i, 0.1).Check.Ran);
            Assert.AreEqual(1, p.DiffOffset);
            Assert.AreEqual(5, p.TierOf(20));
        }

        [TestCase(1, 1)]
        [TestCase(2, 0)]
        [TestCase(3, -1)]
        public void GiveUps_ScaleToTheWindow(int giveUps, int delta)
        {
            var p = Progress.Fresh(7);
            ClearRange(p, 0, 9, 0.5);
            p.OpenLevel(9);
            for (int i = 0; i < giveUps; i++) p.RecordGiveUp(Lv(p, 9));
            var c = Clear(p, 9, 0.5).Check;
            Assert.AreEqual(giveUps, c.GiveUps);
            Assert.AreEqual(delta, c.Delta);
        }

        [Test]
        public void ReplaysAndTheDaily_NeverRunOrFeedACheck()
        {
            var p = Progress.Fresh(7);
            ClearRange(p, 0, 9, 1.0);
            // replays: fast times and many give-ups on cleared levels, and a daily
            for (int i = 0; i < 9; i++) { Clear(p, i, 0.1); p.RecordGiveUp(Lv(p, i)); }
            var daily = new Level { Num = -1, Batch = -1, DailyKey = 20261223, Pool = new int[0], Targets = new Target[0] };
            for (int i = 0; i < 9; i++) p.RecordGiveUp(daily);
            Assert.IsFalse(p.RecordClear(daily, 1000, 20261223, 20261222).Check.Ran);
            p = RoundTrip(p);
            var c = Clear(p, 9, 1.0).Check;
            Assert.AreEqual(0, c.GiveUps);
            Assert.AreEqual(0, c.Delta);
            Assert.AreEqual(1.0, c.Ratio, 0.001);
            Assert.IsFalse(Clear(p, 9, 0.1).Check.Ran, "a replay of level 10");
            Assert.AreEqual(0, p.DiffOffset);
        }

        [Test]
        public void NoWindUp_AtTheTop()
        {
            var p = Progress.Fresh(7);
            ClearRange(p, 0, 50, 0.2);
            Assert.AreEqual(5, p.TierOf(50));
            Assert.AreEqual(0, p.DiffOffset);
            var c = ClearRange(p, 50, 10, 3);
            Assert.AreEqual(4, c.TierNext, "one slow verdict lowers it");
        }

        [Test]
        public void NoWindUp_AtTheBottom()
        {
            Tuning.Current = Tune(peak: 1);
            var p = Progress.Fresh(7);
            ClearRange(p, 0, 30, 3);
            Assert.AreEqual(0, p.TierOf(30));
            Assert.AreEqual(0, p.DiffOffset);
            Assert.AreEqual(1, ClearRange(p, 30, 10, 0.2).TierNext, "one fast verdict raises it");
        }

        [Test]
        public void NewBatch_DoesNotDropATier()
        {
            var p = Progress.Fresh(7);
            ClearRange(p, 0, 50, 1);
            p.AddBatchAfter(0, p.Judge(0).Next);
            Assert.AreEqual(5, p.TierOf(49));
            Assert.AreEqual(5, p.TierOf(50));
        }

        // ---------- older saves ----------

        /// <summary>A save as 0.2.0 and 0.3.0 wrote it: no difficulty fields.</summary>
        static string OldSave(int unlocked, int firstBatch, params int[] bases)
        {
            string Times() => string.Join(",", Enumerable.Range(0, unlocked).Select(i => "{\"k\":\"" + i + "\",\"v\":" + (20000 + i) + "}"));
            string cleared = string.Join(",", Enumerable.Range(0, unlocked).Select(i => "\"" + i + "\""));
            string batches = string.Join(",", bases.Select(b => "{\"base\":" + b + ",\"made\":true}"));
            return "{\"v\":1,\"seed\":4242,\"batches\":[" + batches + "],\"firstBatch\":" + firstBatch + ",\"cleared\":[" + cleared + "],\"best\":["
                + Times() + "],\"first\":[" + Times() + "],\"giveUps\":[],\"unlocked\":" + unlocked + ",\"seenHowto\":true,\"tutDone\":true}";
        }

        [TestCase(0, 50, new[] { 1 })]          // installed, nothing cleared
        [TestCase(4, 50, new[] { 1 })]
        [TestCase(20, 50, new[] { 1 })]
        [TestCase(37, 50, new[] { 1 })]
        [TestCase(50, 50, new[] { 1 })]         // waiting for the next batch
        [TestCase(55, 50, new[] { 1, 2 })]
        [TestCase(25, 20, new[] { 1, 2 })]
        [TestCase(45, 20, new[] { 1, 1, 1 })]
        [TestCase(45, 20, new[] { 1, 3, 4 })]
        public void OldSave_KeepsItsLevels_AndTheNextIsAtMostOneTierUp(int unlocked, int firstBatch, int[] bases)
        {
            var gen = new LevelGenerator();
            var p = SaveCodec.FromJson(OldSave(unlocked, firstBatch, bases));
            Assert.IsNotNull(p);
            int last = System.Math.Min(unlocked, p.TotalLevels - 1);
            Assert.AreEqual(last + 1, p.Tiers.Count);
            for (int i = 0; i <= last; i++)
                Assert.AreEqual(gen.Generate(p.Seed, i, p.BaseOf, p.FirstBatch).Tier, p.TierOf(i), "level " + (i + 1));

            int next = last + 1, before = p.TierOf(next);
            Assert.LessOrEqual(before, p.TierOf(last) + 1);
            var q = RoundTrip(RoundTrip(p));
            Assert.AreEqual(SaveCodec.ToJson(p), SaveCodec.ToJson(q), "migrated once");
            q.OpenLevel(next);
            Assert.AreEqual(before, q.TierOf(next));
            Assert.LessOrEqual(q.DiffOffset, 0);
            Assert.AreEqual(-1, q.DiffStartAt, "settled");
        }

        [Test]
        public void OldSave_StartOffset_UsesTheRemoteConfigThatArrivesAfterTheLoad()
        {
            var p = SaveCodec.FromJson(OldSave(20, 50, 1));   // level 21 was tier 3 of 6
            Tuning.Current = Tune(step: 2);
            Assert.AreEqual(3, p.TierOf(21));
            p.OpenLevel(21);
            Assert.AreEqual(-2, p.DiffOffset);
        }

        [Test]
        public void OldSave_CheckOnItsCurrentLevel_StartsFromTheSettledOffset()
        {
            var p = SaveCodec.FromJson(OldSave(19, 50, 1));   // the clear of level 20 runs the check
            var c = Clear(p, 19, 0.3).Check;
            Assert.AreEqual(1, c.Delta);
            Assert.AreEqual(4, c.TierNext, "3 from the start rule, then +1");
            Assert.AreEqual(-1, p.DiffStartAt);
            Assert.AreEqual(4, RoundTrip(p).TierOf(20));
        }

        // ---------- save ----------

        [Test]
        public void Save_RoundTrips()
        {
            var p = Progress.Fresh(7);
            ClearRange(p, 0, 20, 0.3);
            p.RecordGiveUp(Lv(p, 3));
            string json = SaveCodec.ToJson(p);
            var q = SaveCodec.FromJson(json);
            Assert.AreEqual(json, SaveCodec.ToJson(q));
            Assert.AreEqual(p.DiffOffset, q.DiffOffset);
            Assert.AreNotEqual(0, q.DiffOffset);
            CollectionAssert.AreEquivalent(p.Tiers, q.Tiers);
            Assert.AreEqual(1, q.ReplayGiveUps["3"]);
        }

        [Test]
        public void Save_BadValues_AreClampedOrDropped()
        {
            var p = Progress.Fresh(7);
            p.Tiers["0"] = 99; p.Tiers["1"] = -4; p.Tiers["-1"] = 2; p.Tiers["x"] = 2; p.Tiers["007"] = 2; p.Tiers["50"] = 2;
            p.DiffOffset = 1000;
            p.DiffStartAt = 30;   // no tier stored for it
            var q = RoundTrip(p);
            CollectionAssert.AreEquivalent(new[] { "0", "1" }, q.Tiers.Keys);
            Assert.AreEqual(5, q.TierOf(0));
            Assert.AreEqual(0, q.TierOf(1));
            Assert.AreEqual(5, q.DiffOffset);
            Assert.AreEqual(-1, q.DiffStartAt);
        }

        [Test]
        public void ResetProgress_StartsClean()
        {
            var p = Progress.Fresh(7);
            ClearRange(p, 0, 20, 0.3);
            p.RecordGiveUp(Lv(p, 3));
            var q = RoundTrip(Progress.ResetKeepingSettings(p, 8));
            Assert.AreEqual(0, q.DiffOffset);
            Assert.AreEqual(0, q.Tiers.Count + q.ReplayGiveUps.Count);
            Assert.AreEqual(0, q.TierOf(0));
            Assert.AreEqual(2, q.TierOf(10));
        }
    }
}
