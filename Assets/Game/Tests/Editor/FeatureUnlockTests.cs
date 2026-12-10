using KraftForm.Core;
using KraftForm.Game;
using NUnit.Framework;

namespace KraftForm.Tests
{
    public class FeatureUnlockTests
    {
        static Level Lv(int num) => new Level { Num = num, Batch = Rules.BatchOf(num, Rules.FirstBatch), Idx = num - Rules.BatchStart(Rules.BatchOf(num, Rules.FirstBatch), Rules.FirstBatch), Pool = new int[0], Targets = new Target[0] };

        [Test]
        public void DailyFromTheStart_HintAt6_EachOnce()
        {
            var p = Progress.Fresh(3);
            CollectionAssert.AreEqual(new[] { Features.Daily }, p.CheckUnlocks(), "the daily is open for a new player (2026-12-10)");
            Assert.IsTrue(p.NeedsPointer(Features.Daily));
            for (int i = 0; i < 4; i++) { p.RecordClear(Lv(i), 1000, 1, 0); Assert.AreEqual(0, p.CheckUnlocks().Count, "after level " + (i + 1)); }
            Assert.IsFalse(p.Has(Features.Hint));
            p.RecordClear(Lv(4), 1000, 1, 0);   // level 5 cleared: level 6 reached
            CollectionAssert.AreEqual(new[] { Features.Hint }, p.CheckUnlocks());
            Assert.IsTrue(p.NeedsPointer(Features.Hint), "a new player gets the hand");
            Assert.AreEqual(0, p.CheckUnlocks().Count, "each feature unlocks once");
            p.MarkPointed(Features.Hint);
            Assert.IsFalse(p.NeedsPointer(Features.Hint));
        }

        [Test]
        public void DailyAt7_StillWorks_WhenRemoteConfigSetsIt()
        {
            Tuning.Current = Tuning.From(6, 7, true, 10, true);
            try
            {
                var p = Progress.Fresh(3);
                for (int i = 0; i < 5; i++) p.RecordClear(Lv(i), 1000, 1, 0);
                CollectionAssert.AreEqual(new[] { Features.Hint }, p.CheckUnlocks());
                p.RecordClear(Lv(5), 1000, 1, 0);
                CollectionAssert.AreEqual(new[] { Features.Daily }, p.CheckUnlocks());
            }
            finally { Tuning.Current = new Tuning(); }
        }

        [Test]
        public void Replays_DoNotUnlockAnything()
        {
            var p = Progress.Fresh(3);
            p.CheckUnlocks();   // the daily, open from the start
            for (int i = 0; i < 10; i++) p.RecordClear(Lv(0), 1000, 1, 0);
            Assert.AreEqual(0, p.CheckUnlocks().Count);
        }

        [Test]
        public void Unlocks_SurviveARoundTrip()
        {
            var p = Progress.Fresh(3);
            for (int i = 0; i < 6; i++) p.RecordClear(Lv(i), 1000, 1, 0);
            p.CheckUnlocks();
            p.MarkPointed(Features.Hint);
            p.FreeHintUsed = true;
            string json = SaveCodec.ToJson(p);
            var q = SaveCodec.FromJson(json);
            Assert.IsTrue(q.Has(Features.Hint) && q.Has(Features.Daily));
            Assert.IsFalse(q.NeedsPointer(Features.Hint));
            Assert.IsTrue(q.NeedsPointer(Features.Daily), "the daily hand was not shown yet");
            Assert.IsTrue(q.FreeHintUsed);
            Assert.AreEqual(0, q.CheckUnlocks().Count);
            Assert.AreEqual(json, SaveCodec.ToJson(q));
        }

        /// <summary>A save written before staged unlocks (no feature fields).</summary>
        static string OldSave(int unlocked) =>
            "{\"v\":1,\"seed\":5,\"batches\":[{\"base\":1,\"made\":true}],\"firstBatch\":50,\"cleared\":[],\"best\":[],\"first\":[],\"giveUps\":[],\"unlocked\":"
            + unlocked + ",\"seenHowto\":true,\"tutDone\":true}";

        [Test]
        public void OldSave_PastLevel7_GetsEverythingAtOnce_WithoutHands_EventsOnce()
        {
            var p = SaveCodec.FromJson(OldSave(12));
            Assert.IsNotNull(p);
            CollectionAssert.AreEquivalent(new[] { Features.Hint, Features.Daily }, p.CheckUnlocks(), "feature_unlocked fires once for each");
            Assert.IsFalse(p.NeedsPointer(Features.Hint));
            Assert.IsFalse(p.NeedsPointer(Features.Daily));
            Assert.IsFalse(p.FreeHintUsed);
            var q = SaveCodec.FromJson(SaveCodec.ToJson(p));
            Assert.AreEqual(0, q.CheckUnlocks().Count, "not again after the save is written in the new format");
        }

        [Test]
        public void OldSave_AtLevel6_GetsTheHintAndTheDailyAtOnce_WithoutHands()
        {
            var p = SaveCodec.FromJson(OldSave(5));
            CollectionAssert.AreEquivalent(new[] { Features.Hint, Features.Daily }, p.CheckUnlocks());
            Assert.IsFalse(p.NeedsPointer(Features.Hint));
            Assert.IsFalse(p.NeedsPointer(Features.Daily));
        }

        [Test]
        public void OldSave_Early_KeepsTheStagedUnlocks()
        {
            var p = SaveCodec.FromJson(OldSave(2));
            CollectionAssert.AreEqual(new[] { Features.Daily }, p.CheckUnlocks(), "only the daily, open from the start");
            for (int i = 2; i < 5; i++) p.RecordClear(Lv(i), 1000, 1, 0);
            CollectionAssert.AreEqual(new[] { Features.Hint }, p.CheckUnlocks());
            Assert.IsTrue(p.NeedsPointer(Features.Hint), "reached after the update: the hand shows");
        }

        [Test]
        public void ResetProgress_LocksTheFeaturesAgain()
        {
            var p = SaveCodec.FromJson(OldSave(12));
            p.CheckUnlocks();
            var r = Progress.ResetKeepingSettings(p, 9);
            Assert.IsFalse(r.Has(Features.Hint));
            CollectionAssert.AreEqual(new[] { Features.Daily }, r.CheckUnlocks(), "the hint locks again; the daily is open from the start");
        }

        [Test]
        public void FirstHint_IsFree_LaterHintsCostTenSeconds()
        {
            var lv = new LevelGenerator().Build(Hash.Hash2(12345, 7), 2);
            var s = new LevelSession();
            s.Start(lv, false);
            Assert.AreEqual(LevelSession.HintResult.Shown, s.UseHint(free: true));
            Assert.AreEqual(0, s.ElapsedMs, "no penalty");
            Assert.AreEqual(1, s.Hints);
            Assert.IsTrue(s.Started, "a hint still starts the clock");
            var h = s.Hint.Value;
            s.Place(h.Pid, h.R, h.C);
            Assert.AreEqual(LevelSession.HintResult.Shown, s.UseHint());
            Assert.AreEqual(Rules.HintPenaltyMs, s.ElapsedMs);
        }
    }
}
