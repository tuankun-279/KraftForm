using System;
using KraftForm.Core;
using KraftForm.UI;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>
    /// How a popup opens and closes (owner pick "E, triangle tiles", 2026-12-07; replaces PopIn).
    /// Open, 613 ms cubic-bezier(.22,1,.36,1): the card is clipped by a shape going point -> diamond (at t = 0.5, card
    /// scale 0.92) -> full rectangle; it starts at the opening button's centre at scale 0.3 and moves into place. The
    /// scrim fades in over 293 ms (linear).
    /// Close, 320 ms cubic-bezier(.55,0,1,.45): rectangle -> diamond (t = 0.4, scale 0.8) -> a point flying back to the
    /// button; the scrim fades out over 320 ms. Input is blocked while it moves (<see cref="InputGate"/>); unscaled time.
    /// The clip mask is on only while the card moves, so the open card's shadow is not cut.
    /// </summary>
    public sealed class PopupMotion : MonoBehaviour
    {
        public const float OpenMs = 613f, ScrimInMs = 293f, CloseMs = 320f;
        const float OpenFromScale = 0.3f, OpenDiamondScale = 0.92f, CloseDiamondScale = 0.8f, CloseToScale = 0.3f;
        const float OpenDiamondAt = 0.5f, CloseDiamondAt = 0.4f;

        [Tooltip("The card that moves (a child of Clip, pivot in its centre).")]
        public RectTransform Card;
        [Tooltip("Clip shape over the popup area, with a Mask that hides its graphic.")]
        public DiamondClipGraphic Clip;
        public Mask ClipMask;
        [Tooltip("Scrim layers that fade in and out (their colours stay with their theme role).")]
        public Graphic[] Scrims = new Graphic[0];

        enum Phase { Closed, Opening, Open, Closing }

        /// <summary>The sound of the next open (the streak popup uses the fan; others a light paper place).</summary>
        [NonSerialized] public Sfx.Cue OpenSound = Sfx.Cue.Place;

        Phase _phase;
        Vector2 _rest, _from;
        bool _hasRest, _locked;
        double _t0;
        Action _closed;

        public bool IsOpen => gameObject.activeSelf && _phase != Phase.Closing;
        public bool Moving => _phase == Phase.Opening || _phase == Phase.Closing;

        static double Now => Time.unscaledTimeAsDouble * 1000.0;

        void Rest()
        {
            if (_hasRest) return;
            _rest = Card.anchoredPosition;
            _hasRest = true;
        }

        /// <summary>Open from the centre of <paramref name="from"/> (null: from the card's own place).</summary>
        public void Open(RectTransform from) => Open(from != null ? UiPoints.CentreOnScreen(from) : (Vector2?)null);

        /// <summary>Open from a screen point (null: from the card's own place).</summary>
        public void Open(Vector2? screenFrom)
        {
            Rest();
            gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(Card);   // the card fits its content: size it before the first frame
            _from = screenFrom.HasValue ? CardSpace(screenFrom.Value) : _rest;
            _phase = Phase.Opening;
            _t0 = Now;
            _closed = null;
            Lock(true);
            SetMask(true);
            Sfx.Play(OpenSound);
            Apply(0);
        }

        /// <summary>Close with the animation, back to where it opened from; <paramref name="done"/> runs once it is hidden.</summary>
        public void Close(Action done = null)
        {
            if (!gameObject.activeSelf || _phase == Phase.Closed) { gameObject.SetActive(false); done?.Invoke(); return; }
            if (_phase == Phase.Closing) { _closed += done; return; }
            Rest();
            _phase = Phase.Closing;
            _t0 = Now;
            _closed = done;
            Lock(true);
            SetMask(true);
            Sfx.Play(Sfx.Cue.PopupClose);
            Apply(0);
        }

        /// <summary>Hide at once (a screen change closes every popup).</summary>
        public void CloseNow()
        {
            var done = _closed;
            _closed = null;
            Finish(false);
            done?.Invoke();
        }

        void OnDisable()
        {
            // deactivated from outside while moving: never keep a lock
            if (_phase != Phase.Closed && _phase != Phase.Open) Finish(false);
            if (_phase == Phase.Open) { _phase = Phase.Closed; Lock(false); }
        }

        void Finish(bool open)
        {
            Lock(false);
            SetMask(false);
            if (Card != null) { Rest(); Card.anchoredPosition = _rest; Card.localScale = Vector3.one; }
            SetScrim(open ? 1 : 0);
            _phase = open ? Phase.Open : Phase.Closed;
            if (!open && gameObject.activeSelf) gameObject.SetActive(false);
        }

        void Update() => Tick();

        /// <summary>One frame of the open or close (public so tests can check it does not allocate).</summary>
        public void Tick()
        {
            if (!Moving) return;
            float t = (float)(Now - _t0);
            Apply(t);
            if (_phase == Phase.Opening && t >= OpenMs) Finish(true);
            else if (_phase == Phase.Closing && t >= CloseMs)
            {
                var done = _closed;
                _closed = null;
                Finish(false);
                done?.Invoke();
            }
        }

        /// <summary>The frame at <paramref name="ms"/> after the start of the current open or close.</summary>
        void Apply(float ms)
        {
            float scale, grow, square, move;
            if (_phase == Phase.Opening)
            {
                float e = CubicBezierEase.PopupOpen.Eval(ms / OpenMs);
                if (e < OpenDiamondAt)
                {
                    float k = e / OpenDiamondAt;
                    grow = k; square = 0; scale = Mathf.Lerp(OpenFromScale, OpenDiamondScale, k);
                }
                else
                {
                    float k = (e - OpenDiamondAt) / (1 - OpenDiamondAt);
                    grow = 1; square = k; scale = Mathf.Lerp(OpenDiamondScale, 1, k);
                }
                move = e;
                SetScrim(Mathf.Clamp01(ms / ScrimInMs));
            }
            else
            {
                float e = CubicBezierEase.PopupClose.Eval(ms / CloseMs);
                if (e < CloseDiamondAt)
                {
                    float k = e / CloseDiamondAt;
                    grow = 1; square = 1 - k; scale = Mathf.Lerp(1, CloseDiamondScale, k);
                }
                else
                {
                    float k = (e - CloseDiamondAt) / (1 - CloseDiamondAt);
                    grow = 1 - k; square = 0; scale = Mathf.Lerp(CloseDiamondScale, CloseToScale, k);
                }
                move = 1 - e;
                SetScrim(1 - Mathf.Clamp01(ms / CloseMs));
            }
            Card.anchoredPosition = Vector2.LerpUnclamped(_from, _rest, move);
            Card.localScale = new Vector3(scale, scale, 1);
            if (Clip != null)
            {
                var r = Card.rect;
                Vector2 centre = (Vector2)Card.localPosition + r.center * scale;
                Clip.SetShape(centre, r.size * (0.5f * scale), grow, square);
            }
        }

        void SetScrim(float a)
        {
            for (int i = 0; i < Scrims.Length; i++) if (Scrims[i] != null) Scrims[i].canvasRenderer.SetAlpha(a);
        }

        void SetMask(bool on)
        {
            if (ClipMask != null && ClipMask.enabled != on) ClipMask.enabled = on;
            if (Clip != null && Clip.enabled != on) Clip.enabled = on;
        }

        void Lock(bool on)
        {
            if (on == _locked) return;
            _locked = on;
            if (on) InputGate.Lock(); else InputGate.Unlock();
        }

        /// <summary>A screen point as an anchored position of the card.</summary>
        Vector2 CardSpace(Vector2 screen)
        {
            var parent = (RectTransform)Card.parent;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, UiPoints.CameraOf(parent), out var local)) return _rest;
            // anchoredPosition is measured from the anchor point (the parent's centre for a centred card)
            var pr = parent.rect;
            var anchor = new Vector2(pr.x + pr.width * Card.anchorMin.x, pr.y + pr.height * Card.anchorMin.y);
            return local - anchor;
        }
    }
}
