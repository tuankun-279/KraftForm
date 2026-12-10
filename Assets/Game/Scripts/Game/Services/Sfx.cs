using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>
    /// Paper sound cues (owner pick 2026-12-10: Kenney CC0 paper / cloth / book sounds, see Assets/Game/Audio/CREDITS.md).
    /// Off when Settings > Sound is off. Jingles (win, daily done, feature unlock, batch done) duck the music a little.
    /// </summary>
    public sealed class Sfx : MonoBehaviour
    {
        public enum Cue
        {
            Tap, Pick, Place, Back, Swap, Shape, Win,
            Blocked, Hint, HintReward, Record, FanOpen, PopupClose, Crane, Transition, DailyDone, FeatureUnlock, BatchDone,
        }

        /// <summary>Asset names, in the order of <see cref="Cue"/>: Assets/Game/Audio/sfx_&lt;name&gt;.ogg.</summary>
        public static readonly string[] Names =
        {
            "tap", "pick", "place", "back", "swap", "shape", "win",
            "blocked", "hint", "hint_reward", "record", "fan_open", "popup_close", "crane", "transition", "daily_done", "feature_unlock", "batch_done",
        };

        public const float Volume = 0.8f;

        [Tooltip("One clip per cue, in the order of Sfx.Cue.")]
        public AudioClip[] Clips = new AudioClip[Names.Length];
        public AudioSource Source;

        public static Sfx Instance { get; private set; }
        /// <summary>Settings > Sound.</summary>
        public static bool On = true;

        void Awake() => Instance = this;

        /// <summary>A jingle: the music ducks while it plays.</summary>
        public static bool IsJingle(Cue c) => c == Cue.Win || c == Cue.DailyDone || c == Cue.FeatureUnlock || c == Cue.BatchDone;

        public static void Play(Cue cue)
        {
            var s = Instance;
            if (!On || s == null || s.Source == null || (int)cue >= s.Clips.Length) return;
            var clip = s.Clips[(int)cue];
            if (clip == null) return;
            s.Source.PlayOneShot(clip, Volume);
            if (IsJingle(cue)) Music.Duck(clip.length);
        }
    }
}
