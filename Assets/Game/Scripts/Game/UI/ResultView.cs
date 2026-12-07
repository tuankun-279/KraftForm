using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>
    /// The clear popup (.cele): stars, rating word, cheer line, time, new-best ribbon and splits. It opens with the
    /// popup motion from the board's centre while the paper triangles burst out (owner pick "E", 2026-12-07); the stars
    /// keep the reference's starIn, 0.3 s with 0.12 s steps. Tap anywhere goes on.
    /// </summary>
    public sealed class ResultView : MonoBehaviour
    {
        public Button Tap;
        public RectTransform Card;
        public Image[] StarsOn = new Image[3];
        public RectTransform[] Stars = new RectTransform[3];
        public TMP_Text Word, Sub, Time, Splits;
        public GameObject BestBadge;
        public PopupMotion Motion;
        public WinBurst Burst;

        double _t0;

        public bool IsOpen => Motion != null ? Motion.IsOpen : gameObject.activeSelf;

        /// <summary>Open from the board's centre (a screen point) with the burst.</summary>
        public void Play(Vector2 boardCentre)
        {
            _t0 = UnityEngine.Time.unscaledTimeAsDouble;
            if (Motion != null) Motion.Open(boardCentre); else gameObject.SetActive(true);
            if (Burst != null) Burst.Play(boardCentre);
            Animate(0);
        }

        public void CloseNow()
        {
            if (Motion != null) Motion.CloseNow(); else gameObject.SetActive(false);
        }

        void Update() => Animate((float)(UnityEngine.Time.unscaledTimeAsDouble - _t0));

        void Animate(float t)
        {
            for (int i = 0; i < 3; i++)
            {
                float s = Mathf.Clamp01((t - 0.12f * i) / 0.3f);
                Stars[i].localScale = Vector3.one * s;
            }
        }
    }
}
