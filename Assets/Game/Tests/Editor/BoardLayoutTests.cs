using System;
using KraftForm.Core;
using NUnit.Framework;

namespace KraftForm.Tests
{
    /// <summary>Expected numbers come from resize(), applyZoom(), zoomAt() and snapAt() of Reference/html5/index.html run in Node.</summary>
    public class BoardLayoutTests
    {
        const double Eps = 1e-9;

        [Test]
        public void Resize_MatchesTheReference_ForATallStage()
        {
            var L = new BoardLayout();
            L.Resize(360, 560, 7);
            Assert.AreEqual(32, L.Cell0, Eps);
            Assert.AreEqual(20, L.Bx0, Eps);
            Assert.AreEqual(8, L.Oy0, Eps);
            Assert.AreEqual(336, L.BoardH, Eps);
            Assert.AreEqual(350, L.Ty, Eps);
            Assert.AreEqual(13.20754716981132, L.Tc, Eps);
            Assert.AreEqual(7, L.SlotCount);
            double[,] slots = { { 0, 350 }, { 120, 350 }, { 240, 350 }, { 0, 420 }, { 120, 420 }, { 240, 420 }, { 120, 490 } };
            for (int i = 0; i < 7; i++)
            {
                Assert.AreEqual(slots[i, 0], L.Slot(i).X, Eps, "slot x " + i);
                Assert.AreEqual(slots[i, 1], L.Slot(i).Y, Eps, "slot y " + i);
                Assert.AreEqual(120, L.Slot(i).W, Eps);
                Assert.AreEqual(70, L.Slot(i).H, Eps);
            }
        }

        [Test]
        public void Resize_MatchesTheReference_ForAShortStage()
        {
            var L = new BoardLayout();
            L.Resize(360, 520, 7);
            Assert.AreEqual(29.714285714285715, L.Cell0, Eps);
            Assert.AreEqual(31.428571428571416, L.Bx0, Eps);
            Assert.AreEqual(312, L.BoardH, Eps);
            Assert.AreEqual(326, L.Ty, Eps);
            Assert.AreEqual(12.201257861635222, L.Tc, Eps);
            Assert.AreEqual(455.33333333333337, L.Slot(6).Y, Eps);
            Assert.AreEqual(64.66666666666667, L.Slot(6).H, Eps);
        }

        [Test]
        public void Zoom_KeepsThePointUnderTheFingers_AndClampsTheRangeAndPan()
        {
            var L = new BoardLayout();
            L.Resize(360, 520, 7);
            L.ZoomAt(1.5, 100, 80);
            Assert.AreEqual(1.5, L.Zoom, Eps);
            Assert.AreEqual(-34.28571428571428, L.Dx, Eps);
            Assert.AreEqual(-36.28571428571428, L.Dy, Eps);
            Assert.AreEqual(-2.857142857142861, L.Bx, Eps);
            Assert.AreEqual(-28.857142857142847, L.Oy, Eps);
            Assert.AreEqual(44.57142857142857, L.Cell, Eps);

            // one wheel notch up (deltaY -100)
            L.ZoomAt(L.Zoom * Math.Exp(100 * BoardLayout.WheelRate), 300, 200);
            Assert.AreEqual(1.7427513640924246, L.Zoom, Eps);
            Assert.AreEqual(-83.29837065485148, L.Dx, Eps);
            Assert.AreEqual(-73.32263669295848, L.Dy, Eps);
            Assert.AreEqual(-51.869799226280065, L.Bx, Eps);
            Assert.AreEqual(-65.89406526438705, L.Oy, Eps);

            L.ZoomAt(5, 0, 0);
            Assert.AreEqual(BoardLayout.ZoomMax, L.Zoom, Eps);
            Assert.AreEqual(-90.95490466807215, L.Dx, Eps);
            Assert.AreEqual(-83.04930152474647, L.Dy, Eps);

            L.Pan(500, -900);
            Assert.AreEqual(0, L.Dx, Eps);
            Assert.AreEqual(-297.14285714285717, L.Dy, Eps);

            L.ResetZoom();
            Assert.AreEqual(1, L.Zoom);
            Assert.AreEqual(L.Bx0, L.Bx, Eps);
        }

        [Test]
        public void SnapAt_RoundsLikeJavaScript()
        {
            var L = new BoardLayout();
            L.Resize(360, 520, 7);
            L.SnapAt(120.4, 200.2, 17, 51, out int r, out int c);
            Assert.AreEqual(5, r); Assert.AreEqual(2, c);
            L.SnapAt(L.Bx + 2.5 * L.Cell, L.Oy + 3.5 * L.Cell, 0, 0, out r, out c);
            Assert.AreEqual(4, r, "Math.round(3.5) = 4");
            Assert.AreEqual(3, c, "Math.round(2.5) = 3, not banker's 2");
            L.SnapAt(L.Bx - 0.5 * L.Cell, L.Oy - 1.5 * L.Cell, 0, 0, out r, out c);
            Assert.AreEqual(-1, r, "Math.round(-1.5) = -1");
            Assert.AreEqual(0, c, "Math.round(-0.5) = -0");
        }

        [Test]
        public void Visible_AllowsTwoPixelsOverTheTableEdge()
        {
            var L = new BoardLayout();
            L.Resize(360, 560, 7);
            var bar = Shapes.All[2]; // XXXX
            Assert.IsTrue(L.Visible(bar, 0, 0));
            Assert.IsTrue(L.Visible(bar, 9, 6));
            Assert.IsFalse(L.Visible(bar, 10, 0), "below the table");
            Assert.IsFalse(L.Visible(bar, 0, 7), "past the right pad");
            Assert.IsFalse(L.Visible(bar, -1, 0));
        }
    }
}
