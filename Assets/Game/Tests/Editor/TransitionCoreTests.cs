using KraftForm.Core;
using NUnit.Framework;

namespace KraftForm.Tests
{
    /// <summary>The pure parts of the screen and popup transitions: the CSS easing curves and the triangle tiles.</summary>
    public class TransitionCoreTests
    {
        const float Tol = 1e-3f;

        // y at x = 0.1, 0.25, 0.5, 0.75, 0.9 for CSS keyword curves (the browser's "ease" at 0.5 is 0.8024)
        static readonly float[] Xs = { 0.1f, 0.25f, 0.5f, 0.75f, 0.9f };

        [TestCase(0.25f, 0.1f, 0.25f, 1f, 0.094796f, 0.408511f, 0.802403f, 0.960459f, 0.994316f, TestName = "Ease")]
        [TestCase(0.42f, 0f, 1f, 1f, 0.017027f, 0.093465f, 0.315357f, 0.621862f, 0.839428f, TestName = "EaseIn")]
        [TestCase(0.42f, 0f, 0.58f, 1f, 0.019722f, 0.129162f, 0.5f, 0.870838f, 0.980278f, TestName = "EaseInOut")]
        [TestCase(0.22f, 1f, 0.36f, 1f, 0.401097f, 0.764865f, 0.961383f, 0.996894f, 0.99984f, TestName = "PopupOpen")]
        [TestCase(0.7f, 0f, 0.84f, 0f, 0.000122f, 0.002323f, 0.028221f, 0.174378f, 0.505609f, TestName = "FlipOut")]
        public void CubicBezier_MatchesCss(float x1, float y1, float x2, float y2, float a, float b, float c, float d, float e)
        {
            var ease = new CubicBezierEase(x1, y1, x2, y2);
            float[] want = { a, b, c, d, e };
            for (int i = 0; i < Xs.Length; i++) Assert.AreEqual(want[i], ease.Eval(Xs[i]), Tol, "x = " + Xs[i]);
            Assert.AreEqual(0f, ease.Eval(0f));
            Assert.AreEqual(1f, ease.Eval(1f));
            Assert.AreEqual(0f, ease.Eval(-0.5f), "clamped below");
            Assert.AreEqual(1f, ease.Eval(1.5f), "clamped above");
        }

        [Test]
        public void CubicBezier_Overshoot_LeavesZeroToOne()
        {
            // the button release spring cubic-bezier(.3,1.6,.5,1) goes past 1
            Assert.Greater(CubicBezierEase.Eval(0.5f, 0.3f, 1.6f, 0.5f, 1f), 1f);
        }

        static TriangleTiles Screen()
        {
            var t = new TriangleTiles();
            t.Layout(0, 0, 1080, 1920);
            return t;
        }

        [Test]
        public void Tiles_Are224_AndCoverTheRect()
        {
            var t = Screen();
            Assert.AreEqual(224, TriangleTiles.Count);
            double sum = 0;
            for (int i = 0; i < TriangleTiles.Count; i++)
            {
                float a = t.Area(i);
                Assert.Greater(a, 0f, "counter-clockwise, not degenerate: " + i);
                sum += a;
                for (int k = 0; k < 3; k++)
                {
                    Assert.That(t.Vx[i * 3 + k], Is.InRange(0f, 1080f));
                    Assert.That(t.Vy[i * 3 + k], Is.InRange(0f, 1920f));
                }
                Assert.AreEqual(1f, t.Ax[i] * t.Ax[i] + t.Ay[i] * t.Ay[i], 1e-4f, "unit axis");
            }
            Assert.AreEqual(1080.0 * 1920.0, sum, 1.0, "areas add up to the rect");
        }

        [Test]
        public void Tiles_DiagonalsAlternateLikeACheckerboard()
        {
            var t = Screen();
            // cells (0,0) and (0,1): tiles 0 and 2
            Assert.Greater(t.Ay[0], 0f);
            Assert.Less(t.Ay[2], 0f);
            // cell (1,0) is tile 16: alternates again
            Assert.Less(t.Ay[TriangleTiles.Cols * 2], 0f);
            // both tiles of a cell flip around the same diagonal, through the cell's centre
            float cw = 1080f / TriangleTiles.Cols, ch = 1920f / TriangleTiles.Rows;
            for (int i = 0; i < TriangleTiles.Count; i++)
            {
                int cell = i / 2, r = cell / TriangleTiles.Cols, c = cell % TriangleTiles.Cols;
                Assert.AreEqual(c * cw + cw / 2, t.Px[i], 1e-3f);
                Assert.AreEqual(r * ch + ch / 2, t.Py[i], 1e-3f);
            }
        }

        [Test]
        public void Delays_StayInRange_AndTheNearestTileStartsFirst()
        {
            var t = Screen();
            float ox = 200, oy = 300;
            t.SetOrigin(ox, oy);
            int nearest = 0, farthest = 0;
            float dn = float.MaxValue, df = 0;
            for (int i = 0; i < TriangleTiles.Count; i++)
            {
                Assert.That(t.DelayMs[i], Is.InRange(0f, TriangleTiles.SpreadMs));
                float dx = t.Cx[i] - ox, dy = t.Cy[i] - oy, d = dx * dx + dy * dy;
                if (d < dn) { dn = d; nearest = i; }
                if (d > df) { df = d; farthest = i; }
            }
            for (int i = 0; i < TriangleTiles.Count; i++) Assert.GreaterOrEqual(t.DelayMs[i], t.DelayMs[nearest]);
            Assert.AreEqual(TriangleTiles.SpreadMs, t.DelayMs[farthest], 0.01f, "the farthest tile starts last, at 373 ms");
            Assert.Less(t.DelayMs[nearest], 1f);
        }

        [Test]
        public void Delays_GrowWithDistance()
        {
            var t = Screen();
            t.SetOrigin(540, 960);
            for (int i = 0; i < TriangleTiles.Count; i++)
                for (int j = 0; j < TriangleTiles.Count; j++)
                {
                    float di = Dist(t, i, 540, 960), dj = Dist(t, j, 540, 960);
                    if (di + 1e-3f < dj) Assert.LessOrEqual(t.DelayMs[i], t.DelayMs[j] + 1e-3f);
                }
        }

        static float Dist(TriangleTiles t, int i, float x, float y)
        {
            float dx = t.Cx[i] - x, dy = t.Cy[i] - y;
            return (float)System.Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
