using KraftForm.Core;
using KraftForm.Game;
using NUnit.Framework;

namespace KraftForm.Tests
{
    /// <summary>The hint wallet (owner rule 2026-12-08): start hints, spending, ad hints per attempt, streak rewards, the cap, the save.</summary>
    public class HintWalletTests
    {
        [TearDown]
        public void Restore() => Tuning.Current = new Tuning();

        static Level Lv(int num) => new Level { Num = num, Batch = Rules.BatchOf(num, Rules.FirstBatch), Idx = num - Rules.BatchStart(Rules.BatchOf(num, Rules.FirstBatch), Rules.FirstBatch), Pool = new int[0], Targets = new Target[0] };

        static Level Daily(int dayKey) => new Level { Num = -1, DailyKey = dayKey, Pool = new int[0], Targets = new Target[0] };

        static Progress ReachedLevel(int level)
        {
            var p = Progress.Fresh(1);
            for (int i = 0; i < level - 1; i++) p.RecordClear(Lv(i), 1000, 1, 0);
            return p;
        }

        /// <summary>Clear the daily on <paramref name="days"/> days in a row (day keys 1..days) and return the last result.</summary>
        static Progress.ClearResult Streak(Progress p, int from, int days, out int total)
        {
            Progress.ClearResult r = default;
            total = 0;
            for (int d = from; d < from + days; d++) { r = p.RecordClear(Daily(d), 1000, d, d - 1); total += r.StreakHintsAdded; }
            return r;
        }

        [Test]
        public void Defaults_AndClamps()
        {
            var t = new Tuning();
            Assert.AreEqual(3, t.HintStart); Assert.AreEqual(10, t.HintMax); Assert.AreEqual(1, t.HintAdPerLevel);
            Assert.AreEqual(7, t.StreakWeekDays); Assert.AreEqual(1, t.StreakWeekReward);
            Assert.AreEqual(30, t.StreakMonthDays); Assert.AreEqual(3, t.StreakMonthReward);
            var c = t.WithHintWallet(500, 0, 9, 0, -2, 1000, 50);
            Assert.AreEqual(1, c.HintMax, "max at least 1");
            Assert.AreEqual(1, c.HintStart, "start never above max");
            Assert.AreEqual(5, c.HintAdPerLevel);
            Assert.AreEqual(1, c.StreakWeekDays); Assert.AreEqual(0, c.StreakWeekReward);
            Assert.AreEqual(365, c.StreakMonthDays); Assert.AreEqual(10, c.StreakMonthReward);
            var d = t.WithHintWallet(-1, 1000, -1, 7, 1, 30, 3);
            Assert.AreEqual(0, d.HintStart); Assert.AreEqual(99, d.HintMax); Assert.AreEqual(0, d.HintAdPerLevel);
            Assert.AreEqual(6, d.HintLevel, "the other rules are kept");
        }

        [Test]
        public void StartHints_OnceWhenTheHintUnlocks()
        {
            var p = ReachedLevel(5);
            p.CheckUnlocks();
            Assert.AreEqual(0, HintWallet.GiveStart(p), "no hint button yet");
            Assert.IsFalse(p.HintStartGiven);
            p.RecordClear(Lv(4), 1000, 1, 0);
            p.CheckUnlocks();
            Assert.AreEqual(3, HintWallet.GiveStart(p));
            Assert.AreEqual(3, p.Hints);
            Assert.AreEqual(0, HintWallet.GiveStart(p), "only once");
            Assert.AreEqual(3, p.Hints);
        }

        [Test]
        public void OldSave_PastTheHint_GetsTheStartOnce_AndKeepsItThroughTheSave()
        {
            const string old = "{\"v\":1,\"seed\":5,\"batches\":[{\"base\":1,\"made\":true}],\"firstBatch\":50,\"cleared\":[],\"best\":[],\"first\":[],\"giveUps\":[],"
                + "\"unlocked\":12,\"seenHowto\":true,\"tutDone\":true,\"featuresV\":1,\"features\":[\"daily\",\"hint\"],\"pointed\":[\"daily\",\"hint\"]}";
            var p = SaveCodec.FromJson(old);
            Assert.AreEqual(0, p.Hints);
            p.CheckUnlocks();
            Assert.AreEqual(3, HintWallet.GiveStart(p));
            HintWallet.Spend(p);
            var q = SaveCodec.FromJson(SaveCodec.ToJson(p));
            Assert.AreEqual(2, q.Hints);
            Assert.IsTrue(q.HintStartGiven);
            Assert.AreEqual(0, HintWallet.GiveStart(q), "not again after the update");
        }

        [Test]
        public void Spend_TakesOne_NeverBelowZero()
        {
            var p = Progress.Fresh(1);
            p.Hints = 1;
            Assert.IsTrue(HintWallet.Spend(p));
            Assert.IsFalse(HintWallet.Spend(p));
            Assert.AreEqual(0, p.Hints);
        }

