using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace KraftForm.EditorTools
{
    /// <summary>
    /// Packs the UI art into one sprite atlas (Tools/KraftForm/Build Atlases):
    /// Art/Atlases/UI.spriteatlasv2 holds the folders in <see cref="ArtPaths.AtlasFolders"/> (and the logo), so screens
    /// batch into few draw calls. Backgrounds stay separate full-screen images. Run it again after changing any UI image.
    /// </summary>
    public static class AtlasBuilder
    {
        [MenuItem("Tools/KraftForm/Build Atlases")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(ArtPaths.Atlases);
            BuildUiAtlas();
            AssetDatabase.SaveAssets();
            Debug.Log("[KraftForm] Atlases built.");
        }

        public static void BuildUiAtlas()
        {
            if (!AssetDatabase.IsValidFolder(ArtPaths.Atlases)) AssetDatabase.CreateFolder(ArtPaths.Root, "Atlases");
            string path = ArtPaths.Atlases + "/UI.spriteatlasv2";
            var atlas = new SpriteAtlasAsset();
            var content = new List<Object>();
            foreach (var folder in ArtPaths.AtlasFolders)
            {
                var f = AssetDatabase.LoadAssetAtPath<DefaultAsset>(ArtPaths.UI + "/" + folder);
                if (f != null) content.Add(f);
            }
            var logo = ArtPaths.Sprite("logo_mark");
            if (logo != null) content.Add(logo);
            atlas.Add(content.ToArray());
            SpriteAtlasAsset.Save(atlas, path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(path);
            importer.packingSettings = new SpriteAtlasPackingSettings
            {
                padding = 4, enableRotation = false, enableTightPacking = false, enableAlphaDilation = true, blockOffset = 1,
            };
            importer.textureSettings = new SpriteAtlasTextureSettings
            {
                readable = false, generateMipMaps = false, sRGB = true, filterMode = FilterMode.Bilinear, anisoLevel = 0,
            };
            var platform = importer.GetPlatformSettings("DefaultTexturePlatform");
            platform.maxTextureSize = 4096;
            platform.textureCompression = TextureImporterCompression.Compressed;
            importer.SetPlatformSettings(platform);
            importer.includeInBuild = true;
            importer.SaveAndReimport();
            var packed = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
            if (packed != null) SpriteAtlasUtility.PackAtlases(new[] { packed }, EditorUserBuildSettings.activeBuildTarget);
        }
    }
}
