using System.Collections.Generic;
using KraftForm.Core;
using KraftForm.Game;
using NUnit.Framework;
using UnityEngine;

namespace KraftForm.Tests
{
    /// <summary>
    /// The first batch has 50 levels (owner, 2026-12-07; the reference has 20), every later batch 20. Old saves still
    /// in their first batch are topped up to 50 with their progress kept; old saves past it keep 20. Levels 1-20 are the
    /// same as before (the golden vectors do not move).
    /// </summary>
    public class FirstBatchTests
    {
        [Test]
        public void Layout_FirstBatch50_Then20()
        {
            Assert.AreEqual(50, Rules.BatchSize(0, 50));
            Assert.AreEqual(20, Rules.BatchSize(1, 50));
            Assert.AreEqual(0, Rules.BatchStart(0, 50));
            Assert.AreEqual(50, Rules.BatchStart(1, 50));
            Assert.AreEqual(70, Rules.BatchStart(2, 50));
            Assert.AreEqual(0, Rules.BatchOf(49, 50));
            Assert.AreEqual(1, Rules.BatchOf(50, 50));
            Assert.AreEqual(1, Rules.BatchOf(69, 50));
            Assert.AreEqual(2, Rules.BatchOf(70, 50));
            Assert.AreEqual(50, Rules.LevelsIn(1, 50));
            Assert.AreEqual(90, Rules.LevelsIn(3, 50));
            // the reference layout is the same formula with 20
            for (int n = 0; n < 100; n++) Assert.AreEqual(n / 20, Rules.BatchOf(n, 20));
        }

        [Test]
        public void NewSave_Has50Levels()
        {
            var p = Progress.Fresh(7);
            Assert.AreEqual(50, p.FirstBatch);
            Assert.AreEqual(50, p.TotalLevels);
            p.Unlocked = 20;
            Assert.IsFalse(p.PendingBatch, "level 21 is there");
            Assert.AreEqual(20, p.NextPlayable());
        }

        [Test]
        public void Tiers_First20Unchanged_ThenClimbToThePeak()
        {
            for (int i = 0; i < 20; i++) Assert.AreEqual(i / 7, Rules.TierFor(1, i, 0), "level " + (i + 1));
            Assert.AreEqual(2, Rules.TierFor(1, 20, 0));
            Assert.AreEqual(3, Rules.TierFor(1, 21, 0));
            Assert.AreEqual(Rules.FirstBatchPeakTier, Rules.TierFor(1, 49, 0), "never past the peak");
            Assert.AreEqual(Rules.TierFor(3, 5, 1), 3 + 0, "later batches unchanged");
        }

        [Test]
        public void Levels1To20_AreTheSameAsBefore_And21To50_AreStable()
        {
            var gen = new LevelGenerator();
            for (int n = 0; n < 20; n++)
            {
                var a = gen.Generate(4242, n, b => 1);
                var b2 = gen.Generate(4242, n, b => 1, 50);
                Assert.AreEqual(a.Seed, b2.Seed); Assert.AreEqual(a.Tier, b2.Tier);
                CollectionAssert.AreEqual(a.Pool, b2.Pool, "level " + (n + 1));
            }
            for (int n = 20; n < 50; n++)
            {
                var a = gen.Generate(4242, n, b => 1, 50);
                var b2 = gen.Generate(4242, n, b => 1, 50);
                Assert.AreEqual(0, a.Batch);
                Assert.AreEqual(n, a.Idx);
                Assert.AreEqual(a.Seed, b2.Seed);
                CollectionAssert.AreEqual(a.Pool, b2.Pool);
                Assert.AreEqual(Rules.TierFor(1, n, 0), a.Tier);
            }
            var l50 = gen.Generate(4242, 50, b => b == 1 ? 2 : 1, 50);
            Assert.AreEqual(1, l50.Batch); Assert.AreEqual(0, l50.Idx);
            Assert.AreEqual(Rules.TierFor(2, 0, 1), l50.Tier);
        }

        static string OldSave(int batches, int cleared)
        {
            // a save written before the first batch had 50: no firstBatch field
            var p = Progress.Fresh(99);
            p.Batches.Clear();
            for (int i = 0; i < batches; i++) p.Batches.Add(new BatchInfo { Base = i == 0 ? 1 : 2 });
            for (int i = 0; i < cleared; i++) { var k = Progress.KeyOf(i); p.Cleared.Add(k); p.Best[k] = p.First[k] = 20000 + i; }
            p.Unlocked = cleared;
            string json = SaveCodec.ToJson(p);
            json = json.Replace(",\"firstBatch\":" + p.FirstBatch, "");
            Assert.IsFalse(json.Contains("firstBatch"));
            return json;
        }

        [Test]
        public void OldSave_StillInBatch1_IsToppedUpTo50_WithProgressKept()
        {
            var q = SaveCodec.FromJson(OldSave(1, 20));   // finished the old 20 and was waiting for "make 20 new levels"
            Assert.IsNotNull(q);
            Assert.AreEqual(50, q.FirstBatch);
            Assert.AreEqual(50, q.TotalLevels);
            Assert.IsFalse(q.PendingBatch, "levels 21-50 are there now");
            Assert.AreEqual(20, q.NextPlayable());
            Assert.AreEqual(20, q.ClearedLevels());
            Assert.AreEqual(20019, q.Best["19"]);
            Assert.AreEqual(20, q.Unlocked);
            StringAssert.Contains("\"firstBatch\":50", SaveCodec.ToJson(q), "written back with the size");
        }

        [Test]
        public void OldSave_PastBatch1_Keeps20()
        {
            var q = SaveCodec.FromJson(OldSave(2, 25));
            Assert.AreEqual(20, q.FirstBatch);
            Assert.AreEqual(40, q.TotalLevels);
            Assert.AreEqual(1, q.BatchOf(25), "level 26 stays in batch 2");
            Assert.AreEqual(25, q.NextPlayable());
            var r = SaveCodec.FromJson(SaveCodec.ToJson(q));
            Assert.AreEqual(20, r.FirstBatch, "kept after a round trip");
        }

        [Test]
        public void Judge_CoversAll50_AndScalesTheGiveUpLimits()
        {
            var first = new Dictionary<int, long>();
            for (int i = 0; i < 50; i++) first[i] = 1000;   // far under par: +1 unless too many give-ups
            var gu = new Dictionary<int, int> { { 3, 5 } };
            Assert.AreEqual(1, Adaptive.JudgeBatch(0, 1, first, null, gu, 50).Delta, "5 give-ups in 50 is like 2 in 20");
            gu[3] = 6;
            Assert.AreEqual(0, Adaptive.JudgeBatch(0, 1, first, null, gu, 50).Delta);
            gu[3] = 15;
            Assert.AreEqual(-1, Adaptive.JudgeBatch(0, 2, first, null, gu, 50).Delta, "15 in 50 is like 6 in 20");
            var p = Progress.Fresh(7);
            for (int i = 0; i < 50; i++) { var k = Progress.KeyOf(i); p.First[k] = p.Best[k] = 30000; }
            p.GiveUps[Progress.KeyOf(45)] = 1;
            Assert.AreEqual(1, p.Judge(0).GiveUps, "level 46 counts in batch 1");
            Assert.AreEqual(30000L * 50, p.Judge(0).Total);
        }
    }
}
