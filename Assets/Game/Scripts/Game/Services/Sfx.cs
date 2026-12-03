using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>The reference's sound cues (sfx()): tap, pick, place, back, swap, shape, win. Off when Settings > Sound is off.</summary>
    public sealed class Sfx : MonoBehaviour
    {
        public enum Cue { Tap, Pick, Place, Back, Swap, Shape, Win }

        [Tooltip("One clip per cue, in the order of Sfx.Cue.")]
        public AudioClip[] Clips = new AudioClip[7];
        public AudioSource Source;

        public static Sfx Instance { get; private set; }
        /// <summary>Settings > Sound.</summary>
        public static bool On = true;

        void Awake() => Instance = this;

        public static void Play(Cue cue)
        {
            var s = Instance;
            if (!On || s == null || s.Source == null) return;
            var clip = s.Clips[(int)cue];
            if (clip != null) s.Source.PlayOneShot(clip);
        }
    }
}
