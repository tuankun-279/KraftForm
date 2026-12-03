using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>
    /// Google's consent form (UMP), run once at startup before any data collection, whether ads are on or not.
    /// Firebase Analytics and Crashlytics start switched off (Plugins/Android/KraftConsent.androidlib); the callback
    /// given to <see cref="Run"/> switches them and the ads SDK on only when the form has been answered or is not
    /// required where the player is (<see cref="Allowed"/>). Analytics and AdMob then read the choice from the IAB TCF
    /// data UMP stores. If the consent info cannot be fetched (no network) and the player never answered before,
    /// nothing is collected this session and the form is tried again next launch.
    /// </summary>
    public static class Consent
    {
        static bool _started, _checked, _allowed;
        static Action _onAllowed;

        /// <summary>The consent step has finished (answered, not required, or failed).</summary>
        public static bool Checked => _checked;
        /// <summary>Data collection and ads may start.</summary>
        public static bool Allowed => _allowed;

        /// <summary>The player's region needs a way to change the choice later (Settings shows the button).</summary>
        public static bool PrivacyOptionsRequired
        {
            get
            {
                if (!_checked) return false;
                try { return ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required; }
                catch (Exception) { return false; }
            }
        }

        /// <summary>Run the consent step; <paramref name="onAllowed"/> runs once, on the main thread, when collection may start.</summary>
        public static void Run(Action onAllowed)
        {
            if (_started) return;
            _started = true;
            _onAllowed = onAllowed;
            try
            {
                // runs the queued UMP callbacks in Update; MobileAds.Initialize would create it later, too late for these
                MobileAdsEventExecutor.Initialize();
                var request = new ConsentRequestParameters { TagForUnderAgeOfConsent = false };
                ConsentInformation.Update(request, updateError => MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    if (updateError != null)
                    {
                        Debug.LogWarning("[Consent] update failed: " + updateError.Message);
                        Finish();
                        return;
                    }
                    ConsentForm.LoadAndShowConsentFormIfRequired(formError => MobileAdsEventExecutor.ExecuteInUpdate(() =>
                    {
                        if (formError != null) Debug.LogWarning("[Consent] form failed: " + formError.Message);
                        Finish();
                    }));
                }));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Consent] not available: " + e.Message);
                Finish();
            }
        }

        /// <summary>Settings > Privacy options: the form where the player changes the choice.</summary>
        public static void ShowPrivacyOptions(Action done = null)
        {
            try
            {
                ConsentForm.ShowPrivacyOptionsForm(error => MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    if (error != null) Debug.LogWarning("[Consent] privacy options failed: " + error.Message);
                    Finish();
                    done?.Invoke();
                }));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Consent] privacy options failed: " + e.Message);
                done?.Invoke();
            }
        }

        static void Finish()
        {
            _checked = true;
            bool can;
            try { can = ConsentInformation.CanRequestAds(); }
            catch (Exception) { can = false; }
            if (!can || _allowed) return;
            _allowed = true;
            var a = _onAllowed;
            _onAllowed = null;
            try { a?.Invoke(); }
            catch (Exception e) { Debug.LogException(e); }
        }
    }
}
