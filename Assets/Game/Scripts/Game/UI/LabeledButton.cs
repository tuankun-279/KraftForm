using KraftForm.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>A button and its label.</summary>
    [System.Serializable]
    public sealed class LabeledButton
    {
        public Button Button;
        public TMP_Text Label;
    }
}
