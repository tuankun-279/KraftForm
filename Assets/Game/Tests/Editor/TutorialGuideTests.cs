using KraftForm.Core;
using NUnit.Framework;

namespace KraftForm.Tests
{
    public class TutorialGuideTests
    {
        static Level Level1(int seed) => new LevelGenerator().Generate(seed, 0, _ => 1, Rules.FirstBatch);

        static void Place(LevelSession s, Placement p) =>
            Assert.AreNotEqual(LevelSession.PlaceResult.Rejected, s.Place(p.Pid, p.R, p.C));

        [Test]
        public void Steps_0_1_2_AreReportedOnce_InOrder_AndTheGuideEnds()
        {
            foreach (int seed in new[] { 1, 20261201, 777 })
            {
                var lv = Level1(seed);
                var s = new LevelSession();
                s.Start(lv, true);
                var g = new TutorialGuide();
                g.Begin();
                Assert.AreEqual(0, g.Step);
                var sol0 = lv.Targets[0].Sol;
                Assert.AreEqual(sol0[0].Pid, g.Target(s).Value.Pid, "step 0 points at the first piece");

                var seen = new System.Collections.Generic.List<int>();
                for (int i = 0; i < sol0.Length; i++)
                {
                    Place(s, sol0[i]);
                    Assert.IsFalse(g.OnPlaced(s));
                    seen.AddRange(g.JustDone);
                    if (i == 0 && sol0.Length > 1)
                    {
                        Assert.AreEqual(1, g.Step, "the first piece in place ends step 0");
                        Assert.AreEqual(sol0[1].Pid, g.Target(s).Value.Pid, "step 1 points at the remaining piece");
                    }
                }
                CollectionAssert.AreEqual(new[] { 0, 1 }, seen, "seed " + seed);
                Assert.AreEqual(2, g.Step);
                Assert.IsFalse(s.Started, "no clock during the guide");

                // step 2: a piece that came back from shape 1, and its place in shape 2
                var t = g.Target(s).Value;
                bool fromShape1 = false;
                foreach (var q in sol0) if (q.Pid == t.Pid) fromShape1 = true;
                bool inShape2 = false;
                foreach (var q in lv.Targets[1].Sol) if (q.Pid == t.Pid && q.R == t.R && q.C == t.C) inShape2 = true;
                Assert.IsTrue(inShape2, "seed " + seed);
                bool shared = false;
                foreach (var a in sol0) foreach (var b in lv.Targets[1].Sol) if (a.Pid == b.Pid) shared = true;
                Assert.AreEqual(shared, fromShape1, "prefers a returned piece when shape 2 uses one");

                Place(s, t);
                Assert.IsTrue(g.OnPlaced(s), "placing during step 2 ends the guide");
                CollectionAssert.AreEqual(new[] { 2 }, g.JustDone);
                Assert.IsFalse(g.Active);
                Assert.IsNull(g.Target(s));
                Assert.IsFalse(g.OnPlaced(s));
                Assert.AreEqual(0, g.JustDone.Count, "nothing reported twice");
            }
        }

        [Test]
        public void AWrongPlacement_DoesNotMoveTheGuideOn()
        {
            var lv = Level1(20261201);
            var s = new LevelSession();
            s.Start(lv, true);
            var g = new TutorialGuide();
            g.Begin();
            Place(s, lv.Targets[2].Sol[0]);   // a piece of shape 3
            g.OnPlaced(s);
            Assert.AreEqual(0, g.Step);
            Assert.AreEqual(0, g.JustDone.Count);
        }

        [Test]
        public void ClockStartsAtTheNextTouch_AfterTheGuide()
        {
            var lv = Level1(20261201);
            var s = new LevelSession();
            s.Start(lv, true);
            s.StartClock();
            Assert.IsFalse(s.Started, "touches during the guide do not start the clock");
            s.Tutorial = false;   // the guide ended
            s.Tick(1000);
            Assert.AreEqual(0, s.ElapsedMs);
            s.StartClock();
            Assert.IsTrue(s.Started);
        }
    }
}
