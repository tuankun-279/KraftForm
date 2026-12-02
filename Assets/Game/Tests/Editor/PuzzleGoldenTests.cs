using System.Collections.Generic;
using System.IO;
using System.Linq;
using KraftForm.Core;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace KraftForm.Tests
{
    /// <summary>
    /// The C# puzzle core must give exactly what the HTML5 reference v9.1 gives. Vectors: Tools/Golden/export.js.
    /// </summary>
    public class PuzzleGoldenTests
    {
        static JObject _g;
        static JObject G => _g ??= JObject.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Game/Tests/Golden/kraftform-v91.json")));

        [Test]
        public void Prng_StreamsMatch()
        {
            foreach (var c in G["prng"])
            {
                var rng = new Mulberry32((int)c["seed"]);
                foreach (var v in c["values"]) Assert.AreEqual((uint)v, rng.NextUint(), "seed " + c["seed"]);
            }
        }

        [Test]
        public void Hash2_Matches()
        {
            foreach (var c in G["hash2"])
                Assert.AreEqual((uint)c["h"], Hash.Hash2((long)c["a"], (long)c["b"]), "hash2(" + c["a"] + ", " + c["b"] + ")");
        }

        [Test]
        public void Shuffle_Matches()
        {
            foreach (var c in G["shuffle"])
            {
                var list = Enumerable.Range(0, (int)c["n"]).ToList();
                Hash.ShuffleInPlace(list, new Mulberry32((int)c["seed"]));
                CollectionAssert.AreEqual(c["result"].Select(x => (int)x).ToArray(), list);
            }
        }

        [Test]
        public void TierFor_Matches()
        {
            foreach (var c in G["tierFor"])
                Assert.AreEqual((int)c["tier"], Rules.TierFor((int)c["base"], (int)c["idx"], (int)c["b"]), c.ToString());
        }

        [Test]
        public void Build_MatchesEverySeedAndTier()
        {
            var gen = new LevelGenerator();
            foreach (var c in G["build"])
                AssertLevel(c["level"], gen.Build((uint)c["seed"], (int)c["tier"]), "seed " + c["seed"] + " tier " + c["tier"]);
        }

        [Test]
        public void Generate_MatchesThroughPlayerSeedAndBatchBases()
        {
            var gen = new LevelGenerator();
            foreach (var c in G["generate"])
            {
                var bases = c["bases"].Select(x => (int)x).ToArray();
                var lv = gen.Generate((int)c["playerSeed"], (int)c["num"], b => b < bases.Length ? bases[b] : 0);
                string what = "player " + c["playerSeed"] + " level " + c["num"];
                Assert.AreEqual((int)c["tier"], lv.Tier, what);
                Assert.AreEqual((uint)c["seed"], lv.Seed, what);
                AssertLevel(c["level"], lv, what);
            }
        }

        [Test]
        public void Daily_Matches()
        {
            var gen = new LevelGenerator();
            foreach (var c in G["daily"])
            {
                var lv = gen.GenerateDaily((int)c["dayKey"]);
                Assert.AreEqual((int)c["tier"], lv.Tier);
                Assert.AreEqual((uint)c["seed"], lv.Seed);
                Assert.AreEqual("d" + c["dayKey"], lv.Key);
                AssertLevel(c["level"], lv, "daily " + c["dayKey"]);
            }
        }

        [Test]
        public void CountSolutions_Matches()
        {
            var gen = new LevelGenerator();
            foreach (var c in G["count"])
                Assert.AreEqual((int)c["count"], gen.CountSolutions(c["keys"].Select(x => (int)x).ToArray(), c["pool"].Select(x => (int)x).ToArray(), (int)c["cap"]));
        }

        [Test]
        public void JudgeBatch_Matches()
        {
            foreach (var c in G["judge"])
            {
                var s = c["save"];
                int b = (int)c["batch"];
                int baseTier = (int)s["batches"][b]["base"];
                var verdict = Adaptive.JudgeBatch(b, baseTier, Longs(s["first"]), Longs(s["best"]), Ints(s["giveUps"]));
                var r = c["result"];
                string what = (string)c["name"] + " batch " + b;
                Assert.AreEqual((int)r["next"], verdict.Next, what);
                Assert.AreEqual((int)r["delta"], verdict.Delta, what);
                Assert.AreEqual((int)r["gu"], verdict.GiveUps, what);
                Assert.AreEqual((long)r["total"], verdict.Total, what);
                Assert.AreEqual((long)r["median"], verdict.Median, what);
            }
        }

        [Test]
        public void GeneratorIsFastEnough_ForABatchOf20()
        {
            var gen = new LevelGenerator();
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int n = 0; n < Rules.Batch; n++) gen.Generate(12345, 40 + n, b => 4);
            sw.Stop();
            Assert.Less(sw.ElapsedMilliseconds, 2000, "20 hard levels took " + sw.ElapsedMilliseconds + " ms");
        }

        static Dictionary<int, long> Longs(JToken o) => ((JObject)o).Properties().ToDictionary(p => int.Parse(p.Name), p => (long)p.Value);
        static Dictionary<int, int> Ints(JToken o) => ((JObject)o).Properties().ToDictionary(p => int.Parse(p.Name), p => (int)p.Value);

        static void AssertLevel(JToken want, Level got, string what)
        {
            CollectionAssert.AreEqual(want["pool"].Select(x => (int)x).ToArray(), got.Pool, what + ": pool");
            Assert.AreEqual(3, got.Targets.Length, what);
            for (int t = 0; t < 3; t++)
            {
                var wt = want["targets"][t];
                var gt = got.Targets[t];
                CollectionAssert.AreEqual(wt["keys"].Select(x => (int)x).ToArray(), gt.Keys, what + ": target " + t + " keys (order matters)");
                Assert.AreEqual((int)wt["solutions"], gt.Solutions, what + ": target " + t + " solutions");
                var ws = wt["sol"].Select(x => new Placement((int)x[0], (int)x[1], (int)x[2])).ToArray();
                Assert.AreEqual(ws.Length, gt.Sol.Length, what + ": target " + t + " sol");
                for (int i = 0; i < ws.Length; i++)
                {
                    Assert.AreEqual(ws[i].Pid, gt.Sol[i].Pid, what + ": sol pid");
                    Assert.AreEqual(ws[i].R, gt.Sol[i].R, what + ": sol r");
                    Assert.AreEqual(ws[i].C, gt.Sol[i].C, what + ": sol c");
                }
            }
        }
    }
}
