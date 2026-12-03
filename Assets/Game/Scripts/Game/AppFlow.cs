using System;
using KraftForm.Core;
using KraftForm.UI;
using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>
    /// The app's screens and popups and the player's progress: the flow of the HTML5 reference v9.1 (show, renderHome,
    /// playNext, startDaily, finish/celebrate, giveUp, quitToHome, openBatch, settings, the save notice). Screens and
    /// popups are parts of the UI prefab; this class fills them and moves between them.
    /// Step 6 note: the level map (step 7) is not ported yet, so after a clear the app returns to Home.
    /// </summary>
    public sealed class AppFlow : MonoBehaviour
    {
        public UIRoot Root;
        public PlayController Play;
        public HomeView Home;
        public HowtoView Howto;
        public BatchView Batch;
        public MapView Map;
        public MapController MapCtl;
        public PopupView Pause, Quit, SaveNotice, ResetConfirm;
        [Tooltip("Give up this level? (owner decision 2026-12-03: give-up asks first; in v9.1 the confirm card existed but was never opened)")]
        public PopupView ConfirmGiveUp;
        public SettingsView Settings;
        public ResultView Result;
        public Toast Toast;
        [Tooltip("The version line in Settings.")]
        public string VersionText = "KraftForm: Puzzle · Unity";

        public SaveService Save { get; private set; }
        public Progress P => Save.Data;

        readonly LevelGenerator _gen = new LevelGenerator();
        Action _howtoThen;
        double _resultAt = double.NaN;
        Action _resultNext;
        bool _making;
        int _makeBatch, _makeIndex;

        public static int TodayKey() { var d = DateTime.Now; return Rules.DayKey(d.Year, d.Month, d.Day); }
        public static int YesterdayKey() { var d = DateTime.Now.AddDays(-1); return Rules.DayKey(d.Year, d.Month, d.Day); }

        /// <summary>Folder of the save file; tests point it at a temp folder before the scene starts.</summary>
        public static string SaveFolderOverride;

        void Awake()
        {
            KraftText.Register();
            Loc.Persist = false;   // the language lives in the save
            Save = new SaveService(SaveFolderOverride ?? Application.persistentDataPath);
            Save.Load();
            ApplySettings();
            Wire();
            KraftServices.Start(P);
        }

        void Start()
        {
            Show(Home);
            if (Save.LoadIssue != SaveService.Issue.None)
            {
                KraftTrack.Log("save_corrupt", ("restored", Save.LoadIssue == SaveService.Issue.Restored ? 1 : 0));
                OpenSaveNotice();
            }
        }

        void Wire()
        {
            Home.Settings.onClick.AddListener(OpenSettings);
            Home.Daily.onClick.AddListener(() =>
            {
                if (!P.SeenHowto) { P.SeenHowto = true; Save.Persist(); ShowHowto(StartDaily); return; }
                StartDaily();
            });
            Home.Play.Button.onClick.AddListener(PlayNext);
            Home.Levels.Button.onClick.AddListener(() => ShowMap(-1));
            MapCtl.PlayLevel += i => { if (i < 0) Show(Home); else StartLevel(i); };
            MapCtl.PlayNext += PlayNext;
            Home.Howto.Button.onClick.AddListener(() => ShowHowto(null));
            Howto.Back.onClick.AddListener(() => Show(Home));
            Howto.Ok.Button.onClick.AddListener(() => { KraftTrack.Log("tutorial_complete"); var f = _howtoThen; _howtoThen = null; if (f != null) f(); else Show(Home); });

            Play.PauseRequested += () => Pause.Open();
            Play.Finished += OnFinished;
            Play.TutorialEnded += () => { P.TutDone = true; P.SeenHowto = true; Save.Persist(); };
            Pause.A.Button.onClick.AddListener(() => { Pause.Close(); Play.ResumePlay(); });
            Pause.B.Button.onClick.AddListener(ConfirmGiveUp.Open);
            ConfirmGiveUp.A.Button.onClick.AddListener(GiveUp);
            ConfirmGiveUp.B.Button.onClick.AddListener(ConfirmGiveUp.Close);   // back to the pause card
            Pause.C.Button.onClick.AddListener(() =>
            {
                // the clock has started: ask first, because the run in progress is thrown away
                if (Play.Session.Started && !Play.Session.Finished) Quit.Open(); else QuitToHome();
            });
            Quit.A.Button.onClick.AddListener(QuitToHome);
            Quit.B.Button.onClick.AddListener(() => { Quit.Close(); Pause.Close(); Play.ResumePlay(); });
            SaveNotice.A.Button.onClick.AddListener(SaveNotice.Close);

            Settings.Close.onClick.AddListener(CloseSettings);
            Settings.Backdrop.onClick.AddListener(CloseSettings);
            Settings.SoundOn.Button.onClick.AddListener(() => SetSetting(ref P.Settings.Sound, "on"));
            Settings.SoundOff.Button.onClick.AddListener(() => SetSetting(ref P.Settings.Sound, "off"));
            Settings.VibrateOn.Button.onClick.AddListener(() => SetSetting(ref P.Settings.Vibrate, "on"));
            Settings.VibrateOff.Button.onClick.AddListener(() => SetSetting(ref P.Settings.Vibrate, "off"));
            Settings.LangVi.Button.onClick.AddListener(() => SetSetting(ref P.Settings.Lang, "vi"));
            Settings.LangEn.Button.onClick.AddListener(() => SetSetting(ref P.Settings.Lang, "en"));
            Settings.Reset.onClick.AddListener(ResetConfirm.Open);
            Settings.Privacy.onClick.AddListener(() => RewardedAds.ShowPrivacyOptions());
            Settings.VersionTap.onClick.AddListener(VersionTapped);
            ResetConfirm.A.Button.onClick.AddListener(() => { Save.ResetProgress(); ResetConfirm.Close(); CloseSettings(); Show(Home); });
            ResetConfirm.B.Button.onClick.AddListener(ResetConfirm.Close);

            Result.Tap.onClick.AddListener(() => _resultNext?.Invoke());
        }

        // ---------- screens ----------

        /// <summary>show(id): one screen, every popup closed.</summary>
        public void Show(UIScreen screen)
        {
            Toast.Hide();
            Toast.PlaceAt(float.NaN);
            Pause.Close(); ConfirmGiveUp.Close(); Quit.Close(); ResetConfirm.Close();
            CloseSettings();
            Result.gameObject.SetActive(false);
            _resultNext = null;
            if (screen != Play.Hud) Play.Deactivate();
            foreach (var s in Root.Screens) if (s != null && s != screen) s.Hide();
            screen.Show();
            if (screen == Home) RenderHome();
        }

        /// <summary>show("levels") + renderLevels(flyFrom).</summary>
        public void ShowMap(int flyFrom)
        {
            Show(Map);
            Canvas.ForceUpdateCanvases();
            MapCtl.Open(P, flyFrom);
        }

        void ShowHowto(Action then)
        {
            _howtoThen = then;
            Show(Howto);
        }

        /// <summary>renderHome().</summary>
        public void RenderHome()
        {
            int n = P.NextPlayable();
            Home.LevelValue.text = (n + 1).ToString();
            Home.BatchValue.text = P.Batches.Count.ToString();
            Home.ClearedValue.text = P.ClearedLevels().ToString();
            Home.Play.Label.text = P.PendingBatch ? Loc.T(KraftText.MakeBatch) : Loc.F(KraftText.PlayN, n + 1);
            int dk = TodayKey();
            bool doneToday = P.Daily.Last == dk;
            Home.DailyState.text = doneToday && P.Best.TryGetValue(Progress.DailyKeyOf(dk), out int ms)
                ? Loc.F(KraftText.DailyDone, PlayController.Format(ms)) : Loc.T(KraftText.DailyNew);
            Home.Streak.text = DailyStreak.Shown(P.Daily.Last, P.Daily.Streak, dk, YesterdayKey()).ToString();
            var tagRole = Home.DailyTag.GetComponent<ThemeRole>();
            if (tagRole != null) { tagRole.Role = doneToday ? UiRole.PositiveText : UiRole.TextMuted; tagRole.Apply(); }
        }

        // ---------- levels ----------

        void PlayNext()
        {
            if (P.PendingBatch) { OpenBatch(P.Batches.Count - 1); return; }
            int next = P.NextPlayable();
            if (!P.SeenHowto && !(next == 0 && !P.TutDone)) { P.SeenHowto = true; Save.Persist(); ShowHowto(() => StartLevel(next)); return; }
            StartLevel(next);
        }

        public void StartLevel(int num)
        {
            var lv = _gen.Generate(P.Seed, num, P.BaseOf);
            Show(Play.Hud);
            Play.Begin(lv, num == 0 && !P.TutDone);
            TrackStart(lv);
        }

        void TrackStart(Level lv) => KraftTrack.Log("level_start", ("replay", P.Cleared.Contains(lv.Key) ? 1 : 0));

        void StartDaily()
        {
            var lv = _gen.GenerateDaily(TodayKey());
            Show(Play.Hud);
            Play.Begin(lv, false);
            TrackStart(lv);
        }

        void GiveUp()
        {
            var lv = Play.Session.Level;
            KraftTrack.Log("level_restart", ("seconds", KraftTrack.Seconds(Play.Session.ElapsedMs)), ("moves", Play.Session.Moves));
            P.RecordGiveUp(lv);
            Save.Persist();
            ConfirmGiveUp.Close();
            Pause.Close();
            Play.Begin(lv, false);
            TrackStart(lv);
        }

        void QuitToHome()
        {
            if (!Play.Session.Finished) KraftTrack.Log("level_quit", ("seconds", KraftTrack.Seconds(Play.Session.ElapsedMs)), ("moves", Play.Session.Moves));
            KraftTrack.Current = null;
            Show(Home);
        }

        // ---------- result ----------

        void OnFinished()
        {
            var s = Play.Session;
            var lv = s.Level;
            bool first = !P.Cleared.Contains(lv.Key);
            KraftTrack.Log("level_complete", ("seconds", s.FinalMs / 1000.0), ("moves", s.Moves), ("hints", s.Hints), ("first", first ? 1 : 0));
            var r = P.RecordClear(lv, s.FinalMs, TodayKey(), YesterdayKey());
            if (lv.IsDaily) KraftTrack.Log("daily_complete", ("streak", P.Daily.Streak));
            Save.Persist();
            Sfx.Play(Sfx.Cue.Win);
            ShowResult(lv, r);
        }

        /// <summary>celebrate(): stars, a cheer, the time, splits; tap or 1.9 s goes on.</summary>
        void ShowResult(Level lv, Progress.ClearResult r)
        {
            int rate = Progress.Rate(r.Ms, lv.Tier);
            KraftTrack.Log("clear_popup", ("rate", rate));
            Result.Word.text = Loc.T(KraftText.Rates[rate]);
            var lines = KraftText.Cheers[rate];
            Result.Sub.text = Loc.T(lines[UnityEngine.Random.Range(0, lines.Length)]);
            Result.Time.text = PlayController.Format(r.Ms);
            Result.BestBadge.SetActive(r.ShowNewBest);
            var s = Play.Session;
            string splits = PlayController.Glyph(0) + " " + PlayController.Format(s.Split[0]) + " · " + PlayController.Glyph(1) + " " + PlayController.Format(s.Split[1])
                + " · " + PlayController.Glyph(2) + " " + PlayController.Format(s.Split[2]);
            if (lv.IsDaily) splits += " · " + Loc.T(KraftText.Streak) + " " + P.Daily.Streak;
            Result.Splits.text = splits;
            int lit = Math.Max(1, rate);
            for (int i = 0; i < 3; i++) Result.StarsOn[i].gameObject.SetActive(i < lit);
            Result.gameObject.SetActive(true);
            _resultAt = Time.unscaledTimeAsDouble;
            Result.Play();
            _resultNext = () =>
            {
                _resultNext = null;
                Result.gameObject.SetActive(false);
                if (lv.IsDaily) { Show(Home); return; }   // never an ad after the daily
                Action next = () =>
                {
                    if (r.EndOfBatch) { OpenBatch(lv.Num / Rules.Batch); return; }
                    ShowMap(r.FirstClear ? lv.Num : -1);   // the crane flies from the level just cleared
                };
                if (r.FirstClear && AdAfterClear(lv.Num)) { InterstitialAds.Show("between_levels", () => next()); return; }
                next();
            };
        }

        /// <summary>Ads.afterClear(): only after a first clear of a numbered level (never after the daily, a give-up or a replay).</summary>
        bool AdAfterClear(int num)
        {
            var pace = KraftServices.Pacing;
            if (!pace.Enabled) return false;
            bool show = pace.OnEligibleEnd(num + 1, Time.realtimeSinceStartupAsDouble, UnityEngine.Random.value);
            if (P.Ads == null) P.Ads = new AdsInfo();
            P.Ads.Left = pace.Left;
            Save.Persist();
            if (show) KraftTrack.Log("ad_interstitial_show", ("next_after", pace.Left), ("session_count", pace.ShownThisSession));
            return show;
        }

        void Update()
        {
            KraftServices.Tick();
            if (_resultNext != null && Time.unscaledTimeAsDouble - _resultAt >= 1.9) _resultNext();
            if (_making) MakeStep();
        }

        // ---------- batch ----------

        BatchVerdict _verdict;

        /// <summary>openBatch(b): the batch summary and the button that makes the next 20 levels.</summary>
        void OpenBatch(int b)
        {
            _verdict = P.Judge(b);
            _makeBatch = b;
            KraftTrack.Log("batch_complete", ("batch", b + 1), ("next_base", _verdict.Next), ("delta", _verdict.Delta), ("give_ups", _verdict.GiveUps));
            Batch.Title.text = Loc.F(KraftText.BatchDone, b + 1);
            Batch.TotalValue.text = PlayController.Format(_verdict.Total);
            Batch.MedianValue.text = PlayController.Format(_verdict.Median);
            Batch.GiveUpsValue.text = _verdict.GiveUps.ToString();
            Batch.Verdict.text = Loc.T(KraftText.NewBatchT);
            Batch.Why.text = Loc.T(KraftText.NewBatchWhy);
            Batch.Progress.SetActive(false);
            SetProgress(0);
            Batch.Go.Button.interactable = true;
            Batch.Go.Label.text = Loc.T(KraftText.MakeBatch);
            Batch.Go.Button.onClick.RemoveAllListeners();
            Batch.Go.Button.onClick.AddListener(MakeBatch);
            Show(Batch);
        }

        void MakeBatch()
        {
            P.AddBatchAfter(_makeBatch, _verdict.Next);
            Save.Persist();
            Batch.Go.Button.interactable = false;
            Batch.Progress.SetActive(true);
            _makeIndex = 0;
            _making = true;
        }

        /// <summary>One level per frame, like the reference's setTimeout steps, so the bar moves.</summary>
        void MakeStep()
        {
            int first = (_makeBatch + 1) * Rules.Batch;
            _gen.Generate(P.Seed, first + _makeIndex, P.BaseOf);
            _makeIndex++;
            SetProgress(_makeIndex / (float)Rules.Batch);
            Batch.Go.Label.text = Loc.F(KraftText.Making, _makeIndex);
            if (_makeIndex < Rules.Batch) return;
            _making = false;
            Batch.Go.Button.interactable = true;
            Batch.Go.Label.text = Loc.F(KraftText.StartN, first + 1);
            Batch.Go.Button.onClick.RemoveAllListeners();
            Batch.Go.Button.onClick.AddListener(() => StartLevel(first));
        }

        void SetProgress(float f)
        {
            var fill = Batch.ProgressFill;
            fill.anchorMax = new Vector2(Mathf.Clamp01(f), 1);
        }

        // ---------- settings ----------

        void OpenSettings()
        {
            RenderSettings();
            Settings.gameObject.SetActive(true);
        }

        void CloseSettings()
        {
            Settings.gameObject.SetActive(false);
            ResetConfirm.Close();
        }

        void SetSetting(ref string field, string value)
        {
            field = value;
            Save.Persist();
            ApplySettings();
            RenderSettings();
        }

        int _taps;
        double _tapsAt;

        /// <summary>Five taps on the version line switch the simulated Remote Config ads flag (kept from the reference for tests).</summary>
        void VersionTapped()
        {
            double t = Time.unscaledTimeAsDouble;
            if (t - _tapsAt > 1.5) _taps = 0;
            _tapsAt = t;
            if (++_taps < 5) return;
            _taps = 0;
            if (P.Ads == null) P.Ads = new AdsInfo();
            P.Ads.Rc = !P.Ads.Rc;
            P.Ads.Left = KraftServices.Pacing.Roll(UnityEngine.Random.value);
            KraftServices.Pacing.Left = P.Ads.Left;
            KraftServices.Pacing.Enabled = P.Ads.Rc || RemoteFlags.Bool("ads_enabled");
            Save.Persist();
            Toast.Show(Loc.T(P.Ads.Rc ? KraftText.AdsOn : KraftText.AdsOff));
        }

        void RenderSettings()
        {
            Settings.Privacy.gameObject.SetActive(RewardedAds.PrivacyOptionsRequired);
            Seg(Settings.SoundOn, P.Settings.Sound == "on"); Seg(Settings.SoundOff, P.Settings.Sound == "off");
            Seg(Settings.VibrateOn, P.Settings.Vibrate == "on"); Seg(Settings.VibrateOff, P.Settings.Vibrate == "off");
            Seg(Settings.LangVi, P.Settings.Lang == "vi"); Seg(Settings.LangEn, P.Settings.Lang == "en");
            Settings.Version.text = VersionText;
        }

        /// <summary>A segment button: accent when pressed, otherwise transparent on the fold strip.</summary>
        static void Seg(LabeledButton b, bool on)
        {
            var bg = b.Button.targetGraphic.GetComponent<ThemeRole>();
            if (bg != null) { bg.Role = on ? UiRole.Accent : UiRole.Transparent; bg.Apply(); }
            var tx = b.Label.GetComponent<ThemeRole>();
            if (tx != null) { tx.Role = on ? UiRole.OnAccent : UiRole.Text; tx.Apply(); }
        }

        /// <summary>applySettings(): language, sound and vibration.</summary>
        void ApplySettings()
        {
            Loc.Set(P.Settings.Lang == "en" ? Loc.English : "vi");
            Haptics.Enabled = P.Settings.Vibrate == "on";
            Sfx.On = P.Settings.Sound == "on";
            AudioListener.volume = P.Settings.Sound == "on" ? 1 : 0;
            if (Home != null && Home.isActiveAndEnabled) RenderHome();
        }

        void OpenSaveNotice()
        {
            bool restored = Save.LoadIssue == SaveService.Issue.Restored;
            SaveNotice.Title.text = Loc.T(restored ? KraftText.SaveRestoredT : KraftText.SaveResetT);
            SaveNotice.Note.text = Loc.T(restored ? KraftText.SaveRestoredN : KraftText.SaveResetN);
            SaveNotice.Open();
            Save.LoadIssue = SaveService.Issue.None;
        }
    }
}
