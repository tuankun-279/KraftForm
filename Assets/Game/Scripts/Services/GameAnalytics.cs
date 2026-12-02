using System;
using System.Collections.Generic;
using Firebase;
using Firebase.Analytics;
using Firebase.Extensions;
using UnityEngine;

namespace StudioTemplate.Game
{
    /// <summary>
    /// Firebase Analytics events. Events logged before Firebase is up wait in a short queue. Without a Firebase
    /// config (google-services.json) or in the editor, events only go to the console when <see cref="EchoToConsole"/>
    /// is on, and the game carries on as normal. Consent: Analytics reads the choice the player made in Google's
    /// consent form (UMP writes it in the IAB TCF format that the Analytics SDK reads by itself).
    ///
    /// Use <see cref="LogEvent"/> and <see cref="SetUserProperty"/> for anything. The level_* helpers log the standard
    /// level events with the same parameter names in every game: mode, level, serial, rev, cv, hints, seconds, expert.
    /// </summary>
    public static class GameAnalytics
    {
        /// <summary>Print every event to the console (editor by default; a game may switch it on for development builds).</summary>
        public static bool EchoToConsole = Application.isEditor;

        const int MaxQueued = 50;
        static readonly List<(string name, Parameter[] args)> Queue = new List<(string, Parameter[])>();
        static readonly Dictionary<string, string> PendingProps = new Dictionary<string, string>();
        static bool _initStarted, _ready, _failed;

        public static void Init()
        {
            if (_initStarted || Application.isEditor) return;   // the editor has no mobile Analytics backend
            _initStarted = true;
            try
            {
                FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
                {
                    if (task.IsFaulted || task.Result != DependencyStatus.Available)
                    {
                        Fail("dependencies " + (task.IsFaulted ? task.Exception?.Message : task.Result.ToString()));
                        return;
                    }
                    try
                    {
                        FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
                        _ready = true;
                        foreach (var e in Queue) FirebaseAnalytics.LogEvent(e.name, e.args);
                        Queue.Clear();
                        foreach (var kv in PendingProps) FirebaseAnalytics.SetUserProperty(kv.Key, kv.Value);
                        PendingProps.Clear();
                    }
                    catch (Exception e) { Fail(e.Message); }
                });
            }
            catch (Exception e) { Fail(e.Message); }
        }

        static void Fail(string why)
        {
            _failed = true;
            Queue.Clear();
            Debug.LogWarning("[Analytics] off: " + why);
        }

        /// <summary>Log an event. Values may be string, int, long, float, double or bool.</summary>
        public static void LogEvent(string name, params (string key, object value)[] args)
        {
            if (args == null) args = new (string, object)[0];
            if (EchoToConsole) Debug.Log("[Analytics] " + name + Describe(args));
            if (_failed || Application.isEditor) return;
            var ps = new Parameter[args.Length];
            for (int i = 0; i < args.Length; i++) ps[i] = ToParameter(args[i].key, args[i].value);
            if (!_ready)
            {
                if (Queue.Count < MaxQueued) Queue.Add((name, ps));
                return;
            }
            try { FirebaseAnalytics.LogEvent(name, ps); }
            catch (Exception e) { Fail(e.Message); }
        }

        /// <summary>A user property (at most 36 characters), kept until Firebase is up.</summary>
        public static void SetUserProperty(string name, string value)
        {
            if (EchoToConsole) Debug.Log("[Analytics] user property " + name + "=" + value);
            if (_failed || Application.isEditor) return;
            if (!_ready) { PendingProps[name] = value; return; }
            try { FirebaseAnalytics.SetUserProperty(name, value); }
            catch (Exception e) { Fail(e.Message); }
        }

        // ------------------------------------------------------------------ level_* events

        /// <summary>Which level an event belongs to. Fields a game does not use stay at their defaults.</summary>
        public struct LevelInfo
        {
            /// <summary>Game mode, world or shape id.</summary>
            public string Mode;
            public int Level;
            /// <summary>Position of the level in the content list (stays stable when levels are reordered).</summary>
            public int Serial;
            /// <summary>Revision of this level's content.</summary>
            public int Rev;
            /// <summary>Content pack version.</summary>
            public int ContentVersion;
        }

        static (string key, object value)[] LevelParams(LevelInfo info, params (string key, object value)[] extra)
        {
            var p = new (string key, object value)[5 + extra.Length];
            p[0] = ("mode", info.Mode ?? "");
            p[1] = ("level", info.Level);
            p[2] = ("serial", info.Serial);
            p[3] = ("rev", info.Rev);
            p[4] = ("cv", info.ContentVersion);
            Array.Copy(extra, 0, p, 5, extra.Length);
            return p;
        }

        public static void LevelStart(LevelInfo info, bool resumed = false)
            => LogEvent("level_start", LevelParams(info, ("resumed", resumed)));

        public static void LevelComplete(LevelInfo info, int hints, int seconds, bool expert, params (string key, object value)[] extra)
        {
            var all = new (string key, object value)[3 + extra.Length];
            all[0] = ("hints", hints);
            all[1] = ("seconds", seconds);
            all[2] = ("expert", expert);
            Array.Copy(extra, 0, all, 3, extra.Length);
            LogEvent("level_complete", LevelParams(info, all));
        }

        public static void LevelRestart(LevelInfo info, int hints, int seconds)
            => LogEvent("level_restart", LevelParams(info, ("hints", hints), ("seconds", seconds)));

        public static void LevelQuit(LevelInfo info, int hints, int seconds)
            => LogEvent("level_quit", LevelParams(info, ("hints", hints), ("seconds", seconds)));

        // ------------------------------------------------------------------ helpers

        static Parameter ToParameter(string key, object value)
        {
            switch (value)
            {
                case int i: return new Parameter(key, i);
                case long l: return new Parameter(key, l);
                case float f: return new Parameter(key, f);
                case double d: return new Parameter(key, d);
                case bool b: return new Parameter(key, b ? 1L : 0L);
                default: return new Parameter(key, value != null ? value.ToString() : "");
            }
        }

        static string Describe((string key, object value)[] args)
        {
            if (args.Length == 0) return "";
            var sb = new System.Text.StringBuilder(" {");
            for (int i = 0; i < args.Length; i++) sb.Append(i > 0 ? ", " : "").Append(args[i].key).Append('=').Append(args[i].value);
            return sb.Append('}').ToString();
        }
    }
}
