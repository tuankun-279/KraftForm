using System.Collections;
using System.IO;
using KraftForm.Core;
using KraftForm.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace KraftForm.Tests
{
    /// <summary>
    /// Plays levels 1-7 in the Play scene with a fresh save and with a save from before staged unlocks: the text-free
    /// level-1 guide, the hint button from level 6 with its hand once, the daily card from the start with its hand
    /// once after level 1.
    /// </summary>
    public class StagedUnlockTests
    {
        const string Scene = "Assets/Game/Scenes/Play.unity";
        AppFlow _app;
        PlayController _play;
        string _saveDir;

        IEnumerator Load(string oldSaveJson = null)
        {
            _saveDir = Path.Combine(Path.GetTempPath(), "kf-unlock-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_saveDir);
            if (oldSaveJson != null) File.WriteAllText(Path.Combine(_saveDir, SaveService.FileName), oldSaveJson);
            AppFlow.SaveFolderOverride = _saveDir;
            yield return SceneManager.LoadSceneAsync(Scene, LoadSceneMode.Single);
            yield return null;
            _app = Object.FindFirstObjectByType<AppFlow>();
            _play = _app.Play;
        }

        [TearDown]
        public void Clean()
        {
            Tuning.Current = new Tuning();
            AppFlow.SaveFolderOverride = null;
            if (_saveDir != null && Directory.Exists(_saveDir)) Directory.Delete(_saveDir, true);
        }

        static IEnumerator Wait(float s) { float t = 0; while (t < s) { t += Time.unscaledDeltaTime; yield return null; } }

        void Place(Placement p)
        {
            Assert.AreNotEqual(LevelSession.PlaceResult.Rejected, _play.Session.Place(p.Pid, p.R, p.C));
            _play.RefreshHud();
        }

        /// <summary>Solve the level on screen and wait for the result popup.</summary>
        IEnumerator Solve()
        {
            var lv = _play.Session.Level;
            for (int ti = 0; ti < lv.Targets.Length; ti++)
            {
                if (_play.Session.Done[ti]) continue;
                foreach (var p in lv.Targets[ti].Sol)
                {
                    var piece = _play.Session.Pieces[p.Pid];
                    if (piece.OnBoard && piece.OnR == p.R && piece.OnC == p.C) continue;
                    Place(p);
                }
            }
            Assert.IsTrue(_play.Session.Finished);
            float w = 0;
            while (!_app.Result.gameObject.activeSelf && w < 3) { w += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(_app.Result.gameObject.activeSelf, "result shown");
        }

        IEnumerator Home()
        {
            _app.Show(_app.Home);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FreshSave_Levels1To7_GuideThenHintThenDaily()
        {
            yield return Load();
            var P = _app.P;
            Assert.IsTrue(_app.Home.Daily.gameObject.activeSelf, "the daily is open from the start (2026-12-10)");
            Assert.IsTrue(_app.Home.StreakChip.gameObject.activeSelf, "with its streak card");
            Assert.IsFalse(_app.Home.DailyHand.Showing, "no hand on the first Home: level 1 comes first");

            // level 1: the text-free guide
            _app.StartLevel(0);
            yield return null;
            Assert.AreEqual(0, _play.TutorialStep);
            Assert.IsFalse(_play.Hud.Hint.gameObject.activeSelf, "no hint button in levels 1-5");
            var lv = _play.Session.Level;
            var sol0 = lv.Targets[0].Sol;
            Place(sol0[0]);
            Assert.AreEqual(sol0.Length > 1 ? 1 : 2, _play.TutorialStep);
            for (int i = 1; i < sol0.Length; i++) Place(sol0[i]);
            Assert.AreEqual(2, _play.TutorialStep, "shape 1 done: pieces fly back, the hand goes to shape 2");
            yield return Wait(0.3f);
            Assert.IsFalse(_play.Session.Started, "no clock during the guide");
            Place(lv.Targets[1].Sol[0]);
            Assert.AreEqual(-1, _play.TutorialStep, "placing during step 2 ends the guide");
            Assert.IsTrue(P.TutDone);
            Assert.IsFalse(_play.Session.Started, "the clock waits for the next touch");
            _play.Session.StartClock();
            Assert.IsTrue(_play.Session.Started);
            yield return Solve();

            for (int num = 1; num < 7; num++)
            {
                yield return Home();
                Assert.IsTrue(_app.Home.Daily.gameObject.activeSelf, "daily card before level " + (num + 1));
                if (num == 1)   // back on Home after level 1: the hand points at the daily once
                {
                    Assert.IsTrue(_app.Home.DailyHand.Showing, "the hand points at the daily card once");
                    yield return Home();
                    Assert.IsTrue(_app.Home.DailyHand.Showing, "still on while Home stays up");
                    _app.StartLevel(num);
                    yield return Home();
                    Assert.IsFalse(_app.Home.DailyHand.Showing, "only once");
                }
                _app.StartLevel(num);
                yield return null;
                Assert.AreEqual(num >= 5, _play.Hud.Hint.gameObject.activeSelf, "hint button on level " + (num + 1));
                Assert.AreEqual(num == 5, _play.Hud.HintHand.Showing, "hint hand on level " + (num + 1));
                if (num == 5)
                {
                    float before = (float)_play.Session.ElapsedMs;
                    _play.Hud.Hint.onClick.Invoke();
                    Assert.AreEqual(1, _play.Session.Hints);
                    Assert.Less(_play.Session.ElapsedMs - before, 1000, "the first hint is free");
                    Assert.IsTrue(P.FreeHintUsed);
                    Assert.IsFalse(_play.Hud.HintHand.Showing, "the hand goes when the hint is used");
                }
                if (num == 6)
                {
                    var h = _play.Session;
                    _play.Hud.Hint.onClick.Invoke();
                    Assert.GreaterOrEqual(h.ElapsedMs, Rules.HintPenaltyMs, "later hints cost 10 s");
                }
                yield return Solve();
            }
            CollectionAssert.AreEquivalent(new[] { Features.Hint, Features.Daily }, P.Features);
        }

        [UnityTest]
        public IEnumerator RemoteRules_TutorialOff_LowerUnlocks_NoFreeHint_NoPenalty()
        {
            yield return Load();
            Tuning.Current = Tuning.From(1, 1, false, 0, false);
            _app.SendMessage("OnTuningChanged");   // what a finished Remote Config fetch does
            yield return null;
            Assert.IsTrue(_app.P.Has(Features.Hint) && _app.P.Has(Features.Daily), "a lowered level opens at once");
            Assert.IsTrue(_app.Home.Daily.gameObject.activeSelf, "Home shows it without a restart");
            Assert.IsFalse(_app.Home.DailyHand.Showing, "a new player's first Home leads to level 1");
            _app.StartLevel(0);
            yield return null;
            Assert.AreEqual(-1, _play.TutorialStep, "tutorial_enabled off: no guide");
            Assert.IsTrue(_play.Hud.Hint.gameObject.activeSelf);
            Assert.AreEqual("Gợi ý", _play.Hud.HintLabel.text, "no penalty, no free label");
            _play.Hud.Hint.onClick.Invoke();
            Assert.AreEqual(1, _play.Session.Hints);
            Assert.Less(_play.Session.ElapsedMs, 1000);
            Assert.IsFalse(_app.P.FreeHintUsed, "hint_first_free off: the free hint stays for later");

            Tuning.Current = Tuning.From(50, 60, true, 10, true);
            _app.SendMessage("OnTuningChanged");
            Assert.IsTrue(_app.P.Has(Features.Hint) && _app.P.Has(Features.Daily), "a raised level never locks again");
        }

        [UnityTest]
        public IEnumerator OldSave_PastLevel7_GetsEverythingAtOnce_WithoutHands()
        {
            const string old = "{\"v\":1,\"seed\":20261201,\"batches\":[{\"base\":1,\"made\":true}],\"firstBatch\":50,\"cleared\":[\"0\",\"1\",\"2\",\"3\",\"4\",\"5\",\"6\",\"7\"],"
                + "\"best\":[],\"first\":[],\"giveUps\":[],\"unlocked\":8,\"seenHowto\":true,\"tutDone\":true}";
            yield return Load(old);
            Assert.IsTrue(_app.P.Has(Features.Hint) && _app.P.Has(Features.Daily));
            Assert.IsTrue(_app.Home.Daily.gameObject.activeSelf);
            Assert.IsFalse(_app.Home.DailyHand.Showing);
            _app.StartLevel(8);
            yield return null;
            Assert.IsTrue(_play.Hud.Hint.gameObject.activeSelf);
            Assert.IsFalse(_play.Hud.HintHand.Showing);
            Assert.AreEqual(-1, _play.TutorialStep);
        }
    }
}
