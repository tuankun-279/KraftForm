using System.Collections.Generic;

namespace KraftForm.Game
{
    /// <summary>
    /// The game's texts, ported from STR of the HTML5 reference v9.1: the key is the English text (Loc's source
    /// language) and the Vietnamese comes from STR.vi. Placeholders {n}, {s}, {t}, {p} became {0}.
    /// </summary>
    public static class KraftText
    {
        public const string Tagline = "Fill 3 silhouettes from one shared tray of pieces, as fast as you can.";
        public const string Level = "Level", Batch = "Batch", Cleared = "Cleared", Levels = "Levels", Howto = "How to play", Settings = "Settings";
        public const string PlayN = "Play Level {0}", NextShort = "Next", ReplayShort = "Replay", GiveUp = "Give up", Paused = "Paused";
        public const string PausedNote = "The timer is stopped. The board is hidden.", Resume = "Resume", GiveUpReplay = "Give up and replay";
        public const string Home = "Home", GiveUpQ = "Give up this level?", GiveUpNote = "You will replay this same level from the start, timer at 0.";
        public const string SaveRestoredT = "Progress restored", SaveRestoredN = "The main save was damaged, so the game used the backup copy. Your progress is safe.";
        public const string SaveResetT = "Save could not be read", SaveResetN = "Both the main save and the backup were damaged, so the game starts again from Level 1. The damaged copy is kept on this device, not deleted.";
        public const string KeepPlaying = "Keep playing", YourTime = "Time", NewBest = "New best!", Replay = "Replay level";
        public const string Rate3 = "Excellent!", Rate2 = "Great!", Rate1 = "Well done!", Rate0 = "Complete!";
        public static readonly string[][] Cheers =
        {
            new[] { "Finishing is what counts!", "Next time will be faster!", "Piece by piece, nicely done!" },
            new[] { "Faster every level!", "Keep it up!", "You did it!" },
            new[] { "Neatly done!", "You're in the groove!", "Impressive speed!" },
            new[] { "Fast as a flying crane!", "Lightning-quick folding!", "Flawless!" },
        };
        public static readonly string[] Rates = { Rate0, Rate1, Rate2, Rate3 };
        public const string Next = "Next level", Best = "Best", Moves = "Pieces placed";
        public static readonly string[] ShapeNames = { "Shape 1", "Shape 2", "Shape 3" };
        public const string BatchDone = "Batch {0} done!", NextBatch = "Next batch", Upcoming = "Upcoming levels", Making = "Making levels… {0}/20";
        public const string StartN = "Start Level {0}";
        public const string TotalTime = "Total time", Median = "Median time", GiveUps = "Give-ups";
        public const string NewBatchT = "20 new levels", NewBatchWhy = "Made just for you, based on how you played the last batch.";
        public const string GotIt = "Got it", Sound = "Sound", Vibrate = "Vibration", Language = "Language", On = "On", Off = "Off";
        public const string Music = "Music";
        public const string Reset = "Reset progress", ResetQ = "Reset all progress?", ResetNote = "Best times and level batches will be lost. This cannot be undone.";
        public const string QuitQ = "Leave this level?", QuitNote = "The time so far will be lost. Next time this level starts from 0.", QuitYes = "Leave to home";
        public const string HintWait = "Place the hinted piece first";
        public const string Cancel = "Cancel", Done = "Done", Swap = "Swap", ShapeDone = "Shape done!";
        public const string H1 = "Drag a piece from the tray into a silhouette. Pieces only fit inside silhouettes.";
        public const string H2 = "Tap a placed piece to send it back. Drop on another piece to send that one back.";
        public const string H3 = "Fill a silhouette and it lights up; its pieces return to the tray for reuse.";
        public const string H4 = "The tray can't fill all 3 at once. Finish all 3 as fast as you can. The timer starts at your first touch.";
        public const string Daily = "Today's challenge", DailyNew = "A new level every day · Not played", DailyDone = "Done · {0}";
        public const string StreakDays = "day streak", Streak = "Day streak", Ready = "Ready", TapToStart = "The timer starts when you touch the first piece";
        public const string Hint = "Hint (+10 s)", HintUsed = "Hint: +10 s", DragHint = "Drag a piece into a silhouette";
        public const string HintFree = "Hint (free)";
        /// <summary>The hint texts with the Remote Config penalty (<see cref="Hint"/> is the builder's default label).</summary>
        public const string HintPlus = "Hint (+{0} s)", HintUsedPlus = "Hint: +{0} s", HintPlain = "Hint";
        /// <summary>Hint wallet (2026-12-08): toast when none are left and no ad is allowed; daily result line for a streak reward.</summary>
        public const string NoHints = "No hints left for this level";
        /// <summary>A count of days or hints with the right English singular or plural ("1 hint", "2 hints"); fill
        /// the result into the texts below, whose placeholder is the whole count.</summary>
        public const string DayOne = "{0} day", DayMany = "{0} days", HintOne = "{0} hint", HintMany = "{0} hints";
        public static string Days(int n) => Loc.F(n == 1 ? DayOne : DayMany, n);
        public static string Hints(int n) => Loc.F(n == 1 ? HintOne : HintMany, n);
        /// <summary>{1}: <see cref="Hints"/>.</summary>
        public const string StreakHints = "{0}-day streak: +{1}", StreakHintsFull = "{0}-day streak: hint box full ({1})";
        /// <summary>The streak popup (owner pick N5 fan + N1 strip, 2026-12-08). No "month" wording: the strip is a 30-day cycle.
        /// StreakBroken {0}: <see cref="Days"/>; StreakNext {0}: <see cref="Days"/>, {1}: <see cref="Hints"/>; StreakReward {0}: <see cref="Hints"/>.</summary>
        public const string TodayPlayed = "Today: played", TodayNotPlayed = "Today: not played yet", StreakBroken = "Streak broken. Best: {0}";
        public const string StreakCycle = "{0}/{1} days", StreakNext = "{0} to go: +{1}", HintsHeld = "Hints: {0}/{1}";
        public const string StreakReward = "+{0} earned!", HintsFullNote = "Hint box full ({0}/{0}), the rest is lost";
        public const string PlayDaily = "Play today's challenge", NewStreak = "Start a new streak", Close = "Close";
        public static readonly string[] WeekDays = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
        public const string LocalNote ="Progress is saved on this device only. Reinstalling loses it.";
        public const string Pieces = "{0} pcs";
        public const string CloudNote = "Clear level {0} to part the clouds and open new land", CloudReady = "Ready to part the clouds: upcoming levels";
        public const string PrivacyOptions = "Privacy options", AdsOn = "Simulated Remote Config: ads ON", AdsOff = "Simulated Remote Config: ads OFF";
        public const string LevelsN = "Levels {0}–{1}";

