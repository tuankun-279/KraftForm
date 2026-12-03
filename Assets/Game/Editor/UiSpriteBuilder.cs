using UnityEditor;
using UnityEngine;

namespace KraftForm.EditorTools
{
    /// <summary>
    /// Where the builders find UI sprites. Every UI shape is generated art: the paper pieces (ArtRef/tools/cut_batch1.py)
    /// and the white shape kit, icons and effects (ArtRef/tools/cut_batch2.py), all tinted by the theme. Nothing is drawn
    /// in code.
    /// </summary>
    public static class UiSpriteBuilder
    {
        public const string Common = ArtPaths.UI + "/Common";
        public const string Icons = ArtPaths.Icons;

        public static Sprite Get(string folder, string name) => AssetDatabase.LoadAssetAtPath<Sprite>(folder + "/" + name + ".png");
    }
}
