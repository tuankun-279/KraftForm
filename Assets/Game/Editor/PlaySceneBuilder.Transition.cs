using KraftForm.Game;
using KraftForm.UI;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.EditorTools
{
    // The screen transition layer (owner pick "E, triangle tiles", 2026-12-07): its own overlay canvas above the UI
    // prefab, so it is never part of a snapshot, and the camera that renders the new screen of a back transition.
    public static partial class PlaySceneBuilder
    {
        static ScreenTransition BuildTransition(Camera worldCamera, Canvas mainCanvas)
        {
            var capGo = new GameObject("CaptureCamera");
            var cap = capGo.AddComponent<Camera>();
            cap.CopyFrom(worldCamera);
            cap.enabled = false;

            var root = new GameObject("Transition", typeof(RectTransform));
            root.layer = LayerMask.NameToLayer("UI");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;   // over the UI prefab and its popups
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0;
            root.AddComponent<GraphicRaycaster>();

            var backdrop = Node("Backdrop", root.transform);
            Stretch(backdrop);
            var raw = backdrop.gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            raw.color = Color.white;   // a snapshot: shown as captured
            raw.enabled = false;

            var tilesRt = Node("Tiles", root.transform);
            Stretch(tilesRt);
            tilesRt.gameObject.AddComponent<CanvasRenderer>();
            var tiles = tilesRt.gameObject.AddComponent<TriangleTilesGraphic>();
            tiles.raycastTarget = false;
            tiles.color = Color.white;
            tiles.enabled = false;

            // last: eats every tap while input is blocked (transparent role, never visible)
            var blockRt = Node("Blocker", root.transform);
            Stretch(blockRt);
            var blocker = Paint(blockRt, UiRole.Transparent, 1, true, Scrim);
            blocker.enabled = false;

            var t = root.AddComponent<ScreenTransition>();
            t.MainCanvas = mainCanvas;
            t.WorldCamera = worldCamera;
            t.CaptureCamera = cap;
            t.Blocker = blocker;
            t.Backdrop = raw;
            t.Tiles = tiles;
            return t;
        }
    }
}
