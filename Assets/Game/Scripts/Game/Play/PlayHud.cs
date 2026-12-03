using KraftForm.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>
    /// The play screen's parts in the UI prefab (built by Tools/KraftForm/Build/Play Scene): top bar, silhouette
    /// chips, the stage the board view fills, the hint button and the level-1 guide ribbon. Runtime code only fills
    /// text, toggles objects and listens to the buttons.
    /// </summary>
    public sealed class PlayHud : UIScreen
    {
        [Header("Top bar")]
        public Button Pause;
        public TMP_Text LevelLabel;
        public TMP_Text Timer;
        [Tooltip("Frame rate readout, shown in development builds and the Editor only.")]
        public TMP_Text Fps;

        [Header("Chips (one per silhouette)")]
        public TMP_Text[] ChipName = new TMP_Text[3];
        public TMP_Text[] ChipSub = new TMP_Text[3];
        [Tooltip("Folded corner shown on a finished chip (.chip.done).")]
        public GameObject[] ChipDone = new GameObject[3];
        [Tooltip("The check after a finished chip's name (Lexend has no ✓ glyph, so it is an icon).")]
        public GameObject[] ChipCheck = new GameObject[3];

        [Header("Stage")]
        [Tooltip("The board and tray area; the board view fills this rectangle.")]
        public RectTransform Stage;
        public RectTransform ZoomBadge;
        public TMP_Text ZoomText;

        [Header("Bottom bar")]
        public Button Hint;
        public TMP_Text HintLabel;

        [Header("Level 1 guide")]
        public GameObject Tutorial;
        public TMP_Text TutorialText;
        public LabeledButton TutorialGo;
    }
}
