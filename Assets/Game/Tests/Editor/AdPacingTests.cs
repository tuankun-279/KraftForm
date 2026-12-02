using NUnit.Framework;
using StudioTemplate.Core;

namespace StudioTemplate.Tests
{
    public class AdPacingTests
    {
        static AdPacing Make()
        {
            var p = new AdPacing { Enabled = true, FirstLevel = 10, EveryMin = 2, EveryMax = 3, MinGapSeconds = 90, MaxPerSession = 6 };
            p.StartSession(0);
            return p;
        }

        [Test]
        public void Off_NeverShows()
        {
            var p = Make();
            p.Enabled = false;
            for (int i = 0; i < 50; i++) Assert.IsFalse(p.OnEligibleEnd(20 + i, 1000 + i * 100, 0));
        }

        [Test]
        public void NoAdBeforeTheFirstLevel()
        {
            var p = Make();
            for (int lv = 1; lv < 10; lv++) Assert.IsFalse(p.OnEligibleEnd(lv, 10000 + lv * 1000, 0));
        }

        [Test]
        public void EveryTwoEnds_WhenTheRollIsLow()
        {
            var p = Make();
            // first use rolls 2 (r = 0): ends 1 and 2, then the ad
            Assert.IsFalse(p.OnEligibleEnd(10, 1000, 0));
            Assert.IsTrue(p.OnEligibleEnd(11, 2000, 0));
            Assert.IsFalse(p.OnEligibleEnd(12, 3000, 0));
            Assert.IsTrue(p.OnEligibleEnd(13, 4000, 0));
        }

        [Test]
        public void HighRoll_GivesThree() => Assert.AreEqual(3, Make().Roll(0.99));

        [Test]
        public void TooSoon_StaysDue_ForTheNextEnd()
        {
            var p = Make();
            Assert.IsFalse(p.OnEligibleEnd(10, 10, 0));
            Assert.IsFalse(p.OnEligibleEnd(11, 20, 0));   // due, but only 20 s after the session start
            Assert.IsTrue(p.OnEligibleEnd(12, 200, 0));
        }

        [Test]
        public void SessionCap()
        {
            var p = Make();
            int shown = 0;
            for (int i = 0; i < 100; i++) if (p.OnEligibleEnd(10 + i, 1000 * (i + 1), 0)) shown++;
            Assert.AreEqual(6, shown);
        }
    }
}
