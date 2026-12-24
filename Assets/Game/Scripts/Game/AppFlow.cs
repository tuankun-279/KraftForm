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
        [Tooltip("The streak popup (fan of the week, 30-day cycle), opened from the streak chip on Home.")]
        public StreakPopup Streak;
        public ResultView Result;
        public Toast Toast;
        [Tooltip("Screen changes with triangle tiles (owner pick E, 2026-12-07). Empty: screens change at once.")]
        public ScreenTransition Transition;
        [Tooltip("The version line in Settings.")]
        public string VersionText = "KraftForm: Puzzle · Unity";

        public SaveService Save { get; private set; }
        public Progress P => Save.Data;

        readonly LevelGenerator _gen = new LevelGenerator();
        Action _howtoThen;
        double _resultAt = double.NaN;
        Action _resultNext;
        bool _making;
        /// <summary>A first daily clear today: Home opens the streak popup with the fan motion (hints earned, hints added).</summary>
        (int reward, int added)? _streakCelebrate;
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
            AppUpdates.InLevel = () => Play != null && Play.Active;   // a downloaded update never restarts the app mid-level
            KraftServices.Start(P);
            KraftServices.TuningChanged += OnTuningChanged;
        }

        void OnDestroy()
        {
            AppUpdates.InLevel = null;
            KraftServices.TuningChanged -= OnTuningChanged;
            AppLifecycle.WentToBackground -= OnAppBackground;
            AppLifecycle.CameBack -= OnAppForeground;
        }

        /// <summary>
        /// Remote Config changed the unlock levels or hint rules: a lowered level opens its feature now (one
        /// <c>feature_unlocked</c>); a raised one never locks what the player has. Home shows the result at once.
        /// </summary>
        void OnTuningChanged()
        {
            if (P == null) return;
            ApplyUnlocks();
            if (Home != null && Home.gameObject.activeInHierarchy) RenderHome();
        }

        /// <summary>The text-free guide runs on level 1 for a player who has not finished it, unless Remote Config turns it off.</summary>
        bool Guided(int num) => num == 0 && !P.TutDone && Tuning.Current.TutorialEnabled;

        void Start()
        {
            ApplyUnlocks();   // a save from before staged unlocks gets what it already passed (and its events) now
            SendPendingQuit();
            AppLifecycle.WentToBackground += OnAppBackground;
            AppLifecycle.CameBack += OnAppForeground;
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
            // the streak card opens the streak popup; its play button starts today's challenge
            Home.Daily.onClick.AddListener(() => { if (Home.DailyHand != null) Home.DailyHand.Hide(); OpenStreak(false); });
            if (Home.DailyPlay != null) Home.DailyPlay.onClick.AddListener(() => OpenDaily(Home.DailyPlay));
            if (Streak != null)
            {
                Streak.Close.onClick.AddListener(Streak.Hide);
                Streak.Backdrop.onClick.AddListener(Streak.Hide);
                Streak.CloseButton.Button.onClick.AddListener(Streak.Hide);
                Streak.PlayButton.Button.onClick.AddListener(() => OpenDaily(Streak.PlayButton.Button));
            }
            Home.Play.Button.onClick.AddListener(() => Go(Home.Play.Button, false, PlayNext));
            Home.Levels.Button.onClick.AddListener(() => Go(Home.Levels.Button, false, () => ShowMap(-1)));
            MapCtl.PlayLevel += i => { if (i < 0) Go(MapCtl.From, true, () => Show(Home)); else Go(MapCtl.From, false, () => StartLevel(i)); };
            MapCtl.PlayNext += () => Go(MapCtl.From, false, PlayNext);
            Home.Howto.Button.onClick.AddListener(() => Go(Home.Howto.Button, false, () => ShowHowto(null)));
            Howto.Back.onClick.AddListener(() => Go(Howto.Back, true, () => Show(Home)));
            Howto.Ok.Button.onClick.AddListener(() => Go(Howto.Ok.Button, _howtoThen == null, () =>
            {
                // the "How to play" screen; tutorial_complete is the level-1 guide's own event (PlayController)
                KraftTrack.Log("howto_done");
                var f = _howtoThen; _howtoThen = null;
                if (f != null) f(); else Show(Home);
            }));

            Play.PauseRequested += () => Pause.Open(Play.Hud.Pause.transform as RectTransform);
            Play.Finished += OnFinished;
            Play.TutorialEnded += () => { P.TutDone = true; P.SeenHowto = true; Save.Persist(); };
            Play.FreeHintUsed += () => { P.FreeHintUsed = true; Save.Persist(); };
            Play.HintsChanged += () => Save.Persist();
            Pause.A.Button.onClick.AddListener(() => { Pause.Close(); Play.ResumePlay(); });
            Pause.B.Button.onClick.AddListener(() => ConfirmGiveUp.Open(Rt(Pause.B.Button)));
            ConfirmGiveUp.A.Button.onClick.AddListener(GiveUp);
            ConfirmGiveUp.B.Button.onClick.AddListener(ConfirmGiveUp.Close);   // back to the pause card
            Pause.C.Button.onClick.AddListener(() =>
            {
                // the clock has started: ask first, because the run in progress is thrown away
                if (Play.Session.Started && !Play.Session.Finished) Quit.Open(Rt(Pause.C.Button)); else QuitToHome(Pause.C.Button);
            });
            Quit.A.Button.onClick.AddListener(() => QuitToHome(Quit.A.Button));
            Quit.B.Button.onClick.AddListener(() => { Quit.Close(); Pause.Close(); Play.ResumePlay(); });
            SaveNotice.A.Button.onClick.AddListener(SaveNotice.Close);

            Settings.Close.onClick.AddListener(() => CloseSettings(true));
            Settings.Backdrop.onClick.AddListener(() => CloseSettings(true));
            Settings.SoundOn.Button.onClick.AddListener(() => SetSetting(ref P.Settings.Sound, "on"));
            Settings.SoundOff.Button.onClick.AddListener(() => SetSetting(ref P.Settings.Sound, "off"));
            Settings.MusicOn.Button.onClick.AddListener(() => SetSetting(ref P.Settings.Music, "on"));
            Settings.MusicOff.Button.onClick.AddListener(() => SetSetting(ref P.Settings.Music, "off"));
            Settings.VibrateOn.Button.onClick.AddListener(() => SetSetting(ref P.Settings.Vibrate, "on"));
            Settings.VibrateOff.Button.onClick.AddListener(() => SetSetting(ref P.Settings.Vibrate, "off"));
            Settings.LangVi.Button.onClick.AddListener(() => SetSetting(ref P.Settings.Lang, "vi"));
            Settings.LangEn.Button.onClick.AddListener(() => SetSetting(ref P.Settings.Lang, "en"));
            Settings.Reset.onClick.AddListener(() => ResetConfirm.Open(Rt(Settings.Reset)));
            Settings.Privacy.onClick.AddListener(() => Consent.ShowPrivacyOptions());
            Settings.VersionTap.onClick.AddListener(VersionTapped);
            ResetConfirm.A.Button.onClick.AddListener(() => Go(ResetConfirm.A.Button, true, () => { Save.ResetProgress(); Show(Home); }));
            ResetConfirm.B.Button.onClick.AddListener(ResetConfirm.Close);

            Result.Tap.onClick.AddListener(() => _resultNext?.Invoke());
        }

        // ---------- screens ----------

        static RectTransform Rt(Component c) => c != null ? c.transform as RectTransform : null;

        /// <summary>
        /// Change screens with the triangle tiles from the centre of <paramref name="from"/> (forward: the old screen's
        /// tiles flip away; back: the new screen's tiles flip in). Ignored while a transition runs.
        /// </summary>
        bool Go(Component from, bool back, Action swap)
        {
            if (Transition == null) { swap(); return true; }
            return Transition.Run(Rt(from), back, swap);
        }

        bool Go(Vector2 screenFrom, bool back, Action swap)
        {
            if (Transition == null) { swap(); return true; }
            return Transition.Run(screenFrom, back, swap);
        }

        /// <summary>show(id): one screen, every popup closed (at once: a screen change covers them).</summary>
        public void Show(UIScreen screen)
        {
            Toast.Hide();
            Toast.PlaceAt(float.NaN);
            Pause.CloseNow(); ConfirmGiveUp.CloseNow(); Quit.CloseNow(); ResetConfirm.CloseNow();
            CloseSettings(false);
            if (Streak != null) Streak.HideNow();
            Result.CloseNow();
            _resultNext = null;
            if (screen != Play.Hud) Play.Deactivate();
            if (screen != Home && Home.DailyHand != null) Home.DailyHand.Hide();   // the unlock hand shows once
            foreach (var s in Root.Screens) if (s != null && s != screen) s.Hide();
            screen.Show();
            if (screen == Home) RenderHome();
        }

        /// <summary>show("levels") + renderLevels(flyFrom); <paramref name="justCleared"/> is the level cleared right before (Replay works on this visit only).</summary>
        public void ShowMap(int flyFrom, int justCleared = -1)
        {
            Show(Map);
            Canvas.ForceUpdateCanvases();
            MapCtl.Open(P, flyFrom, justCleared);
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
            Home.Play.Label.text = P.PendingBatch ? Loc.T(KraftText.Upcoming) : Loc.F(KraftText.PlayN, n + 1);
            int dk = TodayKey();
            bool doneToday = P.Daily.Last == dk;
            Home.DailyState.text = doneToday && P.Best.TryGetValue(Progress.DailyKeyOf(dk), out int ms)
                ? Loc.F(KraftText.DailyDone, PlayController.Format(ms)) : Loc.T(KraftText.DailyNew);
            if (Home.DailyGo != null) Home.DailyGo.SetActive(!doneToday);
            if (Home.DailyDoneMark != null) Home.DailyDoneMark.SetActive(doneToday);
            var tagRole = Home.DailyTag.GetComponent<ThemeRole>();
            if (tagRole != null) { tagRole.Role = doneToday ? UiRole.PositiveText : UiRole.TextMuted; tagRole.Apply(); }
            // the daily card and its streak open at feature_daily_level (default 1: from the start), with a hand
            // pointing at it once; never on a new player's first Home, where level 1 comes first
            bool daily = P.Has(Features.Daily);
            Home.Daily.gameObject.SetActive(daily);
            if (Home.StreakChip != null)
            {
                Home.StreakChip.gameObject.SetActive(daily);
                if (daily) Home.StreakChip.Render(StreakNow());
            }
            if (Home.DailyHand == null) return;
            if (!daily) Home.DailyHand.Hide();
            else if (P.NeedsPointer(Features.Daily) && P.ReachedLevel > 1)
            {
                P.MarkPointed(Features.Daily);
                Save.Persist();
                Home.DailyHand.Show();
                Sfx.Play(Sfx.Cue.FeatureUnlock);
            }
        }

        /// <summary>The streak fan and cycle for today.</summary>
        StreakCalendar.View StreakNow() => StreakCalendar.Build(DateTime.Now, P.Daily.Last, P.Daily.Streak, P.Daily.Best);

        /// <summary>The daily challenge, from its card or the streak popup (the how-to first if it was never seen).</summary>
        void OpenDaily(Component from) => Go(from, false, () =>
        {
            if (Home.DailyHand != null) Home.DailyHand.Hide();
            if (!P.SeenHowto) { P.SeenHowto = true; Save.Persist(); ShowHowto(StartDaily); return; }
            StartDaily();
        });

        /// <summary>
        /// The streak popup from the chip. <paramref name="celebrate"/>: right after today's first daily clear, the
        /// fan opens and the reward of that clear shows.
        /// </summary>
        public void OpenStreak(bool celebrate)
        {
            if (Streak == null) return;
            var c = celebrate ? _streakCelebrate : null;
            _streakCelebrate = null;
            Streak.Render(StreakNow(), P.Hints, Tuning.Current.HintMax, c?.reward ?? 0, c?.added ?? 0);
            Streak.Open(Home.StreakChip != null && Home.StreakChip.isActiveAndEnabled ? Rt(Home.StreakChip) : null, c.HasValue);
            KraftTrack.Log("streak_open", ("streak", P.Daily.Streak), ("from", celebrate ? "clear" : "card"));   // the Home streak card (2026-12-09)
        }

        /// <summary>Open the features the player has reached; one <c>feature_unlocked</c> each, kept in the save.</summary>
        void ApplyUnlocks()
        {
            var opened = P.CheckUnlocks();
            bool startBefore = P.HintStartGiven;
            int start = HintWallet.GiveStart(P);   // once: on the unlock, or now for a save already past it
            if (opened.Count == 0 && P.HintStartGiven == startBefore) return;
            foreach (var f in opened) KraftTrack.Log("feature_unlocked", ("feature", f), ("level", P.ReachedLevel));
            if (P.HintStartGiven != startBefore) LogHintGrant(HintWallet.Source.Start, start);
            Save.Persist();
        }

        /// <summary><c>reward_granted</c>: hints added to the wallet and from where (<c>amount</c> can be 0 when the box was full).</summary>
        void LogHintGrant(HintWallet.Source source, int amount) =>
            KraftTrack.Log("reward_granted", ("source", HintWallet.NameOf(source)), ("amount", amount), ("total", P.Hints));

        /// <summary>The hint button and its free first use follow the save; the hand points at it once.</summary>
        void PrepareHint()
        {
            Play.HintUnlocked = P.Has(Features.Hint);
            Play.NextHintFree = !P.FreeHintUsed && Tuning.Current.HintFirstFree;
            Play.Wallet = P;
        }

        void PointAtHintOnce()
        {
            if (!P.NeedsPointer(Features.Hint) || Play.TutorialStep >= 0) return;
            P.MarkPointed(Features.Hint);
            Save.Persist();
            Play.PointAtHint();
            Sfx.Play(Sfx.Cue.FeatureUnlock);
        }

        // ---------- levels ----------

        void PlayNext()
        {
            if (P.PendingBatch) { OpenBatch(P.Batches.Count - 1); return; }
            int next = P.NextPlayable();
            if (!P.SeenHowto && !Guided(next)) { P.SeenHowto = true; Save.Persist(); ShowHowto(() => StartLevel(next)); return; }
            StartLevel(next);
        }

        public void StartLevel(int num)
        {
            if (P.OpenLevel(num)) Save.Persist();   // its tier is fixed from here on
            var lv = _gen.GenerateAt(P.Seed, num, P.TierOf(num), P.FirstBatch);
            Show(Play.Hud);
            PrepareHint();
            Play.Begin(lv, Guided(num));
            TrackStart(lv);
            PointAtHintOnce();
        }

        void TrackStart(Level lv)
        {
            KraftTrack.Log("level_start", ("replay", P.Cleared.Contains(lv.Key) ? 1 : 0));
            _attempt.Begin();
            ClearPendingQuit();
            CrashReports.SetLevel(lv.IsDaily ? "daily" : "level", lv.Num + 1);   // sent with any crash that follows
        }

        // ---------- level_quit: leaving, a long background stay, or a killed app (sent at the next launch) ----------

        readonly LevelAttempt _attempt = new LevelAttempt();
        const string PendingQuitKey = "kf.pendingQuit";

        static double WallSeconds => (DateTime.UtcNow - new DateTime(2020, 1, 1)).TotalSeconds;

        bool InLevel => Play != null && Play.Session != null && Play.Session.Level != null && KraftTrack.Current != null;

        void LogQuit() => KraftTrack.Log("level_quit", ("seconds", KraftTrack.Seconds(Play.Session.ElapsedMs)), ("moves", Play.Session.Moves));

        void OnAppBackground()
        {
            if (!InLevel || !_attempt.Background(WallSeconds, Play.Session.Finished, Play.Session.Moves)) return;
            var lv = Play.Session.Level;
            // kept in case the app is killed in the background: mode|level|batch|tier|seconds|moves
            PlayerPrefs.SetString(PendingQuitKey, string.Join("|", lv.IsDaily ? "daily" : "level", lv.Num + 1, lv.Batch + 1, lv.Tier,
                KraftTrack.Seconds(Play.Session.ElapsedMs).ToString(System.Globalization.CultureInfo.InvariantCulture), Play.Session.Moves));
            PlayerPrefs.Save();
        }

        void OnAppForeground()
        {
            bool quit = InLevel && _attempt.Foreground(WallSeconds, Play.Session.Finished, Play.Session.Moves);
            ClearPendingQuit();
            if (quit) LogQuit();
        }

        static void ClearPendingQuit()
        {
            if (!PlayerPrefs.HasKey(PendingQuitKey)) return;
            PlayerPrefs.DeleteKey(PendingQuitKey);
            PlayerPrefs.Save();
        }

        /// <summary>A quit kept by the last session (the app was killed in the background mid-level): send it now.</summary>
        static void SendPendingQuit()
        {
            string s = PlayerPrefs.GetString(PendingQuitKey, "");
            ClearPendingQuit();
            var f = s.Split('|');
            if (f.Length != 6) return;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            if (!int.TryParse(f[1], out int level) || !int.TryParse(f[2], out int batch) || !int.TryParse(f[3], out int tier)
                || !double.TryParse(f[4], System.Globalization.NumberStyles.Float, inv, out double seconds) || !int.TryParse(f[5], out int moves)) return;
            KraftTrack.Log("level_quit", ("mode", f[0]), ("level", level), ("batch", batch), ("tier", tier),
                ("seconds", seconds), ("moves", moves), ("killed", 1));
        }

        void StartDaily()
        {
            var lv = _gen.GenerateDaily(TodayKey());
            Show(Play.Hud);
            PrepareHint();
            Play.Begin(lv, false);
            TrackStart(lv);
            PointAtHintOnce();
        }

        void GiveUp()
        {
            var lv = Play.Session.Level;
            KraftTrack.Log("level_restart", ("seconds", KraftTrack.Seconds(Play.Session.ElapsedMs)), ("moves", Play.Session.Moves));
            _attempt.Close();   // a restart closes the attempt without a quit
            P.RecordGiveUp(lv);
            Save.Persist();
            ConfirmGiveUp.Close();
            Pause.Close();
            PrepareHint();
            Play.Begin(lv, false);
            TrackStart(lv);
        }

        void QuitToHome(Component from) => Go(from, true, QuitToHomeNow);

        void QuitToHomeNow()
        {
            // at least one move, once per attempt, never after a win (studio player-tracking rules)
            if (_attempt.Leave(Play.Session.Finished, Play.Session.Moves)) LogQuit();
            ClearPendingQuit();
            KraftTrack.Current = null;
            Show(Home);
        }

        // ---------- result ----------

        void OnFinished()
        {
            var s = Play.Session;
            var lv = s.Level;
            bool first = !P.Cleared.Contains(lv.Key);
            // expert: cleared with no hint (the standard level_complete parameter); seconds like the other level events
            KraftTrack.Log("level_complete", ("seconds", KraftTrack.Seconds(s.FinalMs)), ("moves", s.Moves), ("hints", s.Hints),
                ("expert", s.Hints == 0 ? 1 : 0), ("first", first ? 1 : 0));
            _attempt.Close();
            ClearPendingQuit();
            int lastDaily = P.Daily.Last;
            var r = P.RecordClear(lv, s.FinalMs, TodayKey(), YesterdayKey());
            _streakCelebrate = lv.IsDaily && P.Daily.Last != lastDaily ? (r.StreakWeekHints + r.StreakMonthHints, r.StreakHintsAdded) : ((int, int)?)null;
            if (lv.IsDaily) KraftTrack.Log("daily_complete", ("streak", P.Daily.Streak));
            if (r.Check.Ran)
                KraftTrack.Log("difficulty_check", ("level", r.Check.Level), ("delta", r.Check.Delta), ("offset", r.Check.Offset),
                    ("tier_next", r.Check.TierNext), ("ratio", Math.Round(r.Check.Ratio, 2)), ("give_ups", r.Check.GiveUps));
            if (r.StreakReward)
            {
                int weekAdded = Math.Min(r.StreakWeekHints, r.StreakHintsAdded);
                if (r.StreakWeekHints > 0) LogHintGrant(HintWallet.Source.StreakWeek, weekAdded);
                if (r.StreakMonthHints > 0) LogHintGrant(HintWallet.Source.StreakMonth, r.StreakHintsAdded - weekAdded);
            }
            Save.Persist();
            ApplyUnlocks();
            Sfx.Play(lv.IsDaily ? Sfx.Cue.DailyDone : Sfx.Cue.Win);
            if (r.ShowNewBest) StartCoroutine(PlayLater(Sfx.Cue.Record, RecordDelay));   // after the jingle, with the badge
            ShowResult(lv, r);
        }

        const float RecordDelay = 0.7f;

        static System.Collections.IEnumerator PlayLater(Sfx.Cue cue, float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            Sfx.Play(cue);
        }

        /// <summary>celebrate(): stars, a cheer, the time, splits; tap or 1.9 s goes on.</summary>
        void ShowResult(Level lv, Progress.ClearResult r)
        {
            int rate = Progress.Rate(r.Ms, lv.Tier);
            KraftTrack.Log("clear_popup", ("rate", rate));
            Result.Word.text = Loc.T(KraftText.Rates[rate]);
            var lines = KraftText.Cheers[rate];
            Result.Sub.text = Loc.T(lines[UnityEngine.Random.Range(0, lines.Length)]);
            // a daily clear on a streak reward day says what it earned (or that the hint box is full) instead of the cheer
            if (lv.IsDaily && r.StreakReward)
                Result.Sub.text = r.StreakHintsAdded > 0 ? Loc.F(KraftText.StreakHints, P.Daily.Streak, KraftText.Hints(r.StreakHintsAdded))
                    : Loc.F(KraftText.StreakHintsFull, P.Daily.Streak, Tuning.Current.HintMax);
            Result.Time.text = PlayController.Format(r.Ms);
            Result.BestBadge.SetActive(r.ShowNewBest);
            var s = Play.Session;
            string splits = PlayController.Glyph(0) + " " + PlayController.Format(s.Split[0]) + " · " + PlayController.Glyph(1) + " " + PlayController.Format(s.Split[1])
                + " · " + PlayController.Glyph(2) + " " + PlayController.Format(s.Split[2]);
            if (lv.IsDaily) splits += " · " + Loc.T(KraftText.Streak) + " " + P.Daily.Streak;
            Result.Splits.text = splits;
            int lit = Math.Max(1, rate);
            for (int i = 0; i < 3; i++) Result.StarsOn[i].gameObject.SetActive(i < lit);
            _resultAt = Time.unscaledTimeAsDouble;
            Result.Play(UiPoints.CentreOnScreen(Play.Hud.Stage));   // the popup and the burst start at the board's centre
            _resultNext = () =>
            {
                if (Transition != null && Transition.Busy) return;
                _resultNext = null;
                // Result -> next screen is a back transition from the screen's centre; the crane flies only after it
                if (lv.IsDaily)   // never an ad after the daily; the first clear of the day opens the streak fan on Home
                {
                    Go(UiPoints.ScreenCentre, true, () => { Show(Home); if (_streakCelebrate.HasValue && P.Has(Features.Daily)) OpenStreak(true); });
                    return;
                }
                Action next = () => Go(UiPoints.ScreenCentre, true, () =>
                {
                    if (r.EndOfBatch) { OpenBatch(P.BatchOf(lv.Num)); return; }
                    ShowMap(r.FirstClear ? lv.Num : -1, lv.Num);   // the crane flies from the level just cleared; Replay works on this visit only
                });
                if (r.FirstClear && AdAfterClear(lv.Num, next)) return;
                next();
            };
        }

        const string BetweenLevels = "between_levels";

        /// <summary>
        /// Ads.afterClear(): only after a first clear of a numbered level (never after the daily, a give-up or a
        /// replay). Sends <c>ad_interstitial</c> when an ad shows and <c>ad_interstitial_skipped</c> when one was due
        /// but did not show. True when the ad is showing (it runs <paramref name="next"/> when closed).
        /// </summary>
        bool AdAfterClear(int num, Action next)
        {
            var pace = KraftServices.Pacing;
            int level = num + 1;
            var d = pace.OnEligibleEnd(level, Time.realtimeSinceStartupAsDouble, UnityEngine.Random.value);
            if (P.Ads == null) P.Ads = new AdsInfo();
            P.Ads.Left = pace.Left;
            Save.Persist();
            if (!d.Due) return false;
            if (!d.Show) { KraftTrack.Log("ad_interstitial_skipped", ("level", level), ("reason", d.ReasonName)); return false; }
            string failed = InterstitialAds.Show(BetweenLevels, next);
            if (failed != null) { KraftTrack.Log("ad_interstitial_skipped", ("level", level), ("reason", failed)); return true; }
            KraftTrack.Log("ad_interstitial", ("placement", BetweenLevels), ("level", level), ("gap_s", d.GapSeconds));
            return true;
        }

        void Update()
        {
            KraftServices.Tick();
            if (_resultNext != null && Time.unscaledTimeAsDouble - _resultAt >= 1.9) _resultNext();
            if (_making) MakeStep();
        }

        // ---------- batch ----------

        BatchVerdict _verdict;

        /// <summary>openBatch(b): the batch summary and the button that makes the next 20 levels (every batch after the first has 20).</summary>
        void OpenBatch(int b)
        {
            _verdict = P.Judge(b);
            _makeBatch = b;
            KraftTrack.Log("batch_complete", ("batch", b + 1), ("next_base", _verdict.Next), ("delta", _verdict.Delta), ("give_ups", _verdict.GiveUps));
            Sfx.Play(Sfx.Cue.BatchDone);
            Batch.Title.text = Loc.F(KraftText.BatchDone, b + 1);
            Batch.TotalValue.text = PlayController.Format(_verdict.Total);
            Batch.MedianValue.text = PlayController.Format(_verdict.Median);
            Batch.GiveUpsValue.text = _verdict.GiveUps.ToString();
            Batch.Verdict.text = Loc.T(KraftText.NewBatchT);
            Batch.Why.text = Loc.T(KraftText.NewBatchWhy);
            Batch.Progress.SetActive(false);
            SetProgress(0);
            Batch.Go.Button.interactable = true;
            Batch.Go.Label.text = Loc.T(KraftText.Upcoming);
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
            int first = P.BatchStart(_makeBatch + 1);
            _gen.GenerateAt(P.Seed, first + _makeIndex, P.TierOf(first + _makeIndex), P.FirstBatch);
            _makeIndex++;
            SetProgress(_makeIndex / (float)Rules.Batch);
            Batch.Go.Label.text = Loc.F(KraftText.Making, _makeIndex);
            if (_makeIndex < Rules.Batch) return;
            _making = false;
            Batch.Go.Button.interactable = true;
            Batch.Go.Label.text = Loc.F(KraftText.StartN, first + 1);
            Batch.Go.Button.onClick.RemoveAllListeners();
            Batch.Go.Button.onClick.AddListener(() => Go(Batch.Go.Button, false, () => StartLevel(first)));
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
            if (Settings.Motion != null) Settings.Motion.Open(Rt(Home.Settings)); else Settings.gameObject.SetActive(true);
        }

        /// <summary>Close Settings (and the reset question over it), animated or at once.</summary>
        void CloseSettings(bool animate)
        {
            if (animate) ResetConfirm.Close(); else ResetConfirm.CloseNow();
            if (Settings.Motion == null) { Settings.gameObject.SetActive(false); return; }
            if (animate) { if (Settings.gameObject.activeSelf) Settings.Motion.Close(); }
            else Settings.Motion.CloseNow();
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

        /// <summary>
        /// Development builds and the Editor only: five taps on the version line switch the simulated Remote Config ads
        /// flag (kept from the reference for tests). Players never switch ads: that is Remote Config's job (2026-12-09).
        /// </summary>
        void VersionTapped()
        {
            if (!Debug.isDebugBuild) return;
            double t = Time.unscaledTimeAsDouble;
            if (t - _tapsAt > 1.5) _taps = 0;
            _tapsAt = t;
            if (++_taps < 5) return;
            _taps = 0;
            if (P.Ads == null) P.Ads = new AdsInfo();
            P.Ads.Rc = !P.Ads.Rc;
            P.Ads.Left = KraftServices.Pacing.Roll(UnityEngine.Random.value);
            KraftServices.Pacing.Left = P.Ads.Left;
            KraftServices.ApplyAdsSwitch(P);
            Save.Persist();
            Toast.Show(Loc.T(P.Ads.Rc ? KraftText.AdsOn : KraftText.AdsOff));
        }

        void RenderSettings()
        {
            Settings.Privacy.gameObject.SetActive(Consent.PrivacyOptionsRequired);
            Seg(Settings.SoundOn, P.Settings.Sound == "on"); Seg(Settings.SoundOff, P.Settings.Sound == "off");
            Seg(Settings.MusicOn, P.Settings.Music == "on"); Seg(Settings.MusicOff, P.Settings.Music == "off");
            Seg(Settings.VibrateOn, P.Settings.Vibrate == "on"); Seg(Settings.VibrateOff, P.Settings.Vibrate == "off");
            string lang = GameLanguage.Current(P.Settings.Lang);
            Seg(Settings.LangVi, lang == GameLanguage.Vietnamese); Seg(Settings.LangEn, lang == GameLanguage.English);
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

        /// <summary>applySettings(): language, sound, music and vibration.</summary>
        void ApplySettings()
        {
            Loc.Set(GameLanguage.Current(P.Settings.Lang) == GameLanguage.English ? Loc.English : GameLanguage.Vietnamese);
            Haptics.Enabled = P.Settings.Vibrate == "on";
            Sfx.On = P.Settings.Sound == "on";
            Music.On = P.Settings.Music == "on";   // its own switch (2026-12-10): the listener stays on for either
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
