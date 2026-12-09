using KraftForm.Core;
using KraftForm.Game;
using NUnit.Framework;
using UnityEngine;

namespace KraftForm.Tests
{
    /// <summary>Owner 2026-12-09: the game follows the phone's language (Vietnamese or English), else English; a pick in Settings wins.</summary>
    public class GameLanguageTests
    {
        [TestCase(SystemLanguage.Vietnamese, "vi")]
        [TestCase(SystemLanguage.English, "en")]
        [TestCase(SystemLanguage.French, "en")]
        [TestCase(SystemLanguage.Japanese, "en")]
        [TestCase(SystemLanguage.Unknown, "en")]
        public void NoPick_FollowsThePhone_ElseEnglish(SystemLanguage phone, string expected)
        {
            Assert.AreEqual(expected, GameLanguage.Resolve("", phone));
            Assert.AreEqual(expected, GameLanguage.Resolve(null, phone));
        }

        [Test]
        public void APick_Wins()
        {
            Assert.AreEqual("vi", GameLanguage.Resolve("vi", SystemLanguage.English));
            Assert.AreEqual("en", GameLanguage.Resolve("en", SystemLanguage.Vietnamese));
            Assert.AreEqual("en", GameLanguage.Resolve("fr", SystemLanguage.German), "an unknown saved value is no pick");
        }

        [Test]
        public void ANewPlayer_HasNoPick()
        {
            Assert.AreEqual("", Progress.Fresh(1).Settings.Lang, "Vietnamese is not the default");
        }

        [Test]
        public void Save_KeepsNoPick_AndAPick()
        {
            var p = Progress.Fresh(1);
            Assert.AreEqual("", SaveCodec.FromJson(SaveCodec.ToJson(p)).Settings.Lang, "no pick stays no pick after a save");
            p.Settings.Lang = "vi";
            Assert.AreEqual("vi", SaveCodec.FromJson(SaveCodec.ToJson(p)).Settings.Lang);
        }
    }
}
