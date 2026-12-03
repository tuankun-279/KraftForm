using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>
    /// A ribbon along a polyline in map world units (ribbonPath of the HTML5 reference v9.1): the road and the rivers
    /// and streams. The generated strip texture runs across the ribbon (u 0..1, edge to edge) and repeats along it.
    /// Built once per map; RectMask2D culls it by its bounds.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MapRibbon : MaskableGraphic
    {
        [Tooltip("Strip texture (Art/Map/road.png or water.png), the long side along the ribbon.")]
        public Texture Texture;
        [Tooltip("Length of one texture repeat, in ribbon widths.")]
        public float RepeatWidths = 4;

        readonly List<Vector2> _p = new List<Vector2>();
        float _half;
        Vector2 _min;

        public override Texture mainTexture => Texture != null ? Texture : s_WhiteTexture;

        /// <summary>Points in world units (y down, as the reference); half width in world units.</summary>
        public void Build(IList<double> xs, IList<double> ys, double half)
        {
            _p.Clear();
            _half = (float)half;
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            for (int i = 0; i < xs.Count; i++)
            {
                // content space: y up = -world y
                var p = new Vector2((float)xs[i], (float)-ys[i]);
                _p.Add(p);
                x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y);
            }
            if (_p.Count == 0) { x0 = y0 = x1 = y1 = 0; }
            _min = new Vector2(x0 - _half, y0 - _half);
            var rt = rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = _min;
            rt.sizeDelta = new Vector2(x1 - x0 + 2 * _half, y1 - y0 + 2 * _half);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            int n = _p.Count;
            if (n < 2) return;
            float along = 0, rep = 1f / Mathf.Max(1e-3f, RepeatWidths * 2 * _half);
            Color32 c = color;
            for (int j = 0; j < n; j++)
            {
                var a = _p[Mathf.Max(0, j - 1)];
                var b = _p[Mathf.Min(n - 1, j + 1)];
                var d = b - a;
                float l = d.magnitude;
                var nrm = l > 1e-5f ? new Vector2(-d.y, d.x) / l : Vector2.up;
                if (j > 0) along += (_p[j] - _p[j - 1]).magnitude;
                var p = _p[j] - _min;
                vh.AddVert(p + nrm * _half, c, new Vector2(0, along * rep));
                vh.AddVert(p - nrm * _half, c, new Vector2(1, along * rep));
                if (j > 0)
                {
                    int v = j * 2;
                    vh.AddTriangle(v - 2, v, v + 1);
                    vh.AddTriangle(v - 2, v + 1, v - 1);
                }
            }
        }
    }
}
