using UnityEngine;

namespace KraftForm.UI
{
    /// <summary>
    /// Screen-sized render textures for the screen transition, from Unity's temporary pool. Every <see cref="Get"/> is
    /// paired with a <see cref="Release"/>; <see cref="Live"/> counts the ones not given back (tests check it returns to 0).
    /// </summary>
    public static class ScreenSnapshot
    {
        /// <summary>Snapshots taken and not released yet.</summary>
        public static int Live { get; private set; }

        /// <summary>
        /// A capture of the back buffer is upside down where texture v starts at the top (D3D, Metal, Vulkan); a camera
        /// render into a texture is not.
        /// </summary>
        public static bool ScreenCaptureFlipped => SystemInfo.graphicsUVStartsAtTop;

        /// <summary>A screen-sized texture (sRGB colour, depth and stencil for masked UI).</summary>
        public static RenderTexture Get()
        {
            var rt = RenderTexture.GetTemporary(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height), 24,
                RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.filterMode = FilterMode.Bilinear;
            rt.wrapMode = TextureWrapMode.Clamp;
            Live++;
            return rt;
        }

        /// <summary>Copy what is on screen into <paramref name="rt"/>. Call at the end of a frame (WaitForEndOfFrame).</summary>
        public static void CaptureScreen(RenderTexture rt) => ScreenCapture.CaptureScreenshotIntoRenderTexture(rt);

        public static void Release(ref RenderTexture rt)
        {
            if (rt == null) return;
            RenderTexture.ReleaseTemporary(rt);
            rt = null;
            Live--;
        }
    }
}
