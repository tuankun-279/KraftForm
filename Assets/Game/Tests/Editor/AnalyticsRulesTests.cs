using KraftForm.Core;
using KraftForm.Game;
using NUnit.Framework;

namespace KraftForm.Tests
{
    /// <summary>The analytics fixes of 2026-12-09, checked against the studio player-tracking rules.</summary>
    public class AnalyticsRulesTests
    {
        [Test]
        public void Quit_OnLeave_NeedsAMove_AndComesOnce()
        {
            var a = new LevelAttempt();
            a.Begin();
            Assert.IsFalse(a.Leave(finished: false, moves: 0), "no move: no quit");

            a.Begin();
            Assert.IsTrue(a.Leave(false, 3));
            Assert.IsFalse(a.Leave(false, 3), "once per attempt");
        }

        [Test]
        public void Quit_NeverAfterAWinOrARestart()
        {
            var a = new LevelAttempt();
            a.Begin();
            Assert.IsFalse(a.Leave(finished: true, moves: 9), "won");

            a.Begin();
            a.Close();   // restart or win closes the attempt
            Assert.IsFalse(a.Leave(false, 4));
        }

        [Test]
        public void Quit_AfterALongBackgroundStay_NotAShortOne()
        {
            var a = new LevelAttempt();
            a.Begin();
            Assert.IsTrue(a.Background(100, false, 2), "kept in case the app is killed");
            Assert.IsFalse(a.Foreground(130, false, 2), "30 s away: the attempt goes on");
            Assert.IsTrue(a.Open);

            Assert.IsTrue(a.Background(200, false, 2));
            Assert.IsTrue(a.Foreground(200 + LevelAttempt.BackgroundLimitSeconds, false, 2), "60 s away: level_quit");
            Assert.IsFalse(a.Leave(false, 2), "and not again when the player then leaves");
        }

        [Test]
        public void Background_WithoutAMove_KeepsNothing()
        {
            var a = new LevelAttempt();
            a.Begin();
            Assert.IsFalse(a.Background(10, false, 0));
            Assert.IsFalse(a.Foreground(500, false, 0));
        }

        [Test]
        public void TutorialStep_HasAStringStepAndAnAction()
        {
            var p = PlayController.StepParams(1, "shown");
            Assert.AreEqual(("step", (object)"guide1"), p[0]);
            Assert.AreEqual(("action", (object)"shown"), p[1]);
        }

        [Test]
        public void BuildType_ReleaseOrDev()
        {
            Assert.AreEqual("release", KraftServices.BuildType(false));
            Assert.AreEqual("dev", KraftServices.BuildType(true));
        }
    }
}
