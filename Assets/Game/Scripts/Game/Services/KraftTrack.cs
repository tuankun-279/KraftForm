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

        /// <summary>Log <paramref name="name"/> with the base parameters; an extra parameter with a base name replaces it.</summary>
        public static void Log(string name, params (string key, object value)[] extra)
        {
            var lv = Current;
            var bases = new (string key, object value)[]
            {
                ("mode", lv != null && lv.IsDaily ? "daily" : "level"),
                ("level", lv != null ? lv.Num + 1 : 0),
                ("batch", lv != null ? lv.Batch + 1 : 0),
                ("tier", lv != null ? lv.Tier : 0),
            };
            var all = new System.Collections.Generic.List<(string key, object value)>(bases.Length + extra.Length);
            foreach (var b in bases)
            {
                bool replaced = false;
                foreach (var e in extra) if (e.key == b.key) { replaced = true; break; }
                if (!replaced) all.Add(b);
            }
            all.AddRange(extra);
            GameAnalytics.LogEvent(name, all.ToArray());
        }

        /// <summary>Math.round(ms / 100) / 10: seconds with one decimal, as the reference sends them.</summary>
        public static double Seconds(double ms) => JsMath.Round(ms / 100) / 10;
    }
}
