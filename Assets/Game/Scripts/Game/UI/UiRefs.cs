using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>The parts of the UI prefab, so the scene and tests can find them without searching by name.</summary>
    public sealed class UiRefs : MonoBehaviour
    {
        public HomeView Home;
        public HowtoView Howto;
        public PlayHud Play;
        public BatchView Batch;
        public MapView Map;
        public PopupView Pause, ConfirmGiveUp, Quit, SaveNotice, ResetConfirm;
        public SettingsView Settings;
        public StreakPopup Streak;
        public ResultView Result;
        public Toast Toast;
    }
}
