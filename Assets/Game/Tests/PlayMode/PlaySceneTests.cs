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

        IEnumerator Load()
        {
            _mouse = InputSystem.AddDevice<Mouse>();
            yield return SceneManager.LoadSceneAsync(Scene, LoadSceneMode.Single);
            yield return null;
            _play = Object.FindFirstObjectByType<PlayController>();
            Assert.IsNotNull(_play, "PlayController in the Play scene");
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
            while (!_play.Hud.Finished.activeSelf && wait < 2f) { wait += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(_play.Hud.Finished.activeSelf, "result stand-in shown");
            Debug.Log($"[Perf] level {_play.Num + 1} tier {_play.Session.Level.Tier}: board calls max {maxCalls}, quads {_play.View.Batch.QuadsLastFrame}, time {PlayController.Format(_play.Session.FinalMs)}");
        }

        [UnityTest]
        public IEnumerator Level1_PlaysToTheEnd_WithTheMouse()
        {
            yield return Load();
            _play.ForceTier = -1;
            _play.StartNumbered(0);
            yield return null;
            Assert.AreEqual(0, _play.Session.Level.Tier, "level 1 is tier 0");
            yield return PlayToTheEnd();
        }

        [UnityTest]
        public IEnumerator Tier5Level_PlaysToTheEnd_WithTheMouse()
        {
            yield return Load();
            _play.ForceTier = 5;
            _play.StartNumbered(41);
            yield return null;
            Assert.AreEqual(5, _play.Session.Level.Tier);
            yield return PlayToTheEnd();
        }

        [UnityTest]
        public IEnumerator Frame_DoesNotAllocate_IdleOrDragging()
        {
            yield return Load();
            _play.ForceTier = 5;
            _play.StartNumbered(3);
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
            _play.ForceTier = 2;
            _play.StartNumbered(5);
            yield return null;
            var p = _play.Session.Level.Targets[2].Sol[0];
            yield return DragPiece(p);
            Assert.IsTrue(_play.Session.Started);
            AppLifecycle.SimulateForTests(true);
            double t = _play.Session.ElapsedMs;
            for (int i = 0; i < 5; i++) yield return null;
            Assert.AreEqual(t, _play.Session.ElapsedMs, "clock stopped");
            Assert.IsTrue(_play.Hud.PauseCover.activeSelf, "board covered");
            AppLifecycle.SimulateForTests(false);
            _play.ResumePlay();
            yield return null;
            yield return null;
            Assert.Greater(_play.Session.ElapsedMs, t);
        }
    }
}
