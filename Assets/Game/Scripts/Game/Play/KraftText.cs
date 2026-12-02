using System.Collections.Generic;

namespace KraftForm.Game
{
    /// <summary>
    /// The game's texts: English keys (the source) with the Vietnamese of the HTML5 reference v9.1 (STR.vi). Only the
    /// texts the play screen uses so far; the UI step adds the rest.
    /// </summary>
    public static class KraftText
    {
        public const string Level = "Level";
        public const string Daily = "Today's challenge";
        public const string Ready = "Ready";
        public const string Hint = "Hint (+10 s)";
        public const string HintUsed = "Hint: +10 s";
        public const string HintWait = "Place the hinted piece first";
        public const string DragHint = "Drag a piece into a silhouette";
        public const string Swap = "Swap";
        public const string ShapeDone = "Shape done!";
        public const string TapToStart = "The timer starts when you touch the first piece";
        public const string Paused = "Paused";
        public const string PausedNote = "The timer is stopped. The board is hidden.";
        public const string Resume = "Resume";
        public const string Next = "Next level";
        public const string Time = "Time";

        static bool _done;

        public static void Register()
        {
            if (_done) return;
            _done = true;
            Loc.Register("vi", new Dictionary<string, string>
            {
                { Level, "Màn" },
                { Daily, "Thử thách hôm nay" },
                { Ready, "Sẵn sàng" },
                { Hint, "Gợi ý (+10 giây)" },
                { HintUsed, "Gợi ý: +10 giây" },
                { HintWait, "Đặt mảnh đang được gợi ý trước đã" },
                { DragHint, "Kéo mảnh vào hình bóng" },
                { Swap, "Đổi chỗ" },
                { ShapeDone, "Xong một hình!" },
                { TapToStart, "Đồng hồ chạy khi bạn chạm mảnh đầu tiên" },
                { Paused, "Tạm dừng" },
                { PausedNote, "Đồng hồ đã dừng. Bảng được che lại." },
                { Resume, "Chơi tiếp" },
                { Next, "Màn tiếp theo" },
                { Time, "Thời gian" },
            });
        }
    }
}
