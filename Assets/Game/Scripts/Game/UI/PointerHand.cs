using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>
    /// The "look here" hand of a feature unlock (FTUE, 2026-12-08): the paper hand of the level-1 guide, built in the UI
    /// prefab from existing kit sprites, tapping toward its target with a ring that grows from the fingertip. Runtime
    /// code only moves its parts; <see cref="Show"/> and <see cref="Hide"/> toggle it.
    /// </summary>
    public sealed class PointerHand : MonoBehaviour
    {
        [Tooltip("The hand (finger and palm); it moves toward the target and back.")]
        public RectTransform Hand;
        [Tooltip("The ring around the fingertip.")]
        public RectTransform Ring;
        public CanvasGroup RingGroup;
        [Tooltip("How far the hand moves, in canvas units, along its own up direction.")]
        public float Travel = 24;
        [Tooltip("Seconds for one tap.")]
        public float Period = 1.2f;

        Vector2 _rest;
        float _t0;

        void Awake()
        {
            if (Hand != null) _rest = Hand.anchoredPosition;
        }

        public bool Showing => gameObject.activeSelf;

        public void Show()
        {
            _t0 = Time.unscaledTime;
            gameObject.SetActive(true);
            Tick();
        }

        public void Hide() => gameObject.SetActive(false);

        void Update() => Tick();

        void Tick()
        {
            float t = (Time.unscaledTime - _t0) / Mathf.Max(0.1f, Period) % 1f;
            // in (0..0.35) toward the target, hold, back out (0.6..1): a tap
            float press = t < 0.35f ? Mathf.SmoothStep(0, 1, t / 0.35f) : t < 0.6f ? 1 : 1 - Mathf.SmoothStep(0, 1, (t - 0.6f) / 0.4f);
            if (Hand != null) Hand.anchoredPosition = _rest + (Vector2)(Hand.localRotation * Vector3.up) * (Travel * press);
            if (Ring != null)
            {
                float grow = t < 0.35f ? 0 : Mathf.Clamp01((t - 0.35f) / 0.5f);
                Ring.localScale = Vector3.one * (0.6f + 0.8f * grow);
                if (RingGroup != null) RingGroup.alpha = t < 0.35f ? 0 : 0.6f * (1 - grow);
            }
        }
    }
}
