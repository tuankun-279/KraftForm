using System.Collections;
using System.IO;
using KraftForm.Core;
using KraftForm.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace KraftForm.Tests
{
    /// <summary>
    /// The hint wallet in the Play scene: the count on the button, a rewarded ad for a hint at 0 (in the Editor no ad
    /// is watched: the template's SkipAds grants it at once), one ad per attempt, and the daily streak rewards with the cap.
    /// </summary>
    public class HintWalletPlayTests : InputTestFixture   // isolated input, like MapReplayTests: no UI actions left enabled for the next fixture
    {
        const string Scene = "Assets/Game/Scenes/Play.unity";
        AppFlow _app;
        PlayController _play;
        string _saveDir;

        IEnumerator Load(Progress save)
        {
            _saveDir = Path.Combine(Path.GetTempPath(), "kf-wallet-" + System.Guid.NewGuid().ToString("N"));
            var svc = new SaveService(_saveDir);
            svc.Load();
            typeof(SaveService).GetProperty("Data").SetValue(svc, save);
            svc.Persist();
            AppFlow.SaveFolderOverride = _saveDir;
            yield return SceneManager.LoadSceneAsync(Scene, LoadSceneMode.Single);
            yield return null;
            _app = Object.FindFirstObjectByType<AppFlow>();
            _play = _app.Play;
        }

        /// <summary>Leave an empty scene behind: an input test fixture that runs next must not find this scene's UI input module.</summary>
        [UnityTearDown]
        public IEnumerator Clean()
        {
            Tuning.Current = new Tuning();
            RewardedAds.SkipAds = false;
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

        /// <summary>Tap the hint button. A test Editor window that loses focus pauses the level (as on a phone): resume first.</summary>
        void TapHint()
        {
            if (_play.Session.Paused) { _app.Pause.CloseNow(); _play.ResumePlay(); }
            _play.Hud.Hint.onClick.Invoke();
        }

        /// <summary>A player at level 9 with the hint and daily open, their hands shown, and <paramref name="hints"/> hints.</summary>
        static Progress At9(int hints)
        {
            var p = Progress.Fresh(20261201);
            p.SeenHowto = true; p.TutDone = true; p.FreeHintUsed = true;
            for (int i = 0; i < 8; i++) { var k = Progress.KeyOf(i); p.Cleared.Add(k); p.Best[k] = p.First[k] = 40000; }
            p.Unlocked = 8;
            foreach (var f in Features.All) { p.Features.Add(f); p.Pointed.Add(f); }
            p.HintStartGiven = true;
            p.Hints = hints;
            return p;
        }

        void PlaceHinted()
        {
            var h = _play.Session.Hint.Value;
            Assert.AreNotEqual(LevelSession.PlaceResult.Rejected, _play.Session.Place(h.Pid, h.R, h.C));
            _play.RefreshHud();
        }

        [UnityTest]
        public IEnumerator ZeroHints_AdGivesOne_UsedAtOnce_OnlyOncePerAttempt()
        {
            RewardedAds.SkipAds = true;   // the template's debug switch: granted at once (the Editor would show Google's placeholder ad)
            yield return Load(At9(1));
            _app.StartLevel(8);
            yield return null;
            Assert.IsTrue(_play.Hud.HintCountBadge.activeSelf);
            Assert.AreEqual("1", _play.Hud.HintCount.text);
            TapHint();
            Assert.AreEqual(1, _play.Session.Hints);
            Assert.AreEqual(0, _app.P.Hints, "a hint costs one");
            PlaceHinted();
            yield return null;
            Assert.IsTrue(_play.Hud.HintAdIcon.activeSelf, "none left: the video icon");

            TapHint();   // the ad (no ad in the Editor: granted at once), then the hint
            Assert.AreEqual(2, _play.Session.Hints, "the ad hint is used at once");
            Assert.AreEqual(1, _play.Session.AdHints);
            Assert.AreEqual(0, _app.P.Hints);
            PlaceHinted();
            yield return null;
            Assert.IsFalse(_play.Hud.HintAdIcon.activeSelf, "no second ad in this attempt");
            Assert.AreEqual("0", _play.Hud.HintCount.text);
            TapHint();
            Assert.AreEqual(2, _play.Session.Hints, "second ad refused");

            _app.StartLevel(8);   // a new attempt
            yield return null;
            Assert.AreEqual(0, _play.Session.AdHints);
            Assert.IsTrue(_play.Hud.HintAdIcon.activeSelf, "a new attempt may watch one again");
            var saved = SaveCodec.FromJson(File.ReadAllText(Path.Combine(_saveDir, SaveService.FileName)));
            Assert.AreEqual(0, saved.Hints, "the wallet is saved");
        }

        [UnityTest]
        public IEnumerator NewUnlock_GivesTheStartHints_OldSaveToo()
        {
            var p = At9(0);
            p.HintStartGiven = false;   // a save from before the wallet
            yield return Load(p);
            Assert.AreEqual(3, _app.P.Hints, "hint_start once on the update");
            Assert.IsTrue(_app.P.HintStartGiven);
        }

        IEnumerator ClearDaily(Progress save)
        {
            yield return Load(save);
            _app.SendMessage("StartDaily");
            yield return null;
            var lv = _play.Session.Level;
            Assert.IsTrue(lv.IsDaily);
            foreach (var t in lv.Targets) foreach (var s in t.Sol) _play.Session.Place(s.Pid, s.R, s.C);
            _play.RefreshHud();
            float w = 0;
            while (!_app.Result.gameObject.activeSelf && w < 3) { w += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(_app.Result.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator DailyStreak7_GivesOne_AndSaysSo()
        {
            var p = At9(4);
            p.Daily.Last = AppFlow.YesterdayKey(); p.Daily.Streak = 6; p.Daily.Best = 6;
            yield return ClearDaily(p);
            Assert.AreEqual(7, _app.P.Daily.Streak);
            Assert.AreEqual(5, _app.P.Hints);
            StringAssert.Contains("+1", _app.Result.Sub.text);
        }

        [UnityTest]
        public IEnumerator DailyStreak30_GivesThree_CappedAtTen()
        {
            var p = At9(9);
            p.Daily.Last = AppFlow.YesterdayKey(); p.Daily.Streak = 29; p.Daily.Best = 29;
            yield return ClearDaily(p);
            Assert.AreEqual(30, _app.P.Daily.Streak);
            Assert.AreEqual(10, _app.P.Hints, "3 earned, 1 fits under the max");
            StringAssert.Contains("+1", _app.Result.Sub.text);
        }
    }
}
