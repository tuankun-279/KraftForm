using KraftForm.Core;
using NUnit.Framework;

namespace KraftForm.Tests
{
    /// <summary>Remote Config rules for unlocks, hints and the guide: defaults, clamps, and what a change does to a save.</summary>
    public class TuningTests
    {
        [TearDown]
        public void Restore() => Tuning.Current = new Tuning();

        static Level Lv(int num) => new Level { Num = num, Batch = Rules.BatchOf(num, Rules.FirstBatch), Idx = num - Rules.BatchStart(Rules.BatchOf(num, Rules.FirstBatch), Rules.FirstBatch), Pool = new int[0], Targets = new Target[0] };

        static Progress ReachedLevel(int level)
        {
            var p = Progress.Fresh(1);
            for (int i = 0; i < level - 1; i++) p.RecordClear(Lv(i), 1000, 1, 0);
            return p;
        }

        [Test]
        public void Defaults_AreTheShippedRules()
        {
            var t = new Tuning();
            Assert.AreEqual(6, t.HintLevel);
            Assert.AreEqual(1, t.DailyLevel, "open from the start (2026-12-10)");
            Assert.IsTrue(t.HintFirstFree);
            Assert.AreEqual(Rules.HintPenaltyMs, t.HintPenaltyMs);
            Assert.AreEqual(10, t.HintPenaltySeconds);
            Assert.IsTrue(t.TutorialEnabled);
            Assert.AreEqual(6, Features.LevelOf(Features.Hint));
            Assert.AreEqual(1, Features.LevelOf(Features.Daily));
            Assert.AreEqual(int.MaxValue, Features.LevelOf("nope"));
        }

        [Test]
        public void From_RemoteDefaults_EqualsDefaults()
        {
            var t = Tuning.From(Tuning.DefaultHintLevel, Tuning.DefaultDailyLevel, true, Tuning.DefaultHintPenaltySec, true);
            var d = new Tuning();
            Assert.AreEqual(d.HintLevel, t.HintLevel);
            Assert.AreEqual(d.DailyLevel, t.DailyLevel);
            Assert.AreEqual(d.HintPenaltyMs, t.HintPenaltyMs);
        }

        [TestCase(0L, 1)]
        [TestCase(-5L, 1)]
        [TestCase(1L, 1)]
        [TestCase(40L, 40)]
        [TestCase(999L, 999)]
        [TestCase(100000L, 999)]
        [TestCase(long.MaxValue, 999)]
        [TestCase(long.MinValue, 1)]
        public void Levels_AreClampedTo1To999(long raw, int expected)
        {
            var t = Tuning.From(raw, raw, true, 10, true);
            Assert.AreEqual(expected, t.HintLevel);
            Assert.AreEqual(expected, t.DailyLevel);
        }

        [TestCase(-3.0, 0)]
        [TestCase(0.0, 0)]
        [TestCase(2.5, 2500)]
        [TestCase(60.0, 60000)]
        [TestCase(500.0, 60000)]
        [TestCase(double.NaN, 10000)]
        [TestCase(double.PositiveInfinity, 10000)]
        public void Penalty_IsClampedTo0To60Seconds(double raw, int expectedMs)
        {
            Assert.AreEqual(expectedMs, Tuning.From(6, 7, true, raw, true).HintPenaltyMs);
        }

        [Test]
        public void PenaltyZero_HintsCostNothing()
        {
            Tuning.Current = Tuning.From(6, 7, true, 0, true);
            var s = new LevelSession();
            s.Start(new LevelGenerator().Build(Hash.Hash2(12345, 7), 2), false);
            Assert.AreEqual(LevelSession.HintResult.Shown, s.UseHint());
            Assert.AreEqual(0, s.ElapsedMs);
        }

        [Test]
        public void Penalty_FollowsTheCurrentRules_AndFreeSkipsIt()
        {
            Tuning.Current = Tuning.From(6, 7, true, 4, true);
            var s = new LevelSession();
            s.Start(new LevelGenerator().Build(Hash.Hash2(12345, 7), 2), false);
            Assert.AreEqual(LevelSession.HintResult.Shown, s.UseHint(free: true));
            Assert.AreEqual(0, s.ElapsedMs, "the free first hint");
            var p = s.Hint.Value;
            s.Place(p.Pid, p.R, p.C);
            Assert.AreEqual(LevelSession.HintResult.Shown, s.UseHint());
            Assert.AreEqual(4000, s.ElapsedMs);
        }

        [Test]
        public void LoweringALevel_UnlocksAtTheNextCheck_Once()
        {
            var p = ReachedLevel(4);
            Tuning.Current = Tuning.From(6, 7, true, 10, true);
            Assert.AreEqual(0, p.CheckUnlocks().Count);
            Tuning.Current = Tuning.From(3, 4, true, 10, true);
            CollectionAssert.AreEqual(new[] { Features.Hint, Features.Daily }, p.CheckUnlocks(), "both open at once");
            Assert.AreEqual(0, p.CheckUnlocks().Count, "feature_unlocked fires once");
            Assert.IsTrue(p.NeedsPointer(Features.Hint), "the hand still points once");
        }

        [Test]
        public void RaisingALevel_NeverLocksWhatThePlayerHas()
        {
            var p = ReachedLevel(8);
            CollectionAssert.AreEquivalent(new[] { Features.Hint, Features.Daily }, p.CheckUnlocks());
            Tuning.Current = Tuning.From(50, 60, true, 10, true);
            Assert.AreEqual(0, p.CheckUnlocks().Count);
            Assert.IsTrue(p.Has(Features.Hint) && p.Has(Features.Daily));
        }

        [Test]
        public void RaisingALevel_DelaysItForPlayersBelowIt()
        {
            var p = ReachedLevel(6);
            Tuning.Current = Tuning.From(10, 12, true, 10, true);
            Assert.AreEqual(0, p.CheckUnlocks().Count);
            for (int i = 5; i < 9; i++) p.RecordClear(Lv(i), 1000, 1, 0);
            CollectionAssert.AreEqual(new[] { Features.Hint }, p.CheckUnlocks(), "at level 10");
        }

        [Test]
        public void DailyBeforeHint_Works()
        {
            var p = ReachedLevel(3);
            Tuning.Current = Tuning.From(9, 3, true, 10, true);
            CollectionAssert.AreEqual(new[] { Features.Daily }, p.CheckUnlocks());
        }
    }
}
