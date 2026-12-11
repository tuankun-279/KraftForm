using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace KraftForm.EditorTools
{
    /// <summary>
    /// Where a build is written (owner 2026-12-10: pick the file name and folder at every build).
    /// From the menu: a Save dialog opens with a suggested name such as <c>KraftForm-0.2.0-vc2.aab</c> in the folder used
    /// last time (first time: Builds/Android); Cancel stops the build. Headless (batchmode): <c>-outputPath &lt;file&gt;</c>
    /// on the command line, otherwise the suggested name in Builds/Android.
    /// </summary>
    public static class BuildOutput
    {
        public const string DefaultFolder = "Builds/Android";
        public const string OutputArg = "-outputPath";
        const string FolderPrefKey = "KraftForm.BuildOutput.Folder.";

        /// <summary>The suggested file name: product-version-vcCode[-suffix].ext, e.g. KraftForm-0.2.0-vc2.aab.</summary>
        public static string SuggestedName(string product, string version, int versionCode, string extension, string suffix = "") =>
            Safe(product) + "-" + Safe(version) + "-vc" + versionCode + (string.IsNullOrEmpty(suffix) ? "" : "-" + Safe(suffix)) + "." + extension.TrimStart('.');

        static string Safe(string s)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s.Replace(' ', '_');
        }

        /// <summary>The value after <paramref name="flag"/> in the command line, or null.</summary>
        public static string Arg(string[] args, string flag)
        {
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return null;
        }

        /// <summary>
        /// The output path for one build, or null when the owner cancelled the dialog. <paramref name="extension"/> is
        /// "aab" or "apk"; <paramref name="suffix"/> marks the kind (e.g. "dev").
        /// </summary>
        public static string Choose(string extension, string suffix = "")
        {
            string name = SuggestedName(Application.productName, PlayerSettings.bundleVersion, PlayerSettings.Android.bundleVersionCode, extension, suffix);
            if (Application.isBatchMode)
            {
                string fromArgs = Arg(Environment.GetCommandLineArgs(), OutputArg);
                string path = string.IsNullOrEmpty(fromArgs) ? Path.Combine(DefaultFolder, name) : fromArgs;
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
                return path;
            }
            string key = FolderPrefKey + extension + (string.IsNullOrEmpty(suffix) ? "" : "-" + suffix);   // dev and release APKs apart
            string folder = EditorPrefs.GetString(key, "");
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) { Directory.CreateDirectory(DefaultFolder); folder = Path.GetFullPath(DefaultFolder); }
            string chosen = EditorUtility.SaveFilePanel("Save the " + extension.ToUpperInvariant() + " as", folder, name, extension);
            if (string.IsNullOrEmpty(chosen)) { Debug.Log("[BuildOutput] cancelled: nothing was built."); return null; }
            EditorPrefs.SetString(key, Path.GetDirectoryName(chosen));
            return chosen;
        }
    }
}
