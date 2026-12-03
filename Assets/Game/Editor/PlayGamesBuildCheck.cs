using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace KraftForm.EditorTools
{
    /// <summary>
    /// Stops an Android build whose Play Games web client id is empty. Without it the plugin throws when the game asks
    /// for the server sign-in code, so players signed in to Play Games never reach Unity Gaming Services: no
    /// leaderboards, no daily count. The value is read from the asset as the editor holds it, because that is what
    /// goes into the build, whatever the file on disk says.
    /// </summary>
    public sealed class PlayGamesBuildCheck : IPreprocessBuildWithReport
    {
        const string SettingsAsset = "Assets/GooglePlayGames/Resources/PlayGamesSettings.asset";

        // late, so it sees what earlier build steps wrote
        public int callbackOrder => 10000;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android) return;
            // build 1 ships without Play Games (owner, 2026-12-03): no package, nothing to check
            if (UnityEditor.PackageManager.PackageInfo.FindForPackageName("com.google.play.games") == null) return;
            // development builds are device tests (owner, 2026-12-02): they may run without Play Games sign-in
            if ((report.summary.options & BuildOptions.Development) != 0) return;
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(SettingsAsset);
            var id = asset != null ? new SerializedObject(asset).FindProperty("mWebClientId") : null;
            if (id == null || string.IsNullOrEmpty(id.stringValue))
                throw new BuildFailedException("Play Games web client id is empty in " + SettingsAsset
                    + ". Set it in Window > Google Play Games > Setup > Android setup (use the value <PLAY_GAMES_WEB_CLIENT_ID> from the game's values table).");
        }
    }
}
