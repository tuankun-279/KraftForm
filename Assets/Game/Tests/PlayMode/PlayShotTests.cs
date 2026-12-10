using System.Collections;
using System.Collections.Generic;
using System.IO;
using KraftForm.Core;
using KraftForm.Game;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace KraftForm.Tests
{
    /// <summary>
    /// Screenshots of every screen and popup for the side-by-side check against the HTML5 reference (the same states as
    /// Tools/Reference/ui_shots.js). Explicit: run with <c>-testFilter PlayShotTests</c> in a batch run with graphics.
    /// Output folder: env KF_SHOTS_DIR, else Logs/shots. Sizes: env KF_SIZES (default 1080x1920), e.g.
    /// "1080x1920,1080x2400,1536x2048" for 16:9, 20:9 and 4:3.
    /// </summary>
    [Explicit("Screenshots for the owner; run on demand.")]
    public class PlayShotTests
    {
        const string Scene = "Assets/Game/Scenes/Play.unity";
        const int Seed = 20261201;

        static string Dir
        {
            get
            {
                var d = System.Environment.GetEnvironmentVariable("KF_SHOTS_DIR");
                if (string.IsNullOrEmpty(d)) d = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "shots");
                Directory.CreateDirectory(d);
                return d;
            }
        }

        static IEnumerable<Vector2Int> Sizes()
        {
            var s = System.Environment.GetEnvironmentVariable("KF_SIZES");
            var file = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "shots", "sizes.txt");   // for runs inside an open Editor
            if (string.IsNullOrEmpty(s) && File.Exists(file)) s = File.ReadAllText(file).Trim();
            if (string.IsNullOrEmpty(s)) s = "1080x1920";
            foreach (var part in s.Split(','))
            {
                var wh = part.Split('x');
                yield return new Vector2Int(int.Parse(wh[0]), int.Parse(wh[1]));
            }
        }

        RenderTexture _rt;
        Camera _cam;
        string _saveDir;
        AppFlow _app;
        PlayController _play;

        static Progress Played()
        {
            var p = Progress.Fresh(Seed);
            p.SeenHowto = true; p.TutDone = true;
            int[] ms = { 21300, 38100, 45200, 52000 };
            for (int i = 0; i < 4; i++) { var k = Progress.KeyOf(i); p.Cleared.Add(k); p.Best[k] = ms[i]; p.First[k] = ms[i]; }
            p.Unlocked = 4;
            return p;
        }

        static Progress BatchDone()
        {
            var p = Progress.Fresh(Seed);
            p.SeenHowto = true; p.TutDone = true;
            for (int i = 0; i < 20; i++) { var k = Progress.KeyOf(i); p.Cleared.Add(k); p.Best[k] = p.First[k] = 30000 + i * 2500; }
            p.GiveUps["4"] = 1;
            p.Unlocked = 20;
            return p;
        }

        IEnumerator Open(Progress save, Vector2Int size, bool brokenMain = false)
        {
            _saveDir = Path.Combine(Path.GetTempPath(), "kf-shots-" + System.Guid.NewGuid().ToString("N"));
            var svc = new SaveService(_saveDir);
            svc.Load();
            if (save != null) { typeof(SaveService).GetProperty("Data").SetValue(svc, save); svc.Persist(); }
            if (brokenMain) { svc.Persist(); File.WriteAllText(Path.Combine(_saveDir, SaveService.FileName), "{broken"); }
            AppFlow.SaveFolderOverride = _saveDir;
            // env KF_STORE=1: store screenshots, without the dev fps counter
            PlayController.ShowFps = System.Environment.GetEnvironmentVariable("KF_STORE") != "1";
            yield return SceneManager.LoadSceneAsync(Scene, LoadSceneMode.Single);
            _app = Object.FindFirstObjectByType<AppFlow>();
            _play = _app.Play;
            _cam = _play.BoardCamera;
            _rt = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32);
            _cam.targetTexture = _rt;
            var canvas = _play.Canvas.rootCanvas;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _cam;
            canvas.planeDistance = 5;
            // batch runs have a 640x480 screen: the safe area and the wide-screen rule are set here for the texture size
            bool wide = size.x / (float)size.y > 1080f / 1920f + 0.001f;
            foreach (var f in canvas.GetComponentsInChildren<KraftForm.UI.SafeAreaFitter>(true))
            {
                f.enabled = false;
                var rt = (RectTransform)f.transform;
                rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 1); rt.offsetMin = rt.offsetMax = Vector2.zero;
                if (wide) { rt.anchorMin = new Vector2(0.5f, 0); rt.anchorMax = new Vector2(0.5f, 1); rt.sizeDelta = new Vector2(1080, 0); }
            }
            foreach (var f in canvas.GetComponentsInChildren<KraftForm.UI.ResponsiveScaler>(true)) f.enabled = false;
            canvas.GetComponent<CanvasScaler>().matchWidthOrHeight = wide ? 1 : 0;
            yield return null;
            yield return null;
        }

        IEnumerator Shot(string name, Vector2Int size)
        {
            yield return null;
            yield return null;
            var prev = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            var path = Path.Combine(Dir, "unity-" + name + "-" + size.x + "x" + size.y + ".png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Debug.Log("[Perf] shot " + path);
            Object.Destroy(tex);
        }

        [TearDown]
        public void Release()
        {
            if (_cam != null) _cam.targetTexture = null;
            if (_rt != null) { _rt.Release(); Object.Destroy(_rt); _rt = null; }
            AppFlow.SaveFolderOverride = null;
            PlayController.ShowFps = true;
            if (_saveDir != null && Directory.Exists(_saveDir)) Directory.Delete(_saveDir, true);
        }

        static IEnumerator Wait(float s) { float t = 0; while (t < s) { t += Time.unscaledDeltaTime; yield return null; } }

        [UnityTest]
        public IEnumerator Screens()
        {
            foreach (var size in Sizes())
            {
                yield return Open(Played(), size);
                yield return Shot("home", size);
                _app.Home.Howto.Button.onClick.Invoke();
                yield return Shot("howto", size);
                _app.ShowMap(3);
                yield return Wait(0.3f);
                yield return Shot("map", size);
                yield return Wait(1.3f);
                yield return Shot("map-fly", size);
                _app.Show(_app.Home);
                _app.Home.Settings.onClick.Invoke();
                yield return Wait(0.4f);
                yield return Shot("settings", size);
                _app.Settings.Reset.onClick.Invoke();
                yield return Wait(0.4f);
                yield return Shot("reset", size);
                Release();

                yield return Open(Played(), size);
                _app.StartLevel(4);
                foreach (var p in _play.Session.Level.Targets[0].Sol) _play.Session.Place(p.Pid, p.R, p.C);
                var q = _play.Session.Level.Targets[2].Sol[0];
                _play.Session.Place(q.Pid, q.R, q.C);
                _play.RefreshHud();
                yield return null;
                yield return Shot("play-chips", size);
                _play.Hud.Pause.onClick.Invoke();
                yield return Wait(0.4f);
                yield return Shot("pause", size);
                _app.Pause.B.Button.onClick.Invoke();
                yield return Wait(0.4f);
                yield return Shot("giveup-confirm", size);
                _app.ConfirmGiveUp.B.Button.onClick.Invoke();
                _app.Pause.C.Button.onClick.Invoke();
                yield return Wait(0.4f);
                yield return Shot("quit", size);
                Release();

                yield return Open(Played(), size);
                _app.StartLevel(4);
                _play.Session.StartClock();
                _play.Session.Tick(41300);
                foreach (var t in _play.Session.Level.Targets) foreach (var p in t.Sol) _play.Session.Place(p.Pid, p.R, p.C);
                _play.RefreshHud();
                float w = 0;
                while (!_app.Result.gameObject.activeSelf && w < 3) { w += Time.unscaledDeltaTime; yield return null; }
                yield return Wait(0.6f);
                yield return Shot("result", size);
                Release();

                var fresh = Progress.Fresh(Seed);
                fresh.SeenHowto = true;
                yield return Open(fresh, size);
                _app.Home.Play.Button.onClick.Invoke();
                yield return Wait(0.3f);
                using (var calls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"))
                {
                    yield return null; yield return null;
                    Debug.Log($"[Perf] whole frame draw calls on play: {calls.LastValue} (board {_play.View.Batch.CallsLastFrame})");
                }
                yield return Shot("tutorial", size);
                Release();

                yield return Open(BatchDone(), size);
                _app.Home.Play.Button.onClick.Invoke();
                yield return Shot("batch", size);
                Release();

                yield return Open(Played(), size, brokenMain: true);
                yield return Wait(0.4f);
                yield return Shot("save-restored", size);
                Release();
            }
        }

        /// <summary>A player past level 9 with the daily open and a streak ending at <paramref name="lastAgo"/> days ago.</summary>
        static Progress Streaker(int streak, int lastAgo, int best, int hints)
        {
            var p = Progress.Fresh(Seed);
            p.SeenHowto = true; p.TutDone = true; p.FreeHintUsed = true;
            for (int i = 0; i < 9; i++) { var k = Progress.KeyOf(i); p.Cleared.Add(k); p.Best[k] = p.First[k] = 40000; }
            p.Unlocked = 9;
            foreach (var f in Features.All) { p.Features.Add(f); p.Pointed.Add(f); }
            p.HintStartGiven = true;
            p.Hints = hints;
            var d = System.DateTime.Now.AddDays(-lastAgo);
            p.Daily.Last = Rules.DayKey(d.Year, d.Month, d.Day);
            p.Daily.Streak = streak; p.Daily.Best = best;
            if (lastAgo == 0) p.Best[Progress.DailyKeyOf(p.Daily.Last)] = 52300;
            return p;
        }

        /// <summary>The streak chip on Home and the streak popup: not played today, played, broken, the fan opening after a clear.</summary>
        [UnityTest]
        public IEnumerator Streak()
        {
            foreach (var size in Sizes())
            {
                yield return Open(Streaker(12, 1, 12, 4), size);
                yield return Shot("streak-home", size);
                _app.Home.StreakChip.Button.onClick.Invoke();
                yield return Wait(0.8f);
                yield return Shot("streak-not-played", size);
                Release();

                yield return Open(Streaker(4, 0, 9, 6), size);
                yield return Shot("streak-home-played", size);
                _app.Home.StreakChip.Button.onClick.Invoke();
                yield return Wait(0.8f);
                yield return Shot("streak-played", size);
                Release();

                yield return Open(Streaker(9, 3, 9, 2), size);
                yield return Shot("streak-home-zero", size);
                _app.Home.StreakChip.Button.onClick.Invoke();
                yield return Wait(0.8f);
                yield return Shot("streak-broken", size);
                Release();

                yield return Open(Streaker(6, 1, 6, 10), size);
                _app.SendMessage("StartDaily");
                yield return null;
                foreach (var t in _play.Session.Level.Targets) foreach (var p in t.Sol) _play.Session.Place(p.Pid, p.R, p.C);
                _play.RefreshHud();
                float w = 0;
                while (!_app.Streak.gameObject.activeSelf && w < 6) { w += Time.unscaledDeltaTime; yield return null; }
                yield return Wait(0.75f);
                yield return Shot("streak-fan-opening", size);
                yield return Wait(1.0f);
                yield return Shot("streak-reward-full", size);
                Release();

                yield return Open(Played(), size);   // level 5: before the daily (level 7)
                yield return Shot("streak-home-before-7", size);
                Release();
            }
        }

        /// <summary>English (owner 2026-12-09: Vietnamese is not the default): Home and the streak popup with English
        /// picked, and Home with no pick, which follows this machine's language.</summary>
        [UnityTest]
        public IEnumerator Language()
        {
            foreach (var size in Sizes())
            {
                var en = Streaker(12, 1, 12, 4);
                en.Settings.Lang = "en";
                yield return Open(en, size);
                yield return Shot("lang-en-home", size);
                _app.Home.StreakChip.Button.onClick.Invoke();
                yield return Wait(0.8f);
                yield return Shot("lang-en-streak-popup", size);
                Release();

                var none = Streaker(12, 1, 12, 4);
                none.Settings.Lang = "";
                yield return Open(none, size);
                yield return Shot("lang-nopick-" + GameLanguage.Current("") + "-home", size);
                Release();
            }
        }

        /// <summary>The text-free level-1 guide (steps 0, 1, 2) and the hint and daily unlock hands.</summary>
        [UnityTest]
        public IEnumerator GuideAndUnlocks()
        {
            foreach (var size in Sizes())
            {
                var fresh = Progress.Fresh(Seed);
                fresh.SeenHowto = true;
                yield return Open(fresh, size);
                _app.StartLevel(0);
                yield return Wait(1.0f);   // the hand half way
                yield return Shot("guide-step0", size);
                var sol0 = _play.Session.Level.Targets[0].Sol;
                _play.Session.Place(sol0[0].Pid, sol0[0].R, sol0[0].C);
                _play.RefreshHud();
                yield return Wait(0.5f);
                yield return Shot("guide-step1", size);
                for (int i = 1; i < sol0.Length; i++) _play.Session.Place(sol0[i].Pid, sol0[i].R, sol0[i].C);
                _play.RefreshHud();
                yield return Wait(0.3f);
                yield return Shot("guide-step2-fly", size);
                yield return Wait(1.4f);
                yield return Shot("guide-step2-hand", size);
                Release();

                var six = Played();
                six.Unlocked = 5;
                for (int i = 4; i < 5; i++) { var k = Progress.KeyOf(i); six.Cleared.Add(k); six.Best[k] = six.First[k] = 40000; }
                yield return Open(six, size);
                _app.StartLevel(5);
                yield return Wait(0.5f);
                yield return Shot("unlock-hint", size);
                Release();

                var seven = Played();
                seven.Unlocked = 6;
                for (int i = 4; i < 6; i++) { var k = Progress.KeyOf(i); seven.Cleared.Add(k); seven.Best[k] = seven.First[k] = 40000; }
                seven.Features.Add(Features.Hint); seven.Pointed.Add(Features.Hint);
                yield return Open(seven, size);
                yield return Wait(0.5f);
                yield return Shot("unlock-daily", size);
                Release();

                yield return Open(Played(), size);
                yield return Shot("home-level5", size);
                Release();
            }
        }

        /// <summary>The daily and its streak card from the start (2026-12-10): a new player's Home, then Home after level 1 with the hand.</summary>
        [UnityTest]
        public IEnumerator DailyFromStart()
        {
            foreach (var size in Sizes())
            {
                yield return Open(Progress.Fresh(Seed), size);
                yield return Wait(0.5f);
                yield return Shot("home-new-player", size);
                Release();

                var one = Progress.Fresh(Seed);
                one.SeenHowto = true; one.TutDone = true;
                var k = Progress.KeyOf(0); one.Cleared.Add(k); one.Best[k] = one.First[k] = 21300;
                one.Unlocked = 1;
                yield return Open(one, size);
                yield return Wait(0.5f);
                yield return Shot("home-after-level1", size);
                Release();
            }
        }
    }
}
