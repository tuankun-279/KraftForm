using System;
using System.Text;
using UnityEngine;
#if ST_PLAYGAMES && UNITY_ANDROID && !UNITY_EDITOR
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;
#endif

namespace StudioTemplate.Game
{
    /// <summary>
    /// Progress in the cloud with Play Games Services saved games, so a new or reset phone gets it back. The payload is
    /// one string (normally JSON) that the game builds and merges itself, so this class knows nothing about the game:
    /// <code>
    /// CloudSave.Export = () => JsonUtility.ToJson(MySave.Current);
    /// CloudSave.Merge = cloudJson => MySave.MergeFrom(cloudJson);   // returns true when the device changed
    /// CloudSave.Init();
    /// </code>
    /// At start the game signs in quietly (Play Games v2 signs in on its own; there is no sign-in button), reads the
    /// cloud record, hands it to <see cref="Merge"/> and writes the merged <see cref="Export"/> back. After that
    /// <see cref="MarkDirty"/> marks the record changed and it is written at most once a minute, and whenever
    /// <see cref="Flush"/> is called (when the game goes to the background). Built only with the com.google.play.games
    /// package (define ST_PLAYGAMES) and the Play Games app id set up (Window > Google Play Games > Setup); otherwise it
    /// does nothing and the game plays as before.
    /// </summary>
    public static class CloudSave
    {
        /// <summary>Builds the record to store (set before <see cref="Init"/>). Null or empty = nothing to write.</summary>
        public static Func<string> Export;
        /// <summary>Merges a record read from the cloud into the device; returns true when the device changed.</summary>
        public static Func<string, bool> Merge;
        /// <summary>
        /// How much progress a record holds, used when two devices write at once: the record with the larger weight wins
        /// (Play Games uses it as the played time). Default 1 for every record.
        /// </summary>
        public static Func<long> Weight;
        /// <summary>Name of the saved-game slot.</summary>
        public static string SlotName = "progress";
        /// <summary>Description shown for the slot in the Play Games saved-games list.</summary>
        public static string Description = "Game progress";

        const float MinSecondsBetweenWrites = 60f;

        public static bool SignedIn { get; private set; }
        /// <summary>The Play Games sign-in has answered (or cannot happen in this build); <see cref="Ranks"/> waits for it.</summary>
        public static bool AuthDone { get; private set; }
        static bool _started, _dirty, _busy, _pulled;
        static float _lastWrite = -1000f;

        public static void Init()
        {
            if (_started) return;
            _started = true;
#if ST_PLAYGAMES && UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (!GameInfo.ApplicationIdInitialized()) { AuthDone = true; Debug.LogWarning("[CloudSave] off: no Play Games app id (Window > Google Play Games > Setup)"); return; }
                PlayGamesPlatform.Activate();
                PlayGamesPlatform.Instance.Authenticate(status =>
                {
                    SignedIn = status == SignInStatus.Success;
                    AuthDone = true;
                    GameAnalytics.LogEvent("cloud_signin", ("ok", SignedIn));
                    if (SignedIn) Pull();
                });
            }
            catch (Exception e) { AuthDone = true; Debug.LogWarning("[CloudSave] off: " + e.Message); }
#else
            AuthDone = true;
#endif
        }

        /// <summary>Progress changed; written soon.</summary>
        public static void MarkDirty() => _dirty = true;

        /// <summary>Called every frame: writes a dirty record once the minute is up.</summary>
        public static void Tick()
        {
            if (_dirty && Time.realtimeSinceStartup - _lastWrite >= MinSecondsBetweenWrites) Push();
        }

        /// <summary>The game is going to the background: write now if anything changed.</summary>
        public static void Flush() { if (_dirty) Push(); }

        static byte[] Encode(string record) => Encoding.UTF8.GetBytes(record ?? "");

        static string Decode(byte[] data)
        {
            if (data == null || data.Length == 0) return null;
            try { return Encoding.UTF8.GetString(data); }
            catch (Exception e) { Debug.LogWarning("[CloudSave] unreadable record: " + e.Message); return null; }
        }

#if ST_PLAYGAMES && UNITY_ANDROID && !UNITY_EDITOR
        static ISavedGameClient Client => PlayGamesPlatform.Instance.SavedGame;

        static void Open(Action<ISavedGameMetadata> then)
        {
            _busy = true;
            Client.OpenWithAutomaticConflictResolution(SlotName, DataSource.ReadNetworkOnly, ConflictResolutionStrategy.UseLongestPlaytime,
                (status, meta) =>
                {
                    if (status != SavedGameRequestStatus.Success) { _busy = false; Debug.LogWarning("[CloudSave] open: " + status); return; }
                    then(meta);
                });
        }

        static void Pull()
        {
            if (_busy) return;
            Open(meta => Client.ReadBinaryData(meta, (status, data) =>
            {
                if (status != SavedGameRequestStatus.Success) { _busy = false; Debug.LogWarning("[CloudSave] read: " + status); return; }
                _pulled = true;
                string cloud = Decode(data);
                bool changed = false;
                if (cloud != null && Merge != null)
                {
                    try { changed = Merge(cloud); }
                    catch (Exception e) { Debug.LogWarning("[CloudSave] merge failed: " + e.Message); }
                }
                GameAnalytics.LogEvent("cloud_pull", ("bytes", data != null ? data.Length : 0), ("changed", changed));
                Commit(meta);   // the merged record goes back up
            }));
        }

        static void Push()
        {
            if (_busy || !SignedIn || !_pulled) return;
            _dirty = false;
            _lastWrite = Time.realtimeSinceStartup;
            Open(Commit);
        }

        static void Commit(ISavedGameMetadata meta)
        {
            string record = null;
            try { record = Export != null ? Export() : null; }
            catch (Exception e) { Debug.LogWarning("[CloudSave] export failed: " + e.Message); }
            if (string.IsNullOrEmpty(record)) { _busy = false; return; }
            long weight = 1;
            try { if (Weight != null) weight = Weight(); } catch (Exception) { }
            var update = new SavedGameMetadataUpdate.Builder()
                .WithUpdatedDescription(Description)
                .WithUpdatedPlayedTime(TimeSpan.FromSeconds(Math.Max(1, weight)))   // the furthest record wins a conflict
                .Build();
            Client.CommitUpdate(meta, update, Encode(record), (status, _) =>
            {
                _busy = false;
                if (status != SavedGameRequestStatus.Success) { _dirty = true; Debug.LogWarning("[CloudSave] write: " + status); }
            });
        }
#else
        static void Push() { _dirty = false; }
#endif
    }
}
