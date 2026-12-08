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
        [Tooltip("The streak card (this week's fan, the streak, today's challenge); opens the streak popup. Hidden until the daily unlocks (level 7).")]
        public Button Daily;
        [Tooltip("Play button on the streak card: starts today's challenge (shown while it is not done).")]
        public Button DailyPlay;
        [Tooltip("The hand that points at the daily card once, when it unlocks.")]
        public PointerHand DailyHand;
        public TMP_Text DailyState;
        [Tooltip("The play button (not done today) and the check (done) on the streak card.")]
        public GameObject DailyGo, DailyDoneMark;
        [Tooltip("The streak card's fan and number (on the Daily card).")]
        public StreakChip StreakChip;
        [Tooltip("Daily tag recoloured when today's challenge is done (.daily.done).")]
        public TMP_Text DailyTag;
        public LabeledButton Play, Levels, Howto;
        [Tooltip("Folded paper decorations and cranes behind Home only.")]
        public GameObject Deco;
    }
}
