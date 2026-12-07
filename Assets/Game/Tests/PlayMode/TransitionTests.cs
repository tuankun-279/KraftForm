using System.Collections;
using System.IO;
using KraftForm.Core;
using KraftForm.Game;
using KraftForm.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace KraftForm.Tests
{
    /// <summary>
    /// The screen and popup transitions (owner pick "E, triangle tiles", 2026-12-07) in the Play scene: every screen
    /// change ends with exactly the target screen up and input enabled, a second tap while one runs is ignored, no
    /// render texture is left behind, and a frame of the tiles does not allocate.
    /// <see cref="Shots"/> (explicit) saves mid-transition and end screenshots of the six moments to Logs/transition-shots.
    /// </summary>
    public class TransitionTests
    {
        const string Scene = "Assets/Game/Scenes/Play.unity";

        AppFlow _app;
        string _saveDir;

        IEnumerator Load()
        {
            _saveDir = Path.Combine(Path.GetTempPath(), "kf-trans-" + System.Guid.NewGuid().ToString("N"));
            AppFlow.SaveFolderOverride = _saveDir;
            yield return SceneManager.LoadSceneAsync(Scene, LoadSceneMode.Single);
            yield return null;
            _app = Object.FindFirstObjectByType<AppFlow>();
            Assert.IsNotNull(_app);
            Assert.IsNotNull(_app.Transition, "the scene has the transition layer");
            var p = _app.P;
            p.SeenHowto = true; p.TutDone = true;
            for (int i = 0; i < 4; i++) { var k = Progress.KeyOf(i); p.Cleared.Add(k); p.Best[k] = p.First[k] = 30000 + i * 4000; }
            p.Unlocked = 4;
            _app.RenderHome();
            yield return null;
        }

        [TearDown]
        public void Clean()
        {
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

        void AssertOnly(UIScreen target)
        {
            int active = 0;
            foreach (var s in _app.Root.Screens) if (s != null && s.gameObject.activeSelf) { active++; Assert.AreSame(target, s, "the target screen is the one shown"); }
            Assert.AreEqual(1, active, "exactly one screen");
            Assert.IsFalse(_app.Transition.Busy);
            Assert.IsFalse(InputGate.Blocked, "input enabled again");
            Assert.IsFalse(_app.Transition.Blocker.enabled, "blocker gone");
            Assert.IsFalse(_app.Transition.Tiles.enabled);
            Assert.IsFalse(_app.Transition.Backdrop.enabled);
            Assert.IsFalse(_app.Transition.CaptureCamera.enabled);
            Assert.AreEqual(RenderMode.ScreenSpaceOverlay, _app.Root.GetComponent<Canvas>().renderMode, "the UI canvas is back on the screen");
            Assert.AreEqual(0, ScreenSnapshot.Live, "snapshots released");
        }

        [UnityTest]
        public IEnumerator EveryTransition_EndsOnTheTargetScreen_WithInputOn()
        {
            yield return Load();
            AssertOnly(_app.Home);

            _app.Home.Levels.Button.onClick.Invoke();           // Home -> Map (forward)
            Assert.IsTrue(_app.Transition.Busy);
            Assert.IsTrue(InputGate.Blocked, "input blocked while it runs");
            yield return WaitIdle();
            AssertOnly(_app.Map);

            _app.Map.Next.Button.onClick.Invoke();              // Map -> Play (forward)
            yield return WaitIdle();
            AssertOnly(_app.Play.Hud);
            Assert.IsFalse(_app.Play.Session.Started, "the clock waits for the first piece touch");

            _app.Play.Hud.Pause.onClick.Invoke();               // Pause open
            Assert.IsTrue(_app.Pause.IsOpen);
            Assert.IsTrue(InputGate.Blocked, "blocked while the card opens");
            yield return WaitIdle();
            Assert.IsTrue(_app.Pause.IsOpen);
            Assert.IsFalse(InputGate.Blocked);
            _app.Pause.C.Button.onClick.Invoke();               // not started: quit to Home at once (back)
            yield return WaitIdle();
            AssertOnly(_app.Home);
            Assert.IsFalse(_app.Pause.gameObject.activeSelf, "popups closed by the screen change");

            _app.Home.Levels.Button.onClick.Invoke();
            yield return WaitIdle();
            _app.Map.Back.onClick.Invoke();                     // Map -> Home (back)
            yield return WaitIdle();
            AssertOnly(_app.Home);
        }

        [UnityTest]
        public IEnumerator SecondTap_DuringATransition_IsIgnored()
        {
            yield return Load();
            _app.Home.Levels.Button.onClick.Invoke();
            yield return null;
            _app.Home.Play.Button.onClick.Invoke();             // second tap while the first runs
            _app.Home.Howto.Button.onClick.Invoke();
            Assert.IsTrue(_app.Transition.Blocker.enabled, "the blocker eats real taps");
            yield return WaitIdle();
            AssertOnly(_app.Map);
        }

        [UnityTest]
        public IEnumerator LevelClear_ResultToMap_ThenTheCraneFlies()
        {
            yield return Load();
            _app.StartLevel(4);
            yield return null;
            foreach (var t in _app.Play.Session.Level.Targets) foreach (var p in t.Sol) _app.Play.Session.Place(p.Pid, p.R, p.C);
            float w = 0;
            while (!_app.Result.gameObject.activeSelf && w < 3) { w += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(_app.Result.IsOpen, "result popup");
            Assert.IsTrue(_app.Result.Burst.Playing, "paper triangles burst");
            yield return WaitIdle();
            _app.Result.Tap.onClick.Invoke();                    // Result -> Map (back)
            Assert.IsTrue(_app.Transition.Busy);
            Assert.IsTrue(_app.Transition.IsBack);
            var m = _app.MapCtl.Model;
            while (_app.Transition.Busy)
            {
                Assert.Less(m.FlyFrom, 0, "the crane waits for the transition");
                yield return null;
            }
            yield return null;
            AssertOnly(_app.Map);
            Assert.AreEqual(4, m.WaitFrom);
            w = 0;
            while (m.FlyFrom < 0 && w < 2) { w += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(4, m.FlyFrom, "then it takes off");
        }

        [UnityTest]
        public IEnumerator TwentyTransitions_ReleaseEveryTexture()
        {
            yield return Load();
            for (int i = 0; i < 10; i++)
            {
                _app.Home.Levels.Button.onClick.Invoke();
                yield return WaitIdle();
                _app.Map.Back.onClick.Invoke();
                yield return WaitIdle();
            }
            AssertOnly(_app.Home);
        }

        [UnityTest]
        public IEnumerator TileFrame_DoesNotAllocate()
        {
            yield return Load();
            _app.Home.Levels.Button.onClick.Invoke();
            float w = 0;
            while (!_app.Transition.Animating && w < 1) { w += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(_app.Transition.Animating);
            yield return null;
            var tiles = _app.Transition.Tiles;
            tiles.SetTime(100);
            tiles.Rebuild(CanvasUpdate.PreRender);   // warm up
            Assert.That(() => { _app.Transition.Tick(); tiles.Rebuild(CanvasUpdate.PreRender); }, Is.Not.AllocatingGCMemory(), "tile frame");
            yield return WaitIdle();

            _app.Home.Settings.onClick.Invoke();
            yield return null;
            yield return null;
            var motion = _app.Settings.Motion;
            Assert.IsTrue(motion.Moving);
            Assert.That(() => { motion.Tick(); motion.Clip.Rebuild(CanvasUpdate.PreRender); }, Is.Not.AllocatingGCMemory(), "popup frame");
            yield return WaitIdle();
        }

        /// <summary>The profiler's GC counter over whole frames of a transition (logged: the Editor adds its own allocations).</summary>
        [UnityTest]
        public IEnumerator TransitionFrames_GcPerFrame_IsLogged()
        {
            yield return Load();
            using (var gc = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame", 1))
            {
                long idleMax = 0, idleSum = 0;
                for (int i = 0; i < 60; i++) { yield return null; long v = gc.LastValue; idleSum += v; if (v > idleMax) idleMax = v; }
                Debug.Log($"[Perf] idle frames 60 (baseline, no transition): GC per frame max {idleMax} B, total {idleSum} B");
                long max = 0, sum = 0;
                int frames = 0, withGc = 0;
                foreach (var back in new[] { false, true })
                {
                    if (back) _app.Map.Back.onClick.Invoke(); else _app.Home.Levels.Button.onClick.Invoke();
                    while (!_app.Transition.Animating) yield return null;
                    yield return null;   // the frame the tiles start in sets them up
                    while (_app.Transition.Animating)
                    {
                        yield return null;
                        long v = gc.LastValue;
                        if (!_app.Transition.Animating) break;   // the end frame releases the textures
                        frames++; sum += v; if (v > max) max = v; if (v > 0) withGc++;
                    }
                    yield return WaitIdle();
                }
                Debug.Log($"[Perf] transition frames {frames}: GC per frame max {max} B, total {sum} B, frames with GC {withGc}");
                Assert.Greater(frames, 10);
            }
        }

        // ---------- screenshots (run on demand at each Game view size) ----------

        static string ShotDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "transition-shots"));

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

        IEnumerator MidTiles(string name)
        {
            float w = 0;
            while (!_app.Transition.Animating && w < 1) { w += Time.unscaledDeltaTime; yield return null; }
            while (_app.Transition.Animating && _app.Transition.ElapsedMs < _app.Transition.Tiles.TotalMs * 0.45f) yield return null;
            yield return Shot(name + "-mid");
            yield return WaitIdle();
            yield return Wait(0.2f);
            yield return Shot(name + "-end");
        }

        [UnityTest, Explicit("Screenshots for the owner; set the Game view size first.")]
        public IEnumerator Shots()
        {
            yield return Load();
            yield return Wait(0.3f);
            _app.Home.Levels.Button.onClick.Invoke();
            yield return MidTiles("1-home-to-map");

            _app.Map.Next.Button.onClick.Invoke();
            yield return MidTiles("2-map-to-play");

            _app.Play.Hud.Pause.onClick.Invoke();
            yield return Wait(0.22f);
            yield return Shot("3-pause-open-mid");
            yield return WaitIdle();
            yield return Shot("3-pause-open-end");
            _app.Pause.A.Button.onClick.Invoke();
            yield return Wait(0.12f);
            yield return Shot("3-pause-close-mid");
            yield return WaitIdle();
            yield return Shot("3-pause-close-end");

            foreach (var t in _app.Play.Session.Level.Targets) foreach (var p in t.Sol) _app.Play.Session.Place(p.Pid, p.R, p.C);
            float w = 0;
            while (!_app.Result.gameObject.activeSelf && w < 3) { w += Time.unscaledDeltaTime; yield return null; }
            yield return Wait(0.25f);
            yield return Shot("4-level-clear-mid");
            yield return Wait(1.0f);
            yield return Shot("4-level-clear-end");

            _app.Result.Tap.onClick.Invoke();
            yield return MidTiles("5-result-to-map");

            _app.Map.Back.onClick.Invoke();
            yield return MidTiles("6-map-to-home");
        }
    }
}
