using KraftForm.Core;
using NUnit.Framework;

namespace KraftForm.Tests
{
    public class BoardInputTests
    {
        LevelSession _s;
        BoardLayout _l;
        BoardInput _in;
        double _now;

        void Setup(int tier)
        {
            var lv = new LevelGenerator().Build(Hash.Hash2(12345, 7), tier);
            _s = new LevelSession();
            _s.Start(lv, false);
            _l = new BoardLayout();
            _l.Resize(360, 560, lv.Pool.Length);
            _in = new BoardInput(_s, _l);
            _now = 1000;
        }

        /// <summary>Drag a tray piece with the mouse so it snaps to (r, c).</summary>
        BoardInput.Outcome DragFromTray(int pid, int r, int c, bool touch = false)
        {
            var slot = _l.Slot(pid);
            double sx = slot.X + slot.W / 2, sy = slot.Y + slot.H / 2;
            Assert.AreEqual(BoardInput.Outcome.PickedFromTray, _in.Down(1, sx, sy, touch, _now += 100));
            var d = _in.Drag.Value;
            double x = _l.Bx + c * _l.Cell + d.Ox, y = _l.Oy + r * _l.Cell + d.Oy;
            _in.Move(1, (sx + x) / 2, (sy + y) / 2);
            _in.Move(1, x, y);
            return _in.Up(1);
        }

        [TestCase(0)]
        [TestCase(5)]
        public void PlayingTheSolutionThroughTheInput_FinishesTheLevel(int tier)
        {
            Setup(tier);
            foreach (var t in _s.Level.Targets)
                foreach (var p in t.Sol)
                {
                    var o = DragFromTray(p.Pid, p.R, p.C, touch: p.Pid % 2 == 0);
                    Assert.AreEqual(BoardInput.Outcome.Placed, o);
                }
            Assert.IsTrue(_s.Finished);
        }

        [Test]
        public void TouchPickUp_FloatsThePieceAboveTheFinger_MouseCentresIt()
        {
            Setup(2);
            var sh = Shapes.All[_s.Pieces[0].Si];
            var slot = _l.Slot(0);
            _in.Down(1, slot.X + 1, slot.Y + 1, true, 0);
            Assert.AreEqual(sh.H * _l.Cell + 0.7 * _l.Cell, _in.Drag.Value.Oy, 1e-9);
            Assert.AreEqual(sh.W * _l.Cell / 2, _in.Drag.Value.Ox, 1e-9);
            _in.Cancel(1);
            _in.Down(1, slot.X + 1, slot.Y + 1, false, 0);
            Assert.AreEqual(sh.H * _l.Cell / 2, _in.Drag.Value.Oy, 1e-9);
        }

        [Test]
        public void Press_StartsTheClock_BeforeAnyPlacement()
        {
            Setup(2);
            var slot = _l.Slot(0);
            _in.Down(1, slot.X + 1, slot.Y + 1, false, 0);
            Assert.IsTrue(_s.Started);
        }

        [Test]
        public void TapOnTrayPiece_IsAHint_TapOnBoardPiece_SendsItBack()
        {
            Setup(2);
            var slot = _l.Slot(0);
            _in.Down(1, slot.X + 2, slot.Y + 2, false, _now);
            _in.Move(1, slot.X + 5, slot.Y + 5); // under the 6 px threshold
            Assert.AreEqual(BoardInput.Outcome.TrayTap, _in.Up(1));

            var p = _s.Level.Targets[2].Sol[0];
            Assert.AreEqual(BoardInput.Outcome.Placed, DragFromTray(p.Pid, p.R, p.C));
            var sh = Shapes.All[_s.Pieces[p.Pid].Si];
            double x = _l.Bx + (p.C + sh.Xs[0] + 0.5) * _l.Cell, y = _l.Oy + (p.R + sh.Ys[0] + 0.5) * _l.Cell;
            Assert.AreEqual(BoardInput.Outcome.PressedBoardPiece, _in.Down(1, x, y, true, _now += 1000));
            Assert.AreEqual(BoardInput.Outcome.SentBack, _in.Up(1));
            Assert.IsFalse(_s.Pieces[p.Pid].OnBoard);
        }

        [Test]
        public void DropOutsideTheSilhouettes_ReturnsThePiece()
        {
            Setup(2);
            var o = DragFromTray(0, 20, 20);
            Assert.AreEqual(BoardInput.Outcome.Returned, o);
            Assert.IsFalse(_s.Pieces[0].OnBoard);
        }

        [Test]
        public void SecondFinger_CancelsTheDrag_AndPinchZooms_TheTrayDoesNot()
        {
            Setup(2);
            var slot = _l.Slot(0);
            _in.Down(1, slot.X + 2, slot.Y + 2, true, 0);
            _in.Move(1, 100, 100);
            _in.Down(2, 200, 100, true, 10);
            Assert.IsNull(_in.Drag);
            Assert.IsTrue(_in.Pinching);
            _in.Move(2, 300, 100);   // fingers twice as far apart
            Assert.AreEqual(2, _l.Zoom, 1e-9);
            _in.Up(2);
            Assert.IsFalse(_in.Pinching);
            Assert.AreEqual(BoardInput.Outcome.None, _in.Up(1));
            Assert.IsFalse(_s.Pieces[0].OnBoard);
        }

        [Test]
        public void DoubleTapOnEmptyBoard_ResetsTheZoom_OnlyWhenZoomed()
        {
            Setup(2);
            double x = _l.Bx + 0.5 * _l.Cell, y = _l.Oy + 0.5 * _l.Cell;
            Assert.IsTrue(_in.Wheel(x, y, -200));
            Assert.Greater(_l.Zoom, 1);
            // find an empty board cell under the zoomed board
            _in.Down(1, x, y, true, 1000); _in.Up(1);
            Assert.AreEqual(BoardInput.Outcome.ZoomReset, _in.Down(1, x, y, true, 1200));
            _in.Up(1);
            Assert.AreEqual(1, _l.Zoom);
            _in.Down(1, x, y, true, 2000); _in.Up(1);
            Assert.AreNotEqual(BoardInput.Outcome.ZoomReset, _in.Down(1, x, y, true, 2100), "not zoomed: nothing to reset");
        }

        [Test]
        public void Wheel_OnlyOverTheBoard_AndNotWhilePaused()
        {
            Setup(2);
            Assert.IsFalse(_in.Wheel(100, _l.Ty + 10, -100));
            _s.Pause();
            Assert.IsFalse(_in.Wheel(100, 100, -100));
            _s.Resume();
            Assert.IsTrue(_in.Wheel(100, 100, -100));
        }

        [Test]
        public void Paused_IgnoresPresses()
        {
            Setup(2);
            _s.Pause();
            var slot = _l.Slot(0);
            Assert.AreEqual(BoardInput.Outcome.None, _in.Down(1, slot.X + 2, slot.Y + 2, false, 0));
            Assert.IsNull(_in.Drag);
        }
    }
}
