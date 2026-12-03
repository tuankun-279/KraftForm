using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>
    /// The clear popup (.cele): stars, rating word, cheer line, time, new-best ribbon, splits and 16 paper bits that
    /// burst out of the card. Animations from the reference CSS: celeIn 0.35 s cubic-bezier(.2,1.5,.4,1) from 0.6,
    /// starIn 0.3 s with 0.12 s steps, bits 0.9-1.3 s cubic-bezier(.2,.7,.4,1). Tap anywhere goes on.
    /// </summary>
    public sealed class ResultView : MonoBehaviour
    {
        public Button Tap;
        public RectTransform Card;
        public Image[] StarsOn = new Image[3];
        public RectTransform[] Stars = new RectTransform[3];
        public TMP_Text Word, Sub, Time, Splits;
        public GameObject BestBadge;
        public RectTransform[] Bits = new RectTransform[16];

        const float U = 3f;   // canvas units per CSS px
        double _t0;
        readonly Vector2[] _bitTo = new Vector2[16];
        readonly float[] _bitDur = new float[16], _bitSpin = new float[16];

        public void Play()
        {
            _t0 = UnityEngine.Time.unscaledTimeAsDouble;
            for (int i = 0; i < Bits.Length; i++)
            {
                float a = Random.value * Mathf.PI * 2, d = 90 + Random.value * 80;
                _bitTo[i] = new Vector2(Mathf.Cos(a) * d, -(Mathf.Sin(a) * d + 40)) * U;
                _bitDur[i] = 0.9f + Random.value * 0.4f;
                _bitSpin[i] = 360 + Random.value * 360;
            }
            Animate(0);
        }

        void Update() => Animate((float)(UnityEngine.Time.unscaledTimeAsDouble - _t0));

        void Animate(float t)
        {
            float u = Mathf.Clamp01(t / 0.35f);
            Card.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, Bezier(u, 0.2f, 1.5f, 0.4f, 1f));
            for (int i = 0; i < 3; i++)
            {
                float s = Mathf.Clamp01((t - 0.12f * i) / 0.3f);
                Stars[i].localScale = Vector3.one * s;
            }
            for (int i = 0; i < Bits.Length; i++)
            {
                var b = Bits[i];
                if (b == null) continue;
                float p = Mathf.Clamp01(t / Mathf.Max(0.01f, _bitDur[i])), e = Bezier(p, 0.2f, 0.7f, 0.4f, 1f);
                b.anchoredPosition = _bitTo[i] * e;
                b.localRotation = Quaternion.Euler(0, 0, -_bitSpin[i] * e);
                var g = b.GetComponent<Graphic>();
                var c = g.color; c.a = 1 - e; g.color = c;
            }
        }

        /// <summary>CSS cubic-bezier(x1, y1, x2, y2) at time x (solved for t by bisection).</summary>
        public static float Bezier(float x, float x1, float y1, float x2, float y2)
        {
            float lo = 0, hi = 1, t = x;
            for (int i = 0; i < 20; i++)
            {
                t = (lo + hi) * 0.5f;
                float bx = 3 * (1 - t) * (1 - t) * t * x1 + 3 * (1 - t) * t * t * x2 + t * t * t;
                if (bx < x) lo = t; else hi = t;
            }
            return 3 * (1 - t) * (1 - t) * t * y1 + 3 * (1 - t) * t * t * y2 + t * t * t;
        }
    }
}
