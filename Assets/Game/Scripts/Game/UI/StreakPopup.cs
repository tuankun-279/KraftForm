using KraftForm.Core;
using KraftForm.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>
    /// The streak popup (owner pick N5 "paper fan" with the N1 cycle strip, 2026-12-08): this week as a seven-pleat
    /// fan, the streak, today's state, the 30-day cycle as a strip of pleats with its reward tag, the next reward and
    /// the hints held, and one button. After today's daily clear the fan opens and today's pleat turns red.
    /// </summary>
    public sealed class StreakPopup : MonoBehaviour
    {
        public PopupMotion Motion;
        [Tooltip("Tap on the dim area outside the card closes it.")]
        public Button Backdrop;
        public Button Close;
        [Tooltip("The fan, pivot on its hub (scaled on X when it opens).")]
        public RectTransform Fan;
        public FanPleat[] Pleats = new FanPleat[7];
        public TMP_Text Value, Status, CycleText, CycleTag, NextText, HintsText, Badge, FullNote;
        public GameObject BadgeBox;
        [Tooltip("The cycle's pleats: on = played days of this cycle.")]
        public ThemeRole[] Strip = new ThemeRole[30];
        [Tooltip("Primary: play today's challenge (or start a new streak). Secondary: close.")]
        public LabeledButton PlayButton, CloseButton;

        public const float FanMs = 350f, CoverDelayMs = 350f, CoverMs = 300f, BadgeMs = 250f;

        public bool IsOpen => Motion != null ? Motion.IsOpen : gameObject.activeSelf;

        double _celebrateAt = double.NaN;
        int _todayIndex = -1, _newPleat = -1;

        static double Now => Time.unscaledTimeAsDouble * 1000.0;

        /// <summary>Fill the popup. <paramref name="reward"/>: hints earned by the clear being celebrated (0: none).</summary>
        public void Render(StreakCalendar.View v, int hints, int hintMax, int reward, int rewardAdded)
        {
            for (int i = 0; i < Pleats.Length; i++)
            {
                Pleats[i].Set(v.Week[i]);
                Pleats[i].MarkToday(i == v.TodayIndex);
            }
            Value.text = v.Streak.ToString();
            Status.text = v.Broken ? Loc.F(KraftText.StreakBroken, KraftText.Days(v.Best))
                : Loc.T(v.DoneToday ? KraftText.TodayPlayed : KraftText.TodayNotPlayed);
            var sr = Status.GetComponent<ThemeRole>();
            if (sr != null) { sr.Role = v.Broken || !v.DoneToday ? UiRole.Accent : UiRole.TextMuted; sr.Apply(); }
            CycleText.text = Loc.F(KraftText.StreakCycle, v.Cycle, v.CycleLength);
            CycleTag.text = "+" + v.CycleReward;
            int lit = v.CycleLength > 0 ? Mathf.RoundToInt(v.Cycle * Strip.Length / (float)v.CycleLength) : 0;
            for (int i = 0; i < Strip.Length; i++)
            {
                Strip[i].Role = i < lit ? UiRole.Accent : UiRole.Fold;
                Strip[i].Alpha = 1;
                Strip[i].Apply();
            }
            _newPleat = lit - 1;
            NextText.text = Loc.F(KraftText.StreakNext, KraftText.Days(v.NextIn), KraftText.Hints(v.NextReward));
            HintsText.text = Loc.F(KraftText.HintsHeld, hints, hintMax);
            BadgeBox.SetActive(reward > 0);
            if (reward > 0) Badge.text = Loc.F(KraftText.StreakReward, KraftText.Hints(reward));
            FullNote.gameObject.SetActive(reward > rewardAdded);
            if (reward > rewardAdded) FullNote.text = Loc.F(KraftText.HintsFullNote, hintMax);
            bool play = v.Broken || !v.DoneToday;
            PlayButton.Button.gameObject.SetActive(play);
            CloseButton.Button.gameObject.SetActive(!play);
            PlayButton.Label.text = Loc.T(v.Broken ? KraftText.NewStreak : KraftText.PlayDaily);
            _todayIndex = v.TodayIndex;
            _celebrateAt = double.NaN;
            Fan.localScale = Vector3.one;
        }

        public void Open(RectTransform from, bool celebrate)
        {
            if (Motion != null) { Motion.OpenSound = Sfx.Cue.FanOpen; Motion.Open(from); }
            else gameObject.SetActive(true);
            if (!celebrate) return;
            // after the card lands: the fan opens from the hub, today's pleat turns red, the strip's new pleat fills
            _celebrateAt = Now + (Motion != null ? PopupMotion.OpenMs : 0);
            Apply(0);
        }

        public void Hide()
        {
            if (!gameObject.activeSelf) return;
            if (Motion != null) Motion.Close(); else gameObject.SetActive(false);
        }

        public void HideNow()
        {
            _celebrateAt = double.NaN;
            if (Motion != null) Motion.CloseNow(); else gameObject.SetActive(false);
        }

        /// <summary>True while the open-fan motion still runs.</summary>
        public bool Celebrating => !double.IsNaN(_celebrateAt);

        void Update()
        {
            if (double.IsNaN(_celebrateAt)) return;
            float t = (float)(Now - _celebrateAt);
            Apply(t);
            if (t >= CoverDelayMs + CoverMs + BadgeMs) _celebrateAt = double.NaN;
        }

        /// <summary>The celebration frame <paramref name="ms"/> after it starts (negative: still waiting for the card).</summary>
        void Apply(float ms)
        {
            float k = Mathf.Clamp01(ms / FanMs);
            float e = 1 - (1 - k) * (1 - k);
            Fan.localScale = new Vector3(Mathf.Lerp(0.06f, 1, e), 1, 1);
            float c = 1 - Mathf.Clamp01((ms - CoverDelayMs) / CoverMs);
            if (_todayIndex >= 0 && _todayIndex < Pleats.Length && Pleats[_todayIndex].Cover != null)
            {
                var cover = Pleats[_todayIndex].Cover;
                cover.gameObject.SetActive(c > 0);
                cover.canvasRenderer.SetAlpha(c);
            }
            if (_newPleat >= 0 && _newPleat < Strip.Length)
            {
                Strip[_newPleat].Role = c > 0.5f ? UiRole.Fold : UiRole.Accent;
                Strip[_newPleat].Apply();
            }
            if (BadgeBox.activeSelf)
            {
                float b = Mathf.Clamp01((ms - CoverDelayMs - CoverMs) / BadgeMs);
                float s = Mathf.Lerp(0.6f, 1, b);
                BadgeBox.transform.localScale = new Vector3(s, s, 1);
                var g = BadgeBox.GetComponent<CanvasGroup>();
                if (g != null) g.alpha = b;
            }
        }
    }
}
