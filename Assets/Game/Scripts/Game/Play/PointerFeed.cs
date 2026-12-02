using KraftForm.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace KraftForm.Game
{
    /// <summary>
    /// Reads the Input System (EnhancedTouch fingers on phones, mouse and wheel in the Editor) and feeds the board's
    /// pointer rules. Like the reference's canvas listeners, only pointers that went down on the stage take part.
    /// No allocation per frame.
    /// </summary>
    public sealed class PointerFeed
    {
        /// <summary>Wheel: CSS px of one notch (the reference reads deltaY, about 100 per notch).</summary>
        const double NotchPx = 100;
        const int MouseId = 0, MaxTracked = 8;

        readonly BoardInput _input;
        readonly int[] _ids = new int[MaxTracked];
        int _count;
        bool _mouseDown;

        /// <summary>Screen px to layout units; set by the controller each frame.</summary>
        public Rect StageScreen;
        public float PxPerUnit = 1;

        public PointerFeed(BoardInput input) { _input = input; }

        public static void Enable() { if (!EnhancedTouchSupport.enabled) EnhancedTouchSupport.Enable(); }
        public static void Disable() { if (EnhancedTouchSupport.enabled) EnhancedTouchSupport.Disable(); }

        public void Reset() { _count = 0; _mouseDown = false; }

        double Lx(Vector2 p) => (p.x - StageScreen.xMin) / PxPerUnit;
        double Ly(Vector2 p) => (StageScreen.yMax - p.y) / PxPerUnit;

        /// <summary>Process this frame's pointer events. <paramref name="onOutcome"/> gets each press and release result.</summary>
        public void Update(double nowMs, System.Action<BoardInput.Outcome> onOutcome)
        {
            if (EnhancedTouchSupport.enabled)
            {
                var touches = Touch.activeTouches;
                if (touches.Count > 0)
                {
                    for (int i = 0; i < touches.Count; i++)
                    {
                        var t = touches[i];
                        int id = t.touchId + 1;
                        var pos = t.screenPosition;
                        switch (t.phase)
                        {
                            case TouchPhase.Began:
                                if (!StageScreen.Contains(pos) || !Track(id)) break;
                                onOutcome(_input.Down(id, Lx(pos), Ly(pos), true, nowMs));
                                break;
                            case TouchPhase.Moved:
                            case TouchPhase.Stationary:
                                if (Tracked(id)) _input.Move(id, Lx(pos), Ly(pos));
                                break;
                            case TouchPhase.Ended:
                                if (Untrack(id)) { _input.Move(id, Lx(pos), Ly(pos)); onOutcome(_input.Up(id)); }
                                break;
                            case TouchPhase.Canceled:
                                if (Untrack(id)) _input.Cancel(id);
                                break;
                        }
                    }
                    return;
                }
            }

            var mouse = Mouse.current;
            if (mouse == null) return;
            var mp = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame && StageScreen.Contains(mp))
            {
                _mouseDown = true;
                onOutcome(_input.Down(MouseId, Lx(mp), Ly(mp), false, nowMs));
            }
            else if (_mouseDown && mouse.leftButton.isPressed) _input.Move(MouseId, Lx(mp), Ly(mp));
            if (_mouseDown && mouse.leftButton.wasReleasedThisFrame)
            {
                _mouseDown = false;
                _input.Move(MouseId, Lx(mp), Ly(mp));
                onOutcome(_input.Up(MouseId));
            }
            float sy = mouse.scroll.ReadValue().y;
            if (sy != 0 && StageScreen.Contains(mp))
            {
                // Windows reports 120 per notch; normalised platforms report about 1. The reference's deltaY is the opposite sign.
                double deltaY = -sy * (Mathf.Abs(sy) <= 3 ? NotchPx : NotchPx / 120.0);
                _input.Wheel(Lx(mp), Ly(mp), deltaY);
            }
        }

        bool Tracked(int id)
        {
            for (int i = 0; i < _count; i++) if (_ids[i] == id) return true;
            return false;
        }

        bool Track(int id)
        {
            if (Tracked(id)) return true;
            if (_count == MaxTracked) return false;
            _ids[_count++] = id;
            return true;
        }

        bool Untrack(int id)
        {
            for (int i = 0; i < _count; i++)
                if (_ids[i] == id) { _ids[i] = _ids[--_count]; return true; }
            return false;
        }
    }
}
