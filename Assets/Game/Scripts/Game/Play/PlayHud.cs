using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>
    /// The minimal play HUD (step 5 of the port): references to the prefab's parts. Layout, colours and fonts live in
    /// the prefab (built by the editor tool Tools/KraftForm/Build/Play Scene); runtime code only fills text, toggles
    /// objects and listens to the buttons. The full screens (chips, result, pause menu) come with the UI step.
    /// </summary>
    public sealed class PlayHud : MonoBehaviour
    {
        [Header("Top bar")]
        public Button Pause;
        public TMP_Text LevelLabel;
        public TMP_Text Timer;
        [Tooltip("Frame rate readout, shown in development builds and the Editor only.")]
        public TMP_Text Fps;

        [Header("Stage")]
        [Tooltip("The board and tray area; the board view fills this rectangle.")]
        public RectTransform Stage;
        public RectTransform ZoomBadge;
        public TMP_Text ZoomText;
        public RectTransform Toast;
        public TMP_Text ToastText;
        public CanvasGroup ToastGroup;

        [Header("Bottom bar")]
        public Button Hint;
        public TMP_Text HintLabel;

        [Header("Covers")]
        [Tooltip("Covers the board while paused (the clock is stopped and the board hidden).")]
        public GameObject PauseCover;
        public TMP_Text PauseTitle;
        public TMP_Text PauseNote;
        public Button Resume;
        public TextMeshProUGUI ResumeLabel;
        [Tooltip("Stand-in for the result popup until the UI step: shows the time and a Next button.")]
        public GameObject Finished;
        public TMP_Text FinishedTime;
        public Button Next;
        public TMP_Text NextLabel;
    }
}
