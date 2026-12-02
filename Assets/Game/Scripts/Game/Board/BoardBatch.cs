using UnityEngine;
using UnityEngine.Rendering;

namespace KraftForm.Game
{
    /// <summary>
    /// Collects board quads for one frame and draws them with Graphics.RenderMeshInstanced and the
    /// KraftForm/BoardInstanced shader. Quads inside one call blend in the order they were added (the reference's
    /// painter order); a full batch flushes into a new call drawn a little closer to the camera, so order holds across
    /// calls too. No allocation after construction.
    /// </summary>
    public sealed class BoardBatch
    {
        /// <summary>Keep in step with the #defines in BoardInstanced.shader.</summary>
        public enum Kind { Rect = 0, Fold = 1, FoldFlip = 2, Diamond = 3, Circle = 4, Triangle = 5, RoundOutline = 6, RoundFill = 7, DashH = 8, DashV = 9, Soft = 10, Corner = 11 }

        public const int Capacity = 1023;
        const int MaxCalls = 4;

        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int Color2Id = Shader.PropertyToID("_Color2");
        static readonly int ShapeId = Shader.PropertyToID("_Shape");
        static readonly int ClipId = Shader.PropertyToID("_Clip");
        static readonly int CreaseId = Shader.PropertyToID("_Crease");

        readonly Material _material;
        readonly Mesh _quad;
        readonly Matrix4x4[] _m = new Matrix4x4[Capacity];
        readonly Vector4[] _c = new Vector4[Capacity], _c2 = new Vector4[Capacity], _shape = new Vector4[Capacity], _clip = new Vector4[Capacity];
        readonly MaterialPropertyBlock[] _blocks = new MaterialPropertyBlock[MaxCalls];
        int _count, _call;
        float _z;

        /// <summary>Draw calls issued by the last frame (for the perf budget).</summary>
        public int CallsLastFrame { get; private set; }
        public int QuadsLastFrame { get; private set; }
        int _quads;

        public Camera Camera;
        /// <summary>The crease line of folded cells (theme colour).</summary>
        public Color Crease = new Color(1, 1, 1, 0.55f);
        public int Layer;

        /// <summary>The clip used by <see cref="Add"/> (world px: xmin, ymin, xmax, ymax). Default: no clip.</summary>
        public Vector4 Clip = NoClip;
        public static readonly Vector4 NoClip = new Vector4(-1e6f, -1e6f, 1e6f, 1e6f);

        public BoardBatch(Material material)
        {
            _material = material;
            _quad = new Mesh { name = "BoardQuad" };
            _quad.SetVertices(new[] { new Vector3(0, 0), new Vector3(1, 0), new Vector3(0, 1), new Vector3(1, 1) });
            _quad.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) });
            _quad.SetTriangles(new[] { 0, 2, 1, 2, 3, 1 }, 0);
            _quad.bounds = new Bounds(new Vector3(0.5f, 0.5f), Vector3.one);
            for (int i = 0; i < MaxCalls; i++) _blocks[i] = new MaterialPropertyBlock();
        }

        public void Begin()
        {
            _count = 0; _call = 0; _z = 0; _quads = 0;
            Clip = NoClip;
        }

        /// <summary>
        /// Add a quad at world px (x, y) = bottom-left, size (w, h). <paramref name="color"/> and <paramref name="color2"/>
        /// are gamma colours (converted here); <paramref name="raw2"/> passes color2 unconverted (line widths, dash lengths).
        /// </summary>
        public void Add(Kind kind, float x, float y, float w, float h, Color color, Color color2 = default, float radius = 0, bool raw2 = false)
        {
            if (w <= 0 || h <= 0 || color.a <= 0) return;
            if (_count == Capacity) Flush();
            int i = _count++;
            _m[i] = Matrix4x4.TRS(new Vector3(x, y, _z), Quaternion.identity, new Vector3(w, h, 1));
            _c[i] = color.linear;
            _c2[i] = raw2 ? (Vector4)color2 : (Vector4)color2.linear;
            _shape[i] = new Vector4((float)kind, radius, w, h);
            _clip[i] = Clip;
        }

        public void End()
        {
            Flush();
            CallsLastFrame = _call;
            QuadsLastFrame = _quads;
        }

        void Flush()
        {
            if (_count == 0) return;
            if (_call >= MaxCalls) { _count = 0; return; }   // over budget: drop rather than allocate
            var block = _blocks[_call];
            block.SetVectorArray(ColorId, _c);
            block.SetVectorArray(Color2Id, _c2);
            block.SetVectorArray(ShapeId, _shape);
            block.SetVectorArray(ClipId, _clip);
            block.SetColor(CreaseId, Crease);
            var rp = new RenderParams(_material)
            {
                matProps = block,
                // no camera filter: with the URP 2D renderer a camera-filtered RenderMeshInstanced is never drawn
                // (Unity 6000.0.76, URP 17.0.4); the layer keeps it to the cameras that render that layer
                layer = Layer,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                worldBounds = new Bounds(Vector3.zero, new Vector3(1e6f, 1e6f, 1e3f)),
            };
            Graphics.RenderMeshInstanced(rp, _quad, 0, _m, _count);
            _quads += _count;
            _count = 0;
            _call++;
            _z -= 0.01f;   // the next call is closer to the camera, so it sorts on top
        }
    }
}
