using KraftForm.Game;
using NUnit.Framework;

namespace KraftForm.Tests
{
    /// <summary>
    /// Google Play in-app updates: which flow starts, when the start check runs and when a downloaded update may
    /// install. The Play calls themselves only run in a build installed from Google Play.
    /// </summary>
    public class AppUpdatesTests
    {
        static AppUpdates.Mode Decide(int installed, int available, int forceBelow = 0, bool immediate = true, bool flexible = true, bool prompted = false)
            => AppUpdates.Decide(installed, available, forceBelow, immediate, flexible, prompted);

        [Test]
        public void NoNewerVersion_NeverPrompts()
        {
            Assert.AreEqual(AppUpdates.Mode.None, Decide(5, 5));
            Assert.AreEqual(AppUpdates.Mode.None, Decide(5, 4));
            Assert.AreEqual(AppUpdates.Mode.None, Decide(5, 5, forceBelow: 9), "forced, but Play has nothing newer");
        }

        [Test]
        public void BelowTheForcedVersion_IsImmediate_EvenIfPromptedToday()
        {
            Assert.AreEqual(AppUpdates.Mode.Immediate, Decide(2, 5, forceBelow: 3));
            Assert.AreEqual(AppUpdates.Mode.Immediate, Decide(2, 5, forceBelow: 3, prompted: true));
            Assert.AreEqual(AppUpdates.Mode.Flexible, Decide(3, 5, forceBelow: 3), "the forced version itself is not below it");
        }

        [Test]
        public void Forced_ButImmediateNotAllowed_FallsBackToFlexible()
            => Assert.AreEqual(AppUpdates.Mode.Flexible, Decide(2, 5, forceBelow: 3, immediate: false));

        [Test]
        public void Flexible_IsOfferedOnceADay()
        {
            Assert.AreEqual(AppUpdates.Mode.Flexible, Decide(2, 5));
            Assert.AreEqual(AppUpdates.Mode.None, Decide(2, 5, prompted: true));
            Assert.AreEqual(AppUpdates.Mode.None, Decide(2, 5, flexible: false), "not allowed by Play");
        }

        [Test]
        public void ForceBelowZero_IsNeverImmediate()
        {
            for (int installed = 0; installed < 5; installed++)
                Assert.AreEqual(AppUpdates.Mode.Flexible, Decide(installed, 9));
            Assert.AreEqual(0L, KraftServices.RemoteDefaults[KraftServices.KeyUpdateForceBelow], "off until the admin sets it");
        }

        [Test]
        public void DownloadedUpdate_InstallsOnlyOutsideALevelAndBehindNoAd()
        {
            Assert.IsTrue(AppUpdates.CanInstall(ready: true, inLevel: false, adShowing: false));
            Assert.IsFalse(AppUpdates.CanInstall(ready: true, inLevel: true, adShowing: false), "a running timer is never lost");
            Assert.IsFalse(AppUpdates.CanInstall(ready: true, inLevel: false, adShowing: true), "an ad also sends the game to the background");
            Assert.IsFalse(AppUpdates.CanInstall(ready: false, inLevel: false, adShowing: false), "nothing downloaded");
        }

        [Test]
        public void StartCheck_WaitsForConsent_ThenForRemoteConfigOrTheTimeout()
        {
            Assert.IsFalse(KraftServices.UpdateCheckDue(false, true, 60), "never over the consent form");
            Assert.IsTrue(KraftServices.UpdateCheckDue(true, true, 0));
            Assert.IsFalse(KraftServices.UpdateCheckDue(true, false, 1));
            Assert.IsTrue(KraftServices.UpdateCheckDue(true, false, KraftServices.UpdateFlagsTimeoutSeconds), "offline: the default");
        }
    }
}
