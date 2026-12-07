using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>
    /// Button feedback (Tuan, 2026-12-01): pressed down 2 px and scaled to 0.96 while held (.btn:active), back with a
    /// short spring. The colour tint of the Button does the darkening.
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public sealed class ButtonPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        Selectable _sel;
        RectTransform _rt;
        Vector3 _scale = Vector3.one;
        bool _down;
        float _t = 1;

        void Awake()
        {
            _sel = GetComponent<Selectable>();
            _rt = (RectTransform)transform;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!_sel.IsInteractable()) return;
            _down = true; _t = 0;
            Sfx.Play(Sfx.Cue.Tap);
            Haptics.Play(Haptics.Kind.Tick);   // buzz(6) on every button press
        }
        public void OnPointerUp(PointerEventData e) { _down = false; _t = 0; }
        public void OnPointerExit(PointerEventData e) { if (_down) { _down = false; _t = 0; } }

        void OnDisable() { _down = false; _t = 1; if (_rt != null) _rt.localScale = _scale; }

        void Update()
        {
            if (_t >= 1 && !_down) return;
            _t = Mathf.Min(1, _t + Time.unscaledDeltaTime / (_down ? 0.05f : 0.12f));
            float s = _down ? Mathf.Lerp(1, 0.96f, _t) : Mathf.LerpUnclamped(0.96f, 1, KraftForm.Core.CubicBezierEase.Eval(_t, 0.3f, 1.6f, 0.5f, 1f));
            _rt.localScale = _scale * s;
        }
    }
}
