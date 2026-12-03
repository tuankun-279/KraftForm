using KraftForm.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>Batch complete: stats, verdict and the button that makes the next 20 levels.</summary>
    public sealed class BatchView : UIScreen
    {
        public TMP_Text Title;
        public TMP_Text TotalValue, MedianValue, GiveUpsValue;
        public TMP_Text Verdict, Why;
        public GameObject Progress;
        public RectTransform ProgressFill;
        public LabeledButton Go;
    }
}
