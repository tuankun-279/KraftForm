using KraftForm.Core;
using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>
    /// The analytics events of the HTML5 reference v9.1 (its track() stub): same names and parameters, plus the base
    /// parameters every event carries there: mode (daily / level), level (1-based), batch (1-based), tier.
    /// Development builds and the Editor never send to Firebase (they only echo to the console), so the daily active
    /// players Firebase counts come from release builds only.
    /// </summary>
    public static class KraftTrack
    {
        /// <summary>The level being played (null on other screens).</summary>
        public static Level Current;

        public static void Log(string name, params (string key, object value)[] extra)
        {
            var lv = Current;
            var all = new (string key, object value)[4 + extra.Length];
            all[0] = ("mode", lv != null && lv.IsDaily ? "daily" : "level");
            all[1] = ("level", lv != null ? lv.Num + 1 : 0);
            all[2] = ("batch", lv != null ? lv.Batch + 1 : 0);
            all[3] = ("tier", lv != null ? lv.Tier : 0);
            System.Array.Copy(extra, 0, all, 4, extra.Length);
            GameAnalytics.LogEvent(name, all);
        }

        /// <summary>Math.round(ms / 100) / 10: seconds with one decimal, as the reference sends them.</summary>
        public static double Seconds(double ms) => JsMath.Round(ms / 100) / 10;
    }
}