        static bool _done;

        /// <summary>Before any scene object wakes up, so prefab texts (LocText) find their translations.</summary>
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot() => Register();

        public static void Register()
        {
            if (_done && System.Linq.Enumerable.Contains(Loc.Languages, "vi")) return;   // again after Loc.ResetForTests
            _done = true;
            var vi = new Dictionary<string, string>
            {
                { Tagline, "Ghép 3 hình bóng từ một khay mảnh chung, càng nhanh càng tốt." },
                { Level, "Màn" }, { Batch, "Đợt" }, { Cleared, "Đã xong" }, { Levels, "Danh sách màn" }, { Howto, "Cách chơi" }, { Settings, "Cài đặt" },
                { PlayN, "Chơi Màn {0}" }, { NextShort, "Chơi tiếp" }, { ReplayShort, "Chơi lại" }, { GiveUp, "Bỏ cuộc" }, { Paused, "Tạm dừng" },
                { PausedNote, "Đồng hồ đã dừng. Bảng được che lại." }, { Resume, "Chơi tiếp" }, { GiveUpReplay, "Bỏ cuộc và chơi lại" },
                { Home, "Trang chính" }, { GiveUpQ, "Bỏ cuộc màn này?" }, { GiveUpNote, "Bạn sẽ chơi lại đúng màn này từ đầu, đồng hồ về 0." },
                { SaveRestoredT, "Đã khôi phục tiến trình" }, { SaveRestoredN, "Dữ liệu lưu chính bị lỗi nên game đã dùng bản dự phòng. Tiến trình của bạn vẫn còn." },
                { SaveResetT, "Không đọc được dữ liệu lưu" }, { SaveResetN, "Cả bản chính và bản dự phòng đều bị lỗi, nên game bắt đầu lại từ Màn 1. Bản lỗi vẫn được giữ lại trên máy, không bị xóa." },
                { KeepPlaying, "Chơi tiếp" }, { YourTime, "Thời gian" }, { NewBest, "Kỷ lục mới!" }, { Replay, "Chơi lại màn này" },
                { Rate3, "Xuất sắc!" }, { Rate2, "Tuyệt vời!" }, { Rate1, "Làm tốt lắm!" }, { Rate0, "Hoàn thành!" },
                { "Fast as a flying crane!", "Nhanh như hạc giấy bay!" }, { "Lightning-quick folding!", "Đôi tay gấp giấy thần tốc!" }, { "Flawless!", "Không chê vào đâu được!" },
                { "Neatly done!", "Ghép rất gọn gàng!" }, { "You're in the groove!", "Bạn đang vào nhịp rồi!" }, { "Impressive speed!", "Tốc độ đáng nể!" },
                { "Faster every level!", "Mỗi màn một nhanh hơn!" }, { "Keep it up!", "Giữ phong độ nhé!" }, { "You did it!", "Bạn làm được rồi!" },
                { "Finishing is what counts!", "Hoàn thành là đáng khen!" }, { "Next time will be faster!", "Lần sau sẽ nhanh hơn!" }, { "Piece by piece, nicely done!", "Từng mảnh một, rất tốt!" },
                { Next, "Màn tiếp theo" }, { Best, "Tốt nhất" }, { Moves, "Số lần đặt mảnh" },
                { "Shape 1", "Hình 1" }, { "Shape 2", "Hình 2" }, { "Shape 3", "Hình 3" },
                { BatchDone, "Xong đợt {0}!" }, { NextBatch, "Đợt tiếp theo" }, { Upcoming, "Màn sắp tới" }, { Making, "Đang sinh màn… {0}/20" },
                { StartN, "Bắt đầu Màn {0}" },
                { TotalTime, "Tổng thời gian" }, { Median, "Thời gian trung vị" }, { GiveUps, "Số lần bỏ cuộc" },
                { NewBatchT, "20 màn mới" }, { NewBatchWhy, "Được tạo riêng cho bạn, theo cách bạn đã chơi đợt vừa rồi." },
                { GotIt, "Đã hiểu" }, { Sound, "Âm thanh" }, { Music, "Nhạc" },{ Vibrate, "Rung" }, { Language, "Ngôn ngữ" }, { On, "Bật" }, { Off, "Tắt" },
                { Reset, "Xóa tiến trình" }, { ResetQ, "Xóa toàn bộ tiến trình?" }, { ResetNote, "Kỷ lục và các đợt màn sẽ mất. Không hoàn tác được." },
                { QuitQ, "Thoát màn này?" }, { QuitNote, "Thời gian đang chạy sẽ mất. Lần sau vào lại, màn này bắt đầu từ 0." }, { QuitYes, "Thoát về trang chính" },
                { HintWait, "Đặt mảnh đang được gợi ý trước đã" },
                { Cancel, "Hủy" }, { Done, "Xong" }, { Swap, "Đổi chỗ" }, { ShapeDone, "Xong một hình!" },
                { H1, "Kéo mảnh từ khay vào hình bóng. Mảnh chỉ đặt được bên trong hình bóng." },
                { H2, "Chạm mảnh đã đặt để nhấc về khay. Thả đè lên mảnh khác thì mảnh kia về khay." },
                { H3, "Lấp kín một hình thì hình sáng lên và các mảnh quay về khay để dùng tiếp." },
                { H4, "Khay không đủ mảnh cho cả 3 hình cùng lúc. Xong cả 3 hình càng nhanh càng tốt. Đồng hồ chạy khi bạn chạm mảnh đầu tiên." },
                { Daily, "Thử thách hôm nay" }, { DailyNew, "Màn mới mỗi ngày · Chưa chơi" }, { DailyDone, "Đã xong · {0}" },
                { StreakDays, "ngày liên tiếp" }, { Streak, "Chuỗi ngày chơi" }, { Ready, "Sẵn sàng" }, { TapToStart, "Đồng hồ chạy khi bạn chạm mảnh đầu tiên" },
                { Hint, "Gợi ý (+10 giây)" }, { HintUsed, "Gợi ý: +10 giây" }, { DragHint, "Kéo mảnh vào hình bóng" },
                { HintFree, "Gợi ý (miễn phí)" },
                { HintPlus, "Gợi ý (+{0} giây)" }, { HintUsedPlus, "Gợi ý: +{0} giây" }, { HintPlain, "Gợi ý" },
                { NoHints, "Hết gợi ý cho màn này" },
                { DayOne, "{0} ngày" }, { DayMany, "{0} ngày" }, { HintOne, "{0} gợi ý" }, { HintMany, "{0} gợi ý" },
                { StreakHints, "Chuỗi {0} ngày: +{1}" }, { StreakHintsFull, "Chuỗi {0} ngày: kho gợi ý đã đầy ({1})" },
                { TodayPlayed, "Hôm nay: đã chơi" }, { TodayNotPlayed, "Hôm nay: chưa chơi" }, { StreakBroken, "Chuỗi đã đứt. Kỷ lục: {0}" },
                { StreakCycle, "{0}/{1} ngày" }, { StreakNext, "Còn {0}: +{1}" }, { HintsHeld, "Gợi ý: {0}/{1}" },
                { StreakReward, "Nhận +{0}!" }, { HintsFullNote, "Đầy gợi ý ({0}/{0}), phần dư bị bỏ" },
                { PlayDaily, "Chơi thử thách hôm nay" }, { NewStreak, "Bắt đầu chuỗi mới" }, { Close, "Đóng" },
                { "Mon", "T2" }, { "Tue", "T3" }, { "Wed", "T4" }, { "Thu", "T5" }, { "Fri", "T6" }, { "Sat", "T7" }, { "Sun", "CN" },
                { LocalNote, "Tiến trình chỉ lưu trên máy này. Cài lại app sẽ mất tiến trình." },
                { Pieces, "{0} mảnh" },
                { CloudNote, "Xong màn {0} để vén mây, mở vùng đất mới" }, { CloudReady, "Sẵn sàng vén mây: màn sắp tới" },
                { PrivacyOptions, "Tùy chọn quyền riêng tư" }, { AdsOn, "Remote Config giả lập: quảng cáo BẬT" }, { AdsOff, "Remote Config giả lập: quảng cáo TẮT" },
                { LevelsN, "Màn {0}–{1}" },
            };
            Loc.Register("vi", vi);
        }
    }
}
