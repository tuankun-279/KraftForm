using KraftForm.Core;
using KraftForm.Game;
using NUnit.Framework;

namespace KraftForm.Tests
{
    /// <summary>The drag motion: pieces start where they were last drawn and end exactly in their place, on time.</summary>
    public class PieceMotionTests
    {
        const double Eps = 1e-6;

        LevelSession _s;
        BoardLayout _l;
        BoardInput _in;
        PieceMotion _m;
        Placement _p;

        [SetUp]
        public void SetUp()
        {
            var lv = new LevelGenerator().Build(Hash.Hash2(12345, 7), 2);
            _s = new LevelSession();
            _s.Start(lv, false);
            _l = new BoardLayout();
            _l.Resize(360, 560, lv.Pool.Length);
            _in = new BoardInput(_s, _l);
            _m = new PieceMotion();
            _p = lv.Targets[2].Sol[0];
            Frame(0);
        }

        void Frame(double ms, BoardView.Guide guide = default) => _m.Update(_s, _l, _in.Drag, ms, guide);

        void AssertPose(int pid, double x, double y, double s, string what)
        {
            var a = _m.At(pid);
            Assert.AreEqual(x, a.X, Eps, what + " x");
            Assert.AreEqual(y, a.Y, Eps, what + " y");
            Assert.AreEqual(s, a.S, Eps, what + " size");
        }

        void AssertInSlot(int pid, string what)
        {
            _l.SlotOrigin(pid, Shapes.All[_s.Pieces[pid].Si], out double x, out double y);
            AssertPose(pid, x, y, _l.Tc, what);
        }

        void AssertInCells(Placement p, string what) => AssertPose(p.Pid, _l.Bx + p.C * _l.Cell, _l.Oy + p.R * _l.Cell, _l.Cell, what);

        void Pick(bool touch)
        {
            var slot = _l.Slot(_p.Pid);
            Assert.AreEqual(BoardInput.Outcome.PickedFromTray, _in.Down(1, slot.X + slot.W / 2, slot.Y + slot.H / 2, touch, 0));
        }

        void MoveTo(double r, double c)
        {
            var d = _in.Drag.Value;
            _in.Move(1, _l.Bx + c * _l.Cell + d.Ox, _l.Oy + r * _l.Cell + d.Oy);
        }

        [Test]
        public void PickUp_GrowsFromTheSlot_ToTheHeldPiece()
        {
            Pick(true);
            Frame(1000);
            AssertInSlot(_p.Pid, "first frame: no jump");
            Frame(1000 + DragFeel.PickMs / 2);
            var mid = _m.At(_p.Pid);
            Assert.That(mid.S, Is.GreaterThan(_l.Tc).And.LessThan(_l.Cell));
            Assert.That(mid.Lift, Is.GreaterThan(0.5).And.LessThan(1), "ease-out");
            Frame(1000 + DragFeel.PickMs);
            var d = _in.Drag.Value;
            AssertPose(_p.Pid, d.X - d.Ox, d.Y - d.Oy, _l.Cell, "held");
            MoveTo(3, 3);
            Frame(1000 + DragFeel.PickMs + 16);
            AssertPose(_p.Pid, _l.Bx + 3 * _l.Cell, _l.Oy + 3 * _l.Cell, _l.Cell, "then it follows the pointer exactly");
        }

        [Test]
        public void Drop_SlidesIntoTheCells()
        {
            Pick(false);
            MoveTo(_p.R + 0.3, _p.C + 0.2);
            Frame(1000); Frame(2000);
            var held = _m.At(_p.Pid);
            Assert.AreEqual(BoardInput.Outcome.Placed, _in.Up(1));
            Frame(2016);
            var first = _m.At(_p.Pid);
            Assert.Less(System.Math.Abs(first.X - held.X), 0.2 * _l.Cell, "starts where it was let go");
            Assert.Less(System.Math.Abs(first.Y - held.Y), 0.2 * _l.Cell);
            Assert.AreEqual(_l.Cell * DragFeel.DropScale, first.S, Eps);
            Assert.IsFalse(_m.AtRest(_p.Pid));
            Frame(2016 + DragFeel.DropMs);
            Assert.IsTrue(_m.AtRest(_p.Pid));
            AssertInCells(_p, "in its cells");
        }

