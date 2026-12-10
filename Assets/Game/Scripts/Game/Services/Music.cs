using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>
    /// Background music (owner pick 2026-12-10: "Hot Springs Town" by kistol, CC0): one looping source for Home, the map
    /// and levels. Fades in, ducks under jingles, pauses while the app is in the background, follows Settings > Music.
    /// </summary>
    public sealed class Music : MonoBehaviour
    {
        public const float Volume = 0.35f, DuckVolume = 0.12f, FadeInSeconds = 1.5f, DuckFadeSeconds = 0.25f;

        public AudioClip Clip;
        public AudioSource Source;

        public static Music Instance { get; private set; }
        static bool _on = true;
        float _duckUntil = -1;

        /// <summary>Settings > Music. Off stops the track; on starts it again with a fade.</summary>
        public static bool On
        {
            get => _on;
            set
            {
                if (_on == value) return;
                _on = value;
                if (Instance != null) Instance.Apply();
            }
        }

        void Awake()
        {
            Instance = this;
            if (Source == null) return;
            Source.loop = true;
            Source.playOnAwake = false;
            Source.clip = Clip;
            Source.volume = 0;
        }

        void Start() => Apply();

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Apply()
        {
            if (Source == null || Clip == null) return;
            if (!_on) { Source.Stop(); Source.volume = 0; return; }
            if (!Source.isPlaying) { Source.volume = 0; Source.Play(); }
        }

        /// <summary>Lower the music for <paramref name="seconds"/> (a jingle), then fade back.</summary>
        public static void Duck(float seconds)
        {
            var m = Instance;
            if (m != null) m._duckUntil = Mathf.Max(m._duckUntil, Time.unscaledTime + seconds);
        }

        /// <summary>The volume the music moves to now.</summary>
        public static float Target(bool on, bool ducked) => !on ? 0 : ducked ? DuckVolume : Volume;

        void Update()
        {
            if (Source == null || !Source.isPlaying) return;
            float target = Target(_on, Time.unscaledTime < _duckUntil);
            float rate = (target < Source.volume ? Volume / DuckFadeSeconds : Volume / FadeInSeconds) * Time.unscaledDeltaTime;
            Source.volume = Mathf.MoveTowards(Source.volume, target, rate);
        }

        void OnApplicationPause(bool paused)
        {
            if (Source == null) return;
            if (paused) Source.Pause();
            else if (_on) Source.UnPause();
        }
    }
}
