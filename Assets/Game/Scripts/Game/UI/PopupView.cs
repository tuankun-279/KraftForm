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

        public bool IsOpen => gameObject.activeSelf;
        public void Open() => gameObject.SetActive(true);
        public void Close() => gameObject.SetActive(false);
    }
}
