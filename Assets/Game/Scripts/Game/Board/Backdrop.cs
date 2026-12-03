using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>
    /// The kraft paper background behind every screen (the reference's body background, --bg): the theme colour
    /// times the generated, seamless kraft paper grain, drawn by the camera as one quad before the board and the UI.
    /// One draw call.
    /// </summary>
    public sealed class Backdrop : MonoBehaviour
    {
        public GameTheme Theme;
        public Material Material;
        public Camera Camera;
        public Canvas Canvas;

        BoardBatch _batch;

        void Awake()
        {
            _batch = new BoardBatch(Material) { Camera = Camera, Layer = Camera != null ? Camera.gameObject.layer : 0, BaseZ = 1f };
            if (Theme != null) _batch.FiberB = Theme.Board.FiberB;
        }

        void LateUpdate()
        {
            if (Theme == null || Camera == null) return;
            float w = Camera.pixelWidth, h = Camera.pixelHeight;
            // one world unit = one screen pixel, origin bottom-left (the board view draws in the same space)
            Camera.orthographic = true;
            Camera.orthographicSize = h / 2;
            Camera.transform.SetPositionAndRotation(new Vector3(w / 2, h / 2, -10), Quaternion.identity);
            float pxPerCss = (Canvas != null ? Canvas.rootCanvas.scaleFactor : 1f) * 3f;
            _batch.Begin();
            // z +1: behind the board quads (z 0 and closer)
            _batch.AddRotated(BoardBatch.Kind.Fibers, 0, 0, w, h, Theme.CameraBackground, Theme.Board.FiberA, pxPerCss, false, 0, 0, 0);
            _batch.End();
        }
    }
}
