using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudSave.Model;
using Unity.Services.Leaderboards.Model;

namespace GameRanks
{
    public class ModuleConfig : ICloudCodeSetup
    {
        public void Setup(ICloudCodeConfig config)
        {
            config.Dependencies.AddSingleton(GameApiClient.Create());
        }
    }

    /// <summary>Answer sent back to the game (Assets/Game/Scripts/Services/Ranks.cs RankReply has the same fields).</summary>
    public class RankReply
    {
        public bool ok { get; set; }
        public string error { get; set; } = "";
        public string board { get; set; } = "";
        /// <summary>The score now on the board for this player (the best one when the board keeps the best).</summary>
        public double score { get; set; }
        /// <summary>1 = first, 0 = unknown.</summary>
        public int rank { get; set; }
        public int players { get; set; }
        /// <summary>The play time the server counted (see <see cref="BoardRule.KeepMaxTime"/>).</summary>
        public double seconds { get; set; }
    }

    public class TopRow
    {
        public int rank { get; set; }
        public string name { get; set; } = "";
        public double score { get; set; }
        public bool me { get; set; }
    }

    /// <summary>Answer of GetTop.</summary>
    public class TopReply
    {
        public bool ok { get; set; }
        public string error { get; set; } = "";
        public string board { get; set; } = "";
        public int players { get; set; }
        public List<TopRow> rows { get; set; } = new List<TopRow>();
    }

    /// <summary>What a game sent with a score. Passed to <see cref="BoardRule.Validate"/>.</summary>
    public class ScoreSubmission
    {
        public string BoardId;
        public double Score;
        /// <summary>Play time of the run in seconds (0 when the board does not use it).</summary>
        public double Seconds;
        /// <summary>Free text from the game, for example JSON with the moves of the run.</summary>
        public string Metadata = "";
        public string PlayerId;
    }

    /// <summary>
    /// How one board takes scores. Players cannot write scores themselves (Deploy/ranks.ac denies it); the
    /// SubmitScore endpoint checks the rule and posts with the service token.
    /// </summary>
    public class BoardRule
    {
        /// <summary>True when a smaller score is better (times, moves); false when a bigger one is (points).</summary>
        public bool LowerIsBetter;

        // Keep-the-best is always on: a score is posted only when it beats the player's stored best. The best is
        // stored on the server too, so the rule also holds for boards whose UGS UpdateType is not "keepBest".

        /// <summary>
        /// Keep-the-max-time: the play time of a board never goes back. The server counts the larger of the stored time
        /// and the one sent, so a run cannot claim a shorter play time by resetting the game's data. The counted time
        /// is returned in <see cref="RankReply.seconds"/> for the game to continue its clock from.
        /// </summary>
        public bool KeepMaxTime;

        public double MinScore = double.MinValue;
        public double MaxScore = double.MaxValue;
        /// <summary>Longest play time accepted, in seconds.</summary>
        public double MaxSeconds = 86400;

        /// <summary>
        /// Validation hook: return null to accept the submission or a short error code ("moves", "cheat") to refuse it.
        /// Put the game's own checks here, for example replaying the moves in <see cref="ScoreSubmission.Metadata"/>.
        /// </summary>
        public Func<ScoreSubmission, string> Validate;
    }

    /// <summary>What the server keeps for a player on one board, in protected Cloud Save data (players can read it, not write it).</summary>
    public class BoardRecord
    {
        public bool has { get; set; }
        public double best { get; set; }
        public double seconds { get; set; }
    }

    /// <summary>
    /// Endpoints the game calls with CallModuleEndpointAsync("GameRanks", ...): CheckIn, SubmitScore, GetTop.
    /// </summary>
    public class Ranks
    {
        const string DailyBoard = "daily_players";
        const int MaxTop = 100;

        /// <summary>
        /// The boards this module accepts scores for, by board id (the file name of the .lb file). TODO per game:
        /// replace the examples with the game's boards. daily_players is written by CheckIn only.
        /// </summary>
        public static readonly Dictionary<string, BoardRule> Boards = new Dictionary<string, BoardRule>
        {
            // weekly board of the example_board.lb.template: fewer seconds is better, the play time never goes back
            { "weekly_main", new BoardRule { LowerIsBetter = true, KeepMaxTime = true, MinScore = 0 } },
            // per-mode board: more points is better
            { "mode_a", new BoardRule { LowerIsBetter = false, MinScore = 0 } },
        };

        static readonly JsonSerializerOptions Json = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true };

        readonly IGameApiClient _api;

        public Ranks(IGameApiClient api) { _api = api; }

