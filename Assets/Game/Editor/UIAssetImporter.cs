using System.IO;
using UnityEditor;
using UnityEngine;

namespace KraftForm.EditorTools
{
    /// <summary>
    /// Import settings for the UI art (folders in <see cref="ArtPaths"/>). Only import settings: no UI is built here.
    /// Sprites under Art/UI get no mipmaps and no compression (the UI atlas compresses them once). The rounded shapes
    /// named in <see cref="NineSlice"/> get 9-slice borders from their corner radius. Backgrounds may be 2048 px, the
    /// app icon and the Brand folder 1024, everything else 512.
    /// Applied once per file (marked in the importer's user data); after that changes made in the inspector or Sprite
    /// Editor are kept. <see cref="Reapply"/> clears the mark and imports again.
    /// </summary>
    public sealed class UIAssetImporter : AssetPostprocessor
    {
        const string Marker = "KraftForm-art";
        /// <summary>UI/Common shapes that stretch with 9-slice borders. Add the names your art uses.</summary>
        public static readonly string[] NineSlice = { "ui_button", "ui_card", "ui_pill", "ui_square", "ui_bar", "ui_frame" };

        /// <summary>
        /// 9-slice borders (left, bottom, right, top; px) of the generated paper pieces (ArtRef/tools/cut_batch1.py):
        /// wide enough to keep the cut and folded top-right corner (about 48 px) whole, and the ribbon's notched ends.
        /// </summary>
        public static readonly System.Collections.Generic.Dictionary<string, Vector4> PaperBorders = new System.Collections.Generic.Dictionary<string, Vector4>
        {
            { "paper_card", new Vector4(60, 60, 60, 60) },
            { "paper_button", new Vector4(56, 56, 56, 56) },
            { "paper_button_flap", new Vector4(56, 56, 56, 56) },
            { "paper_card_flap", new Vector4(60, 60, 60, 60) },
            { "paper_tile", new Vector4(54, 54, 54, 54) },
            { "paper_tile_flap", new Vector4(54, 54, 54, 54) },
            { "paper_ribbon", new Vector4(46, 0, 46, 0) },
            // the white shape kit (ArtRef/prompts/raw16_shape_kit.txt): plain sheet, rounded square, bar, strip, tape
            { "kit_paper", new Vector4(12, 12, 12, 12) },
            { "kit_round", new Vector4(34, 34, 34, 34) },
            { "kit_round_line", new Vector4(34, 34, 34, 34) },
            { "kit_bar", new Vector4(24, 0, 24, 0) },
            { "kit_strip", new Vector4(16, 0, 16, 0) },
            { "kit_tape", new Vector4(20, 0, 20, 0) },
        };

        void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (path.StartsWith(ArtPaths.MapTextures + "/")) { MapTexture(path); return; }
            if (!path.StartsWith(ArtPaths.UI + "/")) return;
            if (!(assetImporter is TextureImporter ti)) return;
            if (ti.userData != null && ti.userData.Contains(Marker)) return;

            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.sRGBTexture = true;
            string name = Path.GetFileNameWithoutExtension(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.maxTextureSize = path.Contains("/Backgrounds/") ? 2048 : name == "app_icon" || path.Contains("/Brand/") ? 1024 : 512;
            // sprites are packed into the UI atlas, which is compressed once; the full-screen backgrounds are not
            ti.textureCompression = path.Contains("/Backgrounds/") ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed;
            if (PaperBorders.TryGetValue(name, out var pb))
            {
                ti.spriteBorder = pb;
                var ps = new TextureImporterSettings();
                ti.ReadTextureSettings(ps);
                ps.spriteMeshType = SpriteMeshType.FullRect;
                ti.SetTextureSettings(ps);
            }
            else if (System.Array.IndexOf(NineSlice, name) >= 0)
            {
                float b = Border(path);
                if (b <= 0f) return;   // leave it unmarked so the next import tries again
                ti.spriteBorder = new Vector4(b, b, b, b);
                var settings = new TextureImporterSettings();
                ti.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                ti.SetTextureSettings(settings);
            }
            ti.userData = Marker;
        }

        /// <summary>
        /// Map ground, road and water: plain textures that tile in world units (ground mirrored, so any edge seam
        /// disappears; road and water repeat along the ribbon), with mipmaps since the map is drawn at many scales.
        /// </summary>
        void MapTexture(string path)
        {
            if (!(assetImporter is TextureImporter ti)) return;
            if (ti.userData != null && ti.userData.Contains(Marker)) return;
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.alphaSource = TextureImporterAlphaSource.None;
            ti.mipmapEnabled = true;
            ti.wrapModeU = path.EndsWith("ground.png") ? TextureWrapMode.Mirror : TextureWrapMode.Clamp;
            ti.wrapModeV = path.EndsWith("ground.png") ? TextureWrapMode.Mirror : TextureWrapMode.Repeat;
            ti.maxTextureSize = 512;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.userData = Marker;
        }

        /// <summary>Import every UI texture again with the rules above.</summary>
        public static void Reapply()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtPaths.UI }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue;
                ti.userData = "";
                ti.SaveAndReimport();
            }
        }

        /// <summary>Corner radius of a rounded shape: where its top edge becomes straight, plus a little.</summary>
        public static float Border(string path)
        {
            if (!File.Exists(path)) return 0f;
            var tex = new Texture2D(2, 2);
            tex.LoadImage(File.ReadAllBytes(path));
            int w = tex.width, h = tex.height;
            int y = h - 1 - Mathf.Max(1, h / 64);
            int first = 0;
            for (int x = 0; x < w / 2; x++) if (tex.GetPixel(x, y).a > 0.5f) { first = x; break; }
            // walk down from the top row until the left edge is straight
            int r = first;
            for (int yy = h - 1; yy > h / 2; yy--)
            {
                int fx = 0;
                for (int x = 0; x < w / 2; x++) if (tex.GetPixel(x, yy).a > 0.5f) { fx = x; break; }
                if (fx <= 1) { r = Mathf.Max(r, h - 1 - yy); break; }
            }
            Object.DestroyImmediate(tex);
            float max = Mathf.Min(w, h) * 0.5f - 1f;
            return Mathf.Min(max, r + 4f);
        }
    }
}
