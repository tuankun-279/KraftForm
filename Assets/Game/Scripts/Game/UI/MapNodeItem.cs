using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>One level node on the map (pooled): the disc, its number, the best time under it and the flag of every fifth level.</summary>
    public sealed class MapNodeItem : MonoBehaviour
    {
        public RectTransform Rect;
        public RectTransform Disc;
        public Image Face;
        public Image Rim;
        public Image Locked;
        public TMP_Text Number;
        public GameObject Best;
        public TMP_Text BestText;
        public GameObject Flag;
        public Image FlagCloth;
    }
}
