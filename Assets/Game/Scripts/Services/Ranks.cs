using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
#if ST_UGS
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudCode;
using Unity.Services.Core;
using Unity.Services.Leaderboards;
#endif
#if ST_UGS && ST_PLAYGAMES && UNITY_ANDROID && !UNITY_EDITOR
using GooglePlayGames;
#endif

namespace StudioTemplate.Game
{
    /// <summary>One row of a leaderboard as the game shows it.</summary>
    public class BoardRow
    {
        public int Rank;        // 1 = first
        public string Name;
        public double Score;
        public bool Me;
    }

    /// <summary>The top of a leaderboard and the player's own row (null when they have no score there).</summary>
    public class BoardPage
    {
        public bool Ok;
        public string Board;
        public int Players;
        public List<BoardRow> Top = new List<BoardRow>();
        public BoardRow Mine;
    }

    /// <summary>What the server answered for a posted score or a check-in (Tools/CloudCode GameRanks has the same fields).</summary>
    [Serializable] public class RankReply
    {
        public bool ok;
        public string error = "";
        public string board = "";
        public double score;    // the score now on the board for this player
        public int rank;        // 1 = first, 0 = unknown
        public int players;
        public double seconds;  // the time the server counted (see "keep the max time" in the module)
    }

    /// <summary>
    /// Leaderboards on Unity Gaming Services. The game never writes a score itself: it sends it to the Cloud Code
    /// module <see cref="Module"/> (Tools/CloudCode), which checks it and posts it with the service token.
    /// Scores made offline wait in save/ranks_pending.json and are sent later.
    /// Signs in with the Play Games account once <see cref="CloudSave"/> has answered, otherwise anonymously.
    /// Built only with the com.unity.services.cloudcode, leaderboards and authentication packages (define ST_UGS);
    /// otherwise every call does nothing and the boards are simply not shown.
    ///
    /// Environment: Editor and development builds use the UGS environment "development", release builds "production".
    /// </summary>
    public static class Ranks
    {
        /// <summary>Default Cloud Code module name; the module project in Tools/CloudCode/GameRanks builds this name.</summary>
        public const string DefaultModule = "GameRanks";

        /// <summary>Cloud Code module the client calls. A game may change it before <see cref="Init"/>.</summary>
        public static string Module = DefaultModule;

        /// <summary>UGS environment of this build: "development" for the Editor and development builds, else "production".</summary>
        public const string DevelopmentEnvironment = "development", ProductionEnvironment = "production";
        public static string EnvironmentName => Application.isEditor || Debug.isDebugBuild ? DevelopmentEnvironment : ProductionEnvironment;

        /// <summary>
        /// UTC hour at which a new "player day" starts for <see cref="CheckIn"/>. 17 = 00:00 in Vietnam (UTC+7), matching
        /// the reset of Deploy/daily_players.lb. A game may change it before <see cref="Init"/>; change the reset of the
        /// board to the same time.
        /// </summary>
        public static int DayBoundaryUtcHour = 17;

        /// <summary>Name of the board that counts unique players per day (Deploy/daily_players.lb).</summary>
        public const string DailyBoard = "daily_players";

        const float RetrySeconds = 30f;

        [Serializable] class PendingScore
        {
            public string board;
            public double score;
            public double seconds;
            public string metadata = "";
        }

        [Serializable] class PendingFile { public List<PendingScore> scores = new List<PendingScore>(); }

        public static bool Available
        {
            get
            {
#if ST_UGS
                return true;
#else
                return false;
#endif
            }
        }

        public static bool SignedIn { get; private set; }
        public static string PlayerName { get; private set; } = "";

        /// <summary>A score was ranked: the server's answer (for a result screen).</summary>
        public static event Action<RankReply> Posted;

        static bool _started, _signingIn, _sending, _checkingIn;
        static string _checkedDay = "";   // day key of the last successful check-in
        static float _nextTry;
        static PendingFile _pending;

        static string PendingPath => Path.Combine(Application.persistentDataPath, "save", "ranks_pending.json");

        public static void Init()
        {
            if (_started) return;
            _started = true;
            _pending = LoadPending();
        }

