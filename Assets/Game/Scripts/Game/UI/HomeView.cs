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
        [Tooltip("The daily card with its streak; hidden until the daily unlocks (level 7).")]
        public Button Daily;
        [Tooltip("The hand that points at the daily card once, when it unlocks.")]
        public PointerHand DailyHand;
        public TMP_Text DailyState, Streak;
        [Tooltip("Daily tag recoloured when today's challenge is done (.daily.done).")]
        public TMP_Text DailyTag;
        public LabeledButton Play, Levels, Howto;
        [Tooltip("Folded paper decorations and cranes behind Home only.")]
        public GameObject Deco;
    }
}