        [Test]
        public void Miss_FliesBackToTheSlot()
        {
            Pick(false);
            MoveTo(-3, 20);
            Frame(1000); Frame(2000);
            var held = _m.At(_p.Pid);
            Assert.AreEqual(BoardInput.Outcome.Returned, _in.Up(1));
            Frame(2016);
            AssertPose(_p.Pid, held.X, held.Y, held.S, "first frame: no jump");
            Frame(2016 + DragFeel.ReturnMs - 1);
            Assert.IsFalse(_m.AtRest(_p.Pid));
            Frame(2016 + DragFeel.ReturnMs);
            Assert.IsTrue(_m.AtRest(_p.Pid));
            AssertInSlot(_p.Pid, "back");
        }

        [Test]
        public void FinishedSilhouette_SendsItsPiecesBack_FromWhereTheyWere()
        {
            var sol = _s.Level.Targets[0].Sol;
            for (int i = 0; i < sol.Length - 1; i++) _s.Place(sol[i].Pid, sol[i].R, sol[i].C);
            Frame(1000); Frame(2000);
            var last = sol[sol.Length - 1];
            _s.Place(last.Pid, last.R, last.C);
            Assert.IsTrue(_s.Done[0]);
            Frame(3000);
            AssertInCells(sol[0], "starts in its cells");
            for (int i = 0; i < sol.Length - 1; i++) Assert.IsFalse(_m.AtRest(sol[i].Pid));
            Frame(3000 + DragFeel.ReturnMs);
            foreach (var p in sol) AssertInSlot(p.Pid, "piece " + p.Pid);
        }

        [Test]
        public void GuideFlight_KeepsItsOwnTime()
        {
            var sol = _s.Level.Targets[0].Sol;
            for (int i = 0; i < sol.Length - 1; i++) _s.Place(sol[i].Pid, sol[i].R, sol[i].C);
            Frame(500); Frame(900);
            var last = sol[sol.Length - 1];
            _s.Place(last.Pid, last.R, last.C);
            var g = new BoardView.Guide { On = true, Step = 2, StepAtMs = 1000, FlyMs = 650, Returned = sol };
            Frame(1000, g);
            Frame(1649, g);
            Assert.IsFalse(_m.AtRest(sol[0].Pid));
            Frame(1650, g);
            Assert.IsTrue(_m.AtRest(sol[0].Pid));
        }

        [Test]
        public void NewDrag_ReplacesTheFlight_WithoutAJump()
        {
            Pick(false);
            MoveTo(-3, 20);
            Frame(1000); Frame(2000);
            _in.Up(1);
            Frame(2016); Frame(2100);
            var flying = _m.At(_p.Pid);
            Pick(false);
            Frame(2110);
            AssertPose(_p.Pid, flying.X, flying.Y, flying.S, "starts from mid-flight");
            Assert.AreEqual(_p.Pid, _m.HeldPid);
            Frame(2110 + DragFeel.PickMs);
            Assert.AreEqual(_l.Cell, _m.At(_p.Pid).S, Eps);
        }

        [Test]
        public void Reset_ShowsPiecesInPlace_AtOnce()
        {
            _s.Place(_p.Pid, _p.R, _p.C);
            _m.Reset();
            Frame(1000);
            Assert.IsTrue(_m.AtRest(_p.Pid));
            AssertInCells(_p, "no motion");
        }

        [Test]
        public void SnapTick_OncePerNewSpot_AndRateLimited()
        {
            var t = new SnapTick();
            Assert.IsTrue(t.Step(true, true, 3, 3, 1000));
            Assert.IsFalse(t.Step(true, true, 3, 3, 2000), "same spot");
            Assert.IsFalse(t.Step(true, false, 0, 0, 2100), "no spot");
            Assert.IsTrue(t.Step(true, true, 3, 4, 2200));
            Assert.IsFalse(t.Step(true, true, 3, 5, 2210), "too soon");
            Assert.IsTrue(t.Step(true, true, 3, 5, 2200 + DragFeel.TickGapMs), "still there after the gap");
            Assert.IsFalse(t.Step(false, false, 0, 0, 3000));
            Assert.IsTrue(t.Step(true, true, 3, 5, 4000), "a new drag starts over");
        }
    }
}
