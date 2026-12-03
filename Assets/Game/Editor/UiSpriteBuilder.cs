using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace KraftForm.EditorTools
{
    /// <summary>
    /// Draws the procedural UI shapes of the kraft paper look (white masks, tinted by the theme) from the CSS of the
    /// HTML5 reference: buttons with a cut top-right corner, folded corners, the ribbon of toasts and badges, the
    /// paper crane and the icons. Placeholder-free: these are the real shapes, so no ChatGPT art is needed for them.
    /// <c>Tools/KraftForm/Build/UI Sprites</c>. Sizes are in canvas units (3 per CSS px).
    /// </summary>
    public static class UiSpriteBuilder
    {
        public const string Common = ArtPaths.UI + "/Common";
        public const string Icons = ArtPaths.Icons;
        const int SS = 4;   // supersampling per axis

        [MenuItem("Tools/KraftForm/Build/UI Sprites")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(Common);
            Directory.CreateDirectory(Icons);
            // .btn: 12 px cut corner (36 units); .modal: 22 px (66 units). 9-slice.
            Mask(Common, "ui_cut12", 128, 128, (x, y) => (128 - x) + y >= 36, 40);
            Mask(Common, "ui_cut22", 160, 160, (x, y) => (160 - x) + y >= 66, 70);
            Mask(Common, "ui_rect", 16, 16, (x, y) => true, 4);
            // fold triangles at the top-right corner, legs f*sqrt2 (the 225deg gradient band); the clipped variants skip the cut
            foreach (int f in new[] { 8, 10, 11, 12, 22 })
            {
                int s = Mathf.RoundToInt(f * 3 * 1.41421f);
                Mask(Common, "ui_fold" + f, s, s, (x, y) => x >= y, 0);
            }
            {
                int s = Mathf.RoundToInt(12 * 3 * 1.41421f);
                Mask(Common, "ui_fold12cut", s, s, (x, y) => x >= y && (s - x) + y >= 36, 0);
                int m = Mathf.RoundToInt(22 * 3 * 1.41421f);
                Mask(Common, "ui_fold22cut", m, m, (x, y) => x >= y && (m - x) + y >= 66, 0);
            }
            // the lighter half of a folded paper square (logo marks, stars): the upper-left triangle
            Mask(Common, "ui_half", 64, 64, (x, y) => x + y < 64, 0);
            // ribbon (toasts, badges): 6 px notches at both ends
            Mask(Common, "ui_ribbon", 96, 48, (x, y) => { double n = 18 * (1 - Math.Abs(2.0 * y / 48 - 1)); return x >= n && x <= 96 - n; }, 0, new Vector4(20, 0, 20, 0));
            Mask(Common, "ui_ring", 66, 66, (x, y) => { float d = Mathf.Sqrt((x - 33) * (x - 33) + (y - 33) * (y - 33)); return d <= 33 && d >= 33 - 9; }, 0);
            Mask(Common, "ui_circle", 64, 64, (x, y) => (x - 32) * (x - 32) + (y - 32) * (y - 32) <= 32 * 32, 0);
            // paper crane, viewBox 100 x 64, three tones (k1 paper, k2 fold, k3 shade)
            const float CS = 3f;
            var k1 = new[] { new[] { 50f, 28, 74, 6, 57, 37 }, new[] { 35f, 40, 12, 17, 41, 43 } };
            var k2 = new[] { new[] { 50f, 28, 30, 2, 46, 37 }, new[] { 65f, 40, 94, 21, 61, 45 } };
            var k3 = new[] { new[] { 35f, 40, 50, 28, 65, 40, 50, 50 }, new[] { 12f, 17, 5, 24, 16, 21 } };
            Mask(Common, "crane_k1", 300, 192, (x, y) => InAny(k1, x / CS, y / CS), 0);
            Mask(Common, "crane_k2", 300, 192, (x, y) => InAny(k2, x / CS, y / CS), 0);
            Mask(Common, "crane_k3", 300, 192, (x, y) => InAny(k3, x / CS, y / CS), 0);
            // icons, viewBox 16 x 16 drawn at 96 px (stroke widths from the SVGs)
            const float I = 6f;
            Mask(Icons, "icon_settings", 96, 96, (x, y) =>
            {
                float u = x / I, v = y / I, d = Mathf.Sqrt((u - 8) * (u - 8) + (v - 8) * (v - 8));
                if (Mathf.Abs(d - 2.4f) <= 0.8f) return true;
                float[] rays = { 8, 1.5f, 8, 3.5f, 8, 12.5f, 8, 14.5f, 1.5f, 8, 3.5f, 8, 12.5f, 8, 14.5f, 8,
                                 3.4f, 3.4f, 4.8f, 4.8f, 11.2f, 11.2f, 12.6f, 12.6f, 3.4f, 12.6f, 4.8f, 11.2f, 11.2f, 4.8f, 12.6f, 3.4f };
                for (int i = 0; i < rays.Length; i += 4) if (Seg(u, v, rays[i], rays[i + 1], rays[i + 2], rays[i + 3]) <= 0.8f) return true;
                return false;
            }, 0);
            Mask(Icons, "icon_back", 96, 96, (x, y) => { float u = x / I, v = y / I; return Seg(u, v, 10, 3, 5, 8) <= 1f || Seg(u, v, 5, 8, 10, 13) <= 1f; }, 0);
            Mask(Icons, "icon_check", 96, 96, (x, y) => { float u = x / I, v = y / I; return Seg(u, v, 3, 8.5f, 6.5f, 12) <= 1.1f || Seg(u, v, 6.5f, 12, 13, 4) <= 1.1f; }, 0);
            Mask(Icons, "icon_close", 96, 96, (x, y) => { float u = x / I, v = y / I; return Seg(u, v, 4, 4, 12, 12) <= 1f || Seg(u, v, 12, 4, 4, 12) <= 1f; }, 0);
            Mask(Icons, "icon_pause", 96, 96, (x, y) => { float u = x / I, v = y / I; return RoundRect(u, v, 3, 2, 3.5f, 12, 1) || RoundRect(u, v, 9.5f, 2, 3.5f, 12, 1); }, 0);
            AssetDatabase.SaveAssets();
            Debug.Log("[UiSpriteBuilder] UI sprites built");
        }

        static bool InAny(float[][] polys, float x, float y)
        {
            foreach (var p in polys) if (InPoly(p, x, y)) return true;
            return false;
        }

        static bool InPoly(float[] p, float x, float y)
        {
            bool inside = false;
            int n = p.Length / 2;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float xi = p[2 * i], yi = p[2 * i + 1], xj = p[2 * j], yj = p[2 * j + 1];
                if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
            }
            return inside;
        }

        static float Seg(float px, float py, float ax, float ay, float bx, float by)
        {
            float vx = bx - ax, vy = by - ay, t = Mathf.Clamp01(((px - ax) * vx + (py - ay) * vy) / (vx * vx + vy * vy));
            float dx = ax + vx * t - px, dy = ay + vy * t - py;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        static bool RoundRect(float u, float v, float x, float y, float w, float h, float r)
        {
            float qx = Mathf.Abs(u - (x + w / 2)) - (w / 2 - r), qy = Mathf.Abs(v - (y + h / 2)) - (h / 2 - r);
            return new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - r <= 0;
        }

        /// <summary>Rasterise a white mask (top-left origin, supersampled) and import it as a UI sprite.</summary>
        static void Mask(string folder, string name, int w, int h, Func<float, float, bool> inside, int border, Vector4? borders = null)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int hit = 0;
                    for (int sy = 0; sy < SS; sy++)
                        for (int sx = 0; sx < SS; sx++)
                            if (inside(x + (sx + 0.5f) / SS, y + (sy + 0.5f) / SS)) hit++;
                    byte a = (byte)Mathf.RoundToInt(255f * hit / (SS * SS));
                    px[(h - 1 - y) * w + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply();
            string path = folder + "/" + name + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.spritePixelsPerUnit = 100;
            ti.spriteBorder = borders ?? (border > 0 ? new Vector4(border, border, border, border) : Vector4.zero);
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(settings);
            ti.userData = "KraftForm-art";
            ti.SaveAndReimport();
        }

        public static Sprite Get(string folder, string name) => AssetDatabase.LoadAssetAtPath<Sprite>(folder + "/" + name + ".png");
    }
}
