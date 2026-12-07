using UnityEngine;

namespace KraftForm.UI
{
    /// <summary>Screen points of UI rects, for transitions that start at a tapped button.</summary>
    public static class UiPoints
    {
        static readonly Vector3[] Corners = new Vector3[4];

        /// <summary>The camera that draws <paramref name="rt"/>'s canvas (null for an overlay canvas).</summary>
        public static Camera CameraOf(Transform rt)
        {
            var canvas = rt.GetComponentInParent<Canvas>();
            if (canvas == null) return null;
            var root = canvas.rootCanvas;
            return root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
        }

        /// <summary>The centre of a UI rect in screen pixels.</summary>
        public static Vector2 CentreOnScreen(RectTransform rt)
        {
            rt.GetWorldCorners(Corners);
            return RectTransformUtility.WorldToScreenPoint(CameraOf(rt), (Corners[0] + Corners[2]) * 0.5f);
        }

        /// <summary>The middle of the screen in pixels.</summary>
        public static Vector2 ScreenCentre => new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
    }
}
