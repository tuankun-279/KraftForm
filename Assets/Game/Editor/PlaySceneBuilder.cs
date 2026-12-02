using System.Collections.Generic;
using System.IO;
using KraftForm.Game;
using KraftForm.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace KraftForm.EditorTools
{
    /// <summary>
    /// Builds the step-5 play setup from the HTML5 reference v9.1: the kraft light theme (colours copied from the
    /// reference's :root CSS tokens), the board material, the minimal play HUD prefab and the Play scene. The UI is
    /// built here, in the editor, as a prefab; runtime code only fills it. Run again after changing this file:
    /// <c>Tools/KraftForm/Build/Play Scene</c>, or headless with
    /// <c>-executeMethod KraftForm.EditorTools.PlaySceneBuilder.BuildBatch</c>.
    /// </summary>
    public static class PlaySceneBuilder
    {
        public const string ThemePath = "Assets/Game/Themes/KraftLight.asset";
        public const string MaterialPath = "Assets/Game/Art/Materials/Board.mat";
        public const string ShaderName = "KraftForm/BoardInstanced";
        public const string HudPath = "Assets/Game/Prefabs/PlayHud.prefab";
        public const string ScenePath = "Assets/Game/Scenes/Play.unity";

        /// <summary>Reference units per CSS px (see BoardLayout.CssPx).</summary>
        const float U = 3f;

        [MenuItem("Tools/KraftForm/Build/Play Scene")]
        public static void Build()
        {
            EnsureTmpEssentials();
            var theme = BuildTheme();
            var material = BuildMaterial();
            var hud = BuildHud(theme);
            BuildScene(theme, material, hud);
            AssetDatabase.SaveAssets();
            Debug.Log("[PlaySceneBuilder] built " + ScenePath);
        }

        public static void BuildBatch()
        {
            try
            {
                Build();
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else throw;
            }
        }

        static void EnsureTmpEssentials()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset") != null) return;
            var ugui = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui");
            AssetDatabase.ImportPackage(Path.Combine(ugui.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage"), false);
            // the import finishes after this call returns (headless: pass -importPackage "<that file>" -quit first)
            throw new System.InvalidOperationException("TMP Essential Resources are being imported; run the build again when it is done.");
        }

        static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static Color Hex(string hex, float alpha = 1f)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            c.a = alpha;
            return c;
        }

        // ---------- theme ----------

        static GameTheme BuildTheme()
        {
            EnsureFolder(Path.GetDirectoryName(ThemePath));
            var theme = AssetDatabase.LoadAssetAtPath<GameTheme>(ThemePath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<GameTheme>();
                AssetDatabase.CreateAsset(theme, ThemePath);
            }
            // One theme only (owner decision 2026-11-30): light kraft, no dark mode. Values: Reference/html5/index.html :root.
            theme.Dark = false;
            theme.CameraBackground = Hex("#c8a67b");   // --bg
            theme.Ui = new List<RoleColor>
            {
                new RoleColor(UiRole.Background, Hex("#c8a67b")),    // --bg
                new RoleColor(UiRole.Surface, Hex("#f6efe2")),       // --paper
                new RoleColor(UiRole.Text, Hex("#2e2318")),          // --ink (also --ribbon)
                new RoleColor(UiRole.TextMuted, Hex("#6a5238")),     // --muted
                new RoleColor(UiRole.Accent, Hex("#c23b3b")),        // --accent
                new RoleColor(UiRole.Positive, Hex("#3a9a5b")),      // --good
                new RoleColor(UiRole.Negative, Hex("#c23b3b")),      // --warn
                new RoleColor(UiRole.OnAccent, Hex("#ffffff")),      // --accent-ink
                new RoleColor(UiRole.Overlay, Hex("#2e2318", 0.5f)), // --scrim
                new RoleColor(UiRole.Border, Hex("#a07e55")),        // --line
            };
            var b = theme.Board ?? (theme.Board = new BoardPalette());
            b.Table = Hex("#a07848");             // --board
            b.Hole = Hex("#eee0c4");              // --hole
            b.Dot = Hex("#7d5a33");               // --dot
            b.Paper = Hex("#f6efe2");             // --paper
            b.Fold = Hex("#e2d3b9");              // --fold
            b.Shadow = new Color(60 / 255f, 38 / 255f, 12 / 255f, 0.28f);   // --shadow
            b.Targets = new[] { Hex("#f2c230"), Hex("#2f6db5"), Hex("#d64545") };   // --t0..--t2
            b.Outlines = new[] { Hex("#7a5600"), Hex("#1f4f8f"), Hex("#a02828") };  // --o0..--o2
            b.Pieces = new[] { Hex("#d64545"), Hex("#2f6db5"), Hex("#3a9a5b"), Hex("#f2c230"), Hex("#ef7d2d"), Hex("#1f8f8f"), Hex("#8a5aa8") }; // --p0..--p6
            b.Crease = new Color(1, 1, 1, 0.55f);
            b.Flash = Color.white;
            b.FoldLight = 0.3f;
            EditorUtility.SetDirty(theme);
            return theme;
        }

        static Material BuildMaterial()
        {
            EnsureFolder(Path.GetDirectoryName(MaterialPath));
            var shader = Shader.Find(ShaderName);
            if (shader == null) throw new System.InvalidOperationException("Shader not found: " + ShaderName);
            var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (m == null)
            {
                m = new Material(shader) { name = "Board" };
                AssetDatabase.CreateAsset(m, MaterialPath);
            }
            m.shader = shader;
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------- HUD prefab ----------

        static TMP_FontAsset Font => TMP_Settings.defaultFontAsset;

        static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        static void Stretch(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        static void TopStrip(RectTransform rt, float top, float height)
        {
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(0.5f, 1);
            rt.anchoredPosition = new Vector2(0, -top); rt.sizeDelta = new Vector2(0, height);
        }

        static Image Paint(RectTransform rt, GameTheme theme, UiRole role, float alpha = 1, bool raycast = false)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.raycastTarget = raycast;
            var tr = rt.gameObject.AddComponent<ThemeRole>();
            tr.Role = role; tr.Alpha = alpha;
            var c = theme.Get(role); c.a *= alpha; img.color = c;
            return img;
        }

        static TextMeshProUGUI Label(RectTransform rt, GameTheme theme, UiRole role, float sizeCss, FontStyles style, string text, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = Font;
            t.fontSize = sizeCss * U;
            t.fontStyle = style;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            var tr = rt.gameObject.AddComponent<ThemeRole>();
            tr.Role = role;
            t.color = theme.Get(role);
            return t;
        }

        static Button MakeButton(RectTransform rt, GameTheme theme, UiRole role)
        {
            var img = Paint(rt, theme, role, 1, true);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.transition = Selectable.Transition.ColorTint;
            var cb = b.colors;
            cb.normalColor = Color.white; cb.highlightedColor = Color.white; cb.selectedColor = Color.white;
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            cb.disabledColor = new Color(1f, 1f, 1f, 0.45f);
            cb.fadeDuration = 0.05f;
            b.colors = cb;
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            return b;
        }

        static GameObject BuildHud(GameTheme theme)
        {
            EnsureFolder(Path.GetDirectoryName(HudPath));
            var root = new GameObject("PlayHud", typeof(RectTransform));
            root.layer = LayerMask.NameToLayer("UI");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0;
            root.AddComponent<ResponsiveScaler>();
            root.AddComponent<GraphicRaycaster>();
            var hud = root.AddComponent<PlayHud>();

            var safe = Node("SafeArea", root.transform);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            // .app padding: 12 px top and bottom, 16 px sides
            var screen = Node("Screen", safe);
            Stretch(screen, 16 * U, 16 * U, 12 * U, 12 * U);

            // top bar: pause (top-left), level and timer centred
            var bar = Node("TopBar", screen);
            TopStrip(bar, 0, 44 * U);
            var pause = Node("Pause", bar);
            pause.anchorMin = pause.anchorMax = new Vector2(0, 0.5f); pause.pivot = new Vector2(0, 0.5f);
            pause.sizeDelta = new Vector2(44 * U, 44 * U); pause.anchoredPosition = Vector2.zero;
            hud.Pause = MakeButton(pause, theme, UiRole.Surface);
            for (int i = 0; i < 2; i++)
            {
                var barI = Node("Bar" + i, pause);
                barI.anchorMin = barI.anchorMax = new Vector2(0.5f, 0.5f);
                barI.sizeDelta = new Vector2(3.9f * U, 13.5f * U);
                barI.anchoredPosition = new Vector2((i == 0 ? -3.3f : 3.3f) * U, 0);
                Paint(barI, theme, UiRole.Text);
            }
            var level = Node("Level", bar);
            level.anchorMin = new Vector2(0.5f, 1); level.anchorMax = new Vector2(0.5f, 1); level.pivot = new Vector2(0.5f, 1);
            level.sizeDelta = new Vector2(220 * U, 14 * U); level.anchoredPosition = new Vector2(0, -1 * U);
            hud.LevelLabel = Label(level, theme, UiRole.TextMuted, 12, FontStyles.Bold | FontStyles.UpperCase, "Level 1");
            hud.LevelLabel.characterSpacing = 6;
            var timer = Node("Timer", bar);
            timer.anchorMin = new Vector2(0.5f, 0); timer.anchorMax = new Vector2(0.5f, 0); timer.pivot = new Vector2(0.5f, 0);
            timer.sizeDelta = new Vector2(220 * U, 30 * U); timer.anchoredPosition = new Vector2(0, 0);
            hud.Timer = Label(timer, theme, UiRole.Text, 27.2f, FontStyles.Bold, "Ready");

            var fps = Node("Fps", bar);
            fps.anchorMin = fps.anchorMax = new Vector2(1, 0.5f); fps.pivot = new Vector2(1, 0.5f);
            fps.sizeDelta = new Vector2(60 * U, 30 * U); fps.anchoredPosition = Vector2.zero;
            hud.Fps = Label(fps, theme, UiRole.TextMuted, 11, FontStyles.Normal, "60 fps\n16.7 ms", TextAlignmentOptions.Right);
            fps.gameObject.SetActive(false);

            // the silhouette chips row comes with the UI step; its height is kept so the board has the reference size
            var chips = Node("ChipsSpace", screen);
            TopStrip(chips, 52 * U, 43 * U);

            // stage: board and tray, between the chips and the hint button
            var stage = Node("Stage", screen);
            Stretch(stage, 0, 0, (44 + 8 + 43 + 8) * U, (48 + 8) * U);
            hud.Stage = stage;

            var badge = Node("ZoomBadge", stage);
            badge.anchorMin = badge.anchorMax = new Vector2(0, 1); badge.pivot = new Vector2(0, 1);
            badge.sizeDelta = new Vector2(38 * U, 20 * U);
            Paint(badge, theme, UiRole.Text, 0.85f);
            var badgeText = Node("Text", badge);
            Stretch(badgeText);
            hud.ZoomText = Label(badgeText, theme, UiRole.Surface, 12, FontStyles.Bold, "1.5x");
            hud.ZoomBadge = badge;
            badge.gameObject.SetActive(false);

            var toast = Node("Toast", stage);
            toast.anchorMin = toast.anchorMax = new Vector2(0.5f, 1); toast.pivot = new Vector2(0.5f, 1);
            var toastImg = Paint(toast, theme, UiRole.Text);
            var fit = toast.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var lay = toast.gameObject.AddComponent<HorizontalLayoutGroup>();
            lay.padding = new RectOffset((int)(18 * U), (int)(18 * U), (int)(7 * U), (int)(7 * U));
            lay.childControlWidth = true; lay.childControlHeight = true;
            var toastText = Node("Text", toast);
            hud.ToastText = Label(toastText, theme, UiRole.Surface, 14, FontStyles.Bold, "Toast");
            hud.ToastText.textWrappingMode = TextWrappingModes.NoWrap;
            hud.Toast = toast;
            hud.ToastGroup = toast.gameObject.AddComponent<CanvasGroup>();
            hud.ToastGroup.alpha = 0; hud.ToastGroup.blocksRaycasts = false; hud.ToastGroup.interactable = false;
            toastImg.raycastTarget = false;

            // hint button at the bottom
            var hint = Node("Hint", screen);
            hint.anchorMin = new Vector2(0, 0); hint.anchorMax = new Vector2(1, 0); hint.pivot = new Vector2(0.5f, 0);
            hint.sizeDelta = new Vector2(0, 48 * U); hint.anchoredPosition = Vector2.zero;
            hud.Hint = MakeButton(hint, theme, UiRole.Surface);
            var hintText = Node("Text", hint);
            Stretch(hintText);
            hud.HintLabel = Label(hintText, theme, UiRole.Text, 16, FontStyles.Bold, "Hint (+10 s)");

            // pause cover: hides the board while the clock is stopped
            hud.PauseCover = Cover(root.transform, "PauseCover", theme, out var pauseCard);
            var pTitle = Node("Title", pauseCard); TopStrip(pTitle, 20 * U, 30 * U);
            hud.PauseTitle = Label(pTitle, theme, UiRole.Text, 23.2f, FontStyles.Bold, "Paused");
            var pNote = Node("Note", pauseCard); TopStrip(pNote, 56 * U, 40 * U);
            hud.PauseNote = Label(pNote, theme, UiRole.TextMuted, 16, FontStyles.Normal, "The timer is stopped. The board is hidden.");
            var resume = Node("Resume", pauseCard); TopStrip(resume, 106 * U, 50 * U);
            resume.offsetMin = new Vector2(20 * U, resume.offsetMin.y); resume.offsetMax = new Vector2(-20 * U, resume.offsetMax.y);
            hud.Resume = MakeButton(resume, theme, UiRole.Accent);
            var resumeText = Node("Text", resume); Stretch(resumeText);
            hud.ResumeLabel = Label(resumeText, theme, UiRole.OnAccent, 17.6f, FontStyles.Bold, "Resume");

            // stand-in for the result popup (UI step): the time and a Next button
            hud.Finished = Cover(root.transform, "Finished", theme, out var finCard);
            var fTime = Node("Time", finCard); TopStrip(fTime, 30 * U, 40 * U);
            hud.FinishedTime = Label(fTime, theme, UiRole.Text, 28, FontStyles.Bold, "0:00.0");
            var next = Node("Next", finCard); TopStrip(next, 106 * U, 50 * U);
            next.offsetMin = new Vector2(20 * U, next.offsetMin.y); next.offsetMax = new Vector2(-20 * U, next.offsetMax.y);
            hud.Next = MakeButton(next, theme, UiRole.Accent);
            var nextText = Node("Text", next); Stretch(nextText);
            hud.NextLabel = Label(nextText, theme, UiRole.OnAccent, 17.6f, FontStyles.Bold, "Next level");

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, HudPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>A full-screen cover (opaque kraft with the dark scrim, like .pausepop) with a centred paper card.</summary>
        static GameObject Cover(Transform parent, string name, GameTheme theme, out RectTransform card)
        {
            var cover = Node(name, parent);
            Stretch(cover);
            Paint(cover, theme, UiRole.Background, 1, true);
            var scrim = Node("Scrim", cover);
            Stretch(scrim);
            Paint(scrim, theme, UiRole.Text, 0.72f);
            card = Node("Card", cover);
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(300 * U, 176 * U);
            Paint(card, theme, UiRole.Surface);
            cover.gameObject.SetActive(false);
            return cover.gameObject;
        }

        // ---------- scene ----------

        static void BuildScene(GameTheme theme, Material material, GameObject hudPrefab)
        {
            EnsureFolder(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("BoardCamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = theme.CameraBackground;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 100f;
            camGo.transform.position = new Vector3(540, 960, -10);
            cam.orthographicSize = 960;

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            var hudGo = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab, scene);
            var hud = hudGo.GetComponent<PlayHud>();

            var playGo = new GameObject("Play");
            var play = playGo.AddComponent<PlayController>();
            play.Theme = theme;
            play.BoardMaterial = material;
            play.BoardCamera = cam;
            play.Canvas = hudGo.GetComponent<Canvas>();
            play.Hud = hud;

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath)) scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
