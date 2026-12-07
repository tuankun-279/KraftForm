using System.IO;
using KraftForm.Core;
using KraftForm.Game;
using NUnit.Framework;

namespace KraftForm.Tests
{
    public class ProgressTests
    {
        static Level Lv(int num) => new Level { Num = num, Batch = Rules.BatchOf(num, Rules.FirstBatch), Idx = num - Rules.BatchStart(Rules.BatchOf(num, Rules.FirstBatch), Rules.FirstBatch), Pool = new int[0], Targets = new Target[0] };
        static Level Daily(int dk) => new Level { Num = -1, Batch = -1, DailyKey = dk, Pool = new int[0], Targets = new Target[0] };

        [Test]
        public void Clear_StoresBestAndFirst_UnlocksTheNextLevel()
        {
            var p = Progress.Fresh(7);
            Assert.AreEqual(0, p.NextPlayable());
            var r = p.RecordClear(Lv(0), 30000, 20261203, 20261202);
            Assert.IsTrue(r.FirstClear); Assert.IsTrue(r.IsBest); Assert.IsFalse(r.ShowNewBest, "no ribbon on a first clear");
            Assert.AreEqual(1, p.Unlocked);
            Assert.AreEqual(1, p.NextPlayable());
            r = p.RecordClear(Lv(0), 25000, 20261203, 20261202);
            Assert.IsFalse(r.FirstClear); Assert.IsTrue(r.ShowNewBest);
            Assert.AreEqual(25000, p.Best["0"]);
            Assert.AreEqual(30000, p.First["0"], "first time is kept");
            r = p.RecordClear(Lv(0), 40000, 20261203, 20261202);
            Assert.IsFalse(r.IsBest);
            Assert.AreEqual(1, p.ClearedLevels());
        }

        [Test]
        public void LastLevelOfABatch_EndsTheBatch_AndPlayWaitsForTheNextOne()
        {
            // the first batch has 50 levels (owner, 2026-12-07), every later one 20
            var p = Progress.Fresh(7);
            for (int i = 0; i < 49; i++) Assert.IsFalse(p.RecordClear(Lv(i), 1000, 1, 0).EndOfBatch);
            Assert.IsTrue(p.RecordClear(Lv(49), 1000, 1, 0).EndOfBatch);
            Assert.IsTrue(p.PendingBatch);
            Assert.AreEqual(49, p.NextPlayable());
            var v = p.Judge(0);
            p.AddBatchAfter(0, v.Next);
            p.AddBatchAfter(0, v.Next);
            Assert.AreEqual(2, p.Batches.Count, "added once");
            Assert.IsFalse(p.PendingBatch);
            Assert.AreEqual(50, p.NextPlayable());
            Assert.AreEqual(70, p.TotalLevels, "batch 2 has 20");
            for (int i = 50; i < 69; i++) Assert.IsFalse(p.RecordClear(Lv(i), 1000, 1, 0).EndOfBatch);
            Assert.IsTrue(p.RecordClear(Lv(69), 1000, 1, 0).EndOfBatch);
        }

        [Test]
        public void Daily_CountsTheStreak_AndIsNotALevel()
        {
            var p = Progress.Fresh(7);
            p.RecordClear(Daily(20261202), 50000, 20261202, 20261201);
            p.RecordClear(Daily(20261203), 50000, 20261203, 20261202);
            Assert.AreEqual(2, p.Daily.Streak);
            Assert.AreEqual(0, p.Unlocked);
            Assert.AreEqual(0, p.ClearedLevels());
            Assert.AreEqual(50000, p.Best["d20261203"]);
        }

        [TestCase(18000, 30, 3)]
        [TestCase(18001, 30, 2)]
        [TestCase(30000, 30, 2)]
        [TestCase(48000, 30, 1)]
        [TestCase(48001, 30, 0)]
        public void Rate_MatchesTheReference(int ms, int par, int stars)
        {
            Assert.AreEqual(30, Rules.Tiers[0].Par);
            Assert.AreEqual(stars, Progress.Rate(ms, 0));
        }

        [Test]
        public void Json_RoundTrips_AndRejectsDamage()
        {
            var p = Progress.Fresh(12345);
            p.RecordClear(Lv(0), 31000, 20261203, 20261202);
            p.RecordGiveUp(Lv(1));
            p.RecordClear(Daily(20261203), 41000, 20261203, 20261202);
            p.SeenHowto = true; p.TutDone = true;
            p.Settings.Lang = "en"; p.Settings.Sound = "off";
            p.Ads = new AdsInfo { Left = 2, Rc = true };
            string json = SaveCodec.ToJson(p);
            Assert.IsTrue(SaveCodec.IsValid(json));
            var q = SaveCodec.FromJson(json);
            Assert.AreEqual(12345, q.Seed);
            Assert.AreEqual(1, q.Unlocked);
            Assert.AreEqual(31000, q.Best["0"]);
            Assert.AreEqual(1, q.GiveUps["1"]);
            Assert.IsTrue(q.Cleared.Contains("d20261203"));
            Assert.AreEqual(1, q.Daily.Streak);
            Assert.AreEqual("en", q.Settings.Lang);
            Assert.AreEqual("off", q.Settings.Sound);
            Assert.AreEqual(2, q.Ads.Left);
            Assert.AreEqual(json, SaveCodec.ToJson(q), "same bytes after a round trip");

            Assert.IsFalse(SaveCodec.IsValid(""));
            Assert.IsFalse(SaveCodec.IsValid("{"));
            Assert.IsFalse(SaveCodec.IsValid("{\"seed\":5}"));
            Assert.IsFalse(SaveCodec.IsValid(json.Substring(0, json.Length / 2)));
        }

        [Test]
        public void Service_RestoresFromTheBackup_OrResets_AndKeepsTheBrokenCopy()
        {
            string dir = Path.Combine(Path.GetTempPath(), "kf-save-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var s = new SaveService(dir);
                s.Load();
                Assert.AreEqual(SaveService.Issue.None, s.LoadIssue, "first run");
                s.Data.RecordClear(Lv(0), 1000, 1, 0);
                s.Persist();
                string main = Path.Combine(dir, SaveService.FileName);
                File.WriteAllText(main, "garbage");
                var t = new SaveService(dir);
                t.Load();
                Assert.AreEqual(SaveService.Issue.Restored, t.LoadIssue);
                Assert.AreEqual(1, t.Data.Unlocked);
                Assert.IsTrue(File.Exists(main + ".broken"));
                File.WriteAllText(main, "garbage");
                File.WriteAllText(main + ".bak", "garbage too");
                var u = new SaveService(dir);
                u.Load();
                Assert.AreEqual(SaveService.Issue.Reset, u.LoadIssue);
                Assert.AreEqual(0, u.Data.Unlocked);
                Assert.IsTrue(SaveCodec.IsValid(File.ReadAllText(main)), "fresh start written back");
                u.Data.Settings.Lang = "en";
                u.Data.RecordClear(Lv(0), 1000, 1, 0);
                u.ResetProgress();
                Assert.AreEqual(0, u.Data.Unlocked);
                Assert.AreEqual("en", u.Data.Settings.Lang, "reset keeps the settings");
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }
    }
}
