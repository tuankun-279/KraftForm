using KraftForm.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>The streak on Home's streak card: the seven-pleat fan of this week and the streak number. The card opens the streak popup.</summary>
    public sealed class StreakChip : MonoBehaviour
    {
        public Button Button;
        public TMP_Text Value;
        public FanPleat[] Pleats = new FanPleat[7];

        public void Render(StreakCalendar.View v)
        {
            Value.text = v.Streak.ToString();
            for (int i = 0; i < Pleats.Length && i < v.Week.Length; i++) Pleats[i].Set(v.Week[i]);
        }
    }
}
