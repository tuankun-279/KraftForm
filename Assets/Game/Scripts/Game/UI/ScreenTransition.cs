using System;
using System.Collections;
using KraftForm.UI;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>
    /// Screen changes with triangle tiles (owner pick "E, triangle tiles", 2026-12-07). Lives on its own overlay canvas
    /// above the UI prefab.
    /// Forward (Home -> Map, Map -> Play, ...): at the end of the tap's frame the old screen is captured; next frame the
    /// new screen is shown underneath and the old screen's tiles flip away from the tapped button.
    /// Back (Map -> Home, Result -> Map, quit): the old screen is captured the same way and shown as a backdrop; next
    /// frame the new screen is shown and rendered by <see cref="CaptureCamera"/> into a texture (the UI canvas switches
    /// to that camera for one frame, so nothing new flashes on screen); then the new screen's tiles flip in over the
    /// backdrop.
    /// Input is blocked from the tap to the last tile (<see cref="InputGate"/>); a second request while busy is
    /// ignored. Unscaled time. At the end: one sfx_place and a light haptic.
    /// </summary>
    public sealed class ScreenTransition : MonoBehaviour
    {
        [Tooltip("The UI prefab's canvas (screens and popups).")]
        public Canvas MainCanvas;
        [Tooltip("The camera that draws the board and the kraft backdrop.")]
        public Camera WorldCamera;
        [Tooltip("A disabled camera used for one frame to render the new screen into a texture (back transitions).")]
        public Camera CaptureCamera;
        [Tooltip("Full-screen raycast target shown while input is blocked.")]
        public Graphic Blocker;
        [Tooltip("The old screen under the tiles of a back transition.")]
        public RawImage Backdrop;
        public TriangleTilesGraphic Tiles;

        enum Phase { Idle, CaptureOld, CaptureNew, Tiles }

        Phase _phase;
        bool _back;
        Vector2 _origin;   // screen px
        Action _swap;
        RenderTexture _old, _new;
        double _t0;
        int _captureFrame;
        bool _locked;
        RenderMode _mainMode;
        Camera _mainCam;
        int _mainOrder;
        readonly WaitForEndOfFrame _endOfFrame = new WaitForEndOfFrame();

        public bool Busy => _phase != Phase.Idle;
        public bool IsBack => _back;
        /// <summary>The tiles are moving (the snapshots are taken).</summary>
        public bool Animating => _phase == Phase.Tiles;
        /// <summary>Time since the tiles started (ms), 0 before.</summary>
        public float ElapsedMs => _phase == Phase.Tiles ? (float)(Now - _t0) : 0f;
        /// <summary>Called when the last tile has finished.</summary>
        public event Action Finished;

        static double Now => Time.unscaledTimeAsDouble * 1000.0;

        void Awake()
        {
            InputGate.Reset();
            if (CaptureCamera != null) CaptureCamera.enabled = false;
            SetLayer(false, false, false);
        }

        /// <summary>Change screens with tiles from the centre of <paramref name="from"/> (null: the screen's centre).</summary>
        public bool Run(RectTransform from, bool back, Action swap)
            => Run(from != null ? UiPoints.CentreOnScreen(from) : UiPoints.ScreenCentre, back, swap);

        /// <summary>Change screens with tiles from a screen point; <paramref name="swap"/> shows the new screen. False when busy.</summary>
        public bool Run(Vector2 screenOrigin, bool back, Action swap)
        {
            if (Busy) return false;
            _back = back;
            _origin = screenOrigin;
            _swap = swap;
            _phase = Phase.CaptureOld;
            Lock(true);
            SetLayer(true, false, false);
            StartCoroutine(CaptureOldAtEndOfFrame());
            return true;
        }

        IEnumerator CaptureOldAtEndOfFrame()
        {
            yield return _endOfFrame;
            if (_phase != Phase.CaptureOld) yield break;
            _old = ScreenSnapshot.Get();
            ScreenSnapshot.CaptureScreen(_old);
        }

        void Update()
        {
            switch (_phase)
            {
                case Phase.CaptureOld:
                    if (_old == null) return;   // the end of the tap's frame has not come yet
                    if (_back) BeginCaptureNew(); else BeginForward();
                    break;
                case Phase.CaptureNew:
                    if (Time.frameCount <= _captureFrame) return;   // the capture camera renders at the end of that frame
                    EndCaptureNew();
                    StartTiles(_new, false);
                    break;
                case Phase.Tiles:
                    Tick();
                    break;
            }
        }

        void BeginForward()
        {
            Swap();
            StartTiles(_old, ScreenSnapshot.ScreenCaptureFlipped);
        }

        void BeginCaptureNew()
        {
            Backdrop.texture = _old;
            Backdrop.uvRect = ScreenSnapshot.ScreenCaptureFlipped ? new Rect(0, 1, 1, -1) : new Rect(0, 0, 1, 1);
            SetLayer(true, true, false);
            Swap();
            _new = ScreenSnapshot.Get();
            CaptureCamera.CopyFrom(WorldCamera);
            CaptureCamera.targetTexture = _new;
            CaptureCamera.enabled = true;
            _mainMode = MainCanvas.renderMode;
            _mainCam = MainCanvas.worldCamera;
            _mainOrder = MainCanvas.sortingOrder;
            MainCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            MainCanvas.worldCamera = CaptureCamera;
            MainCanvas.planeDistance = 1;
            MainCanvas.sortingOrder = 1000;   // over the board quads in the 2D renderer's sort
            Canvas.ForceUpdateCanvases();
            _captureFrame = Time.frameCount;
            _phase = Phase.CaptureNew;
        }

        void EndCaptureNew()
        {
            CaptureCamera.enabled = false;
            CaptureCamera.targetTexture = null;
            MainCanvas.renderMode = _mainMode;
            MainCanvas.worldCamera = _mainCam;
            MainCanvas.sortingOrder = _mainOrder;
        }

        void Swap()
        {
            var s = _swap;
            _swap = null;
            try { s?.Invoke(); }
            catch (Exception e) { Debug.LogException(e); }
        }

        void StartTiles(RenderTexture tex, bool flipped)
        {
            var rt = Tiles.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, _origin, null, out var local)) local = rt.rect.center;
            Tiles.Begin(tex, flipped, local, _back);
            SetLayer(true, _back, true);
            _t0 = Now;
            _phase = Phase.Tiles;
        }

        /// <summary>One frame of the tiles (public so tests can check it does not allocate).</summary>
        public void Tick()
        {
            if (_phase != Phase.Tiles) return;
            float t = (float)(Now - _t0);
            Tiles.SetTime(t);
            if (t >= Tiles.TotalMs) Complete();
        }

        void Complete(bool feedback = true)
        {
            _phase = Phase.Idle;
            Tiles.End();
            Backdrop.texture = null;
            ScreenSnapshot.Release(ref _old);
            ScreenSnapshot.Release(ref _new);
            SetLayer(false, false, false);
            Lock(false);
            if (!feedback) return;
            Sfx.Play(Sfx.Cue.Transition);   // a page turn
            Haptics.Play(Haptics.Kind.Tick);   // light buzz at the end of a screen change
            Finished?.Invoke();
        }

        /// <summary>Stop now: show the new screen when <paramref name="swap"/> (a test), or only clean up (unload).</summary>
        public void Cancel(bool swap = true)
        {
            if (_phase == Phase.Idle) return;
            StopAllCoroutines();
            if (_phase == Phase.CaptureNew) EndCaptureNew();
            if (swap) Swap(); else _swap = null;
            Complete(swap);
        }

        void OnDisable() => Cancel(false);

        void SetLayer(bool blocker, bool backdrop, bool tiles)
        {
            if (Blocker != null) Blocker.enabled = blocker;
            if (Backdrop != null) Backdrop.enabled = backdrop;
            if (Tiles != null) Tiles.enabled = tiles;
        }

        void LateUpdate()
        {
            // popups lock input too: the blocker covers the UI whenever any lock is held
            bool on = InputGate.Blocked;
            if (Blocker != null && Blocker.enabled != on) Blocker.enabled = on;
        }

        void Lock(bool on)
        {
            if (on == _locked) return;
            _locked = on;
            if (on) InputGate.Lock(); else InputGate.Unlock();
        }
    }
}
