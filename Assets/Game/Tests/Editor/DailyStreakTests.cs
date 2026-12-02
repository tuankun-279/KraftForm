using KraftForm.Core;
using NUnit.Framework;

namespace KraftForm.Tests
{
    public class DailyStreakTests
    {
        [Test]
        public void ConsecutiveDays_Grow_AGap_Restarts_SameDayCountsOnce()
        {
            int last = 0, streak = 0, best = 0;
            DailyStreak.OnClear(ref last, ref streak, ref best, 20261201, 20261130);
            Assert.AreEqual(1, streak);
            DailyStreak.OnClear(ref last, ref streak, ref best, 20261202, 20261201);
            Assert.AreEqual(2, streak);
            DailyStreak.OnClear(ref last, ref streak, ref best, 20261202, 20261201);   // replay the same day
            Assert.AreEqual(2, streak);
            DailyStreak.OnClear(ref last, ref streak, ref best, 20261205, 20261204);   // missed days
            Assert.AreEqual(1, streak);
            Assert.AreEqual(2, best);
            Assert.AreEqual(0, DailyStreak.Shown(last, streak, 20261207, 20261206));
        }

        [Test]
        public void ShapesTable_Has33ShapesOf3To5Cells()
        {
            Assert.AreEqual(33, Shapes.Count);
            foreach (var s in Shapes.All) Assert.That(s.Count, Is.InRange(3, 5));
        }
    }
}
