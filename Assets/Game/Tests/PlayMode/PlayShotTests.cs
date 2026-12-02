using System.Collections;
using System.IO;
using KraftForm.Core;
using KraftForm.Game;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace KraftForm.Tests
{
    /// <summary>
    /// Screenshots of the play screen for the side-by-side check against the HTML5 reference. Explicit: run with
    /// <c>-testFilter PlayShotTests</c> in a batch run with graphics. Output folder: env KF_SHOTS_DIR, else Logs/shots.
    /// </summary>
    [Explicit("Screenshots for the owner; run on demand.")]
    public class PlayShotTests
    {
        const string Scene = "Assets/Game/Scenes/Play.unity";

        static string Dir
        {
            get
            {
                var d = System.Environment.GetEnvironmentVariable("KF_SHOTS_DIR");
                if (string.IsNullOrEmpty(d)) d = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "shots");
                Directory.CreateDirectory(d);
                return d;
            }
        }

        static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        RenderTexture _rt;

        // Batch runs have a fixed 640x480 screen and no end-of-frame, so the camera renders the board and the HUD
        // (switched to a camera canvas) into a phone-sized RenderTexture instead.
        IEnumerator Shot(string name, int w, int h)
        {
            yield return null;
            var prev = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            var path = Path.Combine(Dir, name + "-" + w + "x" + h + ".png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Debug.Log($"[Perf] shot {path}");
            Object.Destroy(tex);
        }

        [TearDown]
        public void Release()
        {
            if (_rt == null) return;
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (c.targetTexture == _rt) c.targetTexture = null;
            _rt.Release(); Object.Destroy(_rt); _rt = null;
        }

        [UnityTest]
        public IEnumerator PlayScreen([Values(1080, 720)] int width)
        {
            int height = width == 1080 ? 1920 : 1600;
            yield return SceneManager.LoadSceneAsync(Scene, LoadSceneMode.Single);
            var play = Object.FindFirstObjectByType<PlayController>();
            _rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            play.BoardCamera.targetTexture = _rt;
            var canvas = play.Canvas.rootCanvas;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = play.BoardCamera;
            canvas.planeDistance = 5;
            // safe area and the wide-screen rule read the batch screen, not the texture: full frame, match width
            foreach (var f in canvas.GetComponentsInChildren<KraftForm.UI.SafeAreaFitter>(true))
            {
                f.enabled = false;
                var rt = (RectTransform)f.transform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            }
            foreach (var f in canvas.GetComponentsInChildren<KraftForm.UI.ResponsiveScaler>(true)) f.enabled = false;
            canvas.GetComponent<UnityEngine.UI.CanvasScaler>().matchWidthOrHeight = 0;
            yield return Frames(3);
            play.ForceTier = -1;
            play.StartNumbered(0);
            yield return Frames(3);
            yield return Shot("unity-01-level1-start", width, height);

            // first silhouette done, one piece of the last one placed, a hint showing
            var s = play.Session;
            foreach (var p in s.Level.Targets[0].Sol) s.Place(p.Pid, p.R, p.C);
            var q = s.Level.Targets[2].Sol[0];
            s.Place(q.Pid, q.R, q.C);
            s.UseHint();
            yield return Frames(40);
            yield return Shot("unity-02-level1-progress-hint", width, height);

            // a tray piece dragged over the board with the snap preview
            var L = play.Layout;
            var r = s.Level.Targets[1].Sol[0];
            var slot = L.Slot(r.Pid);
            play.Input.Down(77, slot.X + slot.W / 2, slot.Y + slot.H / 2, true, 0);
            var d = play.Input.Drag.Value;
            play.Input.Move(77, L.Bx + r.C * L.Cell + d.Ox + 4, L.Oy + r.R * L.Cell + d.Oy + 3);
            yield return Frames(2);
            using (var calls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"))
            {
                yield return Frames(3);
                Debug.Log($"[Perf] whole frame draw calls while dragging: {calls.LastValue} (board {play.View.Batch.CallsLastFrame})");
            }
            yield return Shot("unity-03-drag-preview", width, height);
            play.Input.Cancel(77);

            L.ZoomAt(1.6, L.W / 2, L.BoardH / 2);
            yield return Frames(2);
            yield return Shot("unity-04-zoom", width, height);
        }
    }
}
