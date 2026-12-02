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
    /// Output: Builds/Android/KraftForm-dev.apk (not in git). Release builds (AAB, keystore) come later.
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

        public static void DevApkBatch()
        {
            bool ok = false;
            try { ok = DevApk(); }
            catch (System.Exception e) { Debug.LogException(e); }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
