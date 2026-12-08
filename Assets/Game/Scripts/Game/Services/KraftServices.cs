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
        };

        /// <summary>Raised after Remote Config values are applied again (a fetch finished): unlock levels may have moved.</summary>
        public static event System.Action TuningChanged;

        public static readonly AdPacing Pacing = new AdPacing();
        static bool _started;

        /// <summary>Analytics go out only from release builds: development builds and the Editor never count as players.</summary>
        public static bool SendAnalytics => !Debug.isDebugBuild && !Application.isEditor;

        public static void Start(Progress p)
        {
            if (_started) return;
            _started = true;
            GameAnalytics.EchoToConsole = Debug.isDebugBuild;
            RemoteFlags.SetDefaults(RemoteDefaults);
            RemoteFlags.Ready += () => { ApplyPacing(p); ApplyTuning(); TuningChanged?.Invoke(); };
            RemoteFlags.Init();
            ApplyPacing(p);
            ApplyTuning();
            Pacing.StartSession(Time.realtimeSinceStartupAsDouble);
            // one "last ad of any kind" time: no interstitial within the gap after a rewarded ad
            RewardedAds.AdFinished += _ => Pacing.RewardedShown(Time.realtimeSinceStartupAsDouble);
            // consent first; nothing is collected and no ad SDK starts before the form is answered or not required
            Consent.Run(() =>
            {
                CrashReports.Init();
                if (SendAnalytics) GameAnalytics.Init();
                RewardedAds.Init();
                InterstitialAds.Init();
            });
        }

        static void ApplyPacing(Progress p)
        {
            Pacing.Enabled = RemoteFlags.Bool("ads_enabled") || (p.Ads != null && p.Ads.Rc);
            Pacing.FirstLevel = (int)RemoteFlags.Long("ad_first_level");   // raised to AdPacing.MinFirstLevel (6) when lower
            Pacing.EveryMin = (int)RemoteFlags.Long("ad_every_min");
            Pacing.EveryMax = (int)RemoteFlags.Long("ad_every_max");
            Pacing.MinGapSeconds = RemoteFlags.Double("ad_min_gap_sec");
            Pacing.MaxPerSession = (int)RemoteFlags.Long("ad_max_per_session");
            if (p.Ads != null) Pacing.Left = p.Ads.Left;
        }

        /// <summary>Unlock levels, hint rules and the guide switch from Remote Config, clamped by <see cref="Tuning.From"/>.</summary>
        public static void ApplyTuning()
        {
            Tuning.Current = Tuning.From(
                RemoteFlags.Long(Tuning.KeyHintLevel), RemoteFlags.Long(Tuning.KeyDailyLevel),
                RemoteFlags.Bool(Tuning.KeyHintFirstFree), RemoteFlags.Double(Tuning.KeyHintPenaltySec),
                RemoteFlags.Bool(Tuning.KeyTutorialEnabled))
                .WithHintWallet(
                    RemoteFlags.Long(Tuning.KeyHintStart), RemoteFlags.Long(Tuning.KeyHintMax), RemoteFlags.Long(Tuning.KeyHintAdPerLevel),
                    RemoteFlags.Long(Tuning.KeyStreakWeekDays), RemoteFlags.Long(Tuning.KeyStreakWeekReward),
                    RemoteFlags.Long(Tuning.KeyStreakMonthDays), RemoteFlags.Long(Tuning.KeyStreakMonthReward));
        }

        public static void Tick()
        {
            RewardedAds.Tick();
            InterstitialAds.Tick();
        }
    }
}
