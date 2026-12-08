using KraftForm.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>A popup card: title, note and up to three buttons (pause, give up, quit, save notice, reset).</summary>
    public sealed class PopupView : MonoBehaviour
    {
        public TMP_Text Title, Note;
        public LabeledButton A, B, C;
        public RectTransform Card;
        [Tooltip("Opens and closes the card with the diamond clip.")]
        public PopupMotion Motion;

        public bool IsOpen => Motion != null ? Motion.IsOpen : gameObject.activeSelf;

        /// <summary>Open from the centre of <paramref name="from"/> (null: from the card's own place).</summary>
        public void Open(RectTransform from = null)
        {
            if (Motion != null) Motion.Open(from); else gameObject.SetActive(true);
        }

        /// <summary>Close with the animation, back to the button it opened from.</summary>
        public void Close()
        {
            if (!gameObject.activeSelf) return;
            if (Motion != null) Motion.Close(); else gameObject.SetActive(false);
        }

        /// <summary>Hide at once (a screen change).</summary>
        public void CloseNow()
        {
            if (Motion != null) Motion.CloseNow(); else gameObject.SetActive(false);
        }
    }
}
