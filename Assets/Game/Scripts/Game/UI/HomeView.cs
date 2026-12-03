using KraftForm.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>Home: logo, stats, daily card and the main buttons.</summary>
    public sealed class HomeView : UIScreen
    {
        public Button Settings;
        public TMP_Text LevelValue, BatchValue, ClearedValue;
        public Button Daily;
        public TMP_Text DailyState, Streak;
        [Tooltip("Daily tag recoloured when today's challenge is done (.daily.done).")]
        public TMP_Text DailyTag;
        public LabeledButton Play, Levels, Howto;
        [Tooltip("Folded paper decorations and cranes behind Home only.")]
        public GameObject Deco;
    }
}
