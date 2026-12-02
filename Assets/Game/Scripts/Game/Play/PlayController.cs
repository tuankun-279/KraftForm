using System;
using KraftForm.Core;
using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>
    /// Runs one level on the play screen: generates it, feeds pointer input and real time to the Core session, draws the
    /// board and fills the HUD. Port of the play parts of the HTML5 reference v9.1 (startLevel, loop, pause, hint, the
    /// feedback of place/checkTargets). The clock uses unscaled real time and stops while the app is in the background,
    /// with the board covered. No allocation per frame while playing.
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

        [Header("Level (until the home and map screens exist)")]
        public int PlayerSeed = 20261201;
        [Tooltip("0-based level number to start with.")]
        public int FirstLevel;
        [Tooltip("-1 = the tier the batch rules give; 0..5 forces a tier (testing).")]
        [Range(-1, 5)] public int ForceTier = -1;

        /// <summary>Real-time delay between the last silhouette and the result (the reference's 650 ms).</summary>
        public const double FinishDelayMs = 650;
        const double ToastMs = 1100, ToastFadeMs = 200;

        public LevelSession Session { get; } = new LevelSession();
        public BoardLayout Layout { get; } = new BoardLayout();
        public BoardInput Input { get; private set; }
        public BoardView View { get; private set; }
        public PointerFeed Pointers { get; private set; }
        public int Num { get; private set; }

        readonly LevelGenerator _gen = new LevelGenerator();
        readonly double[] _doneAt = new double[3];
        readonly Vector3[] _corners = new Vector3[4];
        readonly char[] _timer = new char[8];
        static readonly string[] ZoomTexts = BuildZoomTexts();
        Action<BoardInput.Outcome> _onOutcome;
        double _hintT0, _toastAt = double.NegativeInfinity, _finishedAt = double.NaN;
        int _lastTenth = int.MinValue;
        Rect _stage;
        float _k;
        int _zoomShown = -1;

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
            Hud.Pause.onClick.AddListener(Pause);
            Hud.Resume.onClick.AddListener(ResumePlay);
            Hud.Hint.onClick.AddListener(UseHint);
            Hud.Next.onClick.AddListener(() => StartNumbered(Num + 1));
        }

        void OnEnable()
        {
            PointerFeed.Enable();
            AppLifecycle.WentToBackground += Pause;
        }

        void OnDisable()
        {
            AppLifecycle.WentToBackground -= Pause;
        }

        void Start()
        {
            if (Session.Level == null) StartNumbered(FirstLevel);
        }

        /// <summary>Start numbered level <paramref name="num"/> (0-based) of this player.</summary>
        public void StartNumbered(int num)
        {
            Level lv;
            if (ForceTier >= 0)
            {
                lv = _gen.Build(Hash.Hash2(PlayerSeed, num), ForceTier);
                lv.Num = num; lv.Batch = num / Rules.Batch; lv.Idx = num % Rules.Batch;
            }
            else lv = _gen.Generate(PlayerSeed, num, _ => 1);
            Begin(lv);
        }

        /// <summary>startLevel(): a fresh run of <paramref name="lv"/>, clock at 0, zoom 1x.</summary>
        public void Begin(Level lv)
        {
            Num = lv.Num;
            Session.Start(lv, false);
            Input.Reset();
            Pointers.Reset();
            Array.Clear(_doneAt, 0, 3);
            _finishedAt = double.NaN;
            _lastTenth = int.MinValue;
            _stage = default;   // force a layout pass for the new tray
            Hud.LevelLabel.text = lv.IsDaily ? Loc.T(KraftText.Daily) : Loc.T(KraftText.Level) + " " + (lv.Num + 1);
            Hud.HintLabel.text = Loc.T(KraftText.Hint);
            Hud.PauseTitle.text = Loc.T(KraftText.Paused);
            Hud.PauseNote.text = Loc.T(KraftText.PausedNote);
            Hud.ResumeLabel.text = Loc.T(KraftText.Resume);
            Hud.NextLabel.text = Loc.T(KraftText.Next);
            Hud.PauseCover.SetActive(false);
            Hud.Finished.SetActive(false);
            UpdateFrame();
            ShowToast(KraftText.TapToStart);
        }

        void Update() => Step();

        /// <summary>One frame of play: input, clock, board drawing and HUD. Public so tests can measure it.</summary>
        public void Step()
        {
            if (Session.Level == null) return;
            double now = Now;
            UpdateFrame();
            Pointers.Update(now, _onOutcome);
            Session.Tick(Time.unscaledDeltaTime * 1000.0);
            if (Session.Finished && double.IsNaN(_finishedAt)) _finishedAt = now;
            if (!double.IsNaN(_finishedAt) && !Hud.Finished.activeSelf && now - _finishedAt >= FinishDelayMs) ShowFinished();
            View.Draw(Session, Layout, Input, now, _doneAt, _hintT0);
            UpdateTimer();
            UpdateHud(now);
            UpdateFps(now);
        }

        // ---------- frame rate readout (development builds and the Editor only) ----------
        readonly char[] _fpsBuf = new char[24];
        double _fpsFrom = double.NaN, _logFrom = double.NaN, _worstMs, _logWorstMs, _lastFrameAt;
        int _fpsFrames, _logFrames, _logMinFps = int.MaxValue;

        void UpdateFps(double now)
        {
            if (Hud.Fps == null || !Debug.isDebugBuild) return;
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
            float k = (Canvas != null ? Canvas.rootCanvas.scaleFactor : 1f) * (float)BoardLayout.CssPx;
            if (r == _stage && Mathf.Approximately(k, _k)) return;
            _stage = r; _k = k;
            Layout.Resize(r.width / k, r.height / k, Session.Pieces != null ? Session.Pieces.Length : 0);
            View.SetFrame(r.xMin, r.yMax, k);
            Pointers.StageScreen = r;
            Pointers.PxPerUnit = k;
            // the toast sits on the seam between board and tray, so it never hides the board
            var tp = Hud.Toast.anchoredPosition;
            tp.y = -(float)((Layout.Ty - 22) * BoardLayout.CssPx);
            Hud.Toast.anchoredPosition = tp;
            Hud.ZoomBadge.anchoredPosition = new Vector2((float)((Layout.Bx0 - Layout.Pad0 + 6) * BoardLayout.CssPx), (float)(-6 * BoardLayout.CssPx));
        }

        void OnOutcome(BoardInput.Outcome o)
        {
            switch (o)
            {
                case BoardInput.Outcome.TrayTap:
                    ShowToast(KraftText.DragHint);
                    Haptics.Play(Haptics.Kind.Tick);
                    break;
                case BoardInput.Outcome.Placed:
                case BoardInput.Outcome.Swapped:
                    if (o == BoardInput.Outcome.Swapped) ShowToast(KraftText.Swap);
                    Haptics.Play(Haptics.Kind.Tick);
                    double now = Now;
                    for (int i = 0; i < Session.JustDone.Count; i++)
                    {
                        _doneAt[Session.JustDone[i]] = now;
                        ShowToast(KraftText.ShapeDone);
                        Haptics.Play(Session.Finished ? Haptics.Kind.Success : Haptics.Kind.Tap);
                    }
                    break;
            }
        }

        void UseHint()
        {
            switch (Session.UseHint())
            {
                case LevelSession.HintResult.Wait:
                    ShowToast(KraftText.HintWait);
                    Haptics.Play(Haptics.Kind.Blocked);
                    break;
                case LevelSession.HintResult.Shown:
                    _hintT0 = Now;
                    ShowToast(KraftText.HintUsed);
                    break;
            }
        }

        /// <summary>Stop the clock and cover the board (pause button, or the app went to the background).</summary>
        public void Pause()
        {
            if (Session.Level == null || Session.Finished || Session.Paused) return;
            Session.Pause();
            Input.CancelDrag();
            Hud.PauseCover.SetActive(true);
        }

        public void ResumePlay()
        {
            Session.Resume();
            Hud.PauseCover.SetActive(false);
        }

        void ShowFinished()
        {
            Hud.FinishedTime.text = Loc.T(KraftText.Time) + "  " + Format(Session.FinalMs);
            Hud.Finished.SetActive(true);
        }

        void ShowToast(string key)
        {
            Hud.ToastText.text = Loc.T(key);
            _toastAt = Now;
        }

        void UpdateHud(double now)
        {
            double age = now - _toastAt;
            float a = age < ToastMs ? 1f : (float)Math.Max(0, 1 - (age - ToastMs) / ToastFadeMs);
            if (Hud.ToastGroup.alpha != a) Hud.ToastGroup.alpha = a;

            bool hintOn = !Session.Finished && !Session.Paused && Session.Hint == null && !Session.Tutorial;
            if (Hud.Hint.interactable != hintOn) Hud.Hint.interactable = hintOn;

            int z = Layout.Zoom > 1.01 ? (int)Math.Round(Layout.Zoom * 10) - 10 : -1;
            if (z != _zoomShown)
            {
                _zoomShown = z;
                Hud.ZoomBadge.gameObject.SetActive(z >= 0);
                if (z >= 0) Hud.ZoomText.text = ZoomTexts[Mathf.Clamp(z, 0, 10)];
            }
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
    }
}
