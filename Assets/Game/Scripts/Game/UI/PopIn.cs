using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>A popup card opening: popIn 0.26 s cubic-bezier(.2,1.5,.4,1) from scale 0.82 and transparent.</summary>
    public sealed class PopIn : MonoBehaviour
    {
        CanvasGroup _group;
        float _t;

        void OnEnable()
        {
            if (_group == null && !TryGetComponent(out _group)) _group = gameObject.AddComponent<CanvasGroup>();
            _t = 0;
            Apply();
        }

        void Update()
        {
            if (_t >= 1) return;
            _t = Mathf.Min(1, _t + Time.unscaledDeltaTime / 0.26f);
            Apply();
        }

        void Apply()
        {
            float e = ResultView.Bezier(_t, 0.2f, 1.5f, 0.4f, 1f);
            transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.82f, 1f, e);
            _group.alpha = Mathf.Clamp01(e);
        }
    }
}
