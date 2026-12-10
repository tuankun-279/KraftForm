using System;
using System.Collections;
using System.IO;
using KraftForm.Core;
using KraftForm.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace KraftForm.Tests
{
    /// <summary>
    /// The streak chip on Home and the streak popup (owner pick N5 fan + N1 strip, 2026-12-08): opened from the chip
    /// when today is not played, played, the streak is broken, and after a daily clear with a full hint box.
    /// </summary>
    // A plain fixture (not InputTestFixture): it follows StagedUnlockTests, whose scene is still loaded when the next
    // fixture sets up; an input test fixture would meet that scene's UI input module. It leaves an empty scene behind.
    public class StreakPopupPlayTests
    {
        const string Scene = "Assets/Game/Scenes/Play.unity";
        AppFlow _app;
        string _saveDir;

        static int DayKey(int daysAgo) { var d = DateTime.Now.AddDays(-daysAgo); return Rules.DayKey(d.Year, d.Month, d.Day); }

        static Progress Player(int streak, int lastAgo, int best, int hints)
        {
            var p = Progress.Fresh(20261201);
            p.SeenHowto = true; p.TutDone = true; p.FreeHintUsed = true;
            for (int i = 0; i < 9; i++) { var k = Progress.KeyOf(i); p.Cleared.Add(k); p.Best[k] = p.First[k] = 40000; }
            p.Unlocked = 9;
            foreach (var f in Features.All) { p.Features.Add(f); p.Pointed.Add(f); }
            p.HintStartGiven = true;
            p.Hints = hints;
            if (lastAgo >= 0) p.Daily.Last = DayKey(lastAgo);
            p.Daily.Streak = streak; p.Daily.Best = best;
            return p;
        }

        IEnumerator Load(Progress save)
        {
            _saveDir = Path.Combine(Path.GetTempPath(), "kf-streak-" + Guid.NewGuid().ToString("N"));
            var svc = new SaveService(_saveDir);
            svc.Load();
            typeof(SaveService).GetProperty("Data").SetValue(svc, save);
            svc.Persist();
            AppFlow.SaveFolderOverride = _saveDir;
            yield return SceneManager.LoadSceneAsync(Scene, LoadSceneMode.Single);
            yield return null;
            _app = Object.FindFirstObjectByType<AppFlow>();
        }

        [UnityTearDown]
        public IEnumerator Clean()
        {
            Tuning.Current = new Tuning();
            var empty = SceneManager.CreateScene("empty-" + Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var sc = SceneManager.GetSceneAt(i);
                if (sc != empty) yield return SceneManager.UnloadSceneAsync(sc);
            }
            AppFlow.SaveFolderOverride = null;
            if (_saveDir != null && Directory.Exists(_saveDir)) Directory.Delete(_saveDir, true);
        }

        static IEnumerator Wait(float s) { float t = 0; while (t < s) { t += Time.unscaledDeltaTime; yield return null; } }

        IEnumerator TapChip()
        {
            Assert.IsTrue(_app.Home.StreakChip.gameObject.activeInHierarchy, "the chip is on Home");
            _app.Home.StreakChip.Button.onClick.Invoke();
            yield return Wait(0.8f);
            Assert.IsTrue(_app.Streak.IsOpen);
        }

        [UnityTest]
        public IEnumerator Chip_ShownFromTheStart()
        {
            // a brand-new player: nothing cleared, how-to not seen (feature_daily_level 1, owner 2026-12-10)
            yield return Load(Progress.Fresh(20261201));
            Assert.IsTrue(_app.Home.StreakChip.gameObject.activeSelf);
            Assert.AreEqual("0", _app.Home.StreakChip.Value.text);
            Assert.IsTrue(_app.Home.Daily.gameObject.activeSelf);
            Assert.IsFalse(_app.Home.DailyHand.Showing, "level 1 comes first");
        }

        [UnityTest]
        public IEnumerator NotPlayedToday_PlayButtonOpensTheDaily()
        {
            yield return Load(Player(12, 1, 12, 4));
            Assert.AreEqual("12", _app.Home.StreakChip.Value.text);
            Assert.IsFalse(_app.Home.DailyDoneMark.activeSelf);
            yield return TapChip();
            var s = _app.Streak;
            Assert.AreEqual("12", s.Value.text);
            Assert.AreEqual(Loc.T(KraftText.TodayNotPlayed), s.Status.text);
            Assert.IsTrue(s.PlayButton.Button.gameObject.activeSelf);
            Assert.IsFalse(s.CloseButton.Button.gameObject.activeSelf);
            Assert.AreEqual(Loc.F(KraftText.StreakCycle, 12, 30), s.CycleText.text);
            Assert.AreEqual(Loc.F(KraftText.StreakNext, KraftText.Days(2), KraftText.Hints(1)), s.NextText.text);
            Assert.AreEqual(Loc.F(KraftText.HintsHeld, 4, 10), s.HintsText.text);
            int today = StreakCalendar.WeekIndex(DateTime.Now);
            Assert.IsTrue(s.Pleats[today].Inner.activeSelf, "today: the red edge");
            Assert.IsFalse(s.BadgeBox.activeSelf);
            s.PlayButton.Button.onClick.Invoke();
            yield return Wait(1.2f);
            Assert.IsTrue(_app.Play.Hud.gameObject.activeInHierarchy);
            Assert.IsTrue(_app.Play.Session.Level.IsDaily);
        }

        [UnityTest]
        public IEnumerator StreakCard_PlayButtonStartsTheDaily_CardOpensThePopup()
        {
            yield return Load(Player(3, 1, 3, 4));
            Assert.IsTrue(_app.Home.DailyGo.activeSelf, "not played: the play button");
            Assert.AreEqual("3", _app.Home.StreakChip.Value.text);
            _app.Home.DailyPlay.onClick.Invoke();
            yield return Wait(1.2f);
            Assert.IsFalse(_app.Streak.gameObject.activeSelf, "the play button does not open the popup");
            Assert.IsTrue(_app.Play.Session.Level.IsDaily);
        }

        [UnityTest]
        public IEnumerator PlayedToday_OnlyClose()
        {
            yield return Load(Player(4, 0, 9, 6));
            Assert.IsTrue(_app.Home.DailyDoneMark.activeSelf);
            Assert.IsFalse(_app.Home.DailyGo.activeSelf, "done: no play button");
            yield return TapChip();
            var s = _app.Streak;
            Assert.AreEqual(Loc.T(KraftText.TodayPlayed), s.Status.text);
            Assert.IsFalse(s.PlayButton.Button.gameObject.activeSelf);
            Assert.IsTrue(s.CloseButton.Button.gameObject.activeSelf);
            int today = StreakCalendar.WeekIndex(DateTime.Now);
            Assert.IsTrue(s.Pleats[today].Tick.activeSelf, "today played: tick");
            s.CloseButton.Button.onClick.Invoke();
            yield return Wait(0.6f);
            Assert.IsFalse(_app.Streak.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Broken_ZeroAndBest_NewStreakButton()
        {
            yield return Load(Player(9, 3, 9, 2));
            Assert.AreEqual("0", _app.Home.StreakChip.Value.text);
            yield return TapChip();
            var s = _app.Streak;
            Assert.AreEqual("0", s.Value.text);
            Assert.AreEqual(Loc.F(KraftText.StreakBroken, KraftText.Days(9)), s.Status.text);
            Assert.AreEqual(Loc.T(KraftText.NewStreak), s.PlayButton.Label.text);
            Assert.IsTrue(s.PlayButton.Button.gameObject.activeSelf);
            s.Backdrop.onClick.Invoke();
            yield return Wait(0.6f);
            Assert.IsFalse(_app.Streak.gameObject.activeSelf, "the dim area closes it");
        }

        [UnityTest]
        public IEnumerator DailyClear_OpensTheFan_RewardAndFullBox()
        {
            yield return Load(Player(6, 1, 6, 10));
            _app.SendMessage("StartDaily");
            yield return null;
            var play = _app.Play;
            foreach (var t in play.Session.Level.Targets) foreach (var p in t.Sol) play.Session.Place(p.Pid, p.R, p.C);
            play.RefreshHud();
            float w = 0;
            while (!_app.Streak.gameObject.activeSelf && w < 6) { w += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(_app.Streak.gameObject.activeSelf, "Home opens the streak popup after the first daily clear");
            Assert.IsTrue(_app.Streak.Celebrating || _app.Streak.Fan.localScale.x > 0.99f);
            yield return Wait(1.6f);
            var s = _app.Streak;
            Assert.AreEqual(1f, s.Fan.localScale.x, 0.001f, "the fan is fully open");
            Assert.AreEqual("7", s.Value.text);
            Assert.IsTrue(s.BadgeBox.activeSelf);
            Assert.AreEqual(Loc.F(KraftText.StreakReward, KraftText.Hints(1)), s.Badge.text, "day 7 earns one");
            Assert.IsTrue(s.FullNote.gameObject.activeSelf);
            Assert.AreEqual(10, _app.P.Hints);
            int today = StreakCalendar.WeekIndex(DateTime.Now);
            Assert.IsFalse(s.Pleats[today].Cover.gameObject.activeSelf, "today's pleat is red now");

            // a second clear the same day opens nothing
            s.HideNow();
            _app.SendMessage("StartDaily");
            yield return null;
            foreach (var t in play.Session.Level.Targets) foreach (var p in t.Sol) play.Session.Place(p.Pid, p.R, p.C);
            play.RefreshHud();
            yield return Wait(4f);
            Assert.IsTrue(_app.Home.gameObject.activeInHierarchy);
            Assert.IsFalse(_app.Streak.gameObject.activeSelf, "a replay the same day does not open the fan");
        }
    }
}