        /// <summary>
        /// The player day that contains <paramref name="utcNow"/> as "yyyy-MM-dd": the day changes at
        /// <paramref name="boundaryUtcHour"/> UTC (17 = 00:00 Vietnam). Pure.
        /// </summary>
        public static string DayKey(DateTime utcNow, int boundaryUtcHour)
        {
            int shift = ((24 - boundaryUtcHour) % 24 + 24) % 24;
            return utcNow.AddHours(shift).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        /// <summary>The player day of right now with <see cref="DayBoundaryUtcHour"/>.</summary>
        public static string Today => DayKey(DateTime.UtcNow, DayBoundaryUtcHour);

        /// <summary>Called every frame: signs in once Play Games has answered, checks in for today, then sends waiting scores.</summary>
        public static void Tick()
        {
#if ST_UGS
            if (!_started || Time.realtimeSinceStartup < _nextTry) return;
            if (!SignedIn) { if (!_signingIn && CloudSave.AuthDone) SignIn(); return; }
            CheckIn();
            if (!_sending && _pending.scores.Count > 0) SendNext();
#endif
        }

        /// <summary>
        /// Counts this player once per player day on the daily_players board. Called by <see cref="Tick"/> and safe to call
        /// again: it does nothing when today is already counted.
        /// </summary>
        public static void CheckIn()
        {
            // Editor and development builds never count as daily players.
            if (Application.isEditor || Debug.isDebugBuild) return;
#if ST_UGS
            if (!SignedIn || _checkingIn || _checkedDay == Today) return;
            CheckInAsync();
#endif
        }

        /// <summary>
        /// Send a score for <paramref name="boardId"/>. <paramref name="seconds"/> is the play time of the run (0 when the
        /// board does not use it) and <paramref name="metadata"/> any string the module's validator reads (for example JSON
        /// with the moves of the run). The module decides whether it beats the player's best.
        /// </summary>
        public static void SubmitScore(string boardId, double score, double seconds = 0, string metadata = null)
        {
            if (!Available || string.IsNullOrEmpty(boardId)) return;
            if (_pending == null) _pending = LoadPending();
            _pending.scores.Add(new PendingScore { board = boardId, score = score, seconds = seconds, metadata = metadata ?? "" });
            SavePending();
            _nextTry = 0f;
        }

        static PendingFile LoadPending()
        {
            try { if (File.Exists(PendingPath)) return JsonUtility.FromJson<PendingFile>(File.ReadAllText(PendingPath)) ?? new PendingFile(); }
            catch (Exception e) { Debug.LogWarning("[Ranks] pending unreadable: " + e.Message); }
            return new PendingFile();
        }

        static void SavePending()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PendingPath));
                File.WriteAllText(PendingPath, JsonUtility.ToJson(_pending));
            }
            catch (Exception e) { Debug.LogWarning("[Ranks] pending not saved: " + e.Message); }
        }

        /// <summary>The top <paramref name="limit"/> rows of a board and the player's own row.</summary>
        public static void GetTop(string boardId, int limit, Action<BoardPage> done)
        {
#if ST_UGS
            if (!SignedIn) { done?.Invoke(new BoardPage { Board = boardId }); return; }
            GetTopAsync(boardId, limit, done);
#else
            done?.Invoke(new BoardPage { Board = boardId });
#endif
        }

        /// <summary>Changes the name shown on the boards (the service adds a #1234 tag).</summary>
        public static void Rename(string name, Action<bool> done)
        {
#if ST_UGS
            if (!SignedIn || string.IsNullOrWhiteSpace(name)) { done?.Invoke(false); return; }
            RenameAsync(NameFilter.Clean(name), done);
#else
            done?.Invoke(false);
#endif
        }

