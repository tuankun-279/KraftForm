using System.Collections.Generic;
using NUnit.Framework;
using StudioTemplate.Game;

namespace StudioTemplate.Tests
{
    public class LocTests
    {
        [SetUp]
        public void SetUp()
        {
            Loc.ResetForTests();
            Loc.Persist = false;   // do not touch PlayerPrefs from tests
        }

        [TearDown]
        public void TearDown()
        {
            Loc.ResetForTests();
            Loc.Persist = true;
        }

        [Test]
        public void MissingTranslation_FallsBackToEnglish()
        {
            Loc.Register("vi", new Dictionary<string, string> { { "Play", "Choi" } });
            Loc.Set("vi");
            Assert.AreEqual("Choi", Loc.T("Play"));
            Assert.AreEqual("Quit", Loc.T("Quit"));   // not in the table
        }

        [Test]
        public void English_ReturnsTheKey_EvenWhenAnotherTableIsRegistered()
        {
            Loc.Register("vi", new Dictionary<string, string> { { "Play", "Choi" } });
            Loc.Set("vi");
            Loc.Set(Loc.English);
            Assert.AreEqual("Play", Loc.T("Play"));
        }

        [Test]
        public void UnknownLanguage_IsIgnored()
        {
            Loc.Set("xx");
            Assert.AreEqual(Loc.English, Loc.Current);
            Assert.AreEqual("Hello", Loc.T("Hello"));
        }

        [Test]
        public void Format_UsesTheTranslatedPattern()
        {
            Loc.Register("vi", new Dictionary<string, string> { { "Level {0}", "Man {0}" } });
            Loc.Set("vi");
            Assert.AreEqual("Man 3", Loc.F("Level {0}", 3));
        }

        [Test]
        public void DayKey_ChangesAt1700Utc()
        {
            var before = new System.DateTime(2026, 1, 1, 16, 59, 0, System.DateTimeKind.Utc);
            var after = new System.DateTime(2026, 1, 1, 17, 0, 0, System.DateTimeKind.Utc);
            Assert.AreEqual("2026-01-01", Ranks.DayKey(before, 17));
            Assert.AreEqual("2026-01-02", Ranks.DayKey(after, 17));
        }
    }
}
