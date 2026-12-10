using KraftForm.Core;
using KraftForm.Game;
using NUnit.Framework;

namespace KraftForm.Tests
{
    /// <summary>Sound and music switches (2026-12-10): saved apart, both on by default, old saves keep sound-off silent.</summary>
    public class SoundSettingsTests
    {
        static string OldSave(string sound) =>
            "{\"v\":1,\"seed\":5,\"batches\":[{\"base\":1,\"made\":true}],\"firstBatch\":50,\"cleared\":[],\"best\":[],\"first\":[],\"giveUps\":[],\"unlocked\":0,"
            + "\"seenHowto\":true,\"tutDone\":true,\"settings\":{\"sound\":\"" + sound + "\",\"vibrate\":\"on\",\"lang\":\"en\"}}";

        [Test]
        public void NewPlayer_SoundAndMusicOn()
        {
            var p = Progress.Fresh(1);
            Assert.AreEqual("on", p.Settings.Sound);
            Assert.AreEqual("on", p.Settings.Music);
            var q = SaveCodec.FromJson(SaveCodec.ToJson(p));
            Assert.AreEqual("on", q.Settings.Music);
        }

        [TestCase("on", "off")]
        [TestCase("off", "on")]
        [TestCase("off", "off")]
        public void BothSwitches_SurviveARoundTrip_Apart(string sound, string music)
        {
            var p = Progress.Fresh(1);
            p.Settings.Sound = sound;
            p.Settings.Music = music;
            var q = SaveCodec.FromJson(SaveCodec.ToJson(p));
            Assert.AreEqual(sound, q.Settings.Sound);
            Assert.AreEqual(music, q.Settings.Music);
        }

        [TestCase("off", "off")]
        [TestCase("on", "on")]
        public void OldSave_MusicFollowsSound(string sound, string music)
        {
            var p = SaveCodec.FromJson(OldSave(sound));
            Assert.IsNotNull(p);
            Assert.AreEqual(sound, p.Settings.Sound);
            Assert.AreEqual(music, p.Settings.Music, "a player who had sound off does not suddenly get music");
        }

        [Test]
        public void ResetProgress_KeepsBothSwitches()
        {
            var p = Progress.Fresh(1);
            p.Settings.Music = "off";
            var r = Progress.ResetKeepingSettings(p, 2);
            Assert.AreEqual("off", r.Settings.Music);
            Assert.AreEqual("on", r.Settings.Sound);
        }

        [Test]
        public void MusicVolume_OffDuckedOrNormal()
        {
            Assert.AreEqual(0f, Music.Target(false, false));
            Assert.AreEqual(Music.DuckVolume, Music.Target(true, true));
            Assert.AreEqual(Music.Volume, Music.Target(true, false));
            Assert.Less(Music.DuckVolume, Music.Volume);
        }

        [Test]
        public void EveryCue_HasAName_AndJinglesDuck()
        {
            Assert.AreEqual(System.Enum.GetValues(typeof(Sfx.Cue)).Length, Sfx.Names.Length);
            Assert.IsTrue(Sfx.IsJingle(Sfx.Cue.Win) && Sfx.IsJingle(Sfx.Cue.DailyDone) && Sfx.IsJingle(Sfx.Cue.BatchDone) && Sfx.IsJingle(Sfx.Cue.FeatureUnlock));
            Assert.IsFalse(Sfx.IsJingle(Sfx.Cue.Tap));
        }
    }
}
