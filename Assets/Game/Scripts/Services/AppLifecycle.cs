using System;
using UnityEngine;

namespace StudioTemplate.Game
{
    /// <summary>
    /// App-wide defaults and background events, set up before the first scene loads.
    /// <list type="bullet">
    /// <item>Frame rate: Android runs at 30 fps unless told otherwise; the studio target is 60 (<see cref="TargetFrameRate"/>).</item>
    /// <item><see cref="WentToBackground"/> / <see cref="CameBack"/>: the Unity side of the HTML5 <c>visibilitychange</c>
    /// event. Games pause the clock and cover the board on <see cref="WentToBackground"/>.</item>
    /// </list>
    /// </summary>
    public static class AppLifecycle
    {
        public const int TargetFrameRate = 60;

        /// <summary>The app lost focus or went to the background (home button, call, notification shade on some phones).</summary>
        public static event Action WentToBackground;
        /// <summary>The app is in front again.</summary>
        public static event Action CameBack;

        /// <summary>True while the app is in the background.</summary>
        public static bool InBackground { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFrameRate;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            InBackground = false;
            var go = new GameObject("[AppLifecycle]") { hideFlags = HideFlags.HideInHierarchy };
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<Listener>();
        }

        static void Set(bool background)
        {
            if (background == InBackground) return;
            InBackground = background;
            if (background) WentToBackground?.Invoke();
            else CameBack?.Invoke();
        }

        /// <summary>For tests: raise the events as if the app moved.</summary>
        public static void SimulateForTests(bool background) => Set(background);

        sealed class Listener : MonoBehaviour
        {
            void OnApplicationPause(bool paused) => Set(paused);
            void OnApplicationFocus(bool focus)
            {
                // the Editor and desktop lose focus all the time while testing; only phones treat focus loss as background
                if (Application.isMobilePlatform && !Application.isEditor) Set(!focus);
            }
        }
    }
}
