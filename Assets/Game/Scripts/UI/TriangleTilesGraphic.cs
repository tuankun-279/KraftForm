using KraftForm.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.UI
{
    /// <summary>
    /// The screen transition's tiles (owner pick "E, triangle tiles", 2026-12-07): a snapshot of a screen cut into the
    /// 224 triangles of <see cref="TriangleTiles"/>, each flipping 180 degrees around its cell diagonal while it scales
    /// to 0.6, with a CSS-like perspective (1100 px on the 360 px frame). A tile is hidden past 90 degrees (back face).
    /// Forward: the old screen's tiles flip away, 400 ms each, cubic-bezier(.7,0,.84,0). Back: the new screen's tiles
    /// flip in, 507 ms each, cubic-bezier(.45,0,.55,1). One mesh (224 triangles, 672 vertices), rotated on the CPU, one
    /// draw call with the default UI shader; no allocation per frame.
    /// </summary>
    public sealed class TriangleTilesGraphic : MaskableGraphic
    {
        /// <summary>Durations of one tile (ms), already at the 0.75x speed.</summary>
        public const float ForwardMs = 400f, BackMs = 507f;
        const float PerspectiveCss = 1100f, FrameCss = 360f, EndScale = 0.6f;

        public readonly TriangleTiles Tiles = new TriangleTiles();

        Texture _tex;
        bool _flipV, _back;
        float _timeMs;

        public override Texture mainTexture => _tex != null ? _tex : s_WhiteTexture;

        /// <summary>One tile's duration for the current direction.</summary>
        public float TileMs => _back ? BackMs : ForwardMs;
        /// <summary>From the first tile starting to the last one finishing.</summary>
        public float TotalMs => TriangleTiles.SpreadMs + TileMs;
        public bool Back => _back;

        /// <summary>Start a wave from <paramref name="localOrigin"/> (this rect's local space) over <paramref name="snapshot"/>.</summary>
        public void Begin(Texture snapshot, bool flipV, Vector2 localOrigin, bool back)
        {
            _tex = snapshot;
            _flipV = flipV;
            _back = back;
            _timeMs = 0;
            var r = rectTransform.rect;
            Tiles.Layout(r.x, r.y, r.width, r.height);
            Tiles.SetOrigin(localOrigin.x, localOrigin.y);
            SetMaterialDirty();
            SetVerticesDirty();
        }

        /// <summary>Drop the snapshot (it goes back to the pool) and draw nothing.</summary>
        public void End()
        {
            _tex = null;
            SetMaterialDirty();
            SetVerticesDirty();
        }

        public void SetTime(float ms)
        {
            _timeMs = ms;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_tex == null) return;
            var t = Tiles;
            float w = t.W, h = t.H;
            if (w <= 0 || h <= 0) return;
            float px = t.X + w * 0.5f, py = t.Y + h * 0.5f;   // perspective origin: the frame's centre
            float p = PerspectiveCss / FrameCss * w;
            float dur = TileMs;
            var ease = _back ? CubicBezierEase.FlipIn : CubicBezierEase.FlipOut;
            Color32 col = color;
            for (int i = 0; i < TriangleTiles.Count; i++)
            {
                float e = ease.Eval((_timeMs - t.DelayMs[i]) / dur);
                float deg = _back ? 180f * (1 - e) : 180f * e;
                float s = _back ? EndScale + (1 - EndScale) * e : 1 - (1 - EndScale) * e;
                float rad = deg * Mathf.Deg2Rad, cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
                bool hidden = cos < 0;   // backface-visibility: hidden
                float cx = t.Px[i], cy = t.Py[i], ax = t.Ax[i], ay = t.Ay[i];
                for (int k = 0; k < 3; k++)
                {
                    int j = i * 3 + k;
                    float vx = t.Vx[j], vy = t.Vy[j];
                    float u = (vx - t.X) / w, v = (vy - t.Y) / h;
                    if (_flipV) v = 1 - v;
                    if (hidden) { vh.AddVert(new Vector3(t.Cx[i], t.Cy[i], 0), col, new Vector4(u, v, 0, 0)); continue; }
                    // around the cell diagonal: axis (ax, ay, 0) through the cell centre (Rodrigues), after the scale
                    float dx = (vx - cx) * s, dy = (vy - cy) * s;
                    float dot = (ax * dx + ay * dy) * (1 - cos);
                    float rx = dx * cos + ax * dot, ry = dy * cos + ay * dot;
                    float rz = (ax * dy - ay * dx) * sin;
                    float x = cx + rx, y = cy + ry;
                    float f = p / Mathf.Max(1f, p - rz);
                    vh.AddVert(new Vector3(px + (x - px) * f, py + (y - py) * f, 0), col, new Vector4(u, v, 0, 0));
                }
                vh.AddTriangle(i * 3, i * 3 + 1, i * 3 + 2);
            }
        }
    }
}
