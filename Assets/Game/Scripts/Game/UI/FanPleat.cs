using System;
using KraftForm.Core;
using KraftForm.UI;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>
    /// One pleat of the paper fan (the streak's week): a paper triangle from the hub out, its darker facet, an inner
    /// sheet that leaves a red edge for today, a tick for a played day and a cover for the "just played" fade.
    /// Played: full red with a tick. Missed: a short stub. Today, not played: red edge. Future: plain kraft.
    /// </summary>
    [Serializable]
    public sealed class FanPleat
    {
        [Tooltip("The whole pleat (rotated out from the hub); scaled down for a missed day.")]
        public RectTransform Root;
        public ThemeRole Base, Dark;
        [Tooltip("Paper sheet inside the red edge (today not played yet).")]
        public GameObject Inner;
        public GameObject Tick;
        [Tooltip("Paper over the pleat that fades out when today is played (the fan's open motion).")]
        public Graphic Cover;
        [Tooltip("Day name at the pleat's tip (popup only).")]
        public TMPro.TMP_Text Label;

        public const float MissedScale = 0.55f;

        public void Set(StreakCalendar.Day day)
        {
            UiRole role = day == StreakCalendar.Day.Played || day == StreakCalendar.Day.Today ? UiRole.Accent
                : day == StreakCalendar.Day.Missed ? UiRole.TextMuted : UiRole.Background;
            Base.Role = role; Base.Apply();
            if (Dark != null) Dark.gameObject.SetActive(day != StreakCalendar.Day.Today);
            if (Inner != null) Inner.SetActive(day == StreakCalendar.Day.Today);
            if (Tick != null) Tick.SetActive(day == StreakCalendar.Day.Played);
            if (Cover != null) Cover.gameObject.SetActive(false);
            float s = day == StreakCalendar.Day.Missed ? MissedScale : 1f;
            Root.localScale = new Vector3(s, s, 1);
        }

        /// <summary>Today's name in red, the other days muted.</summary>
        public void MarkToday(bool today)
        {
            if (Label == null) return;
            var tr = Label.GetComponent<ThemeRole>();
            if (tr != null) { tr.Role = today ? UiRole.Accent : UiRole.TextMuted; tr.Apply(); }
        }
    }
}
