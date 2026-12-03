using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>The paper ribbon between two batches on the map ("BATCH 2"), pooled like the nodes.</summary>
    public sealed class MapBatchRibbon : MonoBehaviour
    {
        public RectTransform Rect;
        public Image Paper;
        public TMP_Text Label;
    }
}
