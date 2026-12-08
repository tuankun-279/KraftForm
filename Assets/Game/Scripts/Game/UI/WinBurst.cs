using KraftForm.Core;
using KraftForm.UI;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>
    /// Level clear (owner pick "E", 2026-12-07): 28 paper triangles (ui_tri_paper, tinted by the six piece-colour theme
    /// roles in the prefab) burst from the board centre at evenly spread angles, 140-260 px out on the 360 px frame, and
    /// spin and fade out over 1067 ms, cubic-bezier(.1,.8,.3,1). A fixed pool of Images in the prefab; unscaled time.
    /// </summary>
    public sealed class WinBurst : MonoBehaviour
    {
        public const float DurationMs = 1067f;
        const float U = 3f;   // canvas units per CSS px
        const float MinCss = 140f, MaxCss = 260f;

        [Tooltip("The 28 triangles, children of this rect, raycast-free.")]
        public Image[] Bits = new Image[28];

        readonly Vector2[] _to = new Vector2[28];
        readonly float[] _spin = new float[28], _spin0 = new float[28];
        Vector2 _origin;
        double _t0 = double.NaN;

        public bool Playing => !double.IsNaN(_t0);

        /// <summary>Burst from a screen point (the board's centre).</summary>
        public void Play(Vector2 screenOrigin)
        {
            var rt = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screenOrigin, UiPoints.CameraOf(rt), out _origin)) _origin = rt.rect.center;
            int n = Bits.Length;
            float turn = Random.value * Mathf.PI * 2;
            for (int i = 0; i < n; i++)
            {
                float a = turn + i * Mathf.PI * 2 / n;
                float d = (MinCss + Random.value * (MaxCss - MinCss)) * U;
                _to[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                _spin0[i] = Random.value * 360f;
                _spin[i] = (Random.value < 0.5f ? -1 : 1) * (360f + Random.value * 360f);
                if (Bits[i] != null) Bits[i].gameObject.SetActive(true);
            }
            _t0 = Time.unscaledTimeAsDouble * 1000.0;
            Haptics.Play(Haptics.Kind.Tap);   // medium buzz on level clear
            Apply(0);
        }

        public void Stop()
        {
            _t0 = double.NaN;
            for (int i = 0; i < Bits.Length; i++) if (Bits[i] != null) Bits[i].gameObject.SetActive(false);
        }

        void OnDisable() => Stop();

        void Update()
        {
            if (!Playing) return;
            float t = (float)(Time.unscaledTimeAsDouble * 1000.0 - _t0);
            Apply(t);
            if (t >= DurationMs) Stop();
        }

        void Apply(float ms)
        {
            float p = Mathf.Clamp01(ms / DurationMs), e = CubicBezierEase.Burst.Eval(p);
            for (int i = 0; i < Bits.Length; i++)
            {
                var b = Bits[i];
                if (b == null) continue;
                var rt = b.rectTransform;
                rt.anchoredPosition = _origin + _to[i] * e;
                rt.localRotation = Quaternion.Euler(0, 0, _spin0[i] + _spin[i] * e);
                b.canvasRenderer.SetAlpha(1 - p * p);   // fades out over the whole flight, fastest at the end
            }
        }
    }
}
