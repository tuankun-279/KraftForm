using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>
    /// The language the game shows (owner 2026-12-09): the one the player picked in Settings, otherwise the phone's
    /// language when the game has it (Vietnamese), otherwise English. Vietnamese is never the default by itself.
    /// </summary>
    public static class GameLanguage
    {
        public const string Vietnamese = "vi", English = "en";

        public static string Resolve(string saved, SystemLanguage phone)
        {
            if (saved == Vietnamese || saved == English) return saved;
            return phone == SystemLanguage.Vietnamese ? Vietnamese : English;
        }

        public static string Current(string saved) => Resolve(saved, Application.systemLanguage);
    }
}
