using KraftForm.Core;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace KraftForm.Tests
{
    /// <summary>A drop lands on the nearest fitting spot within one cell, and the preview shows exactly that spot.</summary>
    public class SnapToNearestTests
    {
        const int Bar3 = 0, Square = 6;

        // two bars, one row down and one column right of each other: (3, 2) and (4, 3)
        static readonly int[] TwoBars = { 32, 33, 34, 43, 44, 45 };

        LevelSession _s;
        BoardLayout _l;
        BoardInput _in;

        /// <summary>A board whose first silhouette is <paramref name="keys"/> plus a far cell, so it never completes here.</summary>
        void Setup(int[] pool, params int[] keys)
        {
            var open = new int[keys.Length + 1];
            keys.CopyTo(open, 0);
            open[keys.Length] = 99;
            var none = new Placement[0];
            Start(new Level
            {
                Pool = pool,
                Targets = new[]
                {
                    new Target { Keys = open, Sol = none },
                    new Target { Keys = new[] { 90 }, Sol = none },
                    new Target { Keys = new[] { 92 }, Sol = none },
                },
            });
        }

        void Start(Level lv)
        {
            _s = new LevelSession();
            _s.Start(lv, false);
            _l = new BoardLayout();
            _l.Resize(360, 560, lv.Pool.Length);
            _in = new BoardInput(_s, _l);
        }

        /// <summary>Hold tray piece <paramref name="pid"/> with its top-left at (r, c) cells, not rounded.</summary>
        void Hold(int pid, double r, double c)
        {
            var slot = _l.Slot(pid);
            Assert.AreEqual(BoardInput.Outcome.PickedFromTray, _in.Down(1, slot.X + slot.W / 2, slot.Y + slot.H / 2, false, 0));
            var d = _in.Drag.Value;
            _in.Move(1, _l.Bx + c * _l.Cell + d.Ox, _l.Oy + r * _l.Cell + d.Oy);
        }

        void AssertLands(int pid, double r, double c, int wantR, int wantC)
        {
            Hold(pid, r, c);
            Assert.IsTrue(_in.PreviewSnap(out int pr, out int pc), "preview");
            Assert.AreEqual((wantR, wantC), (pr, pc), "preview spot");
            Assert.AreEqual(BoardInput.Outcome.Placed, _in.Up(1));
            Assert.AreEqual((wantR, wantC), (_s.Pieces[pid].OnR, _s.Pieces[pid].OnC), "landed");
        }

        void AssertReturns(int pid, double r, double c)
        {
            Hold(pid, r, c);
            Assert.IsFalse(_in.PreviewSnap(out _, out _), "preview");
            Assert.AreEqual(BoardInput.Outcome.Returned, _in.Up(1));
            Assert.IsFalse(_s.Pieces[pid].OnBoard);
        }

        [TestCase(4.6, 4.0)]
        [TestCase(3.4, 4.0)]
        [TestCase(4.0, 4.6)]
        [TestCase(4.6, 3.4)]
        [TestCase(4.0, 4.99)]
        public void MoreThanHalfACellOff_StillLands(double r, double c)
        {
            Setup(new[] { Square }, 44, 45, 54, 55);
            AssertLands(0, r, c, 4, 4);
        }

        [TestCase(5.05, 4.0)]
        [TestCase(4.0, 2.95)]
        [TestCase(4.8, 4.8)]   // 1.13 cells on the diagonal
        public void MoreThanOneCellOff_Returns(double r, double c)
        {
            Setup(new[] { Square }, 44, 45, 54, 55);
            AssertReturns(0, r, c);
        }

        [Test]
        public void NoFittingSpot_Returns()
        {
            Setup(new[] { Square }, 44, 45, 54);
            AssertReturns(0, 4, 4);
        }

        [TestCase(3.55, 2.3, 3, 2)]
        [TestCase(3.7, 2.45, 4, 3)]
        public void NearestFittingSpot_Wins(double r, double c, int wantR, int wantC)
        {
            Setup(new[] { Bar3 }, TwoBars);
            AssertLands(0, r, c, wantR, wantC);
        }

        [Test]
        public void Tie_TakesTheFirstSpot_WhenNeitherKicks()
        {
            Setup(new[] { Bar3 }, TwoBars);
            AssertLands(0, 3.6, 2.4, 3, 2);
        }

        [TestCase(3, 2, 4, 3)]
        [TestCase(4, 3, 3, 2)]
        public void Tie_PrefersTheSpotThatKicksNoPiece(int takenR, int takenC, int wantR, int wantC)
        {
            Setup(new[] { Bar3, Bar3 }, TwoBars);
            Assert.AreEqual(LevelSession.PlaceResult.Placed, _s.Place(1, takenR, takenC));
            AssertLands(0, 3.6, 2.4, wantR, wantC);
            Assert.IsTrue(_s.Pieces[1].OnBoard);
        }

        [Test]
        public void RoundedSpotThatFits_StillSwaps()
        {
            Setup(new[] { Bar3, Bar3 }, TwoBars);
            _s.Place(1, 3, 2);
            Hold(0, 3.1, 2.1);
            Assert.AreEqual(BoardInput.Outcome.Swapped, _in.Up(1));
            Assert.IsFalse(_s.Pieces[1].OnBoard);
        }

        [TestCase(1.0)]
        [TestCase(2.0)]
        public void Preview_AlwaysShowsWhereTheDropLands(double zoom)
        {
            var lv = new LevelGenerator().Build(Hash.Hash2(12345, 7), 3);
            int landed = 0, returned = 0;
            for (double r = -1.3; r < 10.5; r += 0.37)
                for (double c = -1.3; c < 10.5; c += 0.41)
                {
                    Start(lv);
                    var q = lv.Targets[2].Sol[0];
                    var own = lv.Targets[2].Sol[1];   // zoom in on where the held piece fits
                    _s.Place(q.Pid, q.R, q.C);
                    _l.ZoomAt(zoom, _l.Bx + (own.C + 1) * _l.Cell, _l.Oy + (own.R + 1) * _l.Cell);
                    int pid = own.Pid;
                    Hold(pid, r, c);
                    bool shown = _in.PreviewSnap(out int pr, out int pc);
                    var o = _in.Up(1);
                    Assert.AreEqual(shown, o == BoardInput.Outcome.Placed || o == BoardInput.Outcome.Swapped, $"({r}, {c}) {o}");
                    if (!shown) { returned++; continue; }
                    landed++;
                    if (_s.Pieces[pid].OnBoard) Assert.AreEqual((pr, pc), (_s.Pieces[pid].OnR, _s.Pieces[pid].OnC), $"({r}, {c})");
                }
            Assert.Greater(landed, 0);
            Assert.Greater(returned, 0);
        }

        [TestCase(true, 0.7)]
        [TestCase(false, 0.0)]
        public void DraggingABoardPiece_FloatsAboveAFinger_NotAboveTheMouse(bool touch, double lift)
        {
            Setup(new[] { Square }, 44, 45, 54, 55);
            _s.Place(0, 4, 4);
            double x = _l.Bx + 4.5 * _l.Cell, y = _l.Oy + 4.5 * _l.Cell;
            _in.Down(1, x, y, touch, 0);
            Assert.AreEqual(0.5 * _l.Cell, _in.Drag.Value.Oy, 1e-9, "not before it moves");
            _in.Move(1, x + 20, y);
            _in.Move(1, x + 30, y);
            Assert.AreEqual((0.5 + lift) * _l.Cell, _in.Drag.Value.Oy, 1e-9);
        }

        [Test]
        public void Resolve_DoesNotAllocate()
        {
            Setup(new[] { Bar3 }, TwoBars);
            Hold(0, 3.6, 2.4);
            _in.PreviewSnap(out _, out _);
            Assert.That(() => { _in.PreviewSnap(out _, out _); }, Is.Not.AllocatingGCMemory());
        }
    }
}
