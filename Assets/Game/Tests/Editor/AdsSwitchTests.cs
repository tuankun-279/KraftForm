using KraftForm.Core;
using KraftForm.Game;
using NUnit.Framework;

namespace KraftForm.Tests
{
    /// <summary>
    /// Owner 2026-12-09: only the admin switches ads, through Remote Config <c>ads_enabled</c>. Off stops the
    /// interstitial and the rewarded hint ad; the old five-tap test toggle never counts in player builds.
    /// </summary>
    public class AdsSwitchTests
    {
        [TearDown]
        public void Restore()
        {
            RemoteFlags.Override("ads_enabled", null);
            AdsGate.Configure(1, "");
            KraftServices.Pacing.Enabled = false;
        }

        [Test]
        public void SavedToggle_CountsOnlyInDevelopmentBuilds()
        {
            Assert.IsFalse(KraftServices.AdsOn(remote: false, savedToggle: true, developmentBuild: false), "release: the saved toggle is ignored");
            Assert.IsTrue(KraftServices.AdsOn(remote: false, savedToggle: true, developmentBuild: true), "development build: the test toggle works");
            Assert.IsFalse(KraftServices.AdsOn(remote: false, savedToggle: false, developmentBuild: true));
            Assert.IsTrue(KraftServices.AdsOn(remote: true, savedToggle: false, developmentBuild: false), "Remote Config on: ads for everyone");
        }

        [Test]
        public void AdsEnabledFalse_BlocksTheInterstitialAndTheRewardedAd()
        {
            RemoteFlags.Override("ads_enabled", false);
            var p = Progress.Fresh(20261201);
            p.Ads = new AdsInfo { Rc = false };
            KraftServices.ApplyAdsSwitch(p);

            Assert.IsFalse(KraftServices.Pacing.Enabled, "no interstitial pacing");
            Assert.IsFalse(AdsGate.On, "the rewarded and interstitial gate is shut");

            bool done = false;
            Assert.AreEqual("off", InterstitialAds.Show("between_levels", () => done = true));
            Assert.IsTrue(done, "the game carries on at once");

            bool granted = false, declined = false;
            RewardedAds.Show(AdsConfig.HintPlacement, () => granted = true, () => declined = true);
            Assert.IsTrue(granted, "ads off: the hint is granted at once, no ad");
            Assert.IsFalse(declined);
        }

        [Test]
        public void AdsEnabledTrue_OpensTheGate()
        {
            RemoteFlags.Override("ads_enabled", true);
            KraftServices.ApplyAdsSwitch(Progress.Fresh(20261201));
            Assert.IsTrue(KraftServices.Pacing.Enabled);
            Assert.IsTrue(AdsGate.On);
        }
    }
}
