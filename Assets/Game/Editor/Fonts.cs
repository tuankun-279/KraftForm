using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace KraftForm.EditorTools
{
    /// <summary>
    /// The reference's fonts as TextMeshPro SDF assets: Lexend (--fb, body: 400, 600, 700) and Baloo 2 ExtraBold (--fd,
    /// headings). Both SIL Open Font License 1.1 (Art/Fonts/OFL-*.txt), static TTFs from Google Fonts (owner OK
    /// 2026-12-03). Dynamic atlases, pre-filled with ASCII and every Vietnamese letter; LiberationSans (TMP Essentials)
    /// is the fallback for symbols Lexend lacks (the silhouette glyphs). <c>Tools/KraftForm/Build/Fonts</c>.
    /// </summary>
    public static class Fonts
    {
        public const string Folder = ArtPaths.Fonts;

        public static TMP_FontAsset Regular => Load("Lexend-Regular SDF");
        public static TMP_FontAsset Semi => Load("Lexend-SemiBold SDF");
        public static TMP_FontAsset Bold => Load("Lexend-Bold SDF");
        public static TMP_FontAsset Display => Load("Baloo2-ExtraBold SDF");

        const string Vietnamese = "ăâđêôơưàảãáạằẳẵắặầẩẫấậèẻẽéẹềểễếệìỉĩíịòỏõóọồổỗốộờởỡớợùủũúụừửữứựỳỷỹýỵ";

        static TMP_FontAsset Load(string name) => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Folder + "/" + name + ".asset") ?? TMP_Settings.defaultFontAsset;

        [MenuItem("Tools/KraftForm/Build/Fonts")]
        public static void Build()
        {
            foreach (var n in new[] { "Lexend-Regular", "Lexend-SemiBold", "Lexend-Bold", "Baloo2-ExtraBold" }) Make(n);
            AssetDatabase.SaveAssets();
        }

        static void Make(string file)
        {
            string path = Folder + "/" + file + " SDF.asset";
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path) != null) return;
            var font = AssetDatabase.LoadAssetAtPath<Font>(Folder + "/" + file + ".ttf");
            if (font == null) { Debug.LogWarning("[Fonts] missing " + file + ".ttf"); return; }
            var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fa.name = file + " SDF";
            AssetDatabase.CreateAsset(fa, path);
            var tex = fa.atlasTextures[0];
            tex.name = fa.name + " Atlas";
            AssetDatabase.AddObjectToAsset(tex, fa);
            fa.material.name = fa.name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            string chars = "";
            for (char c = (char)32; c < 127; c++) chars += c;
            chars += Vietnamese + Vietnamese.ToUpperInvariant() + "·…–—“”‘’×";
            fa.TryAddCharacters(chars, out string missing);
            if (!string.IsNullOrEmpty(missing)) Debug.Log("[Fonts] " + file + " lacks: " + missing);
            if (TMP_Settings.defaultFontAsset != null)
                fa.fallbackFontAssetTable = new List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
        }
    }
}
