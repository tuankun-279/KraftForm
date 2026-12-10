using KraftForm.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>Settings popup: three on/off-style segment rows, reset and the version line.</summary>
    public sealed class SettingsView : MonoBehaviour
    {
        public Button Close;
        [Tooltip("Tap on the dim area outside the card closes it.")]
        public Button Backdrop;
        public LabeledButton SoundOn, SoundOff, VibrateOn, VibrateOff, LangVi, LangEn;
        [Tooltip("Background music, its own switch next to Sound (2026-12-10).")]
        public LabeledButton MusicOn, MusicOff;
        public Button Reset;
        public TMP_Text Version;
        [Tooltip("Five taps on the version line switch the simulated ads flag (the reference's hidden switch).")]
        public Button VersionTap;
        [Tooltip("Google consent: shown only where the law asks for a way to change the choice.")]
        public Button Privacy;
        [Tooltip("Opens and closes the card with the diamond clip.")]
        public PopupMotion Motion;
    }
}
