using System.Collections;
using System.IO;
using KraftForm.Core;
using KraftForm.Game;
using KraftForm.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace KraftForm.Tests
{
    /// <summary>
    /// The map's bottom bar (owner order, 2026-12-07): only Replay and Next. Replay works only on the map visit right
    /// after a clear (Result -> Map); on any later visit, or after a restart, it stays in place but disabled and only
    /// Next works. Old levels are replayed by tapping their node. Session state only, nothing is saved.
    /// <see cref="Shots"/> (explicit) saves both states to Logs/replay-shots.
    /// </summary>
    public class MapReplayTests : InputTestFixture   // isolated input, like PlaySceneTests: no UI actions left enabled for the next fixture
    {
        const string Scene = "Assets/Game/Scenes/Play.unity";
        static string ShotDir => Path.Combine(Directory.GetCurrentDirectory(), "Logs", "replay-shots");

        AppFlow _app;
        string _saveDir;

        IEnumerator Load(bool keepSave = false)
        {
            if (!keepSave) _saveDir = Path.Combine(Path.GetTempPath(), "kf-replay-" + System.Guid.NewGuid().ToString("N"));
            AppFlow.SaveFolderOverride = _saveDir;
            yield return SceneManager.LoadSceneAsync(Scene, LoadSceneMode.Single);
            yield return null;
            _app = Object.FindFirstObjectByType<AppFlow>();
            Assert.IsNotNull(_app);
            var p = _app.P;
            p.SeenHowto = true; p.TutDone = true;
            for (int i = 0; i < 4; i++)
            {
                var k = Progress.KeyOf(i);
                if (!p.Cleared.Contains(k)) p.Cleared.Add(k);
                p.Best[k] = p.First[k] = 30000 + i * 4000;
            }
            if (p.Unlocked < 4) p.Unlocked = 4;
            _app.RenderHome();
            yield return null;
        }

        /// <summary>Leave an empty scene behind: an input test fixture that runs next must not find this scene's UI input module.</summary>
        [UnityTearDown]
        public IEnumerator Clean()
        {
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

        IEnumerator WaitIdle(float max = 3f)
        {
            float w = 0;
            while ((_app.Transition.Busy || InputGate.Blocked) && w < max) { w += Time.unscaledDeltaTime; yield return null; }
            yield return null;
        }

        static IEnumerator Wait(float s) { float t = 0; while (t < s) { t += Time.unscaledDeltaTime; yield return null; } }

        /// <summary>Play level 5 (index 4), solve it and tap the result: Result -> Map.</summary>
        IEnumerator ClearAndGoToMap()
        {
            _app.StartLevel(4);
            yield return null;
            foreach (var t in _app.Play.Session.Level.Targets) foreach (var p in t.Sol) _app.Play.Session.Place(p.Pid, p.R, p.C);
            float w = 0;
            while (!_app.Result.gameObject.activeSelf && w < 3) { w += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(_app.Result.IsOpen, "result popup");
            yield return WaitIdle();
            _app.Result.Tap.onClick.Invoke();
            yield return WaitIdle();
            Assert.IsTrue(_app.Map.gameObject.activeSelf, "on the map");
        }

        IEnumerator HomeToMap()
        {
            _app.Home.Levels.Button.onClick.Invoke();
            yield return WaitIdle();
            Assert.IsTrue(_app.Map.gameObject.activeSelf, "on the map");
        }

        IEnumerator MapToHome()
        {
            _app.Map.Back.onClick.Invoke();
            yield return WaitIdle();
            Assert.IsTrue(_app.Home.gameObject.activeSelf, "on home");
        }

        void AssertReplay(bool enabled)
        {
            var b = _app.Map.Replay.Button;
            Assert.IsTrue(b.gameObject.activeSelf, "Replay stays in its place");
            Assert.AreEqual(enabled, b.interactable, enabled ? "Replay works" : "Replay is disabled");
            Assert.AreEqual(enabled, _app.MapCtl.ReplayEnabled);
            Assert.IsTrue(_app.Map.Next.Button.interactable, "Next always works");
            // owner: the labels are the action only, no level number
            Assert.AreEqual(Loc.T(KraftText.ReplayShort), _app.Map.Replay.Label.text);
            Assert.AreEqual(Loc.T(KraftText.NextShort), _app.Map.Next.Label.text);
        }

        [UnityTest]
        public IEnumerator Labels_AreTheActionOnly_InBothLanguages()
        {
            bool persist = Loc.Persist;
            string was = Loc.Current;
            Loc.Persist = false;
            try
            {
                foreach (var (lang, replay, next) in new[] { ("vi", "Chơi lại", "Chơi tiếp"), ("en", "Replay", "Next") })
                {
                    yield return Load();
                    Loc.Set(lang);
                    yield return ClearAndGoToMap();
                    Assert.AreEqual(replay, _app.Map.Replay.Label.text, lang);
                    Assert.AreEqual(next, _app.Map.Next.Label.text, lang);
                }
            }
            finally { Loc.Set(was); Loc.Persist = persist; }
        }

        int _played;
        void Count(int i) => _played = i;

        [UnityTest]
        public IEnumerator Replay_IsEnabled_RightAfterAClear_AndReplaysThatLevel()
        {
            yield return Load();
            yield return ClearAndGoToMap();
            AssertReplay(true);
            _played = -99;
            _app.MapCtl.PlayLevel += Count;
            _app.Map.Replay.Button.onClick.Invoke();
            _app.MapCtl.PlayLevel -= Count;
            Assert.AreEqual(4, _played, "Replay plays the level just cleared");
            yield return WaitIdle();
            Assert.IsTrue(_app.Play.gameObject.activeSelf);
            Assert.AreEqual(4, _app.Play.Session.Level.Num);
        }

        [UnityTest]
        public IEnumerator Replay_IsDisabled_AfterLeavingTheMapAndComingBack()
        {
            yield return Load();
            yield return ClearAndGoToMap();
            AssertReplay(true);
            yield return MapToHome();
            yield return HomeToMap();
            AssertReplay(false);
            _played = -99;
            _app.MapCtl.PlayLevel += Count;
            _app.Map.Replay.Button.onClick.Invoke();   // a disabled button gets no clicks; even forced, it does nothing
            _app.MapCtl.PlayLevel -= Count;
            Assert.AreEqual(-99, _played, "Replay does nothing");
            Assert.IsFalse(_app.Transition.Busy);
            _app.Map.Next.Button.onClick.Invoke();
            yield return WaitIdle();
            Assert.IsTrue(_app.Play.gameObject.activeSelf, "Next still starts a level");
        }

        [UnityTest]
        public IEnumerator Replay_IsDisabled_AfterARestart()
        {
            yield return Load();
            yield return ClearAndGoToMap();
            AssertReplay(true);
            yield return Load(keepSave: true);   // the app starts again: nothing about the last clear is kept
            yield return HomeToMap();
            AssertReplay(false);
        }

        [UnityTest]
        public IEnumerator NodeTap_StillStartsAnOldLevel()
        {
            yield return Load();
            yield return HomeToMap();
            AssertReplay(false);
            const int old = 1;
            var content = _app.MapCtl.View.Content;
            var world = content.TransformPoint(new Vector3((float)MapModel.NodeX(old), (float)-MapModel.NodeY(old), 0));
            var screen = RectTransformUtility.WorldToScreenPoint(null, world);
            var e = new PointerEventData(EventSystem.current) { position = screen };
            _played = -99;
            _app.MapCtl.PlayLevel += Count;
            _app.MapCtl.OnPointerDown(e);
            _app.MapCtl.OnPointerUp(e);
            _app.MapCtl.PlayLevel -= Count;
            Assert.AreEqual(old, _played, "the tapped node's level");
            yield return WaitIdle();
            Assert.IsTrue(_app.Play.gameObject.activeSelf);
            Assert.AreEqual(old, _app.Play.Session.Level.Num);
        }

        /// <summary>All 50 levels of the first batch cleared: the next batch is not made yet.</summary>
        void ClearFirstBatch()
        {
            var p = _app.P;
            for (int i = 0; i < 50; i++) { var k = Progress.KeyOf(i); p.Cleared.Add(k); p.Best[k] = p.First[k] = 30000; }
            p.Unlocked = 50;
            _app.RenderHome();
        }

        [UnityTest]
        public IEnumerator FinishedBatch_ShowsUpcomingLevels_OnHomeAndMap()
        {
            yield return Load();
            Assert.AreEqual(50, _app.P.TotalLevels, "the first batch has 50");
            ClearFirstBatch();
            Assert.IsTrue(_app.P.PendingBatch);
            Assert.AreEqual(Loc.T(KraftText.Upcoming), _app.Home.Play.Label.text);
            yield return HomeToMap();
            Assert.AreEqual(Loc.T(KraftText.Upcoming), _app.Map.Next.Label.text);
            Assert.AreEqual(Loc.T(KraftText.CloudReady), _app.MapCtl.View.CloudNote.text, "the ribbon over the clouds");
            _app.Map.Next.Button.onClick.Invoke();   // opens the batch summary, as before
            yield return WaitIdle();
            Assert.IsTrue(_app.Batch.gameObject.activeSelf, "batch summary");
            Assert.AreEqual(Loc.T(KraftText.Upcoming), _app.Batch.Go.Label.text, "the summary's button too");
        }

        [UnityTest, Explicit("Screenshots for the owner; set the Game view size first.")]
        public IEnumerator UpcomingShots()
        {
            bool persist = Loc.Persist;
            string was = Loc.Current;
            Loc.Persist = false;
            try
            {
                foreach (var lang in new[] { "vi", "en" })
                {
                    yield return Load();
                    Loc.Set(lang);
                    ClearFirstBatch();
                    yield return HomeToMap();
                    yield return Wait(1.5f);
                    yield return Shot(lang + "-3-upcoming-levels");
                    _app.Map.Next.Button.onClick.Invoke();
                    yield return WaitIdle();
                    yield return Wait(0.4f);
                    yield return Shot(lang + "-4-batch-summary");
                }
            }
            finally { Loc.Set(was); Loc.Persist = persist; }
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            Directory.CreateDirectory(ShotDir);
            var path = Path.Combine(ShotDir, name + "-" + Screen.width + "x" + Screen.height + ".png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
            Debug.Log("[Shot] " + path);
        }

        [UnityTest, Explicit("Screenshots for the owner; set the Game view size first.")]
        public IEnumerator Shots()
        {
            bool persist = Loc.Persist;
            string was = Loc.Current;
            Loc.Persist = false;
            try
            {
                foreach (var lang in new[] { "vi", "en" })
                {
                    yield return Load();
                    Loc.Set(lang);
                    yield return ClearAndGoToMap();
                    yield return Wait(4f);   // the crane lands and Next turns red
                    yield return Shot(lang + "-1-after-clear-replay-on");
                    yield return MapToHome();
                    yield return HomeToMap();
                    yield return Wait(0.6f);
                    yield return Shot(lang + "-2-later-visit-replay-off");
                }
            }
            finally { Loc.Set(was); Loc.Persist = persist; }
        }
    }
}
