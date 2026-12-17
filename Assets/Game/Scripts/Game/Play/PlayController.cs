using System;
using KraftForm.Core;
using KraftForm.UI;
using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>
    /// Runs one level on the play screen: feeds pointer input and real time to the Core session, draws the board, fills
    /// the HUD (timer, chips, hint, guide ribbon). Port of the play parts of the HTML5 reference v9.1 (startLevel,
    /// loop, pause, hint, the level-1 guide, the feedback of place/checkTargets). The clock uses unscaled real time and
    /// stops while paused or in the background. The app flow (<see cref="AppFlow"/>) opens popups and screens.
    /// No allocation per frame while playing.
    /// </summary>
    public sealed class PlayController : MonoBehaviour
    {
        [Header("Look")]
        public GameTheme Theme;
        public Material BoardMaterial;
        public Camera BoardCamera;

        [Header("UI")]
        public Canvas Canvas;
        public PlayHud Hud;
        public Toast Toast;

        [Header("Level (used when the app flow does not start one)")]
        public int PlayerSeed = 20261201;
        [Tooltip("-1 = the tier the batch rules give; 0..5 forces a tier (testing).")]
        [Range(-1, 5)] public int ForceTier = -1;

        /// <summary>Real-time delay between the last silhouette and the result (the reference's 650 ms).</summary>
        public const double FinishDelayMs = 650;

        public LevelSession Session { get; } = new LevelSession();
        public BoardLayout Layout { get; } = new BoardLayout();
        public BoardInput Input { get; private set; }
        public BoardView View { get; private set; }
        public PointerFeed Pointers { get; private set; }
        public int Num => Session.Level != null ? Session.Level.Num : -1;
        /// <summary>Level-1 guide step (<see cref="TutorialGuide"/>): 0 = hand on the first piece, 1 = outline on the rest, 2 = pieces back and reuse; -1 = off.</summary>
        public int TutorialStep => _guide.Step;

        [Header("Staged unlocks (set by the app flow before Begin)")]
        [Tooltip("The hint button is shown (unlocked at level 6).")]
        public bool HintUnlocked = true;
        [Tooltip("The next hint has no time penalty (the player's first hint ever).")]
        public bool NextHintFree;

        /// <summary>The free first hint was used (the save marks it).</summary>
        public event Action FreeHintUsed;

        /// <summary>
        /// The player's hint wallet (set by the app flow; <see cref="HintWallet"/>). Null in a scene without the app flow:
        /// hints are then unlimited, as before the wallet.
        /// </summary>
        [NonSerialized] public Progress Wallet;
        /// <summary>The wallet changed (a hint used or an ad hint granted): the app saves.</summary>
        public event Action HintsChanged;
        bool _adBusy;
        int _shownHints = int.MinValue;

        /// <summary>The level is finished (after the short delay): the app shows the result.</summary>
        public event Action Finished;
        /// <summary>The player asked to pause, or the app went to the background: the app opens the pause popup.</summary>
        public event Action PauseRequested;
        /// <summary>The level-1 guide ended (the save marks it done).</summary>
        public event Action TutorialEnded;

        readonly LevelGenerator _gen = new LevelGenerator();
        readonly TutorialGuide _guide = new TutorialGuide();
        double _guideStepAt;
        readonly double[] _doneAt = new double[3];
        readonly Vector3[] _corners = new Vector3[4];
        readonly char[] _timer = new char[8];
        static readonly string[] ZoomTexts = BuildZoomTexts();
        Action<BoardInput.Outcome> _onOutcome;
        SnapTick _snapTick;
        double _hintT0, _finishedAt = double.NaN;
        int _lastTenth = int.MinValue;
        Rect _stage;
        float _k;
        int _zoomShown = -1;
        bool _finishSent, _active;

        /// <summary>A level is on the play screen (also while paused or showing its result).</summary>
        public bool Active => _active;

        static string[] BuildZoomTexts()
        {
            var a = new string[11];
            for (int i = 0; i <= 10; i++) a[i] = (1 + i / 10.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "x";
            return a;
        }

        double Now => Time.unscaledTimeAsDouble * 1000.0;

        void Awake()
        {
            KraftText.Register();
            Input = new BoardInput(Session, Layout);
            View = new BoardView(BoardMaterial, BoardCamera);
            Pointers = new PointerFeed(Input);
            _onOutcome = OnOutcome;
            if (Theme != null)
            {
                Themes.Set(Theme);
                View.SetPalette(Theme.Board);
                if (BoardCamera != null) BoardCamera.backgroundColor = Theme.CameraBackground;
            }
            Hud.Pause.onClick.AddListener(RequestPause);
            Hud.Hint.onClick.AddListener(UseHint);
        }

        void OnEnable()
        {
            PointerFeed.Enable();
            AppLifecycle.WentToBackground += OnBackground;
        }

        void OnDisable()
        {
            AppLifecycle.WentToBackground -= OnBackground;
        }

        void Start()
        {
            // a scene without the app flow (tests, the play scene on its own) starts level 1 by itself
            if (Session.Level == null && FindFirstObjectByType<AppFlow>() == null) StartNumbered(0);
        }

        /// <summary>Start numbered level <paramref name="num"/> (0-based) with the given batch bases (tests and the stand-alone scene).</summary>
        public void StartNumbered(int num, Func<int, int> batchBase = null, int seed = int.MinValue)
        {
            int s = seed == int.MinValue ? PlayerSeed : seed;
            Level lv;
            if (ForceTier >= 0)
            {
                lv = _gen.Build(Hash.Hash2(s, num), ForceTier);
                lv.Num = num; lv.Batch = Rules.BatchOf(num, Rules.FirstBatch); lv.Idx = num - Rules.BatchStart(lv.Batch, Rules.FirstBatch);
            }
            else lv = _gen.Generate(s, num, batchBase ?? (_ => 1), Rules.FirstBatch);
            Begin(lv, false);
        }

        /// <summary>startLevel(): a fresh run of <paramref name="lv"/>, clock at 0, zoom 1x, with the level-1 guide or not.</summary>
        public void Begin(Level lv, bool tutorial)
        {
            Session.Start(lv, tutorial);
            KraftTrack.Current = lv;
            Input.Reset();
            Pointers.Reset();
            View.Motion.Reset();
            Array.Clear(_doneAt, 0, 3);
            _finishedAt = double.NaN;
            _finishSent = false;
            _lastTenth = int.MinValue;
            _shownHints = int.MinValue;
            _stage = default;   // force a layout pass for the new tray
            _active = true;
            Hud.LevelLabel.text = lv.IsDaily ? Loc.T(KraftText.Daily) : Loc.T(KraftText.Level) + " " + (lv.Num + 1);
            Hud.HintLabel.text = HintLabel(NextHintFree);
            Hud.Hint.gameObject.SetActive(HintUnlocked);
            if (Hud.HintHand != null) Hud.HintHand.Hide();
            RenderChips();
            UpdateFrame();
            if (tutorial) { _guide.Begin(); _guideStepAt = Now; KraftTrack.Log("tutorial_begin"); LogStep(0, "shown"); }
            else _guide.Stop();
            if (!tutorial) ShowToast(KraftText.TapToStart);
        }

        /// <summary>Point the unlock hand at the hint button (once, when it unlocks); it goes when the hint is used.</summary>
        public void PointAtHint()
        {
            if (Hud.HintHand != null && HintUnlocked) Hud.HintHand.Show();
        }

        /// <summary>Stop drawing and reading input (another screen is up).</summary>
        public void Deactivate()
        {
            _active = false;
            Input.CancelDrag();
            View.Batch.Begin();
            View.Batch.End();
        }

        void Update() => Step();

        /// <summary>One frame of play: input, clock, board drawing and HUD. Public so tests can measure it.</summary>
        public void Step()
        {
            if (!_active || Session.Level == null) return;
            double now = Now;
            UpdateFrame();
            if (InputGate.Blocked)
            {
                // a screen or popup transition is running: no board input (and no stray drag after it)
                Pointers.Reset();
                if (Input.Drag != null) Input.CancelDrag();
            }
            else Pointers.Update(now, _onOutcome);
            bool lands = Input.PreviewSnap(out int snapR, out int snapC);
            if (_snapTick.Step(Input.Drag != null, lands, snapR, snapC, now)) Haptics.Play(Haptics.Kind.Tick);
            Session.Tick(Time.unscaledDeltaTime * 1000.0);
            if (Session.Finished && double.IsNaN(_finishedAt)) _finishedAt = now;
            if (!_finishSent && !double.IsNaN(_finishedAt) && now - _finishedAt >= FinishDelayMs)
            {
                _finishSent = true;
                Finished?.Invoke();
            }
            View.Draw(Session, Layout, Input, now, _doneAt, _hintT0, GuideFrame(now));
            UpdateTimer();
            UpdateHud();
            UpdateFps(now);
        }

        /// <summary>Follow the stage rectangle of the HUD prefab: lay out again when it changes (rotation, resize).</summary>
        void UpdateFrame()
        {
            if (BoardCamera != null)
            {
                float pw = BoardCamera.pixelWidth, ph = BoardCamera.pixelHeight;
                BoardCamera.orthographic = true;
                BoardCamera.orthographicSize = ph / 2;
                BoardCamera.transform.SetPositionAndRotation(new Vector3(pw / 2, ph / 2, -10), Quaternion.identity);
            }
            Hud.Stage.GetWorldCorners(_corners);
            var root = Canvas != null ? Canvas.rootCanvas : null;
            var uiCam = root != null && root.renderMode != RenderMode.ScreenSpaceOverlay ? root.worldCamera : null;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(uiCam, _corners[0]), b = RectTransformUtility.WorldToScreenPoint(uiCam, _corners[2]);
            var r = Rect.MinMaxRect(a.x, a.y, b.x, b.y);
            float k = (root != null ? root.scaleFactor : 1f) * (float)BoardLayout.CssPx;
            if (r == _stage && Mathf.Approximately(k, _k)) return;
            _stage = r; _k = k;
            Layout.Resize(r.width / k, r.height / k, Session.Pieces != null ? Session.Pieces.Length : 0);
            View.SetFrame(r.xMin, r.yMax, k);
            Pointers.StageScreen = r;
            Pointers.PxPerUnit = k;
            Hud.ZoomBadge.anchoredPosition = new Vector2((float)((Layout.Bx0 - Layout.Pad0 + 6) * BoardLayout.CssPx), (float)(-6 * BoardLayout.CssPx));
            PlaceToast();
        }

        /// <summary>On the play screen the toast sits on the seam between board and tray (placeToast()).</summary>
        void PlaceToast()
        {
            if (Toast == null || !Layout.Ready) return;
            var toastParent = (RectTransform)Toast.Rect.parent;
            Hud.Stage.GetWorldCorners(_corners);
            Vector3 stageTop = (_corners[1] + _corners[2]) / 2;
            Vector3 local = toastParent.InverseTransformPoint(stageTop);
            float parentTop = toastParent.rect.yMax;
            Toast.PlaceAt(local.y - parentTop - (float)((Layout.Ty - 6 - 16) * BoardLayout.CssPx));
        }

        void OnOutcome(BoardInput.Outcome o)
        {
            switch (o)
            {
                case BoardInput.Outcome.PickedFromTray:
                    Sfx.Play(Sfx.Cue.Pick);
                    break;
                case BoardInput.Outcome.SentBack:
                    Sfx.Play(Sfx.Cue.Back);
                    break;
                case BoardInput.Outcome.Returned:   // dropped where it does not fit
                    Sfx.Play(Sfx.Cue.Blocked);
                    break;
                case BoardInput.Outcome.TrayTap:
                    ShowToast(KraftText.DragHint);
                    Haptics.Play(Haptics.Kind.Tick);
                    break;
                case BoardInput.Outcome.Placed:
                case BoardInput.Outcome.Swapped:
                    if (o == BoardInput.Outcome.Swapped) ShowToast(KraftText.Swap);
                    Sfx.Play(o == BoardInput.Outcome.Swapped ? Sfx.Cue.Swap : Sfx.Cue.Place);
                    Haptics.Play(Haptics.Kind.Tick);
                    double now = Now;
                    for (int i = 0; i < Session.JustDone.Count; i++)
                    {
                        _doneAt[Session.JustDone[i]] = now;
                        ShowToast(KraftText.ShapeDone);
                        Sfx.Play(Sfx.Cue.Shape);
                        KraftTrack.Log("shape_complete", ("shape", Session.JustDone[i]), ("seconds", KraftTrack.Seconds(Session.ElapsedMs)));
                        Haptics.Play(Session.Finished ? Haptics.Kind.Success : Haptics.Kind.Tap);
                    }
                    if (Session.JustDone.Count > 0) RenderChips();
                    if (_guide.Active) StepGuide(now);
                    break;
            }
        }

        /// <summary>The hint button text for the Remote Config penalty: "Hint (free)", "Hint (+N s)", or "Hint" when it costs nothing.</summary>
        static string HintLabel(bool free)
        {
            int penalty = Tuning.Current.HintPenaltySeconds;
            if (penalty <= 0) return Loc.T(KraftText.HintPlain);
            return free ? Loc.T(KraftText.HintFree) : Loc.F(KraftText.HintPlus, penalty);
        }

        void UseHint()
        {
            if (!HintUnlocked || _adBusy) return;
            var can = Session.CanHint();
            if (can == LevelSession.HintResult.Wait)
            {
                ShowToast(KraftText.HintWait);
                Haptics.Play(Haptics.Kind.Blocked);
                Sfx.Play(Sfx.Cue.Blocked);
                return;
            }
            if (can != LevelSession.HintResult.Shown) return;
            if (Wallet != null && Wallet.Hints <= 0)
            {
                // none left: a rewarded ad gives one, used at once (Circuit Cube's flow); at most hint_ad_per_level per attempt
                if (!HintWallet.CanWatchAd(Wallet, Session.AdHints))
                {
                    ShowToast(KraftText.NoHints);
                    Haptics.Play(Haptics.Kind.Blocked);
                    Sfx.Play(Sfx.Cue.Blocked);
                    return;
                }
                _adBusy = true;
                RewardedAds.Show(AdsConfig.HintPlacement, () =>
                {
                    _adBusy = false;
                    Session.AdHints++;
                    int g = HintWallet.Grant(Wallet, 1);
                    Sfx.Play(Sfx.Cue.HintReward);
                    KraftTrack.Log("reward_granted", ("source", HintWallet.NameOf(HintWallet.Source.Ad)), ("amount", g), ("total", Wallet.Hints));
                    HintsChanged?.Invoke();
                    GiveHint();
                }, () => { _adBusy = false; });
                return;
            }
            GiveHint();
        }

        /// <summary>Show one hint and take it from the wallet.</summary>
        void GiveHint()
        {
            bool free = NextHintFree;
            switch (Session.UseHint(free))
            {
                case LevelSession.HintResult.Wait:
                    ShowToast(KraftText.HintWait);
                    Haptics.Play(Haptics.Kind.Blocked);
                    break;
                case LevelSession.HintResult.Shown:
                    _hintT0 = Now;
                    if (Wallet != null) HintWallet.Spend(Wallet);
                    int penalty = Tuning.Current.HintPenaltySeconds;
                    if (!free && penalty > 0 && Toast != null) Toast.Show(Loc.F(KraftText.HintUsedPlus, penalty));
                    Sfx.Play(Sfx.Cue.Hint);
                    KraftTrack.Log("hint_used", ("shape", Session.Hint.Value.Target), ("free", free ? 1 : 0), ("left", Wallet != null ? Wallet.Hints : -1));
                    if (Wallet != null) HintsChanged?.Invoke();
                    if (Hud.HintHand != null) Hud.HintHand.Hide();
                    if (free)
                    {
                        NextHintFree = false;
                        Hud.HintLabel.text = HintLabel(false);
                        FreeHintUsed?.Invoke();
                    }
                    break;
            }
        }

        // ---------- level 1 guide: no text (studio FTUE rules, 2026-12-08) ----------

        /// <summary>How long the pieces of the finished shape take to fly back to the tray at step 2.</summary>
        public const double GuideFlyMs = 650;

        /// <summary>The guide's picture for this frame (nothing while a piece is dragged).</summary>
        BoardView.Guide GuideFrame(double now)
        {
            if (!_guide.Active || Input.Drag != null) return default;
            var t = _guide.Target(Session);
            if (t == null) return default;
            return new BoardView.Guide
            {
                On = true, Step = _guide.Step, Target = t.Value, StepAtMs = _guideStepAt, FlyMs = GuideFlyMs,
                Returned = Session.Level.Targets[0].Sol,
            };
        }

        void StepGuide(double now)
        {
            int before = _guide.Step;
            bool ended = _guide.OnPlaced(Session);
            for (int i = 0; i < _guide.JustDone.Count; i++) LogStep(_guide.JustDone[i], "done");
            if (_guide.Step != before)
            {
                _guideStepAt = now;
                if (_guide.Active) LogStep(_guide.Step, "shown");
            }
            if (ended) EndTutorial();
        }

        /// <summary>
        /// <c>tutorial_step</c> with the studio's (step, action) pair: step is a string ("guide0".."guide2") and action
        /// "shown" or "done", so the tutorial funnel query reads it unchanged.
        /// </summary>
        public static (string key, object value)[] StepParams(int step, string action) =>
            new (string, object)[] { ("step", "guide" + step), ("action", action) };

        static void LogStep(int step, string action) => KraftTrack.Log("tutorial_step", StepParams(step, action));

        void EndTutorial()
        {
            _guide.Stop();
            Session.Tutorial = false;   // the clock starts at the next piece touch
            ShowToast(KraftText.TapToStart);
            KraftTrack.Log("tutorial_complete", ("guided", 1));
            TutorialEnded?.Invoke();
        }

        // ---------- pause ----------

        void RequestPause()
        {
            if (!Pause()) return;
            PauseRequested?.Invoke();
        }

        void OnBackground()
        {
            if (_active) RequestPause();
        }

        /// <summary>Stop the clock (the pause popup covers the board). False when there is nothing to pause.</summary>
        public bool Pause()
        {
            if (!_active || Session.Level == null || Session.Finished || Session.Paused) return false;
            Session.Pause();
            Input.CancelDrag();
            return true;
        }

        public void ResumePlay() => Session.Resume();

        // ---------- HUD ----------

        void ShowToast(string key)
        {
            if (Toast != null) Toast.Show(Loc.T(key));
        }

        /// <summary>renderChips(): each silhouette's glyph, name and either its piece count or its finish time.</summary>
        void RenderChips()
        {
            var lv = Session.Level;
            for (int ti = 0; ti < 3; ti++)
            {
                bool done = Session.Done[ti];
                Hud.ChipName[ti].text = Glyph(ti) + " " + Loc.T(KraftText.ShapeNames[ti]);
                if (Hud.ChipCheck[ti] != null) Hud.ChipCheck[ti].SetActive(done);
                Hud.ChipSub[ti].text = done ? Format(Session.Split[ti]) : Loc.F(KraftText.Pieces, lv.Targets[ti].Sol.Length);
                Hud.ChipDone[ti].SetActive(done);
            }
        }

        /// <summary>Re-render the chips and the guide after the session changed outside the input (tests, tools).</summary>
        public void RefreshHud() { RenderChips(); if (_guide.Active) StepGuide(Now); }

        /// <summary>GLYPH_CH: circle, triangle, square (each silhouette has its own glyph, so it never depends on colour alone).</summary>
        public static string Glyph(int ti) => ti == 0 ? "●" : ti == 1 ? "▲" : "■";

        void UpdateHud()
        {
            bool hintOn = !Session.Finished && !Session.Paused && Session.Hint == null && !_guide.Active && !_adBusy;
            if (Hud.Hint.interactable != hintOn) Hud.Hint.interactable = hintOn;
            UpdateHintCount();

            int z = Layout.Zoom > 1.01 ? (int)Math.Round(Layout.Zoom * 10) - 10 : -1;
            if (z != _zoomShown)
            {
                _zoomShown = z;
                Hud.ZoomBadge.gameObject.SetActive(z >= 0);
                if (z >= 0) Hud.ZoomText.text = ZoomTexts[Mathf.Clamp(z, 0, 10)];
            }
        }

        static readonly string[] CountTexts = BuildCountTexts();

        static string[] BuildCountTexts()
        {
            var a = new string[Tuning.MaxHintMax + 1];
            for (int i = 0; i < a.Length; i++) a[i] = i.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return a;
        }

        /// <summary>
        /// The count badge on the hint button: the number of hints, or the video icon when none are left and an ad can
        /// give one in this attempt. Changes the text only when the state changes (no string per frame).
        /// </summary>
        void UpdateHintCount()
        {
            if (Hud.HintCountBadge == null) return;
            // state: -1 = no wallet (badge hidden), -2 = ad offered, else the count
            int state = Wallet == null ? -1 : Wallet.Hints > 0 ? Wallet.Hints : HintWallet.CanWatchAd(Wallet, Session.AdHints) ? -2 : 0;
            if (state == _shownHints) return;
            _shownHints = state;
            Hud.HintCountBadge.SetActive(state != -1);
            bool ad = state == -2;
            if (Hud.HintAdIcon != null) Hud.HintAdIcon.SetActive(ad);
            Hud.HintCount.gameObject.SetActive(!ad);
            if (state >= 0) Hud.HintCount.text = CountTexts[Math.Min(state, CountTexts.Length - 1)];
        }

        /// <summary>The clock text, rebuilt only when the tenth of a second changes (no string per frame).</summary>
        void UpdateTimer()
        {
            if (!Session.Started && !Session.Finished)
            {
                if (_lastTenth != -1) { _lastTenth = -1; Hud.Timer.text = Loc.T(KraftText.Ready); }
                return;
            }
            int t = Tenths(Session.ElapsedMs);
            if (t == _lastTenth) return;
            _lastTenth = t;
            int n = Write(_timer, t);
            Hud.Timer.SetCharArray(_timer, 0, n);
        }

        static int Tenths(double ms) => (int)Math.Max(0, Math.Min(35999, Math.Floor(ms / 100)));

        /// <summary>fmt(): m:ss.d.</summary>
        static int Write(char[] buf, int t)
        {
            int m = t / 600, sec = t / 10 % 60, d = t % 10, n = 0;
            if (m >= 10) buf[n++] = (char)('0' + m / 10);
            buf[n++] = (char)('0' + m % 10);
            buf[n++] = ':';
            buf[n++] = (char)('0' + sec / 10);
            buf[n++] = (char)('0' + sec % 10);
            buf[n++] = '.';
            buf[n++] = (char)('0' + d);
            return n;
        }

        public static string Format(double ms)
        {
            var buf = new char[8];
            return new string(buf, 0, Write(buf, Tenths(ms)));
        }

        // ---------- frame rate readout (development builds and the Editor only) ----------
        /// <summary>Dev builds show the fps counter; store screenshots turn it off.</summary>
        public static bool ShowFps = true;
        readonly char[] _fpsBuf = new char[24];
        double _fpsFrom = double.NaN, _logFrom = double.NaN, _worstMs, _logWorstMs, _lastFrameAt;
        int _fpsFrames, _logFrames, _logMinFps = int.MaxValue;

        void UpdateFps(double now)
        {
            if (Hud.Fps == null || !Debug.isDebugBuild) return;
            if (!ShowFps) { if (Hud.Fps.gameObject.activeSelf) Hud.Fps.gameObject.SetActive(false); return; }
            if (!Hud.Fps.gameObject.activeSelf) Hud.Fps.gameObject.SetActive(true);
            if (double.IsNaN(_fpsFrom)) { _fpsFrom = _logFrom = _lastFrameAt = now; return; }
            double dt = now - _lastFrameAt;
            _lastFrameAt = now;
            _fpsFrames++; _logFrames++;
            if (dt > _worstMs) _worstMs = dt;
            if (dt > _logWorstMs) _logWorstMs = dt;
            if (now - _fpsFrom < 500) return;
            int fps = (int)Math.Round(_fpsFrames * 1000.0 / (now - _fpsFrom));
            if (fps < _logMinFps) _logMinFps = fps;
            int n = 0;
            n = WriteInt(_fpsBuf, n, fps);
            foreach (char ch in " fps\nmax ") _fpsBuf[n++] = ch;
            n = WriteInt(_fpsBuf, n, (int)Math.Round(_worstMs));
            _fpsBuf[n++] = ' '; _fpsBuf[n++] = 'm'; _fpsBuf[n++] = 's';
            Hud.Fps.SetCharArray(_fpsBuf, 0, n);
            _fpsFrom = now; _fpsFrames = 0; _worstMs = 0;
            // on devices, a line in logcat every 5 s (adb logcat -s Unity) for frame-rate checks over USB
            if (!Application.isEditor && now - _logFrom >= 5000)
            {
                Debug.Log($"[Perf] fps avg {_logFrames * 1000.0 / (now - _logFrom):0.0} min {_logMinFps} worst frame {_logWorstMs:0.0} ms, board calls {View.Batch.CallsLastFrame}, quads {View.Batch.QuadsLastFrame}, zoom {Layout.Zoom:0.00}");
                _logFrom = now; _logFrames = 0; _logWorstMs = 0; _logMinFps = int.MaxValue;
            }
        }

        static int WriteInt(char[] buf, int n, int v)
        {
            v = Math.Max(0, Math.Min(9999, v));
            if (v >= 1000) buf[n++] = (char)('0' + v / 1000);
            if (v >= 100) buf[n++] = (char)('0' + v / 100 % 10);
            if (v >= 10) buf[n++] = (char)('0' + v / 10 % 10);
            buf[n++] = (char)('0' + v % 10);
            return n;
        }
    }
}
