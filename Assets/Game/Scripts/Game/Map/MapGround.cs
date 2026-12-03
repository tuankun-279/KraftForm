using System.Collections.Generic;
using KraftForm.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>
    /// The map ground (drawGround's strips of the HTML5 reference v9.1): one mesh for the whole map in world units,
    /// the generated paper ground texture tiled across it and tinted per region kind, blended over 80 units at each
    /// border. Rows are only emitted where the colour changes, so a long map stays a small mesh. Built once per map.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MapGround : MaskableGraphic
    {
        [Tooltip("Generated ground paper (Art/Map/ground.png), near white, tinted by the region colour.")]
        public Texture Texture;
        [Tooltip("World units per texture tile.")]
        public float Tile = 160;

        const float Step = 6, Margin = 10;
        readonly List<float> _d = new List<float>();
        readonly List<Color32> _c = new List<Color32>();

        public override Texture mainTexture => Texture != null ? Texture : s_WhiteTexture;

        /// <summary>Rebuild for a map: the ground colour of each region kind in <see cref="MapModel.Order"/> order.</summary>
        public void Build(MapModel m, IList<Color> kindColour, IList<string> kinds)
        {
            _d.Clear(); _c.Clear();
            double top = m.TopD + 600;
            Color32 prev = default;
            bool hasPrev = false;
            for (double d = -60; d <= top; d += Step)
            {
                m.BlendAt(d, out int a, out int b, out double t);
                var ca = kindColour[Mathf.Max(0, IndexOf(kinds, m.Zones[a].Kind))];
                var cb = kindColour[Mathf.Max(0, IndexOf(kinds, m.Zones[b].Kind))];
                Color32 c = Color.Lerp(ca, cb, (float)t);
                bool last = d + Step > top;
                if (!hasPrev || !Same(c, prev) || last)
                {
                    // close the constant run on its last row, so the blend starts exactly where the colour changes
                    if (hasPrev && _d[_d.Count - 1] < d - Step) { _d.Add((float)(d - Step)); _c.Add(prev); }
                    _d.Add((float)d); _c.Add(c);
                }
                prev = c; hasPrev = true;
            }
            var rt = rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(-Margin, -60);
            rt.sizeDelta = new Vector2((float)MapModel.VW + 2 * Margin, (float)top + 60);
            SetVerticesDirty();
        }

        static int IndexOf(IList<string> list, string s)
        {
            for (int i = 0; i < list.Count; i++) if (list[i] == s) return i;
            return -1;
        }

        static bool Same(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_d.Count < 2) return;
            // local space: pivot at (-Margin, -60) in content units, where content y is -worldY = distance d
            float w = (float)MapModel.VW + 2 * Margin, inv = 1f / Tile;
            for (int i = 0; i < _d.Count; i++)
            {
                float y = _d[i] + 60;
                var col = _c[i];
                col.r = (byte)(col.r * color.r); col.g = (byte)(col.g * color.g); col.b = (byte)(col.b * color.b);
                vh.AddVert(new Vector3(0, y), col, new Vector2(-Margin * inv, _d[i] * inv));
                vh.AddVert(new Vector3(w, y), col, new Vector2((w - Margin) * inv, _d[i] * inv));
                if (i > 0)
                {
                    int v = i * 2;
                    vh.AddTriangle(v - 2, v, v + 1);
                    vh.AddTriangle(v - 2, v + 1, v - 1);
                }
            }
        }
    }
}
