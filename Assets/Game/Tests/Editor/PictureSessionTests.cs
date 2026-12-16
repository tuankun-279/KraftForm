using System;
using System.Collections.Generic;
using KraftForm.Core;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace KraftForm.Tests
{
    /// <summary>The picture mode's half-cell rules, on the five pictures of the owner's HTML demo (2026-12-15).</summary>
    public class PictureSessionTests
    {
        static readonly PictureLevel[] Demo =
        {
            new PictureLevel("heart", new[] { "d#cd#c", "######", "b####a", ".b##a.", "..ba.." }, new[]
            {
                new PicturePiece(1, 0, "#...", "b###", ".b.."),
                new PicturePiece(0, 0, "d#c", ".##"),
                new PicturePiece(1, 3, ".c#", ".#a", "da."),
                new PicturePiece(0, 3, "d#c", "#b."),
                new PicturePiece(3, 2, "#a", "ba"),
            }),
            new PictureLevel("fish", new[] { "..d##c...", ".d####c.d", "d########", "b########", ".b####a.b", "..b##a..." }, new[]
            {
                new PicturePiece(3, 3, "#c.", ".#.", ".#a"),
                new PicturePiece(1, 3, "##", "#."),
                new PicturePiece(0, 4, "bc.", ".#c", ".#a"),
                new PicturePiece(3, 7, "##", ".b"),
                new PicturePiece(2, 4, "#..", "b#.", ".#a"),
                new PicturePiece(2, 0, "d#.", "b##", ".b."),
                new PicturePiece(1, 6, "..d", "d##", "#.."),
                new PicturePiece(0, 1, ".d#c", "d#..", ".#.."),
                new PicturePiece(4, 2, "##", "b#"),
            }),
            new PictureLevel("duck", new[] { "..d#c....", "d####....", "..###...d", "..#######", "..#######", "..b#####a", "...b###a." }, new[]
            {
                new PicturePiece(4, 2, "###", "..a"),
                new PicturePiece(4, 6, ".cd", ".#a", "#a."),
                new PicturePiece(2, 7, ".d", "##", "ba"),
                new PicturePiece(0, 3, "#c", ".#", ".b"),
                new PicturePiece(4, 4, ".#.", "d##", ".#."),
                new PicturePiece(5, 2, "b#.", ".b#"),
                new PicturePiece(0, 0, "..d.", "d###"),
                new PicturePiece(2, 2, "##", "##"),
                new PicturePiece(2, 4, "c..", "###", "..#"),
            }),
            new PictureLevel("cat", new[] { "c......d", "#c....d#", "########", "########", "########", "b######a", ".b####a." }, new[]
            {
                new PicturePiece(5, 1, "##c", "b#."),
                new PicturePiece(3, 2, ".d..", "####", "...b"),
                new PicturePiece(3, 5, "###", ".a#"),
                new PicturePiece(2, 4, "##", "#."),
                new PicturePiece(0, 6, ".d", "d#", "##"),
                new PicturePiece(5, 3, "b#", "#a"),
                new PicturePiece(2, 1, "###", "a#a"),
                new PicturePiece(3, 0, ".d", "##", "b."),
                new PicturePiece(4, 4, "..d.", ".c#a", "d#a."),
                new PicturePiece(0, 0, "c.", "#c", "#.", "#."),
            }),
            new PictureLevel("butterfly", new[] { "d#c...d#c", "###c.d###", "b#######a", ".b#####a.", ".d#####c.", ".##a#b##.", ".ba.#.ba." }, new[]
            {
                new PicturePiece(1, 0, "c..", "bc.", ".bc", "..b"),
                new PicturePiece(1, 2, "#c", "b#"),
                new PicturePiece(2, 2, "..#", "b#a", ".#a", ".a."),
                new PicturePiece(4, 6, ".c", "##", "ba"),
                new PicturePiece(1, 6, "..#", ".#a", "#a.", "#.."),
                new PicturePiece(2, 4, ".##", "d#."),
                new PicturePiece(4, 1, "dc", "##", "ba"),
                new PicturePiece(0, 0, "d#c", "b#.", ".bc"),
                new PicturePiece(0, 5, ".d#c", "d##."),
                new PicturePiece(4, 4, "d#", "#b", "#."),
            }),
        };

        static IEnumerable<string> Pictures() { foreach (var l in Demo) yield return l.Id; }

        static PictureLevel Find(string id) => Array.Find(Demo, l => l.Id == id);

        /// <summary>One cell cut along a diagonal: two pieces share it.</summary>
        static PictureLevel Shared() => new PictureLevel("shared", new[] { "###" }, new[]
        {
            new PicturePiece(0, 0, "#a"), new PicturePiece(0, 1, "d#"),
        });

        static PictureSession Begin(PictureLevel level) { var s = new PictureSession(); s.Start(level); return s; }

        static PictureSession.PlaceResult Solve(PictureSession s, int pid) =>
            s.Place(pid, s.Level.Pieces[pid].SolR, s.Level.Pieces[pid].SolC);

        [Test]
        public void Masks_AllowOnlyFullCellsAndDiagonalHalves()
        {
            int valid = 0;
            for (int m = 0; m < 16; m++) if (CellMask.IsValid(m)) valid++;
            Assert.AreEqual(5, valid);
            foreach (char ch in "#abcd") Assert.IsTrue(CellMask.IsValid(CellMask.Parse(ch)), ch.ToString());
            Assert.Throws<FormatException>(() => CellMask.Parse('x'));
        }

        [TestCase(0.5, 0.1, CellMask.N)]
        [TestCase(0.9, 0.5, CellMask.E)]
        [TestCase(0.5, 0.9, CellMask.S)]
        [TestCase(0.1, 0.5, CellMask.W)]
        public void QuarterAt_FindsTheTriangleUnderThePoint(double x, double y, byte quarter) =>
            Assert.AreEqual(quarter, CellMask.QuarterAt(x, y));

        [TestCaseSource(nameof(Pictures))]
        public void DemoPicture_IsCoveredByItsPieces_InExactlyOneWay(string id)
        {
            var level = Find(id);
            Assert.IsNull(level.Problem());
            Assert.AreEqual(1, PictureSolver.Count(level, 10));
        }

        [TestCaseSource(nameof(Pictures))]
        public void DemoPicture_FinishesOnlyWithTheLastPiece(string id)
        {
            var level = Find(id);
            var s = Begin(level);
            for (int i = 0; i < level.Pieces.Length; i++)
            {
                Assert.IsFalse(s.Finished);
                Assert.AreEqual(PictureSession.PlaceResult.Placed, Solve(s, i), "piece " + i);
            }
            Assert.IsTrue(s.Finished);
            Assert.AreEqual(level.Pieces.Length, s.Moves);
            foreach (var p in s.Pieces) Assert.IsTrue(p.OnBoard, "pieces stay on the board");
        }

        [Test]
        public void Problem_ReportsGapsOverlapsAndPiecesOutside()
        {
            var a = new PicturePiece(0, 0, "#");
            Assert.IsNotNull(new PictureLevel("gap", new[] { "##" }, new[] { a }).Problem());
            Assert.IsNotNull(new PictureLevel("overlap", new[] { "#" }, new[] { a, new PicturePiece(0, 0, "a") }).Problem());
            Assert.IsNotNull(new PictureLevel("outside", new[] { "#" }, new[] { new PicturePiece(0, 1, "#") }).Problem());
            Assert.IsNotNull(new PictureLevel("corner", new[] { "a" }, new[] { a }).Problem(), "a full cell does not fit a half");
        }

        [Test]
        public void Solver_CountsEveryCovering_ButNotSwapsOfEqualPieces()
        {
            var two = new PictureLevel("two", new[] { "###" }, new[] { new PicturePiece(0, 0, "#"), new PicturePiece(0, 1, "##") });
            Assert.AreEqual(2, PictureSolver.Count(two, 10));
            Assert.AreEqual(1, PictureSolver.Count(two, 1), "stops at the cap");
            var twins = new PictureLevel("twins", new[] { "##" }, new[] { new PicturePiece(0, 0, "#"), new PicturePiece(0, 1, "#") });
            Assert.AreEqual(1, PictureSolver.Count(twins, 10));
            var none = new PictureLevel("none", new[] { "#" }, new[] { new PicturePiece(0, 0, "a"), new PicturePiece(0, 0, "a") });
            Assert.AreEqual(0, PictureSolver.Count(none, 10));
        }

        [Test]
        public void SharedCell_HoldsTwoPieces_AndPicksTheTriangleUnderTheFinger()
        {
            var s = Begin(Shared());
            Solve(s, 0);
            Assert.AreEqual(0, s.PieceAt(0.2, 1.2));
            Assert.AreEqual(-1, s.PieceAt(0.8, 1.8), "the other half is still open");
            Assert.IsFalse(s.Kicks(1, 0, 1), "halves that do not overlap share the cell");
            Assert.AreEqual(PictureSession.PlaceResult.Placed, Solve(s, 1));
            Assert.AreEqual(0, s.PieceAt(0.2, 1.2));
            Assert.AreEqual(1, s.PieceAt(0.8, 1.8));
            Assert.IsTrue(s.Finished);
            Assert.AreEqual(-1, s.PieceAt(-0.1, 0));
            Assert.AreEqual(-1, s.PieceAt(0, 3));
        }

        [Test]
        public void OverlappingPiece_GoesBackToTheTray()
        {
            var s = Begin(Shared());
            Solve(s, 1);                                  // cells 1 (half) and 2
            Assert.IsTrue(s.Kicks(0, 0, 1));
            Assert.AreEqual(PictureSession.PlaceResult.Swapped, s.Place(0, 0, 1));
            Assert.IsFalse(s.Pieces[1].OnBoard);
            Assert.AreEqual(-1, s.PieceAt(0.8, 2.8), "its quarters are open again");
            Assert.IsFalse(s.Finished);
        }

        [Test]
        public void MovingAPiece_FreesItsOldPlace_AndLiftSendsItBack()
        {
            var s = Begin(Shared());
            s.Place(0, 0, 1);
            s.Place(0, 0, 0);
            Assert.AreEqual(-1, s.PieceAt(0.2, 2.2));
            s.Lift(0);
            Assert.IsFalse(s.Pieces[0].OnBoard);
            Assert.AreEqual(-1, s.PieceAt(0.5, 0.2));
        }

        [Test]
        public void Fits_OnlyInsideTheOutline()
        {
            var s = Begin(new PictureLevel("half", new[] { "#a" }, new[] { new PicturePiece(0, 0, "#a"), new PicturePiece(0, 0, "##") }));
            Assert.IsTrue(s.Fits(0, 0, 0));
            Assert.IsFalse(s.Fits(1, 0, 0), "a full cell over a cut corner");
            Assert.IsFalse(s.Fits(0, 0, 1));
            Assert.IsFalse(s.Fits(0, -1, 0));
            Assert.AreEqual(PictureSession.PlaceResult.Rejected, s.Place(1, 0, 0));
            Assert.AreEqual(0, s.Moves);
        }

        [Test]
        public void Clock_StartsOnTouch_StopsWhilePausedAndWhenDone()
        {
            var s = Begin(Shared());
            s.Tick(1000);
            Assert.AreEqual(0, s.ElapsedMs);
            s.StartClock();
            s.Tick(1000);
            s.Pause();
            s.Tick(1000);
            Assert.AreEqual(PictureSession.PlaceResult.Rejected, Solve(s, 0));
            s.Resume();
            Solve(s, 0); Solve(s, 1);
            s.Tick(1000);
            Assert.AreEqual(1000, s.FinalMs);
            s.Lift(0);
            Assert.IsTrue(s.Pieces[0].OnBoard, "nothing moves after the end");
        }

        [Test]
        public void Hint_PointsAtAPieceNotHome_AndWaitsUntilItIs()
        {
            var s = Begin(Shared());
            Solve(s, 0);
            Assert.AreEqual(PictureSession.HintResult.Shown, s.UseHint());
            Assert.AreEqual(1, s.HintPid);
            Assert.AreEqual(Tuning.Current.HintPenaltyMs, s.ElapsedMs);
            Assert.AreEqual(PictureSession.HintResult.Wait, s.UseHint());
            Assert.AreEqual(1, s.Hints);
            Solve(s, 1);
            Assert.AreEqual(-1, s.HintPid);
            Assert.AreEqual(PictureSession.HintResult.Unavailable, s.UseHint());
        }

        [Test]
        public void FreeHint_HasNoPenalty()
        {
            var s = Begin(Shared());
            Assert.AreEqual(PictureSession.HintResult.Shown, s.UseHint(free: true));
            Assert.AreEqual(0, s.ElapsedMs);
        }

        [Test]
        public void DraggingChecks_DoNotAllocate()
        {
            var s = Begin(Demo[0]);
            Solve(s, 0);
            int n = 0;
            Assert.That(() =>
            {
                for (int pid = 0; pid < s.Pieces.Length; pid++)
                    for (int r = 0; r < 4; r++)
                        for (int c = 0; c < 4; c++)
                            if (s.Fits(pid, r, c) && s.Kicks(pid, r, c)) n += s.PieceAt(r + 0.3, c + 0.6);
            }, Is.Not.AllocatingGCMemory());
        }
    }
}
