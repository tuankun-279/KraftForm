using System;
using KraftForm.Core;
using NUnit.Framework;
using Day = KraftForm.Core.StreakCalendar.Day;

namespace KraftForm.Tests
{
    /// <summary>The streak fan (this week) and the 30-day cycle strip (owner pick N5 + N1 strip, 2026-12-08).</summary>
    public class StreakCalendarTests
    {
        [TearDown]
        public void Restore() => Tuning.Current = new Tuning();

        static readonly DateTime Fri = new DateTime(2026, 12, 18);   // a Friday
        static int K(DateTime d) => StreakCalendar.KeyOf(d);

        [Test]
        public void WeekStartsMonday()
        {
            Assert.AreEqual(4, StreakCalendar.WeekIndex(Fri));
            Assert.AreEqual(0, StreakCalendar.WeekIndex(new DateTime(2026, 12, 14)));
            Assert.AreEqual(6, StreakCalendar.WeekIndex(new DateTime(2026, 12, 20)));
        }

        [Test]
        public void PlayedToday_FourDays_MondayMissed()
        {
            var v = StreakCalendar.Build(Fri, K(Fri), 4, 9);
            CollectionAssert.AreEqual(new[] { Day.Missed, Day.Played, Day.Played, Day.Played, Day.Played, Day.Future, Day.Future }, v.Week);
            Assert.AreEqual(4, v.TodayIndex);
            Assert.AreEqual(4, v.Streak);
            Assert.IsTrue(v.DoneToday);
            Assert.IsFalse(v.Broken);
            Assert.AreEqual(4, v.Cycle);
            Assert.AreEqual(30, v.CycleLength);
            Assert.AreEqual(3, v.NextIn); Assert.AreEqual(1, v.NextReward);
            Assert.AreEqual(3, v.CycleReward);
        }

        [Test]
        public void NotPlayedYet_StreakAlive_TodayOpen()
        {
            var v = StreakCalendar.Build(Fri, K(Fri.AddDays(-1)), 12, 12);
            CollectionAssert.AreEqual(new[] { Day.Played, Day.Played, Day.Played, Day.Played, Day.Today, Day.Future, Day.Future }, v.Week);
            Assert.AreEqual(12, v.Streak);
            Assert.IsFalse(v.DoneToday);
            Assert.IsFalse(v.Broken);
            Assert.AreEqual(2, v.NextIn, "12 -> 14");
        }

        [Test]
        public void Broken_ShowsZero_AndTheBest()
        {
            var v = StreakCalendar.Build(Fri, K(Fri.AddDays(-3)), 9, 9);
            Assert.AreEqual(0, v.Streak);
            Assert.IsTrue(v.Broken);
            Assert.AreEqual(9, v.Best);
            CollectionAssert.AreEqual(new[] { Day.Missed, Day.Missed, Day.Missed, Day.Missed, Day.Today, Day.Future, Day.Future }, v.Week,
                "a broken streak shows no played day this week");
            Assert.AreEqual(0, v.Cycle);
            Assert.AreEqual(7, v.NextIn);
        }

        [Test]
        public void NewPlayer_NotBroken()
        {
            var v = StreakCalendar.Build(Fri, 0, 0, 0);
            Assert.IsFalse(v.Broken);
            Assert.AreEqual(Day.Today, v.Week[4]);
            Assert.AreEqual(Day.Missed, v.Week[0]);
        }

        [Test]
        public void StreakFromLastWeek_FillsTheWholeWeekSoFar()
        {
            var sunday = new DateTime(2026, 12, 20);
            var v = StreakCalendar.Build(sunday, K(sunday), 40, 40);
            foreach (var d in v.Week) Assert.AreEqual(Day.Played, d);
            Assert.AreEqual(10, v.Cycle, "40 is day 10 of the second cycle");
            Assert.AreEqual(4, v.NextIn);
        }

        [Test]
        public void NextReward_FollowsTheCycle()
        {
            void Check(int cycle, int days, int reward)
            {
                StreakCalendar.Next(cycle, out int d, out int r);
                Assert.AreEqual(days, d, $"days from {cycle}");
                Assert.AreEqual(reward, r, $"reward from {cycle}");
            }
            Check(0, 7, 1);
            Check(6, 1, 1);
            Check(7, 7, 1);
            Check(27, 1, 1);
            Check(28, 2, 3);
            Check(29, 1, 3);
            Check(30, 7, 1);
            Tuning.Current = new Tuning().WithHintWallet(3, 10, 1, 7, 0, 30, 3);
            Check(3, 27, 3);   // no week reward: the next is the cycle's end
        }

        [Test]
        public void DayKeys_RoundTrip_AndNeverIsNoDate()
        {
            Assert.AreEqual(20261218, K(Fri));
            Assert.AreEqual(Fri, StreakCalendar.DateOf(20261218));
            Assert.IsNull(StreakCalendar.DateOf(0));
            Assert.IsNull(StreakCalendar.DateOf(20261332));
        }
    }
}
