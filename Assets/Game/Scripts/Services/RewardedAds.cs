using System;
using System.Collections.Generic;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>
    /// AdMob rewarded ads in front of a reward, with Google's consent form (UMP) first. Placements are named in
    /// <see cref="AdsConfig.Placements"/> (for example "hint"); <see cref="Show"/> takes the name.
    /// One ad per placement is kept loaded so a tap shows it at once. When no ad can be shown (offline, nothing to
    /// fill, consent not given, the SDK failed, ads switched off by <see cref="AdsGate"/>) the player gets the reward
    /// anyway: the game never gets stuck on an ad. Closing the ad before it finishes gives nothing.
    /// </summary>
    public static class RewardedAds
    {
        /// <summary>Debug switch: grant at once without an ad.</summary>
        public static bool SkipAds;
        /// <summary>An ad is on screen.</summary>
        public static bool Showing { get; private set; }

        static readonly List<string> Placements = new List<string>();
        static readonly Dictionary<string, RewardedAd> Loaded = new Dictionary<string, RewardedAd>();
        static readonly Dictionary<string, bool> Loading = new Dictionary<string, bool>();
        static readonly Dictionary<string, float> RetryAt = new Dictionary<string, float>();
        static readonly Dictionary<string, int> Failures = new Dictionary<string, int>();
        static AdsConfig _config;
        static bool _initStarted, _sdkStarted, _sdkReady;

        /// <summary>The Mobile Ads SDK has started (consent allowed it). Other ad formats wait for this.</summary>
        public static bool SdkReady => _sdkReady;
        /// <summary>Fires on the main thread when the SDK has started.</summary>
        public static event Action SdkStarted;
        /// <summary>
        /// Fires on the main thread when a rewarded ad that was on screen is gone (watched, closed early or failed while
        /// showing), with its placement. The interstitial pacing starts its gap again from here.
        /// </summary>
        public static event Action<string> AdFinished;

        /// <summary>
        /// Start the SDK and load one ad per placement. Call only after <see cref="Consent"/> allowed it (the consent
        /// form runs first, at startup). Safe to call again.
        /// </summary>
        public static void Init()
        {
            if (_initStarted) return;
            _initStarted = true;
            _config = AdsConfig.Load();
            Placements.Clear();
            Placements.AddRange(_config.Names);
            try { StartSdk(); }
            catch (Exception e) { Debug.LogWarning("[Ads] init failed, rewards stay free: " + e.Message); }
        }

        static void StartSdk()
        {
            if (_sdkStarted) return;
            bool canRequest;
            try { canRequest = ConsentInformation.CanRequestAds(); }
            catch (Exception) { canRequest = false; }
            if (!canRequest) return;
            _sdkStarted = true;
            MobileAds.Initialize(status => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                if (status == null) { Debug.LogWarning("[Ads] SDK failed to start"); _sdkStarted = false; return; }
                _sdkReady = true;
                foreach (var p in Placements) Load(p);
                SdkStarted?.Invoke();
            }));
        }

        /// <summary>Retries failed loads with a growing wait (5 s, 10 s ... up to 2 min). Call every frame.</summary>
        public static void Tick()
        {
            if (!_sdkReady) return;
            float now = Time.realtimeSinceStartup;
            foreach (var p in Placements)
                if (RetryAt.TryGetValue(p, out float at) && at > 0f && now >= at)
                {
                    RetryAt[p] = 0f;
                    Load(p);
                }
        }

        static void Load(string p)
        {
            if (!_sdkReady || _config == null) return;
            if (Loading.TryGetValue(p, out bool busy) && busy) return;
            if (Loaded.TryGetValue(p, out var have) && have != null && have.CanShowAd()) return;
            Loading[p] = true;
            // ad callbacks can arrive on another thread: everything below runs in the next Update
            RewardedAd.Load(_config.UnitFor(p), new AdRequest(), (ad, error) => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                Loading[p] = false;
                if (error != null || ad == null)
                {
                    int n = Failures.TryGetValue(p, out int f) ? f + 1 : 1;
                    Failures[p] = n;
                    RetryAt[p] = Time.realtimeSinceStartup + Mathf.Min(120f, 5f * Mathf.Pow(2f, n - 1));
                    Debug.LogWarning("[Ads] " + p + " failed to load: " + error);
                    return;
                }
                Failures[p] = 0;
                Loaded[p] = ad;
            }));
        }

        /// <summary>
        /// Show the rewarded ad for <paramref name="placement"/>. <paramref name="granted"/> runs when it was watched to
        /// the end, or straight away when no ad can be shown; <paramref name="declined"/> runs when the player closed it early.
        /// </summary>
        public static void Show(string placement, Action granted, Action declined)
        {
            string name = placement ?? "";
            Loaded.TryGetValue(name, out var ad);
            bool off = !AdsGate.On;   // switched off in the game's content, for everyone or for this device (closed test)
            if (off || SkipAds || ad == null || !ad.CanShowAd())
            {
                GameAnalytics.LogEvent("ad_unavailable", ("placement", name), ("reason", off ? "off" : SkipAds ? "skipped" : _sdkReady ? "not_loaded" : "no_sdk"));
                Load(name);
                granted?.Invoke();
                return;
            }
            Loaded[name] = null;
            bool earned = false, finished = false;
            void Finish(bool failedToShow)
            {
                if (finished) return;
                finished = true;
                Showing = false;
                AudioListener.pause = false;
                ad.Destroy();
                Load(name);
                AdFinished?.Invoke(name);
                if (earned || failedToShow)
                {
                    if (earned) GameAnalytics.LogEvent("ad_rewarded", ("placement", name));
                    else GameAnalytics.LogEvent("ad_unavailable", ("placement", name), ("reason", "show_failed"));
                    granted?.Invoke();
                }
                else
                {
                    GameAnalytics.LogEvent("ad_declined", ("placement", name));
                    declined?.Invoke();
                }
            }
            ad.OnAdFullScreenContentClosed += () => MobileAdsEventExecutor.ExecuteInUpdate(() => Finish(false));
            ad.OnAdFullScreenContentFailed += error => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                Debug.LogWarning("[Ads] " + name + " failed to show: " + error);
                Finish(true);
            });
            Showing = true;
            AudioListener.pause = true;   // the ad has its own sound
            ad.Show(reward => earned = true);   // the reward comes before the close, both queued in order
        }
    }
}
