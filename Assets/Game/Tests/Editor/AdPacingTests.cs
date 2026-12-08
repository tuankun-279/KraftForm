using NUnit.Framework;
using KraftForm.Core;

namespace KraftForm.Tests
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
        public void Off_NeverShows_AndReportsOffWhenDue()
        {
            var p = Make();
            p.Enabled = false;
            int due = 0;
            for (int i = 0; i < 50; i++)
            {
                var d = p.OnEligibleEnd(20 + i, 1000 + i * 100, 0);
                Assert.IsFalse(d.Show);
                if (d.Due) { due++; Assert.AreEqual("off", d.ReasonName); }
            }
            Assert.AreEqual(25, due, "the countdown still runs (one due every 2 ends with a low roll)");
        }

        [Test]
        public void NoAdBeforeTheFirstLevel()
        {
            var p = Make();
            for (int lv = 1; lv < 10; lv++) Assert.IsFalse(p.OnEligibleEnd(lv, 10000 + lv * 1000, 0).Due);
        }

        [Test]
        public void FirstLevel_IsNeverBelowSix()
        {
            var p = Make();
            p.FirstLevel = 2;   // remote config asks for less
            Assert.AreEqual(AdPacing.MinFirstLevel, p.FirstLevel);
            Assert.AreEqual(6, p.FirstLevel);
            for (int lv = 1; lv < 6; lv++) Assert.IsFalse(p.OnEligibleEnd(lv, 10000 + lv * 1000, 0).Due, "level " + lv);
            Assert.IsFalse(p.OnEligibleEnd(6, 20000, 0).Show);
            Assert.IsTrue(p.OnEligibleEnd(7, 21000, 0).Show, "the countdown starts at level 6");
            p.FirstLevel = 12;
            Assert.AreEqual(12, p.FirstLevel, "higher values are kept");
        }

        [Test]
        public void EveryTwoEnds_WhenTheRollIsLow()
        {
            var p = Make();
            // first use rolls 2 (r = 0): ends 1 and 2, then the ad
            Assert.IsFalse(p.OnEligibleEnd(10, 1000, 0).Show);
            Assert.IsTrue(p.OnEligibleEnd(11, 2000, 0).Show);
            Assert.IsFalse(p.OnEligibleEnd(12, 3000, 0).Show);
            Assert.IsTrue(p.OnEligibleEnd(13, 4000, 0).Show);
        }

        [Test]
        public void HighRoll_GivesThree() => Assert.AreEqual(3, Make().Roll(0.99));

        [Test]
        public void TooSoon_StaysDue_ForTheNextEnd_WithReasonGap()
        {
            var p = Make();
            Assert.IsFalse(p.OnEligibleEnd(10, 10, 0).Due);
            var d = p.OnEligibleEnd(11, 20, 0);   // due, but only 20 s after the session start
            Assert.IsFalse(d.Show);
            Assert.IsTrue(d.Due);
            Assert.AreEqual("gap", d.ReasonName);
            Assert.AreEqual(20, d.GapSeconds);
            Assert.AreEqual(1, p.Left, "still due at the next end");
            var e = p.OnEligibleEnd(12, 200, 0);
            Assert.IsTrue(e.Show);
            Assert.AreEqual(200, e.GapSeconds);
        }

        [Test]
        public void RewardedThenClear_InsideTheGap_NoAd_ReasonAfterRewarded_CounterKept()
        {
            var p = Make();
            Assert.IsFalse(p.OnEligibleEnd(10, 1000, 0).Show);   // countdown 2 -> 1
            p.RewardedShown(1050);
            var d = p.OnEligibleEnd(11, 1100, 0);               // due, 50 s after the rewarded ad
            Assert.IsFalse(d.Show);
            Assert.IsTrue(d.Due);
            Assert.AreEqual("after_rewarded", d.ReasonName);
            Assert.AreEqual(50, d.GapSeconds);
            Assert.AreEqual(1, p.Left, "the ad stays due for the next eligible end");
            Assert.AreEqual(0, p.ShownThisSession);
        }

        [Test]
        public void RewardedThenClear_AfterTheGap_ShowsTheAd()
        {
            var p = Make();
            Assert.IsFalse(p.OnEligibleEnd(10, 1000, 0).Show);
            p.RewardedShown(1050);
            var d = p.OnEligibleEnd(11, 1050 + 90, 0);
            Assert.IsTrue(d.Show);
            Assert.AreEqual(90, d.GapSeconds, "gap_s counts from the rewarded ad");
        }

        [Test]
        public void AfterAnInterstitial_TheReasonIsGapAgain()
        {
            var p = Make();
            p.RewardedShown(500);
            p.OnEligibleEnd(10, 1000, 0);
            Assert.IsTrue(p.OnEligibleEnd(11, 1100, 0).Show);
            p.OnEligibleEnd(12, 1110, 0);
            Assert.AreEqual("gap", p.OnEligibleEnd(13, 1120, 0).ReasonName);
        }

        [Test]
        public void SessionCap()
        {
            var p = Make();
            int shown = 0, capped = 0;
            for (int i = 0; i < 100; i++)
            {
                var d = p.OnEligibleEnd(10 + i, 1000 * (i + 1), 0);
                if (d.Show) shown++;
                else if (d.Due) { Assert.AreEqual("cap", d.ReasonName); capped++; }
            }
            Assert.AreEqual(6, shown);
            Assert.Greater(capped, 0);
        }

        [Test]
        public void NewSession_ResetsTheCap()
        {
            var p = Make();
            for (int i = 0; i < 40; i++) p.OnEligibleEnd(10 + i, 1000 * (i + 1), 0);
            Assert.AreEqual(6, p.ShownThisSession);
            p.StartSession(100000);
            Assert.AreEqual(0, p.ShownThisSession);
        }
    }
}
