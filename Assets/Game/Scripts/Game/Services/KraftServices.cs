using System.Collections.Generic;
using KraftForm.Core;
using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>
    /// Starts the game's services in the locked order (2026-12-01): Remote Config with the locked defaults, then
    /// Google's consent form (UMP), and only once it allows collection: crash reports, analytics (release builds only)
    /// and the ads SDK. Analytics and Crashlytics are off in the manifest until then. Every service degrades to a
    /// no-op without its config (no google-services.json, no network, the Editor).
    /// </summary>
    public static class KraftServices
    {
        public const string KeyUpdateForceBelow = "update_force_below";

        /// <summary>Remote Config keys and defaults locked 2026-12-01 (the reference's RC object).</summary>
        public static readonly Dictionary<string, object> RemoteDefaults = new Dictionary<string, object>
        {
            { "ads_enabled", false }, { "ad_first_level", 10L }, { "ad_every_min", 2L }, { "ad_every_max", 3L },
            { "ad_min_gap_sec", 90L }, { "ad_max_per_session", 6L },
            // staged unlocks, hints and the level-1 guide (2026-12-08); defaults are the shipped behaviour
            { Tuning.KeyHintLevel, (long)Tuning.DefaultHintLevel }, { Tuning.KeyDailyLevel, (long)Tuning.DefaultDailyLevel },
            { Tuning.KeyHintFirstFree, true }, { Tuning.KeyHintPenaltySec, Tuning.DefaultHintPenaltySec },
            { Tuning.KeyTutorialEnabled, true },
            // the hint wallet: start hints, cap, ad hints per attempt, streak rewards (2026-12-08)
            { Tuning.KeyHintStart, (long)Tuning.DefaultHintStart }, { Tuning.KeyHintMax, (long)Tuning.DefaultHintMax },
            { Tuning.KeyHintAdPerLevel, (long)Tuning.DefaultHintAdPerLevel },
            { Tuning.KeyStreakWeekDays, (long)Tuning.DefaultStreakWeekDays }, { Tuning.KeyStreakWeekReward, (long)Tuning.DefaultStreakWeekReward },
            { Tuning.KeyStreakMonthDays, (long)Tuning.DefaultStreakMonthDays }, { Tuning.KeyStreakMonthReward, (long)Tuning.DefaultStreakMonthReward },
            // difficulty ramp and the check every N levels (2026-12-23)
            { Tuning.KeyDiffStepLevels, (long)Tuning.DefaultDiffStepLevels }, { Tuning.KeyDiffPeakTier, (long)Tuning.DefaultDiffPeakTier },
            { Tuning.KeyDiffCheckEvery, (long)Tuning.DefaultDiffCheckEvery },
            { Tuning.KeyDiffFastRatio, Tuning.DefaultDiffFastRatio }, { Tuning.KeyDiffSlowRatio, Tuning.DefaultDiffSlowRatio },
            // version code N: installs below it get Play's full-screen update; 0 = never forced (2026-12-15)
            { KeyUpdateForceBelow, 0L },
        };

        /// <summary>Raised after Remote Config values are applied again (a fetch finished): unlock levels may have moved.</summary>
        public static event System.Action TuningChanged;

        public static readonly AdPacing Pacing = new AdPacing();
        static bool _started;

        /// <summary>After the consent step, how long the update check waits for Remote Config before using the default.</summary>
        public const double UpdateFlagsTimeoutSeconds = 5;
        static bool _updateChecked;
        static int _updateForceBelow;
        static double _consentDoneAt = double.NaN;

        /// <summary>Analytics go out only from release builds: development builds and the Editor never count as players.</summary>
        public static bool SendAnalytics => !Debug.isDebugBuild && !Application.isEditor;

        /// <summary>The <c>build_type</c> user property: "dev" for development builds, "release" otherwise.</summary>
        public static string BuildType(bool developmentBuild) => developmentBuild ? "dev" : "release";

        public static void Start(Progress p)
        {
            if (_started) return;
            _started = true;
            GameAnalytics.EchoToConsole = Debug.isDebugBuild;
            RemoteFlags.SetDefaults(RemoteDefaults);
            RemoteFlags.Ready += () => { ApplyPacing(p); ApplyTuning(); TuningChanged?.Invoke(); RecheckUpdate(); };
            RemoteFlags.Init();
            ApplyPacing(p);
            ApplyTuning();
            Pacing.StartSession(Time.realtimeSinceStartupAsDouble);
            // one "last ad of any kind" time: no interstitial within the gap after a rewarded ad
            RewardedAds.AdFinished += _ => Pacing.RewardedShown(Time.realtimeSinceStartupAsDouble);
            // Google Play in-app updates: the check itself starts from Tick
            AppLifecycle.CameBack += AppUpdates.OnResume;
            AppLifecycle.WentToBackground += AppUpdates.OnPause;
            // consent first; nothing is collected and no ad SDK starts before the form is answered or not required
            Consent.Run(() =>
            {
                CrashReports.Init();
                if (SendAnalytics)
                {
                    GameAnalytics.Init();
                    // every event row carries it, so BigQuery can drop anything that is not a player's release build
                    GameAnalytics.SetUserProperty("build_type", BuildType(Debug.isDebugBuild));
                }
                RewardedAds.Init();
                InterstitialAds.Init();
            });
        }

        /// <summary>
        /// Whether ads show (owner 2026-12-09: only the admin switches ads, through Remote Config). <paramref name="remote"/>
        /// is <c>ads_enabled</c>; the saved test toggle counts only in development builds and the Editor, never for players.
        /// </summary>
        public static bool AdsOn(bool remote, bool savedToggle, bool developmentBuild) => remote || (developmentBuild && savedToggle);

        /// <summary>Apply the ads switch: the interstitial pacing and the rewarded hint ad both follow it.</summary>
        public static void ApplyAdsSwitch(Progress p)
        {
            Pacing.Enabled = AdsOn(RemoteFlags.Bool("ads_enabled"), p != null && p.Ads != null && p.Ads.Rc, Debug.isDebugBuild);
            // off: no ad is shown; a rewarded hint is granted at once (RewardedAds.Show logs ad_unavailable reason "off")
            AdsGate.Configure(Pacing.Enabled ? 1 : 0, "");
        }

        static void ApplyPacing(Progress p)
        {
            ApplyAdsSwitch(p);
            Pacing.FirstLevel = (int)RemoteFlags.Long("ad_first_level");   // raised to AdPacing.MinFirstLevel (6) when lower
            Pacing.EveryMin = (int)RemoteFlags.Long("ad_every_min");
            Pacing.EveryMax = (int)RemoteFlags.Long("ad_every_max");
            Pacing.MinGapSeconds = RemoteFlags.Double("ad_min_gap_sec");
            Pacing.MaxPerSession = (int)RemoteFlags.Long("ad_max_per_session");
            if (p.Ads != null) Pacing.Left = p.Ads.Left;
        }

        /// <summary>Unlock levels, hint rules, the guide switch and the difficulty from Remote Config, clamped by <see cref="Tuning.From"/>.</summary>
        public static void ApplyTuning()
        {
            Tuning.Current = Tuning.From(
                RemoteFlags.Long(Tuning.KeyHintLevel), RemoteFlags.Long(Tuning.KeyDailyLevel),
                RemoteFlags.Bool(Tuning.KeyHintFirstFree), RemoteFlags.Double(Tuning.KeyHintPenaltySec),
                RemoteFlags.Bool(Tuning.KeyTutorialEnabled))
                .WithHintWallet(
                    RemoteFlags.Long(Tuning.KeyHintStart), RemoteFlags.Long(Tuning.KeyHintMax), RemoteFlags.Long(Tuning.KeyHintAdPerLevel),
                    RemoteFlags.Long(Tuning.KeyStreakWeekDays), RemoteFlags.Long(Tuning.KeyStreakWeekReward),
                    RemoteFlags.Long(Tuning.KeyStreakMonthDays), RemoteFlags.Long(Tuning.KeyStreakMonthReward))
                .WithDifficulty(
                    RemoteFlags.Long(Tuning.KeyDiffStepLevels), RemoteFlags.Long(Tuning.KeyDiffPeakTier), RemoteFlags.Long(Tuning.KeyDiffCheckEvery),
                    RemoteFlags.Double(Tuning.KeyDiffFastRatio), RemoteFlags.Double(Tuning.KeyDiffSlowRatio));
        }

        public static void Tick()
        {
            RewardedAds.Tick();
            InterstitialAds.Tick();
            AppUpdates.Tick();
            if (!_updateChecked) CheckUpdateWhenDue();
        }

        /// <summary>
        /// The one update check at start is due once the consent step is over (its form and Play's dialog never overlap)
        /// and Remote Config is ready, or did not answer in time. Pure, for the tests.
        /// </summary>
        public static bool UpdateCheckDue(bool consentDone, bool flagsReady, double secondsSinceConsent)
            => consentDone && (flagsReady || secondsSinceConsent >= UpdateFlagsTimeoutSeconds);

        static void CheckUpdateWhenDue()
        {
            if (!Consent.Checked) return;
            double now = Time.realtimeSinceStartupAsDouble;
            if (double.IsNaN(_consentDoneAt)) _consentDoneAt = now;
            if (!UpdateCheckDue(true, RemoteFlags.IsReady, now - _consentDoneAt)) return;
            _updateChecked = true;
            _updateForceBelow = (int)RemoteFlags.Long(KeyUpdateForceBelow);
            AppUpdates.Check(_updateForceBelow);
        }

        /// <summary>Remote Config came after the check: ask again only if it now forces a newer version.</summary>
        static void RecheckUpdate()
        {
            int force = (int)RemoteFlags.Long(KeyUpdateForceBelow);
            if (!_updateChecked || force <= _updateForceBelow) return;
            _updateForceBelow = force;
            AppUpdates.Check(force);
        }
    }
}
