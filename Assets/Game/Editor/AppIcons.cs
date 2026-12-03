using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

namespace KraftForm.EditorTools
{
    /// <summary>
    /// The app icon (generated with the Codex CLI, ArtRef/prompts/raw13_app_icon.txt, cut by ArtRef/tools/cut_batch2.py):
    /// Art/AppIcon/app_icon.png (1024, kraft with the red crane and the L of three squares) as the default and the
    /// Android legacy / round icons, and adaptive_background.png + adaptive_foreground.png (432) as the Android
    /// adaptive icon, the foreground inside the 66 % safe zone. Tools/KraftForm/Project/Apply App Icons; also run by
    /// the Android builds.
    /// </summary>
    public static class AppIcons
    {
        const string Folder = ArtPaths.Root + "/AppIcon";

        [MenuItem("Tools/KraftForm/Project/Apply App Icons")]
        public static void Apply()
        {
            var icon = Load("app_icon");
            var bg = Load("adaptive_background");
            var fg = Load("adaptive_foreground");
            if (icon == null) { Debug.LogWarning("[AppIcons] " + Folder + "/app_icon.png is missing"); return; }

            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            var android = UnityEditor.Build.NamedBuildTarget.Android;
            Fill(android, AndroidPlatformIconKind.Legacy, icon, null);
            Fill(android, AndroidPlatformIconKind.Round, icon, null);
            if (bg != null && fg != null) Fill(android, AndroidPlatformIconKind.Adaptive, bg, fg);
            AssetDatabase.SaveAssets();
            Debug.Log("[AppIcons] app icons applied");
        }

        static void Fill(UnityEditor.Build.NamedBuildTarget target, PlatformIconKind kind, Texture2D layer0, Texture2D layer1)
        {
            var icons = PlayerSettings.GetPlatformIcons(target, kind);
            foreach (var i in icons)
            {
                if (layer1 == null) i.SetTexture(layer0);
                else i.SetTextures(layer0, layer1);
            }
            PlayerSettings.SetPlatformIcons(target, kind, icons);
        }

        static Texture2D Load(string name)
        {
            string path = Folder + "/" + name + ".png";
            if (AssetImporter.GetAtPath(path) is TextureImporter ti && (ti.textureCompression != TextureImporterCompression.Uncompressed || ti.mipmapEnabled))
            {
                ti.textureType = TextureImporterType.Default;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.mipmapEnabled = false;
                ti.maxTextureSize = 1024;
                ti.alphaIsTransparency = name == "adaptive_foreground";
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
