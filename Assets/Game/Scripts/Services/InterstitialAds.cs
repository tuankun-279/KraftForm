using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>
    /// One AdMob interstitial kept loaded. Consent and SDK start are shared with <see cref="RewardedAds"/>: call
    /// <c>RewardedAds.Init()</c> first, then <see cref="Init"/>. When to show is decided by the game (for example with
    /// <c>KraftForm.Core.AdPacing</c> and values from <see cref="RemoteFlags"/>); <see cref="Show"/> only shows.
    /// When nothing can be shown, <c>done</c> runs at once, so the game never waits on an ad.
    /// </summary>
    public static class InterstitialAds
    {
        public static bool Showing { get; private set; }

        static InterstitialAd _ad;
        static bool _initStarted, _loading;
        static float _retryAt;
        static int _failures;
        static AdsConfig _config;

        public static void Init()
        {
            if (_initStarted) return;
            _initStarted = true;
            _config = AdsConfig.Load();
            if (RewardedAds.SdkReady) Load();
            else RewardedAds.SdkStarted += Load;
        }

        /// <summary>Retries a failed load with a growing wait (5 s, 10 s ... up to 2 min). Call every frame.</summary>
        public static void Tick()
        {
            if (_retryAt > 0f && Time.realtimeSinceStartup >= _retryAt)
            {
                _retryAt = 0f;
                Load();
            }
        }

        public static bool IsLoaded => _ad != null && _ad.CanShowAd();

        static void Load()
        {
            if (!RewardedAds.SdkReady || _config == null || _loading || IsLoaded) return;
            _loading = true;
            InterstitialAd.Load(_config.InterstitialUnit(), new AdRequest(), (ad, error) => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                _loading = false;
                if (error != null || ad == null)
                {
                    _failures++;
                    _retryAt = Time.realtimeSinceStartup + Mathf.Min(120f, 5f * Mathf.Pow(2f, _failures - 1));
                    Debug.LogWarning("[Ads] interstitial failed to load: " + error);
                    return;
                }
                _failures = 0;
                _ad = ad;
            }));
        }

        /// <summary>
        /// Show the interstitial if one is ready and ads are on (<see cref="AdsGate"/>). <paramref name="done"/> always
        /// runs once. Returns null when the ad is showing, otherwise why it could not show: "off" (switched off in the
        /// game's content, or the debug skip) or "not_loaded". The game sends the analytics events.
        /// </summary>
        public static string Show(string placement, Action done)
        {
            if (!AdsGate.On || RewardedAds.SkipAds || !IsLoaded)
            {
                string reason = !AdsGate.On || RewardedAds.SkipAds ? "off" : "not_loaded";
                Load();
                done?.Invoke();
                return reason;
            }
            var ad = _ad;
            _ad = null;
            bool finished = false;
            void Finish()
            {
                if (finished) return;
                finished = true;
                Showing = false;
                AudioListener.pause = false;
                ad.Destroy();
                Load();
                done?.Invoke();
            }
            ad.OnAdFullScreenContentClosed += () => MobileAdsEventExecutor.ExecuteInUpdate(Finish);
            ad.OnAdFullScreenContentFailed += error => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                Debug.LogWarning("[Ads] interstitial failed to show: " + error);
                Finish();
            });
            Showing = true;
            AudioListener.pause = true;
            ad.Show();
            return null;
        }
    }
}
