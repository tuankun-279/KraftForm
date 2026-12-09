using KraftForm.Game;
using NUnit.Framework;

namespace KraftForm.Tests
{
    /// <summary>English counts take the singular at 1 ("1 hint", "1 day to go"); the Vietnamese texts read as before.</summary>
    public class PluralTextTests
    {
        string _before;

        // KraftText registers its table once per domain, so the tables are kept (no Loc.ResetForTests here)
        [SetUp]
        public void SetUp()
        {
            Loc.Persist = false;
            KraftText.Register();
            _before = Loc.Current;
        }

        [TearDown]
        public void TearDown()
        {
            Loc.Set(_before);
            Loc.Persist = true;
        }

        [Test]
        public void English_SingularAtOne()
        {
            Loc.Set(Loc.English);
            Assert.AreEqual("1 day", KraftText.Days(1));
            Assert.AreEqual("2 days", KraftText.Days(2));
            Assert.AreEqual("0 days", KraftText.Days(0));
            Assert.AreEqual("1 hint", KraftText.Hints(1));
            Assert.AreEqual("3 hints", KraftText.Hints(3));
            Assert.AreEqual("1 day to go: +1 hint", Loc.F(KraftText.StreakNext, KraftText.Days(1), KraftText.Hints(1)));
            Assert.AreEqual("2 days to go: +3 hints", Loc.F(KraftText.StreakNext, KraftText.Days(2), KraftText.Hints(3)));
            Assert.AreEqual("+1 hint earned!", Loc.F(KraftText.StreakReward, KraftText.Hints(1)));
            Assert.AreEqual("Streak broken. Best: 1 day", Loc.F(KraftText.StreakBroken, KraftText.Days(1)));
            Assert.AreEqual("7-day streak: +1 hint", Loc.F(KraftText.StreakHints, 7, KraftText.Hints(1)));
        }

        [Test]
        public void Vietnamese_Unchanged()
        {
            Loc.Set("vi");
            Assert.AreEqual("Còn 1 ngày: +1 gợi ý", Loc.F(KraftText.StreakNext, KraftText.Days(1), KraftText.Hints(1)));
            Assert.AreEqual("Còn 2 ngày: +3 gợi ý", Loc.F(KraftText.StreakNext, KraftText.Days(2), KraftText.Hints(3)));
            Assert.AreEqual("Nhận +1 gợi ý!", Loc.F(KraftText.StreakReward, KraftText.Hints(1)));
            Assert.AreEqual("Chuỗi đã đứt. Kỷ lục: 9 ngày", Loc.F(KraftText.StreakBroken, KraftText.Days(9)));
            Assert.AreEqual("Chuỗi 7 ngày: +1 gợi ý", Loc.F(KraftText.StreakHints, 7, KraftText.Hints(1)));
        }
    }
}
