using TMPro;
using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>
    /// The ribbon toast (.toast): shows a line for 1.1 s, then fades in 0.2 s. On the play screen it sits on the seam
    /// between board and tray; elsewhere at its prefab position (70 px from the top).
    /// </summary>
    public sealed class Toast : MonoBehaviour
    {
        public RectTransform Rect;
        public TMP_Text Text;
        public CanvasGroup Group;

        const double ShowMs = 1100, FadeMs = 200;
        double _at = double.NegativeInfinity;
        float _homeY = float.NaN;

        static double Now => Time.unscaledTimeAsDouble * 1000.0;

        public void Show(string text)
        {
            Text.text = text;
            _at = Now;
            Group.alpha = 1;
        }

        public void Hide() { _at = double.NegativeInfinity; Group.alpha = 0; }

        /// <summary>Put the toast at <paramref name="y"/> canvas units from the top, or back home with NaN.</summary>
        public void PlaceAt(float y)
        {
            if (float.IsNaN(_homeY)) _homeY = Rect.anchoredPosition.y;
            var p = Rect.anchoredPosition;
            p.y = float.IsNaN(y) ? _homeY : y;
            Rect.anchoredPosition = p;
        }

        void Update()
        {
            double age = Now - _at;
            float a = age < ShowMs ? 1f : (float)System.Math.Max(0, 1 - (age - ShowMs) / FadeMs);
            if (Group.alpha != a) Group.alpha = a;
        }
    }
}
