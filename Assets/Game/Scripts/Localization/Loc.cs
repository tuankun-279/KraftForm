using System;
using System.Collections.Generic;
using UnityEngine;

namespace StudioTemplate.Game
{
    /// <summary>
    /// Text lookup by English wording. English is the source text and the fallback: code writes
    /// <c>Loc.T("Level complete")</c> and a missing translation simply shows the English. Sentences with numbers or
    /// names use a format: <c>Loc.F("Level {0} / {1}", n, total)</c>. Texts placed in a UI prefab carry a
    /// <see cref="StudioTemplate.UI.LocText"/> and follow <see cref="Changed"/>.
    ///
    /// Registration point: the template ships no translations. A game registers one dictionary per language at start-up,
    /// before the first <c>Loc.T</c> call:
    /// <code>Loc.Register("vi", new Dictionary&lt;string, string&gt; { { "Play", "Chơi" } });</code>
    /// The first start picks the phone's language when it is registered; <see cref="Set"/> changes it and the choice is
    /// kept in PlayerPrefs.
    /// </summary>
    public static class Loc
    {
        /// <summary>The source language. Always available, never needs a table.</summary>
        public const string English = "en";

        /// <summary>PlayerPrefs key of the saved language code.</summary>
        public const string PrefsKey = "st.language";

        /// <summary>Raised after the language changes.</summary>
        public static event Action Changed;

        /// <summary>When true (default) <see cref="Set"/> saves the choice to PlayerPrefs. Tests turn it off.</summary>
        public static bool Persist = true;

        static readonly Dictionary<string, Dictionary<string, string>> Tables = new Dictionary<string, Dictionary<string, string>>();
        static readonly List<string> Codes = new List<string> { English };
        static string _current;
        static bool _chosen;   // Set was called this session

        /// <summary>Language codes in registration order, English first (the order for a language picker).</summary>
        public static IReadOnlyList<string> Languages => Codes;

        /// <summary>
        /// Add or extend a language. Keys are the English texts, values the translations. Registering the same code
        /// again merges the entries (later wins). The "en" code needs no table and is ignored.
        /// </summary>
        public static void Register(string languageCode, IDictionary<string, string> translations)
        {
            if (string.IsNullOrEmpty(languageCode) || translations == null || languageCode == English) return;
            if (!Tables.TryGetValue(languageCode, out var table))
            {
                table = new Dictionary<string, string>();
                Tables[languageCode] = table;
                Codes.Add(languageCode);
            }
            foreach (var kv in translations) table[kv.Key] = kv.Value;
            if (!_chosen) _current = null;   // pick again: the saved or phone language may be this one
        }

        /// <summary>The language in use ("en" until a registered language is picked).</summary>
        public static string Current
        {
            get
            {
                if (_current == null) _current = Pick(Persist ? PlayerPrefs.GetString(PrefsKey, "") : "");
                return _current;
            }
        }

        static string Pick(string saved)
        {
            if (!string.IsNullOrEmpty(saved) && Codes.Contains(saved)) return saved;
            string phone = CodeOf(Application.systemLanguage);
            return Codes.Contains(phone) ? phone : English;
        }

        /// <summary>ISO 639-1 code of a Unity SystemLanguage (empty when unknown).</summary>
        public static string CodeOf(SystemLanguage language)
        {
            switch (language)
            {
                case SystemLanguage.English: return "en";
                case SystemLanguage.Vietnamese: return "vi";
                case SystemLanguage.Spanish: return "es";
                case SystemLanguage.Portuguese: return "pt";
                case SystemLanguage.French: return "fr";
                case SystemLanguage.German: return "de";
                case SystemLanguage.Italian: return "it";
                case SystemLanguage.Russian: return "ru";
                case SystemLanguage.Turkish: return "tr";
                case SystemLanguage.Indonesian: return "id";
                case SystemLanguage.Thai: return "th";
                case SystemLanguage.Japanese: return "ja";
                case SystemLanguage.Korean: return "ko";
                case SystemLanguage.Chinese:
                case SystemLanguage.ChineseSimplified: return "zh";
                default: return "";
            }
        }

        /// <summary>Switch language, save the choice and refresh every text on screen. Unknown codes are ignored.</summary>
        public static void Set(string languageCode)
        {
            if (!Codes.Contains(languageCode) || languageCode == Current) return;
            _current = languageCode;
            _chosen = true;
            if (Persist)
            {
                PlayerPrefs.SetString(PrefsKey, languageCode);
                PlayerPrefs.Save();
            }
            GameAnalytics.LogEvent("language", ("lang", languageCode));
            Changed?.Invoke();
        }

        /// <summary>The text in the current language (the English itself when there is no translation).</summary>
        public static string T(string english)
        {
            if (string.IsNullOrEmpty(english)) return english;
            string lang = Current;
            return lang != English && Tables.TryGetValue(lang, out var table) && table.TryGetValue(english, out var t)
                ? t : english;
        }

        public static string F(string englishFormat, object a) => string.Format(T(englishFormat), a);
        public static string F(string englishFormat, object a, object b) => string.Format(T(englishFormat), a, b);
        public static string F(string englishFormat, object a, object b, object c) => string.Format(T(englishFormat), a, b, c);

        /// <summary>Upper case with the invariant culture (keeps accented letters right).</summary>
        public static string Upper(string s) => s == null ? null : s.ToUpperInvariant();

        /// <summary>Drop every registered table and the chosen language. For tests.</summary>
        public static void ResetForTests()
        {
            Tables.Clear();
            Codes.Clear();
            Codes.Add(English);
            _current = null;
            _chosen = false;
        }
    }
}
