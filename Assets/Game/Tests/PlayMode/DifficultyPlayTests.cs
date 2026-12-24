using System.Collections;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using KraftForm.Core;
using KraftForm.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace KraftForm.Tests
{
    /// <summary>The difficulty rules in the Play scene: a new player's level 1, and an older save through its next check.</summary>
    public class DifficultyPlayTests : InputTestFixture   // isolated input, like MapReplayTests
    {
        const string Scene = "Assets/Game/Scenes/Play.unity";
        AppFlow _app;
        PlayController _play;
        string _saveDir;

        IEnumerator Load(string saveJson)
        {
            _saveDir = Path.Combine(Path.GetTempPath(), "kf-diff-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_saveDir);
            if (saveJson != null) File.WriteAllText(SaveFile, saveJson);
            AppFlow.SaveFolderOverride = _saveDir;
            yield return SceneManager.LoadSceneAsync(Scene, LoadSceneMode.Single);
            yield return null;
            _app = Object.FindFirstObjectByType<AppFlow>();
            _play = _app.Play;
        }

        string SaveFile => Path.Combine(_saveDir, SaveService.FileName);
        Progress Saved => SaveCodec.FromJson(File.ReadAllText(SaveFile));

        [UnityTearDown]
        public IEnumerator Clean()
        {
            Tuning.Current = new Tuning();
            var empty = SceneManager.CreateScene("empty-" + System.Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var sc = SceneManager.GetSceneAt(i);
                if (sc != empty) yield return SceneManager.UnloadSceneAsync(sc);
            }
            AppFlow.SaveFolderOverride = null;
            if (_saveDir != null && Directory.Exists(_saveDir)) Directory.Delete(_saveDir, true);
        }

        /// <summary>Place every solution piece and wait until the clear is recorded.</summary>
        IEnumerator Win(double ms)
        {
            if (_play.Session.Paused) { _app.Pause.CloseNow(); _play.ResumePlay(); }   // an unfocused test Editor pauses
            string key = _play.Session.Level.Key;
            _play.Session.StartClock();
            _play.Session.Tick(ms);
            foreach (var t in _play.Session.Level.Targets) foreach (var p in t.Sol) _play.Session.Place(p.Pid, p.R, p.C);
            Assert.IsTrue(_play.Session.Finished);
            float w = 0;
            while (!_app.P.Cleared.Contains(key) && w < 5) { w += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(_app.P.Cleared.Contains(key), "cleared");
        }

        [UnityTest]
        public IEnumerator FreshSave_Level1_FixesItsTier()
        {
            yield return Load(null);
            _app.Home.Play.Button.onClick.Invoke();
            float w = 0;
            while (!_play.Active && w < 5) { w += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(0, _play.Num);
            Assert.AreEqual(0, _play.Session.Level.Tier);
            Assert.AreEqual(1, Saved.Tiers.Count, "written at the start of the level");
            Tuning.Current = new Tuning().WithDifficulty(1, 6, 10, 0.75, 1.5);
            _app.StartLevel(1);
            Assert.AreEqual(1, _play.Session.Level.Tier, "a level not opened yet follows Remote Config");
            _app.StartLevel(0);
            Assert.AreEqual(0, _play.Session.Level.Tier, "an opened one does not");
        }

        [UnityTest]
        public IEnumerator OldSave_KeepsItsLevel_AndTheCheckAtLevel10_IsLogged()
        {
            string times = string.Join(",", Enumerable.Range(0, 9).Select(i => "{\"k\":\"" + i + "\",\"v\":10000}"));
            yield return Load("{\"v\":1,\"seed\":4242,\"batches\":[{\"base\":1,\"made\":true}],\"firstBatch\":50,\"cleared\":["
                + string.Join(",", Enumerable.Range(0, 9).Select(i => "\"" + i + "\"")) + "],\"best\":[" + times + "],\"first\":[" + times
                + "],\"giveUps\":[],\"unlocked\":9,\"seenHowto\":true,\"tutDone\":true}");
            Assert.AreEqual(9, _app.P.NextPlayable());
            _app.StartLevel(9);
            var old = new LevelGenerator().Generate(4242, 9, _ => 1, 50);
            Assert.AreEqual(old.Tier, _play.Session.Level.Tier);
            CollectionAssert.AreEqual(old.Pool, _play.Session.Level.Pool, "the level in progress did not move");
            // fast at tier 1 (par 45 s): level 11 would be tier 2, the check makes it 3
            LogAssert.Expect(LogType.Log, new Regex("level_complete.*tier=1"));
            LogAssert.Expect(LogType.Log, new Regex("difficulty_check.*level=10, delta=1, offset=1, tier_next=3, ratio=0[.,]33, give_ups=0"));
            yield return Win(10000);
            Assert.AreEqual(1, Saved.DiffOffset);
            _app.StartLevel(10);
            Assert.AreEqual(3, _play.Session.Level.Tier);
            Assert.AreEqual(3, Saved.TierOf(10));
        }
    }
}
