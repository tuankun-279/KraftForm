using System;
using KraftForm.Core;
using UnityEngine;
#if !UNITY_EDITOR
using Firebase;
using Firebase.Extensions;
#endif

namespace KraftForm.Game
{
    /// <summary>
    /// Firebase's dependency check, run once for the whole game. Remote Config, Analytics and Crashlytics all wait on
    /// it: Firebase refuses calls from a second check while the first is still running, which switched Analytics off
    /// (device log 2026-12-09). The callback runs on the main thread with null when Firebase is available, otherwise why not.
    /// </summary>
    public static class FirebaseBoot
    {
        static OnceGate _gate = NewGate();

        public static void WhenReady(Action<string> done) => _gate.Request(done);

        static OnceGate NewGate() => new OnceGate(complete =>
        {
#if UNITY_EDITOR
            complete("editor");
#else
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted) complete("dependencies " + task.Exception?.Message);
                else if (task.IsCanceled) complete("dependencies canceled");
                else complete(task.Result == DependencyStatus.Available ? null : "dependencies " + task.Result);
            });
#endif
        });

        /// <summary>Tests only: forget the check.</summary>
        public static void ResetForTests() => _gate = NewGate();
    }
}
