using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.UI
{
    /// <summary>
    /// The clip shape of a popup card while it opens or closes (owner pick "E", 2026-12-07): an 8-corner polygon that
    /// goes from a point to a diamond (the card's edge midpoints) to the full card rectangle. Drawn as a triangle fan
    /// for a <see cref="Mask"/> on the same object (the mask graphic is not shown). Points are in this rect's local
    /// space; <see cref="SetShape"/> marks the mesh dirty.
    /// </summary>
    public sealed class DiamondClipGraphic : MaskableGraphic
    {
        Vector2 _c, _half;
        float _grow, _square;

        /// <summary>
        /// Card centre and half size in this rect's space; <paramref name="grow"/> 0..1 scales the diamond up from a
        /// point, <paramref name="square"/> 0..1 pushes its corners out to the rectangle's corners.
        /// </summary>
        public void SetShape(Vector2 centre, Vector2 half, float grow, float square)
        {
            _c = centre; _half = half; _grow = Mathf.Clamp01(grow); _square = Mathf.Clamp01(square);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Color32 col = color;
            float w = _half.x * _grow, h = _half.y * _grow;
            float k = 0.5f + 0.5f * _square;   // corner position: 1/2 on the diamond edge, 1 at the rectangle corner
            vh.AddVert(new Vector3(_c.x, _c.y), col, Vector4.zero);
            Add(vh, 0, h, col);
            Add(vh, w * k, h * k, col);
            Add(vh, w, 0, col);
            Add(vh, w * k, -h * k, col);
            Add(vh, 0, -h, col);
            Add(vh, -w * k, -h * k, col);
            Add(vh, -w, 0, col);
            Add(vh, -w * k, h * k, col);
            for (int i = 1; i <= 8; i++) vh.AddTriangle(0, i == 8 ? 1 : i + 1, i);
        }

        void Add(VertexHelper vh, float x, float y, Color32 col) => vh.AddVert(new Vector3(_c.x + x, _c.y + y), col, Vector4.zero);
    }
}
