using System;
using System.Collections.Generic;
using UnityEngine;
#if ST_REMOTECONFIG && !UNITY_EDITOR
using Firebase.Extensions;
using Firebase.RemoteConfig;
#endif

namespace KraftForm.Game
{
    /// <summary>
    /// Firebase Remote Config with in-code defaults. The game registers every key with its default first
    /// (<see cref="SetDefaults"/>), then calls <see cref="Init"/>; values read before the fetch ends, offline, in the
    /// Editor or without the Remote Config package are the defaults. <see cref="Ready"/> fires once the fetched values
    /// are active (or once it is clear they will not come). Keep the defaults safe: ads off, features off.
    /// <see cref="Override"/> is for debug menus and tests. Offline, <see cref="Ready"/> can take until the fetch times
    /// out: never block the first screen on it.
    /// </summary>
    public static class RemoteFlags
    {
        static readonly Dictionary<string, object> Defaults = new Dictionary<string, object>();
        static readonly Dictionary<string, object> Overrides = new Dictionary<string, object>();
        static bool _initStarted, _fetched;

        /// <summary>Fires once on the main thread when values are final for this session (fetched or defaults).</summary>
        public static event Action Ready;
        public static bool IsReady { get; private set; }

        /// <summary>Minimum time between fetches. Firebase's default is 12 h; one hour suits small games.</summary>
        public static TimeSpan FetchInterval = TimeSpan.FromHours(1);

        public static void SetDefaults(IDictionary<string, object> defaults)
        {
            foreach (var kv in defaults) Defaults[kv.Key] = kv.Value;
        }

        public static void Override(string key, object value)
        {
            if (value == null) Overrides.Remove(key);
            else Overrides[key] = value;
        }

        public static void ResetForTests()
        {
            Defaults.Clear();
            Overrides.Clear();
            Ready = null;
            IsReady = false;
            _initStarted = false;
            _fetched = false;
        }

        public static void Init()
        {
            if (_initStarted) return;
            _initStarted = true;
#if ST_REMOTECONFIG && !UNITY_EDITOR
            try
            {
                // one shared dependency check with Analytics and Crashlytics (FirebaseBoot)
                FirebaseBoot.WhenReady(problem =>
                {
                    if (problem != null) { Finish(problem); return; }
                    try
                    {
                        var rc = FirebaseRemoteConfig.DefaultInstance;
                        var settings = new ConfigSettings { MinimumFetchIntervalInMilliseconds = (ulong)FetchInterval.TotalMilliseconds };
                        rc.SetConfigSettingsAsync(settings).ContinueWithOnMainThread(_ =>
                            rc.SetDefaultsAsync(Defaults).ContinueWithOnMainThread(__ =>
                                rc.FetchAndActivateAsync().ContinueWithOnMainThread(fetch =>
                                {
                                    // false with no fault only means "nothing new to activate": cached values are active
                                    _fetched = !fetch.IsFaulted && !fetch.IsCanceled;
                                    if (_fetched)
                                    {
                                        // one line a device check can look for: the value in use and where it came from
                                        var ads = rc.GetValue("ads_enabled");
                                        Debug.Log("[RemoteFlags] fetched: ads_enabled=" + Bool("ads_enabled") + ", source="
                                            + (ads.Source == ValueSource.RemoteValue ? "remote" : "default"));
                                    }
                                    Finish(_fetched ? null : "fetch failed");
                                })));
                    }
                    catch (Exception e) { Finish(e.Message); }
                });
            }
            catch (Exception e) { Finish(e.Message); }
#else
            Finish(null);
#endif
        }

        static void Finish(string problem)
        {
            if (problem != null) Debug.LogWarning("[RemoteFlags] using defaults: " + problem);
            if (IsReady) return;
            IsReady = true;
            Ready?.Invoke();
        }

        public static bool Bool(string key)
        {
            if (Overrides.TryGetValue(key, out var o)) return Convert.ToBoolean(o);
#if ST_REMOTECONFIG && !UNITY_EDITOR
            if (_fetched) { try { return FirebaseRemoteConfig.DefaultInstance.GetValue(key).BooleanValue; } catch (Exception) { } }
#endif
            return Defaults.TryGetValue(key, out var d) && Convert.ToBoolean(d);
        }

        public static long Long(string key)
        {
            if (Overrides.TryGetValue(key, out var o)) return Convert.ToInt64(o);
#if ST_REMOTECONFIG && !UNITY_EDITOR
            if (_fetched) { try { return FirebaseRemoteConfig.DefaultInstance.GetValue(key).LongValue; } catch (Exception) { } }
#endif
            return Defaults.TryGetValue(key, out var d) ? Convert.ToInt64(d) : 0L;
        }

        public static double Double(string key)
        {
            if (Overrides.TryGetValue(key, out var o)) return Convert.ToDouble(o);
#if ST_REMOTECONFIG && !UNITY_EDITOR
            if (_fetched) { try { return FirebaseRemoteConfig.DefaultInstance.GetValue(key).DoubleValue; } catch (Exception) { } }
#endif
            return Defaults.TryGetValue(key, out var d) ? Convert.ToDouble(d) : 0.0;
        }

        public static string String(string key)
        {
            if (Overrides.TryGetValue(key, out var o)) return Convert.ToString(o);
#if ST_REMOTECONFIG && !UNITY_EDITOR
            if (_fetched) { try { return FirebaseRemoteConfig.DefaultInstance.GetValue(key).StringValue; } catch (Exception) { } }
#endif
            return Defaults.TryGetValue(key, out var d) ? Convert.ToString(d) : "";
        }
    }
}