#if ST_UGS
        static async void SignIn()
        {
            _signingIn = true;
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                {
                    // the key the Unity Services Core package reads for the environment name
                    var options = new InitializationOptions().SetOption("com.unity.services.core.environment-name", EnvironmentName);
                    await UnityServices.InitializeAsync(options);
                }
                var auth = AuthenticationService.Instance;
                if (!auth.IsSignedIn)
                {
                    string code = await PlayGamesCode();
                    if (!string.IsNullOrEmpty(code)) await auth.SignInWithGooglePlayGamesAsync(code);
                    else await auth.SignInAnonymouslyAsync();
                }
                SignedIn = auth.IsSignedIn;
                PlayerName = await auth.GetPlayerNameAsync() ?? "";
                GameAnalytics.LogEvent("ranks_signin", ("ok", SignedIn));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Ranks] sign-in: " + e.Message);
                _nextTry = Time.realtimeSinceStartup + RetrySeconds;
            }
            _signingIn = false;
        }

        /// <summary>A one-time code from Play Games for the server sign-in; null without Play Games.</summary>
        static Task<string> PlayGamesCode()
        {
            var tcs = new TaskCompletionSource<string>();
#if ST_PLAYGAMES && UNITY_ANDROID && !UNITY_EDITOR
            if (CloudSave.SignedIn) PlayGamesPlatform.Instance.RequestServerSideAccess(false, code => tcs.TrySetResult(code));
            else tcs.TrySetResult(null);
#else
            tcs.TrySetResult(null);
#endif
            return tcs.Task;
        }

        static async void CheckInAsync()
        {
            _checkingIn = true;
            string day = Today;
            try
            {
                var reply = await CloudCodeService.Instance.CallModuleEndpointAsync<RankReply>(Module, "CheckIn", new Dictionary<string, object>());
                _checkedDay = day;
                if (reply != null) Debug.Log("[Ranks] players today: " + reply.players);
            }
            catch (Exception e)
            {
                _nextTry = Time.realtimeSinceStartup + RetrySeconds;
                Debug.LogWarning("[Ranks] check-in: " + e.Message);
            }
            _checkingIn = false;
        }

        static async void SendNext()
        {
            _sending = true;
            var item = _pending.scores[0];
            bool drop = false;
            try
            {
                var args = new Dictionary<string, object>
                {
                    { "boardId", item.board }, { "score", item.score }, { "seconds", item.seconds }, { "metadata", item.metadata ?? "" },
                };
                var reply = await CloudCodeService.Instance.CallModuleEndpointAsync<RankReply>(Module, "SubmitScore", args);
                drop = true;   // ranked or refused: either way it is not sent again
                if (reply != null && !reply.ok) Debug.LogWarning("[Ranks] SubmitScore refused: " + reply.error);
                if (reply != null) Posted?.Invoke(reply);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Ranks] send: " + e.Message);
                _nextTry = Time.realtimeSinceStartup + RetrySeconds;
            }
            if (drop && _pending.scores.Count > 0 && _pending.scores[0] == item) { _pending.scores.RemoveAt(0); SavePending(); }
            _sending = false;
        }

        static async void GetTopAsync(string board, int limit, Action<BoardPage> done)
        {
            var page = new BoardPage { Board = board };
            try
            {
                var lb = LeaderboardsService.Instance;
                var top = await lb.GetScoresAsync(board, new GetScoresOptions { Limit = limit });
                page.Players = top.Total;
                string me = AuthenticationService.Instance.PlayerId;
                foreach (var e in top.Results)
                    page.Top.Add(new BoardRow { Rank = e.Rank + 1, Name = e.PlayerName, Score = e.Score, Me = e.PlayerId == me });
                try
                {
                    var mine = await lb.GetPlayerScoreAsync(board);
                    page.Mine = new BoardRow { Rank = mine.Rank + 1, Name = mine.PlayerName, Score = mine.Score, Me = true };
                }
                catch (Exception) { page.Mine = null; }   // no score on this board yet
                page.Ok = true;
            }
            catch (Exception e) { Debug.LogWarning("[Ranks] board " + board + ": " + e.Message); }
            done?.Invoke(page);
        }

        static async void RenameAsync(string name, Action<bool> done)
        {
            bool ok = false;
            try { PlayerName = await AuthenticationService.Instance.UpdatePlayerNameAsync(name); ok = true; }
            catch (Exception e) { Debug.LogWarning("[Ranks] rename: " + e.Message); }
            done?.Invoke(ok);
        }
#endif
    }

    /// <summary>
    /// Player names for the boards: letters, digits and _ only, at most 20, with a short list of words blocked.
    /// Add the words of your audience's languages to <see cref="BlockedParts"/> and <see cref="BlockedWords"/>.
    /// </summary>
    public static class NameFilter
    {
        /// <summary>Blocked anywhere in the name (lower case, accents removed).</summary>
        public static readonly List<string> BlockedParts = new List<string> { "fuck", "shit", "bitch", "cunt", "nigg", "porn" };
        /// <summary>Blocked only as a whole word between underscores (short words also sit inside harmless names).</summary>
        public static readonly List<string> BlockedWords = new List<string> { "dick", "fag", "sex" };

        public static string Clean(string name)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in (name ?? "").Trim())
            {
                if (sb.Length >= 20) break;
                if (char.IsLetterOrDigit(c) || c == '_') sb.Append(c);
                else if (c == ' ' && sb.Length > 0 && sb[sb.Length - 1] != '_') sb.Append('_');
            }
            string s = sb.ToString().Trim('_');
            string folded = Fold(s);
            foreach (var w in BlockedParts) if (folded.Contains(w)) return "Player";
            foreach (var part in folded.Split('_'))
                foreach (var w in BlockedWords) if (part == w) return "Player";
            return s.Length == 0 ? "Player" : s;
        }

        /// <summary>Lower case without accent marks, so "đ" reads as "d" and "é" as "e".</summary>
        static string Fold(string s)
        {
            var d = s.ToLowerInvariant().Replace('đ', 'd').Normalize(System.Text.NormalizationForm.FormD);
            var sb = new System.Text.StringBuilder();
            foreach (char c in d)
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
            return sb.ToString();
        }
    }
}
