using System;
using UnityEngine;
#if ST_CRASHLYTICS && !UNITY_EDITOR
using Firebase;
using Firebase.Crashlytics;
using Firebase.Extensions;
#endif

namespace KraftForm.Game
{
    /// <summary>
    /// Firebase Crashlytics: crashes and uncaught exceptions from players' phones show up in the Firebase console
    /// (Crashlytics), with custom keys such as the mode and level. Built only when the Crashlytics package is in the
    /// project (define ST_CRASHLYTICS from the asmdef version define); in the editor and without the package it does nothing.
    /// Collection is off in the manifest; <see cref="Init"/> runs after the consent step and switches it on.
    /// </summary>
    public static class CrashReports
    {
#pragma warning disable CS0414 // assigned, read only when ST_CRASHLYTICS is defined
        static bool _started, _ready;
#pragma warning restore CS0414

        public static void Init()
        {
            if (_started) return;
            _started = true;
#if ST_CRASHLYTICS && !UNITY_EDITOR
            try
            {
                FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
                {
                    if (task.IsFaulted || task.Result != DependencyStatus.Available) { Debug.LogWarning("[Crashlytics] off: " + (task.IsFaulted ? task.Exception?.Message : task.Result.ToString())); return; }
                    try
                    {
                        // off in the manifest until the consent step allows it (Consent, KraftConsent.androidlib)
                        Crashlytics.IsCrashlyticsCollectionEnabled = true;
                        Crashlytics.ReportUncaughtExceptionsAsFatal = true;
                        _ready = true;
                    }
                    catch (Exception e) { Debug.LogWarning("[Crashlytics] off: " + e.Message); }
                });
            }
            catch (Exception e) { Debug.LogWarning("[Crashlytics] off: " + e.Message); }
#endif
        }

        /// <summary>A custom key sent with any crash that follows (for example "content" = "3").</summary>
        public static void SetKey(string key, string value)
        {
#if ST_CRASHLYTICS && !UNITY_EDITOR
            if (!_ready) return;
            try { Crashlytics.SetCustomKey(key, value); }
            catch (Exception) { }
#endif
        }

        /// <summary>Where the player is (mode and level), sent with any crash that follows.</summary>
        public static void SetLevel(string mode, int level)
        {
            SetKey("mode", mode);
            SetKey("level", level.ToString());
        }

        /// <summary>A caught error worth seeing in the console (not a crash).</summary>
        public static void Report(Exception e)
        {
#if ST_CRASHLYTICS && !UNITY_EDITOR
            if (!_ready || e == null) return;
            try { Crashlytics.LogException(e); } catch (Exception) { }
#endif
        }
    }
}