        /// <summary>
        /// A score for <paramref name="boardId"/>. Checks the board's rule and the validation hook, then keeps the best.
        /// <paramref name="seconds"/> is the run's play time (0 when unused), <paramref name="metadata"/> any text the hook reads.
        /// </summary>
        [CloudCodeFunction("SubmitScore")]
        public async Task<RankReply> SubmitScore(IExecutionContext ctx, string boardId, double score, double seconds, string metadata)
        {
            if (string.IsNullOrEmpty(boardId) || boardId == DailyBoard || !Boards.TryGetValue(boardId, out var rule)) return Fail("board");
            if (double.IsNaN(score) || double.IsInfinity(score) || double.IsNaN(seconds) || double.IsInfinity(seconds)) return Fail("args");
            if (score < rule.MinScore || score > rule.MaxScore) return Fail("range");
            if (seconds < 0 || seconds > rule.MaxSeconds) return Fail("seconds");
            if (rule.Validate != null)
            {
                string why = rule.Validate(new ScoreSubmission { BoardId = boardId, Score = score, Seconds = seconds, Metadata = metadata ?? "", PlayerId = ctx.PlayerId });
                if (!string.IsNullOrEmpty(why)) return Fail(why);
            }

            string key = "board_" + boardId;
            var rec = Parse<BoardRecord>(await ReadProtected(ctx, key));
            bool better = !rec.has || (rule.LowerIsBetter ? score < rec.best : score > rec.best);
            bool later = false;
            if (rule.KeepMaxTime)
            {
                // the clock of a board never goes back, whatever happened to the app's data
                later = seconds > rec.seconds;
                if (later) rec.seconds = seconds;
            }
            if (better) { rec.has = true; rec.best = score; }
            if (better || later) await WriteProtected(ctx, key, JsonSerializer.Serialize(rec));
            if (better) await Post(ctx, boardId, score);

            var reply = await Reply(ctx, boardId, rec.best);
            reply.seconds = rec.seconds;
            return reply;
        }

        /// <summary>
        /// Counts the player once on today's board of unique players (Deploy/daily_players.lb, reset every day at
        /// 17:00 UTC = 00:00 Vietnam). The client calls it once per player day, never from the Editor or a development
        /// build. Answers how many players are on the board so far.
        /// </summary>
        [CloudCodeFunction("CheckIn")]
        public async Task<RankReply> CheckIn(IExecutionContext ctx)
        {
            await Post(ctx, DailyBoard, 1);
            return await Reply(ctx, DailyBoard, 1);
        }

        /// <summary>The top <paramref name="limit"/> rows (at most 100) of a board the module knows, with the caller marked.</summary>
        [CloudCodeFunction("GetTop")]
        public async Task<TopReply> GetTop(IExecutionContext ctx, string boardId, int limit)
        {
            if (string.IsNullOrEmpty(boardId) || (boardId != DailyBoard && !Boards.ContainsKey(boardId)))
                return new TopReply { ok = false, error = "board" };
            var r = new TopReply { board = boardId };
            try
            {
                var top = await _api.Leaderboards.GetLeaderboardScoresAsync(ctx, ctx.ServiceToken, new Guid(ctx.ProjectId), boardId,
                    offset: 0, limit: Math.Max(1, Math.Min(MaxTop, limit)));
                r.players = top.Data.Total;
                foreach (var e in top.Data.Results)
                    r.rows.Add(new TopRow { rank = e.Rank + 1, name = e.PlayerName, score = e.Score, me = e.PlayerId == ctx.PlayerId });
                r.ok = true;
            }
            catch (Exception) { r.ok = false; r.error = "read"; }
            return r;
        }

        static RankReply Fail(string error) => new RankReply { ok = false, error = error };

        async Task Post(IExecutionContext ctx, string board, double score) =>
            await _api.Leaderboards.AddLeaderboardPlayerScoreAsync(ctx, ctx.ServiceToken, new Guid(ctx.ProjectId), board, ctx.PlayerId,
                new AddLeaderboardScore(score));

        async Task<RankReply> Reply(IExecutionContext ctx, string board, double score)
        {
            var r = new RankReply { ok = true, board = board, score = score };
            try
            {
                var mine = await _api.Leaderboards.GetLeaderboardPlayerScoreAsync(ctx, ctx.ServiceToken, new Guid(ctx.ProjectId), board, ctx.PlayerId);
                r.rank = mine.Data.Rank + 1;
                var top = await _api.Leaderboards.GetLeaderboardScoresAsync(ctx, ctx.ServiceToken, new Guid(ctx.ProjectId), board, offset: 0, limit: 1);
                r.players = top.Data.Total;
            }
            catch (Exception) { r.rank = 0; }
            return r;
        }

        async Task<object> ReadProtected(IExecutionContext ctx, string key)
        {
            try
            {
                var res = await _api.CloudSaveData.GetProtectedItemsAsync(ctx, ctx.ServiceToken, ctx.ProjectId, ctx.PlayerId, new List<string> { key });
                return res.Data.Results.FirstOrDefault(i => i.Key == key)?.Value;
            }
            catch (Exception) { return null; }
        }

        async Task WriteProtected(IExecutionContext ctx, string key, string value) =>
            await _api.CloudSaveData.SetProtectedItemAsync(ctx, ctx.ServiceToken, ctx.ProjectId, ctx.PlayerId, new SetItemBody(key, value));

        static T Parse<T>(object v) where T : class, new()
        {
            if (v == null) return new T();
            try { return JsonSerializer.Deserialize<T>(v is string s ? s : v.ToString(), Json) ?? new T(); }
            catch (Exception) { return new T(); }
        }
    }
}
