using KraftForm.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>
    /// The play screen's parts in the UI prefab (built by Tools/KraftForm/Build/Play Scene): top bar, silhouette
    /// chips, the stage the board view fills and the hint button (the level-1 guide is drawn on the board, without
    /// text). Runtime code only fills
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
        [Tooltip("Hidden until the hint unlocks (level 6); its bar keeps its height so the board does not move.")]
        public Button Hint;
        public TMP_Text HintLabel;
        [Tooltip("Badge on the hint button: the number of hints the player holds, or the video icon when none are left and an ad can give one.")]
        public GameObject HintCountBadge;
        public TMP_Text HintCount;
        public GameObject HintAdIcon;
        [Tooltip("The hand that points at the hint button once, when it unlocks.")]
        public PointerHand HintHand;
    }
}
