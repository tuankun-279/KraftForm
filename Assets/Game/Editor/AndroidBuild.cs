using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace KraftForm.EditorTools
{
    /// <summary>
    /// Development APK for device tests (debug signing, test ads, FPS readout, no Play Games sign-in needed):
    /// <c>Tools/KraftForm/Build/Android Dev APK</c>, or headless with
    /// <c>-buildTarget Android -executeMethod KraftForm.EditorTools.AndroidBuild.DevApkBatch</c>.
    /// Output: Builds/Android/KraftForm-dev.apk (not in git).
    /// Release AAB: <c>-buildTarget Android -executeMethod KraftForm.EditorTools.AndroidBuild.ReleaseAabBatch</c>.
    /// Signing: the keystore path and alias come from <c>signing.local.json</c> at the project root (gitignored; the
    /// studio keystore shared with Caro and Circuit Cube); the passwords only from the environment variables
    /// <c>KF_KEYSTORE_PASS</c> and <c>KF_KEY_PASS</c>, set by the owner in his own terminal; those fields are cleared
    /// after the build. When the owner has filled the keystore in Project Settings &gt; Player of the open Editor instead,
    /// the menu build uses that and leaves it as it is. Output: Builds/Android/KraftForm-release.aab.
    /// Real AdMob ids come from <c>ads.local.json</c> (gitignored; the game's values table): during the release build
    /// only, the AdMob app id is written into GoogleMobileAdsSettings and a Resources/AdsConfig asset with the real
    /// interstitial unit and test ads off is made; both are put back afterwards. Dev builds keep Google's test ids.
    /// Building is not uploading: the upload to Play Console is a separate step the owner approves.
    /// </summary>
    public static class AndroidBuild
    {
        public const string DevApkPath = "Builds/Android/KraftForm-dev.apk";

        [MenuItem("Tools/KraftForm/Build/Android Dev APK")]
        public static bool DevApk()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(DevApkPath));
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            var scenes = new[] { PlaySceneBuilder.ScenePath };
            AppIcons.Apply();
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = DevApkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.Development,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log($"[AndroidBuild] {s.result}: {s.outputPath}, {s.totalSize / (1024 * 1024)} MB, {s.totalErrors} errors, {s.totalTime}");
            return s.result == BuildResult.Succeeded;
        }

        public const string ReleaseAabPath = "Builds/Android/KraftForm-release.aab";
        const string SigningFile = "signing.local.json";

        [System.Serializable]
        sealed class Signing { public string keystore; public string alias; }

        const string AdsFile = "ads.local.json";
        const string AdsSettingsPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";
        const string AdsConfigPath = "Assets/Game/Resources/AdsConfig.asset";

        [System.Serializable]
        sealed class AdsIds { public string appIdAndroid; public string interstitialAndroid; public string rewardedHintAndroid; }

        /// <summary>Put the real AdMob ids in for one build. Returns the action that restores the test setup.</summary>
        static System.Action ApplyReleaseAds()
        {
            if (!File.Exists(AdsFile)) { Debug.LogWarning("[AndroidBuild] " + AdsFile + " missing: the release keeps Google's test ads."); return () => { }; }
            var ids = JsonUtility.FromJson<AdsIds>(File.ReadAllText(AdsFile));
            if (ids == null || string.IsNullOrEmpty(ids.appIdAndroid) || string.IsNullOrEmpty(ids.interstitialAndroid))
                throw new System.InvalidOperationException(AdsFile + " needs appIdAndroid and interstitialAndroid.");
            string settings = File.ReadAllText(AdsSettingsPath);
            File.WriteAllText(AdsSettingsPath, System.Text.RegularExpressions.Regex.Replace(settings, @"adMobAndroidAppId: .*", "adMobAndroidAppId: " + ids.appIdAndroid));
            AssetDatabase.ImportAsset(AdsSettingsPath, ImportAssetOptions.ForceSynchronousImport);
            if (!AssetDatabase.IsValidFolder("Assets/Game/Resources")) AssetDatabase.CreateFolder("Assets/Game", "Resources");
            var config = ScriptableObject.CreateInstance<KraftForm.Game.AdsConfig>();
            config.UseTestAds = false;
            config.InterstitialAndroid = ids.interstitialAndroid;
            // the rewarded hint unit (optional until it exists in AdMob: without it the release would load Google's test unit)
            if (!string.IsNullOrEmpty(ids.rewardedHintAndroid)) config.Placements[0].Android = ids.rewardedHintAndroid;
            else Debug.LogWarning("[AndroidBuild] " + AdsFile + " has no rewardedHintAndroid: the hint ad uses Google's test unit.");
            AssetDatabase.CreateAsset(config, AdsConfigPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[AndroidBuild] release uses the real AdMob ids from " + AdsFile);
            return () =>
            {
                File.WriteAllText(AdsSettingsPath, settings);
                AssetDatabase.ImportAsset(AdsSettingsPath, ImportAssetOptions.ForceSynchronousImport);
                AssetDatabase.DeleteAsset(AdsConfigPath);
                if (AssetDatabase.IsValidFolder("Assets/Game/Resources") && AssetDatabase.FindAssets("", new[] { "Assets/Game/Resources" }).Length == 0)
                    AssetDatabase.DeleteAsset("Assets/Game/Resources");
            };
        }

        [MenuItem("Tools/KraftForm/Build/Android Release AAB")]
        public static bool ReleaseAab()
        {
            // Signing filled in by the owner in Project Settings > Player of the open Editor: use it as it is and leave
            // it there afterwards (the passwords live only in that Editor session; never read or logged here).
            bool fromEditor = PlayerSettings.Android.useCustomKeystore && File.Exists(PlayerSettings.Android.keystoreName)
                              && !string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName)
                              && !string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) && !string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass);
            if (!fromEditor)
            {
                if (!File.Exists(SigningFile)) { Debug.LogError("[AndroidBuild] " + SigningFile + " is missing (keystore path and alias)."); return false; }
                var sig = JsonUtility.FromJson<Signing>(File.ReadAllText(SigningFile));
                string storePass = System.Environment.GetEnvironmentVariable("KF_KEYSTORE_PASS");
                string keyPass = System.Environment.GetEnvironmentVariable("KF_KEY_PASS");
                if (string.IsNullOrEmpty(sig?.keystore) || !File.Exists(sig.keystore)) { Debug.LogError("[AndroidBuild] keystore not found: " + sig?.keystore); return false; }
                if (string.IsNullOrEmpty(storePass) || string.IsNullOrEmpty(keyPass)) { Debug.LogError("[AndroidBuild] set KF_KEYSTORE_PASS and KF_KEY_PASS, or fill the keystore in Project Settings > Player."); return false; }
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = sig.keystore;
                PlayerSettings.Android.keyaliasName = sig.alias;
                PlayerSettings.Android.keystorePass = storePass;
                PlayerSettings.Android.keyaliasPass = keyPass;
            }
            Debug.Log("[AndroidBuild] signing with alias " + PlayerSettings.Android.keyaliasName + (fromEditor ? " (from Player Settings)" : " (from signing.local.json and the environment)"));
            Directory.CreateDirectory(Path.GetDirectoryName(ReleaseAabPath));
            EditorUserBuildSettings.buildAppBundle = true;
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            System.Action restoreAds = () => { };
            try
            {
                AppIcons.Apply();
                restoreAds = ApplyReleaseAds();
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { PlaySceneBuilder.ScenePath },
                    locationPathName = ReleaseAabPath,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None,
                });
                var s = report.summary;
                Debug.Log($"[AndroidBuild] release {s.result}: {s.outputPath}, {s.totalSize / (1024 * 1024)} MB, {s.totalErrors} errors, {s.totalTime}");
                return s.result == BuildResult.Succeeded;
            }
            finally
            {
                restoreAds();
                if (!fromEditor)
                {
                    // keep the personal path and the passwords out of ProjectSettings (which is in git)
                    PlayerSettings.Android.keystorePass = "";
                    PlayerSettings.Android.keyaliasPass = "";
                    PlayerSettings.Android.keystoreName = "";
                    PlayerSettings.Android.keyaliasName = "";
                    PlayerSettings.Android.useCustomKeystore = false;
                }
                EditorUserBuildSettings.buildAppBundle = false;
            }
        }

        public static void ReleaseAabBatch()
        {
            bool ok = false;
            try { ok = ReleaseAab(); }
            catch (System.Exception e) { Debug.LogException(e); }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        public static void DevApkBatch()
        {
            bool ok = false;
            try { ok = DevApk(); }
            catch (System.Exception e) { Debug.LogException(e); }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
