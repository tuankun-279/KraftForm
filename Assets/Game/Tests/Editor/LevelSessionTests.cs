using KraftForm.Core;
using NUnit.Framework;

namespace KraftForm.Tests
{
    public class LevelSessionTests
    {
        static Level MakeLevel(int tier = 2) => new LevelGenerator().Build(Hash.Hash2(12345, 7), tier);

        [Test]
        public void SolvingEachTargetInTurn_FinishesTheLevel_AndGivesPiecesBack()
        {
            var lv = MakeLevel();
            var s = new LevelSession();
            s.Start(lv, false);
            Assert.IsFalse(s.Started);
            for (int t = 0; t < 3; t++)
            {
                foreach (var p in lv.Targets[t].Sol)
                {
                    s.Tick(500);
                    Assert.AreNotEqual(LevelSession.PlaceResult.Rejected, s.Place(p.Pid, p.R, p.C), "target " + t);
                }
                Assert.IsTrue(s.Done[t], "target " + t);
                foreach (var p in lv.Targets[t].Sol) Assert.IsFalse(s.Pieces[p.Pid].OnBoard, "pieces go back to the tray");
                foreach (int k in lv.Targets[t].Keys) Assert.IsTrue(s.Board[k].Lit);
            }
            Assert.IsTrue(s.Finished);
            Assert.AreEqual(lv.Targets[0].Sol.Length + lv.Targets[1].Sol.Length + lv.Targets[2].Sol.Length, s.Moves);
        }

        [Test]
        public void ClockStartsOnFirstPlacement_AndStopsWhilePaused()
        {
            var lv = MakeLevel();
            var s = new LevelSession();
            s.Start(lv, false);
            s.Tick(1000);
            Assert.AreEqual(0, s.ElapsedMs);
            var p = lv.Targets[2].Sol[0];
            s.Place(p.Pid, p.R, p.C);
            s.Tick(1000);
            s.Pause();
            s.Tick(5000);
            s.Resume();
            s.Tick(250);
            Assert.AreEqual(1250, s.ElapsedMs);
        }

        [Test]
        public void Tutorial_DoesNotStartTheClock_OrAllowHints()
        {
            var lv = MakeLevel(0);
            var s = new LevelSession();
            s.Start(lv, true);
            var first = s.TutorialNext().Value;
            s.Place(first.Pid, first.R, first.C);
            s.Tick(1000);
            Assert.IsFalse(s.Started);
            Assert.AreEqual(LevelSession.HintResult.Unavailable, s.UseHint());
            Assert.AreEqual(1, s.TutorialPlaced());
        }

        [Test]
        public void Hint_Costs10Seconds_LocksUntilPlaced()
        {
            var lv = MakeLevel();
            var s = new LevelSession();
            s.Start(lv, false);
            Assert.AreEqual(LevelSession.HintResult.Shown, s.UseHint());
            Assert.IsTrue(s.Started);
            Assert.AreEqual(10000, s.ElapsedMs);
            Assert.AreEqual(LevelSession.HintResult.Wait, s.UseHint());
            var h = s.Hint.Value;
            s.Place(h.Pid, h.R, h.C);
            Assert.IsFalse(s.HintPending());
            Assert.AreEqual(1, s.Hints);
        }

        [Test]
        public void PlacingOverAnotherPiece_SwapsItBackToTheTray()
        {
            var lv = MakeLevel();
            var s = new LevelSession();
            s.Start(lv, false);
            var a = lv.Targets[2].Sol[0];
            Assert.AreEqual(LevelSession.PlaceResult.Placed, s.Place(a.Pid, a.R, a.C));
            // find another piece that fits over a's cells
            for (int pid = 0; pid < s.Pieces.Length; pid++)
            {
                if (pid == a.Pid) continue;
                for (int r = 0; r < Rules.N; r++)
                    for (int c = 0; c < Rules.N; c++)
                    {
                        if (!s.Fits(s.Pieces[pid].Si, r, c)) continue;
                        var sh = Shapes.All[s.Pieces[pid].Si];
                        bool overlaps = false;
                        for (int i = 0; i < sh.Count; i++) if (s.At(r + sh.Ys[i], c + sh.Xs[i]).Pid == a.Pid) overlaps = true;
                        if (!overlaps) continue;
                        Assert.AreEqual(LevelSession.PlaceResult.Swapped, s.Place(pid, r, c));
                        Assert.IsFalse(s.Pieces[a.Pid].OnBoard);
                        return;
                    }
            }
            Assert.Inconclusive("no overlapping spot in this level");
        }

        [Test]
        public void FinalMs_RoundsLikeJs_AndCaps()
        {
            var s = new LevelSession();
            s.Start(MakeLevel(), false);
            var p = s.Level.Targets[2].Sol[0];
            s.Place(p.Pid, p.R, p.C);
            s.Tick(1234.5);
            Assert.AreEqual(1235, s.FinalMs);
            s.Tick(99999999);
            Assert.AreEqual(Rules.MaxTimeMs, s.FinalMs);
        }

        [Test]
        public void CannotPlaceOutsideSilhouettes()
        {
            var s = new LevelSession();
            s.Start(MakeLevel(), false);
            // region gap: column 4 of rows 0-3 is never a silhouette cell (regions are 0-3 and 5-9)
            Assert.IsFalse(s.Fits(0, 0, 3));
        }
    }
}