        [Test]
        public void Ad_OnlyWithNoHints_AtMostOncePerAttempt()
        {
            var p = Progress.Fresh(1);
            p.Hints = 1;
            Assert.IsFalse(HintWallet.CanWatchAd(p, 0), "hints left: no ad");
            p.Hints = 0;
            Assert.IsTrue(HintWallet.CanWatchAd(p, 0));
            Assert.IsFalse(HintWallet.CanWatchAd(p, 1), "second ad in the same attempt");
            Tuning.Current = new Tuning().WithHintWallet(3, 10, 0, 7, 1, 30, 3);
            Assert.IsFalse(HintWallet.CanWatchAd(p, 0), "hint_ad_per_level 0 turns it off");
            Tuning.Current = new Tuning().WithHintWallet(3, 10, 2, 7, 1, 30, 3);
            Assert.IsTrue(HintWallet.CanWatchAd(p, 1));
            Assert.IsFalse(HintWallet.CanWatchAd(p, 2));
        }

        [Test]
        public void AdHints_ResetOnANewAttempt()
        {
            var lv = new LevelGenerator().Build(Hash.Hash2(12345, 7), 2);
            var s = new LevelSession();
            s.Start(lv, false);
            s.AdHints = 1;
            s.Start(lv, false);   // give up / restart
            Assert.AreEqual(0, s.AdHints);
        }

        [Test]
        public void Grant_IsCappedAtMax_ExcessLost_LoweredMaxTakesNothing()
        {
            var p = Progress.Fresh(1);
            p.Hints = 8;
            Assert.AreEqual(2, HintWallet.Grant(p, 3));
            Assert.AreEqual(10, p.Hints);
            Assert.AreEqual(0, HintWallet.Grant(p, 1));
            Tuning.Current = new Tuning().WithHintWallet(3, 5, 1, 7, 1, 30, 3);
            Assert.AreEqual(0, HintWallet.Grant(p, 1));
            Assert.AreEqual(10, p.Hints, "a lowered max never takes hints away");
        }

        [Test]
        public void Streak_Week7_Gives1_Month30_Gives3_BothWhenBothHit()
        {
            var p = Progress.Fresh(1);
            var r = Streak(p, 1, 6, out int t6);
            Assert.AreEqual(0, t6);
            Assert.IsFalse(r.StreakReward);
            r = p.RecordClear(Daily(7), 1000, 7, 6);
            Assert.AreEqual(7, p.Daily.Streak);
            Assert.AreEqual(1, r.StreakWeekHints); Assert.AreEqual(0, r.StreakMonthHints); Assert.AreEqual(1, r.StreakHintsAdded);
            Assert.AreEqual(1, p.Hints);
            r = Streak(p, 8, 23, out int t30);   // days 8..30
            Assert.AreEqual(30, p.Daily.Streak);
            Assert.AreEqual(0, r.StreakWeekHints, "30 is not a multiple of 7");
            Assert.AreEqual(3, r.StreakMonthHints);
            Assert.AreEqual(1 + 3 + 3, p.Hints, "weeks 14, 21, 28 and the month");

            Tuning.Current = new Tuning().WithHintWallet(3, 99, 1, 7, 1, 35, 3);
            var q = Progress.Fresh(2);
            r = Streak(q, 1, 35, out _);
            Assert.AreEqual(1, r.StreakWeekHints); Assert.AreEqual(3, r.StreakMonthHints); Assert.AreEqual(4, r.StreakHintsAdded, "both on day 35");
        }

        [Test]
        public void Streak_RewardIsCapped_AndReplaysOrBrokenStreaksGiveNothingExtra()
        {
            var p = Progress.Fresh(1);
            p.Hints = 10;
            Streak(p, 1, 6, out _);
            var r = p.RecordClear(Daily(7), 1000, 7, 6);
            Assert.IsTrue(r.StreakReward);
            Assert.AreEqual(0, r.StreakHintsAdded, "box full: lost");
            Assert.AreEqual(10, p.Hints);

            p.Hints = 0;
            r = p.RecordClear(Daily(7), 900, 7, 6);   // the same day again
            Assert.IsFalse(r.StreakReward, "a replay the same day earns nothing");
            r = p.RecordClear(Daily(20), 900, 20, 19);   // missed days: the streak starts over at 1
            Assert.AreEqual(1, p.Daily.Streak);
            Assert.IsFalse(r.StreakReward);
            Assert.AreEqual(0, p.Hints);
        }

        [Test]
        public void ResetProgress_EmptiesTheWallet()
        {
            var p = ReachedLevel(8);
            p.CheckUnlocks();
            HintWallet.GiveStart(p);
            var r = Progress.ResetKeepingSettings(p, 9);
            Assert.AreEqual(0, r.Hints);
            Assert.IsFalse(r.HintStartGiven);
        }

        [Test]
        public void Grant_Source_Names()
        {
            Assert.AreEqual("start", HintWallet.NameOf(HintWallet.Source.Start));
            Assert.AreEqual("ad", HintWallet.NameOf(HintWallet.Source.Ad));
            Assert.AreEqual("streak_week", HintWallet.NameOf(HintWallet.Source.StreakWeek));
            Assert.AreEqual("streak_month", HintWallet.NameOf(HintWallet.Source.StreakMonth));
        }
    }
}
