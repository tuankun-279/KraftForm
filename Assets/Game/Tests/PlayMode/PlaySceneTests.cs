using System.Collections;
using KraftForm.Core;
using KraftForm.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace KraftForm.Tests
{
    /// <summary>
    /// Plays whole levels in the Play scene through the real input path (a simulated mouse in the Input System, the
    /// pointer feed, the board rules) and checks the budgets: no GC allocation per frame while idle or dragging, and
    /// the board in at most 12 draw calls.
    /// </summary>
    public class PlaySceneTests : InputTestFixture
    {
        const string Scene = "Assets/Game/Scenes/Play.unity";
        const int BoardCallBudget = 12;

        Mouse _mouse;
        PlayController _play;
        AppFlow _app;
        string _saveDir;

        IEnumerator Load()
        {
            _mouse = InputSystem.AddDevice<Mouse>();
            _saveDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kf-play-" + System.Guid.NewGuid().ToString("N"));
            AppFlow.SaveFolderOverride = _saveDir;   // never touch the real save
            yield return SceneManager.LoadSceneAsync(Scene, LoadSceneMode.Single);
            yield return null;
            _play = Object.FindFirstObjectByType<PlayController>();
            _app = Object.FindFirstObjectByType<AppFlow>();
            Assert.IsNotNull(_play, "PlayController in the Play scene");
            Assert.IsNotNull(_app, "AppFlow in the Play scene");
        }

        public override void TearDown()
        {
            AppFlow.SaveFolderOverride = null;
            if (_saveDir != null && System.IO.Directory.Exists(_saveDir)) System.IO.Directory.Delete(_saveDir, true);
            base.TearDown();
        }

        /// <summary>The play screen with level <paramref name="num"/> of the test seed, the tier forced or not.</summary>
        IEnumerator Begin(int num, int tier)
        {
            _app.Show(_play.Hud);
            _play.ForceTier = tier;
            _play.StartNumbered(num);
            yield return null;
            yield return null;
        }

        Vector2 Screen(double x, double y) => _play.View.ToScreen(x, y);

        IEnumerator MoveMouse(Vector2 p)
        {
            Set(_mouse.position, p, queueEventOnly: true);
            yield return null;
        }

        IEnumerator DragPiece(Placement p)
        {
            var L = _play.Layout;
            var slot = L.Slot(p.Pid);
            var from = Screen(slot.X + slot.W / 2, slot.Y + slot.H / 2);
            yield return MoveMouse(from);
            Press(_mouse.leftButton, queueEventOnly: true);
            yield return null;
            Assert.IsNotNull(_play.Input.Drag, "picked piece " + p.Pid);
            var d = _play.Input.Drag.Value;
            var to = Screen(L.Bx + p.C * L.Cell + d.Ox, L.Oy + p.R * L.Cell + d.Oy);
            yield return MoveMouse(Vector2.Lerp(from, to, 0.5f));
            yield return MoveMouse(to);
            Release(_mouse.leftButton, queueEventOnly: true);
            yield return null;
            var s = _play.Session;
            var piece = s.Pieces[p.Pid];
            var sh = Shapes.All[piece.Si];
            bool there = piece.OnBoard && piece.OnR == p.R && piece.OnC == p.C;
            bool finished = s.At(p.R + sh.Ys[0], p.C + sh.Xs[0]).Lit;   // its silhouette was completed and lit
            Assert.IsTrue(there || finished, "placed piece " + p.Pid);
        }

        IEnumerator PlayToTheEnd()
        {
            int maxCalls = 0;
            foreach (var t in _play.Session.Level.Targets)
                foreach (var p in t.Sol)
                {
                    yield return DragPiece(p);
                    maxCalls = Mathf.Max(maxCalls, _play.View.Batch.CallsLastFrame);
                }
            Assert.IsTrue(_play.Session.Finished, "level finished");
            Assert.LessOrEqual(maxCalls, BoardCallBudget, "board draw calls");
            float wait = 0;
            while (!_app.Result.gameObject.activeSelf && wait < 2f) { wait += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(_app.Result.gameObject.activeSelf, "result popup shown");
            Assert.AreEqual(_play.Num + 1, _app.P.Unlocked, "the next level is unlocked and saved");
            Debug.Log($"[Perf] level {_play.Num + 1} tier {_play.Session.Level.Tier}: board calls max {maxCalls}, quads {_play.View.Batch.QuadsLastFrame}, time {PlayController.Format(_play.Session.FinalMs)}");
        }

        [UnityTest]
        public IEnumerator Level1_PlaysToTheEnd_WithTheMouse()
        {
            yield return Load();
            yield return Begin(0, -1);
            Assert.AreEqual(0, _play.Session.Level.Tier, "level 1 is tier 0");
            yield return PlayToTheEnd();
        }

        [UnityTest]
        public IEnumerator Tier5Level_PlaysToTheEnd_WithTheMouse()
        {
            yield return Load();
            yield return Begin(41, 5);
            Assert.AreEqual(5, _play.Session.Level.Tier);
            yield return PlayToTheEnd();
        }

        [UnityTest]
        public IEnumerator Frame_DoesNotAllocate_IdleOrDragging()
        {
            yield return Load();
            yield return Begin(3, 5);
            for (int i = 0; i < 5; i++) yield return null;   // warm up: first layout, strings, shader
            Assert.That(() => _play.Step(), Is.Not.AllocatingGCMemory(), "idle frame");

            var L = _play.Layout;
            var slot = L.Slot(0);
            _play.Input.Down(99, slot.X + slot.W / 2, slot.Y + slot.H / 2, true, 0);
            _play.Input.Move(99, L.Bx + 3 * L.Cell, L.Oy + 3 * L.Cell);
            _play.Step();
            Assert.That(() => _play.Step(), Is.Not.AllocatingGCMemory(), "frame while dragging");
            Assert.That(() => _play.Input.Move(99, L.Bx + 4.2 * L.Cell, L.Oy + 2.7 * L.Cell), Is.Not.AllocatingGCMemory(), "pointer move");
            _play.Input.Cancel(99);
            _play.Step();
            Assert.IsFalse(_play.View.Motion.AtRest(0), "the piece is on its way back");
            Assert.That(() => _play.Step(), Is.Not.AllocatingGCMemory(), "frame while a piece flies back");

            _play.Layout.ZoomAt(1.6, 100, 100);
            _play.Step();
            Assert.That(() => _play.Step(), Is.Not.AllocatingGCMemory(), "zoomed frame");
            Assert.LessOrEqual(_play.View.Batch.CallsLastFrame, BoardCallBudget);
            Debug.Log($"[Perf] idle/drag/zoom frames: 0 GC; board calls {_play.View.Batch.CallsLastFrame}, quads {_play.View.Batch.QuadsLastFrame}");
        }

        [UnityTest]
        public IEnumerator GoingToTheBackground_PausesTheClock_AndCoversTheBoard()
        {
            yield return Load();
            yield return Begin(5, 2);
            var p = _play.Session.Level.Targets[2].Sol[0];
            yield return DragPiece(p);
            Assert.IsTrue(_play.Session.Started);
            AppLifecycle.SimulateForTests(true);
            double t = _play.Session.ElapsedMs;
            for (int i = 0; i < 5; i++) yield return null;
            Assert.AreEqual(t, _play.Session.ElapsedMs, "clock stopped");
            Assert.IsTrue(_app.Pause.IsOpen, "pause popup covers the board");
            AppLifecycle.SimulateForTests(false);
            _app.Pause.A.Button.onClick.Invoke();   // Resume
            Assert.IsFalse(_app.Pause.IsOpen);
            yield return null;
            yield return null;
            Assert.Greater(_play.Session.ElapsedMs, t);
        }

        [UnityTest]
        public IEnumerator UpdateInstallGate_IsClosedInALevel_AndOpenOnHome()
        {
            yield return Load();
            Assert.IsFalse(AppUpdates.InLevel(), "Home");
            yield return Begin(5, 2);
            Assert.IsTrue(AppUpdates.InLevel(), "playing");
            AppLifecycle.SimulateForTests(true);
            yield return null;
            Assert.IsTrue(AppUpdates.InLevel(), "paused in the background");
            AppLifecycle.SimulateForTests(false);
            yield return null;
            _app.Show(_app.Home);
            Assert.IsFalse(AppUpdates.InLevel(), "back on Home");
        }

        [UnityTest]
        public IEnumerator GiveUp_AsksFirst_ThenReplaysTheSameLevel()
        {
            yield return Load();
            yield return Begin(5, 2);
            var lv = _play.Session.Level;
            var p = lv.Targets[2].Sol[0];
            yield return DragPiece(p);
            _play.Hud.Pause.onClick.Invoke();
            Assert.IsTrue(_app.Pause.IsOpen);
            _app.Pause.B.Button.onClick.Invoke();   // Give up and replay
            Assert.IsTrue(_app.ConfirmGiveUp.IsOpen, "asks first (owner decision 2026-12-03)");
            Assert.AreEqual(1, _play.Session.Moves, "nothing restarted yet");
            _app.ConfirmGiveUp.B.Button.onClick.Invoke();   // Keep playing: back to the pause card
            Assert.IsFalse(_app.ConfirmGiveUp.IsOpen);
            Assert.IsTrue(_app.Pause.IsOpen);
            _app.Pause.B.Button.onClick.Invoke();
            _app.ConfirmGiveUp.A.Button.onClick.Invoke();   // Give up and replay
            yield return null;
            Assert.IsFalse(_app.ConfirmGiveUp.IsOpen);
            Assert.IsFalse(_app.Pause.IsOpen);
            Assert.AreSame(lv, _play.Session.Level, "the same level again");
            Assert.AreEqual(0, _play.Session.Moves);
            Assert.IsFalse(_play.Session.Started, "clock back to 0");
            Assert.AreEqual(1, _app.P.GiveUps[lv.Key], "give-up counted for the batch verdict");
        }

        [UnityTest]
        public IEnumerator FirstClear_OpensTheMap_AndTheCraneFliesToTheNextLevel()
        {
            yield return Load();
            _app.P.Unlocked = 1; _app.P.TutDone = true; _app.P.SeenHowto = true;
            _app.StartLevel(1);
            yield return null;
            foreach (var t in _play.Session.Level.Targets) foreach (var p in t.Sol) _play.Session.Place(p.Pid, p.R, p.C);
            float w = 0;
            while (!_app.Result.gameObject.activeSelf && w < 3) { w += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(_app.Result.gameObject.activeSelf, "result popup");
            _app.Result.Tap.onClick.Invoke();
            w = 0;
            while (_app.Transition != null && _app.Transition.Busy && w < 3) { w += Time.unscaledDeltaTime; yield return null; }   // Result -> Map with the tiles
            yield return null;
            Assert.IsTrue(_app.Map.gameObject.activeSelf, "map after a clear");
            var m = _app.MapCtl.Model;
            Assert.AreEqual(1, m.WaitFrom, "crane waits on the cleared level");
            Assert.AreEqual(2, m.WaitTo);
            w = 0;
            while (m.FlyFrom < 0 && w < 2) { w += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(1, m.FlyFrom, "takes off by itself");
            w = 0;
            while (m.PopNode != 2 && w < 3) { w += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(2, m.PopNode, "lands on the next level");
            Assert.AreEqual(KraftForm.Core.MapModel.ButtonPhase.Land, m.Buttons);
        }
    }
}