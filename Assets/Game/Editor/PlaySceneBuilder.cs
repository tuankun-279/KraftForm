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
    /// Builds the game's look and UI from the HTML5 reference v9.1: the kraft light theme (colours copied from the
    /// reference's :root CSS tokens), the board material, the UI prefab (every screen and popup, laid out like the
    /// reference's CSS, 3 canvas units per CSS px) and the Play scene. The UI is built here, in the editor, as a
    /// prefab; runtime code only fills it. Run again after changing this file:
    /// <c>Tools/KraftForm/Build/Play Scene</c>, or headless with
    /// <c>-executeMethod KraftForm.EditorTools.PlaySceneBuilder.BuildBatch</c>.
    /// </summary>
    public static partial class PlaySceneBuilder
    {
        public const string ThemePath = "Assets/Game/Themes/KraftLight.asset";
        public const string MaterialPath = "Assets/Game/Art/Materials/Board.mat";
        public const string ShaderName = "KraftForm/BoardInstanced";
        public const string UiPath = "Assets/Game/Prefabs/UI.prefab";
        const string OldHudPath = "Assets/Game/Prefabs/PlayHud.prefab";
        public const string ScenePath = "Assets/Game/Scenes/Play.unity";

        /// <summary>Reference units per CSS px (see BoardLayout.CssPx).</summary>
        const float U = 3f;

        static GameTheme _theme;

        [MenuItem("Tools/KraftForm/Build/Play Scene")]
        public static void Build()
        {
            EnsureTmpEssentials();
            UiSpriteBuilder.BuildAll();
            Fonts.Build();
            SfxBuilder.Build();
            _theme = BuildTheme();
            var material = BuildMaterial();
            var ui = BuildUi();
            BuildScene(_theme, material, ui);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(OldHudPath) != null) AssetDatabase.DeleteAsset(OldHudPath);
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
                new RoleColor(UiRole.Overlay, Hex("#2e2318", 0.69f)), // --scrim .5, raised for linear-space blending to look the same
                new RoleColor(UiRole.Border, Hex("#a07e55")),        // --line
                new RoleColor(UiRole.Fold, Hex("#e2d3b9")),          // --fold
                new RoleColor(UiRole.AccentLight, Hex("#da8989")),   // color-mix(accent 60%, #fff)
                new RoleColor(UiRole.Shadow, new Color(60 / 255f, 38 / 255f, 12 / 255f, 0.28f)),   // --shadow
                new RoleColor(UiRole.Gold, Hex("#f2c230")),          // --t0
                new RoleColor(UiRole.GoldLight, Hex("#f9e198")),     // color-mix(t0 50%, #fff)
                new RoleColor(UiRole.PositiveText, Hex("#2e7d49")),  // --good-ink
                new RoleColor(UiRole.Tagline, Hex("#4a3622")),       // --tagline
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
            b.Ink = Hex("#2e2318");               // --ink
            b.FiberA = new Color(90 / 255f, 60 / 255f, 25 / 255f, 0.08f);     // --fiber-a
            b.FiberB = new Color(1f, 240 / 255f, 215 / 255f, 0.12f);          // --fiber-b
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

        // ---------- scene ----------

        static void BuildScene(GameTheme theme, Material material, GameObject uiPrefab)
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

            var uiGo = (GameObject)PrefabUtility.InstantiatePrefab(uiPrefab, scene);
            var refs = uiGo.GetComponent<UiRefs>();

            var playGo = new GameObject("Play");
            var play = playGo.AddComponent<PlayController>();
            play.Theme = theme;
            play.BoardMaterial = material;
            play.BoardCamera = cam;
            play.Canvas = uiGo.GetComponent<Canvas>();
            play.Hud = refs.Play;
            play.Toast = refs.Toast;

            var back = camGo.AddComponent<Backdrop>();
            back.Theme = theme; back.Material = material; back.Camera = cam; back.Canvas = uiGo.GetComponent<Canvas>();

            var audioGo = new GameObject("Audio");
            var sfx = audioGo.AddComponent<Sfx>();
            sfx.Source = audioGo.AddComponent<AudioSource>();
            sfx.Source.playOnAwake = false;
            for (int i = 0; i < SfxBuilder.Cues.Length; i++)
                sfx.Clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxBuilder.Folder + "/sfx_" + SfxBuilder.Cues[i].name + ".wav");

            var appGo = new GameObject("App");
            var app = appGo.AddComponent<AppFlow>();
            app.Root = uiGo.GetComponent<UIRoot>();
            app.Play = play;
            app.Home = refs.Home; app.Howto = refs.Howto; app.Batch = refs.Batch; app.Map = refs.Map; app.MapCtl = refs.Map.GetComponent<MapController>();
            app.Pause = refs.Pause; app.ConfirmGiveUp = refs.ConfirmGiveUp; app.Quit = refs.Quit; app.SaveNotice = refs.SaveNotice; app.ResetConfirm = refs.ResetConfirm;
            app.Settings = refs.Settings; app.Result = refs.Result; app.Toast = refs.Toast;
            app.VersionText = "KraftForm: Puzzle · v" + PlayerSettings.bundleVersion;

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath)) scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ---------- UI helpers (sizes in CSS px; U converts) ----------

        static TMP_FontAsset Font => TMP_Settings.defaultFontAsset;
        static Sprite Spr(string name) => UiSpriteBuilder.Get(UiSpriteBuilder.Common, name) ?? UiSpriteBuilder.Get(UiSpriteBuilder.Icons, name);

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

        /// <summary>Anchor to a corner or edge (anchor = pivot), at an offset in CSS px, with a size in CSS px.</summary>
        static void Place(RectTransform rt, Vector2 anchor, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = new Vector2(x * U, y * U);
            rt.sizeDelta = new Vector2(w * U, h * U);
        }

        static LayoutElement LE(RectTransform rt, float h = -1, float flexH = -1, float w = -1, float flexW = -1, float minH = -1)
        {
            if (!rt.TryGetComponent<LayoutElement>(out var le)) le = rt.gameObject.AddComponent<LayoutElement>();
            if (h >= 0) le.preferredHeight = h * U;
            if (minH >= 0) le.minHeight = minH * U;
            if (flexH >= 0) le.flexibleHeight = flexH;
            if (w >= 0) { le.preferredWidth = w * U; le.minWidth = w * U; }
            if (flexW >= 0) le.flexibleWidth = flexW;
            return le;
        }

        static VerticalLayoutGroup VStack(RectTransform rt, float gap, float padL = 0, float padR = 0, float padT = 0, float padB = 0, TextAnchor align = TextAnchor.UpperCenter, bool expandW = true)
        {
            var g = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            g.spacing = gap * U;
            g.padding = new RectOffset((int)(padL * U), (int)(padR * U), (int)(padT * U), (int)(padB * U));
            g.childAlignment = align;
            g.childControlWidth = true; g.childControlHeight = true;
            g.childForceExpandWidth = expandW; g.childForceExpandHeight = false;
            return g;
        }

        static HorizontalLayoutGroup HStack(RectTransform rt, float gap, float padL = 0, float padR = 0, float padT = 0, float padB = 0, TextAnchor align = TextAnchor.MiddleCenter, bool expandW = false)
        {
            var g = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            g.spacing = gap * U;
            g.padding = new RectOffset((int)(padL * U), (int)(padR * U), (int)(padT * U), (int)(padB * U));
            g.childAlignment = align;
            g.childControlWidth = true; g.childControlHeight = true;
            g.childForceExpandWidth = expandW; g.childForceExpandHeight = false;
            return g;
        }

        static void FitHeight(RectTransform rt)
        {
            var f = rt.gameObject.AddComponent<ContentSizeFitter>();
            f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        static Image Paint(RectTransform rt, UiRole role, float alpha = 1, bool raycast = false, string sprite = null)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.raycastTarget = raycast;
            if (sprite != null)
            {
                img.sprite = Spr(sprite);
                img.type = img.sprite != null && img.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            }
            var tr = rt.gameObject.AddComponent<ThemeRole>();
            tr.Role = role; tr.Alpha = alpha;
            var c = _theme.Get(role); c.a *= alpha; img.color = c;
            return img;
        }

        /// <summary>box-shadow 0 1px 2px var(--shadow) (or larger for popups) as a UI Shadow effect.</summary>
        static void DropShadow(Graphic g, float y = 1, float alpha = 1)
        {
            var s = g.gameObject.AddComponent<Shadow>();
            var c = _theme.Get(UiRole.Shadow); c.a *= alpha;
            s.effectColor = c;
            s.effectDistance = new Vector2(0, -y * U);
        }

        /// <summary>A text. Fixed wording gets a LocText (the English is the key); texts filled by code do not.</summary>
        static TextMeshProUGUI Label(RectTransform rt, UiRole role, float sizeCss, FontStyles style, string text,
            TextAlignmentOptions align = TextAlignmentOptions.Center, bool loc = false, float spacingEm = 0, bool wrap = true)
        {
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            // real weights instead of synthetic bold: Lexend 600 for bold body text, 400 otherwise (Disp/Heavy change it)
            bool bold = (style & FontStyles.Bold) != 0;
            t.font = bold ? Fonts.Semi : Fonts.Regular;
            t.fontSize = sizeCss * U;
            t.fontStyle = style & ~FontStyles.Bold;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.characterSpacing = spacingEm * 100;
            t.lineSpacing = 0;
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            var tr = rt.gameObject.AddComponent<ThemeRole>();
            tr.Role = role;
            t.color = _theme.Get(role);
            if (loc) rt.gameObject.AddComponent<LocText>();
            return t;
        }

        /// <summary>--fd: Baloo 2 ExtraBold (h1, h2, the clear word, big numbers in display type).</summary>
        static T Disp<T>(T t) where T : TMP_Text { t.font = Fonts.Display; return t; }
        /// <summary>Lexend 700 (the timer, stats, times).</summary>
        static T Heavy<T>(T t) where T : TMP_Text { t.font = Fonts.Bold; return t; }

        static TextMeshProUGUI Text(Transform parent, string name, UiRole role, float sizeCss, FontStyles style, string text,
            TextAlignmentOptions align = TextAlignmentOptions.Center, bool loc = false, float spacingEm = 0)
            => Label(Node(name, parent), role, sizeCss, style, text, align, loc, spacingEm);

        /// <summary>The folded top-right corner of paper (.fold/.card/.btn backgrounds): a triangle of legs f*sqrt2.</summary>
        static void Fold(RectTransform paper, int f, bool cut, UiRole role = UiRole.Fold)
        {
            var fold = Node("Fold", paper);
            float s = Mathf.Round(f * 3 * 1.41421f) / U;
            Place(fold, new Vector2(1, 1), 0, 0, s, s);
            var img = Paint(fold, role, 1, false, "ui_fold" + f + (cut ? "cut" : ""));
            fold.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        }

        /// <summary>A paper card (.card): paper with a folded corner and a soft shadow.</summary>
        static Image Card(RectTransform rt, int fold = 10, UiRole role = UiRole.Surface)
        {
            var img = Paint(rt, role, 1, false, "ui_rect");
            DropShadow(img);
            if (fold > 0) Fold(rt, fold, false);
            return img;
        }

        public enum BtnKind { Normal, Primary, Danger, Icon }

        /// <summary>A button (.btn/.icon): cut corner, folded corner, colour tint feedback, a label.</summary>
        static LabeledButton Btn(RectTransform rt, BtnKind kind, string text, float sizeCss = 16, bool loc = true)
        {
            bool icon = kind == BtnKind.Icon;
            var role = kind == BtnKind.Primary ? UiRole.Accent : kind == BtnKind.Danger ? UiRole.Negative : UiRole.Surface;
            var img = Paint(rt, role, 1, true, icon ? "ui_rect" : "ui_cut12");
            DropShadow(img);
            Fold(rt, icon ? 8 : 12, !icon, kind == BtnKind.Primary || kind == BtnKind.Danger ? UiRole.AccentLight : UiRole.Fold);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.transition = Selectable.Transition.ColorTint;
            var cb = b.colors;
            cb.normalColor = Color.white; cb.highlightedColor = Color.white; cb.selectedColor = Color.white;
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            cb.disabledColor = Color.white;   // CanvasGroupDisabler fades the whole button
            cb.fadeDuration = 0.05f;
            b.colors = cb;
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            var lb = new LabeledButton { Button = b };
            if (text != null)
            {
                var t = Node("Text", rt);
                Stretch(t, 8 * U, 8 * U, 0, 0);
                lb.Label = Label(t, kind == BtnKind.Normal || icon ? UiRole.Text : UiRole.OnAccent, sizeCss, FontStyles.Bold, text, TextAlignmentOptions.Center, loc);
            }
            if (!icon) { rt.gameObject.AddComponent<ButtonPress>(); rt.gameObject.AddComponent<CanvasGroupDisabler>(); }
            return lb;
        }

        static Button IconBtn(Transform parent, string name, string icon)
        {
            var rt = Node(name, parent);
            LE(rt, 44, -1, 44);
            var lb = Btn(rt, BtnKind.Icon, null);
            var ic = Node("Icon", rt);
            Place(ic, new Vector2(0.5f, 0.5f), 0, 0, 18, 18);
            Paint(ic, UiRole.Text, 1, false, icon);
            return lb.Button;
        }

        /// <summary>The paper crane (three tones), viewBox 100 x 64.</summary>
        static RectTransform Crane(Transform parent, string name, float widthCss, bool red)
        {
            var rt = Node(name, parent);
            rt.sizeDelta = new Vector2(widthCss * U, widthCss * 0.64f * U);
            string[] parts = { "crane_k3", "crane_k2", "crane_k1" };
            UiRole[] roles = red ? new[] { UiRole.Text, UiRole.AccentLight, UiRole.Accent } : new[] { UiRole.TextMuted, UiRole.Fold, UiRole.Surface };
            for (int i = 0; i < 3; i++)
            {
                var p = Node(parts[i], rt);
                Stretch(p);
                var img = Paint(p, roles[i], i == 0 && !red ? 0.45f : 1, false, parts[i]);
                if (red && i == 0) { Object.DestroyImmediate(p.GetComponent<ThemeRole>()); var a = _theme.Get(UiRole.Accent); img.color = new Color(a.r * 0.7f, a.g * 0.7f, a.b * 0.7f, 1); }   // color-mix(accent 70%, #000)
            }
            return rt;
        }

        static GameObject BuildUi()
        {
            EnsureFolder(Path.GetDirectoryName(UiPath));
            var root = new GameObject("UI", typeof(RectTransform));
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
            var uiRoot = root.AddComponent<UIRoot>();
            var refs = root.AddComponent<UiRefs>();

            var safe = Node("SafeArea", root.transform);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            refs.Home = BuildHome(safe);
            refs.Howto = BuildHowto(safe);
            refs.Play = BuildPlay(safe);
            refs.Batch = BuildBatchScreen(safe);
            refs.Map = BuildMap(safe);
            uiRoot.Screens = new UIScreen[] { refs.Home, refs.Howto, refs.Play, refs.Batch, refs.Map };

            refs.Toast = BuildToast(root.transform);   // under the popups (.toast z 20 < popups)
            refs.Result = BuildResult(root.transform);
            refs.Pause = BuildPause(root.transform);
            refs.ConfirmGiveUp = BuildQuestion(root.transform, "ConfirmGiveUp", KraftText.GiveUpQ, KraftText.GiveUpNote, KraftText.GiveUpReplay, KraftText.KeepPlaying, true);
            refs.Quit = BuildQuestion(root.transform, "Quit", KraftText.QuitQ, KraftText.QuitNote, KraftText.QuitYes, KraftText.KeepPlaying, true);
            refs.SaveNotice = BuildQuestion(root.transform, "SaveNotice", KraftText.SaveRestoredT, KraftText.SaveRestoredN, KraftText.GotIt, null, true, primary: true);
            refs.Settings = BuildSettings(root.transform);
            refs.ResetConfirm = BuildQuestion(root.transform, "ResetConfirm", KraftText.ResetQ, KraftText.ResetNote, KraftText.Reset, KraftText.Cancel, false);

            foreach (var s in uiRoot.Screens) s.gameObject.SetActive(s == refs.Home);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, UiPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>A screen (.screen): full size, the .app padding 12 px top/bottom and 16 px sides, a column with a gap.</summary>
        static RectTransform Screen(Transform parent, string name, float gap)
        {
            var rt = Node(name, parent);
            Stretch(rt);
            var col = Node("Column", rt);
            Stretch(col);
            VStack(col, gap, 16, 16, 12, 12);
            return rt;
        }

        static RectTransform Column(RectTransform screen) => (RectTransform)screen.Find("Column");

        static Toast BuildToast(Transform parent)
        {
            var rt = Node("Toast", parent);
            Place(rt, new Vector2(0.5f, 1), 0, -70, 10, 10);
            var img = Paint(rt, UiRole.Text, 1, false, "ui_ribbon");
            var fit = rt.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            HStack(rt, 0, 18, 18, 7, 7);
            var t = Node("Text", rt);
            var text = Label(t, UiRole.Surface, 14.08f, FontStyles.Bold, "Toast", TextAlignmentOptions.Center, false, 0, false);
            var toast = rt.gameObject.AddComponent<Toast>();
            toast.Rect = rt; toast.Text = text;
            toast.Group = rt.gameObject.AddComponent<CanvasGroup>();
            toast.Group.alpha = 0; toast.Group.blocksRaycasts = false; toast.Group.interactable = false;
            return toast;
        }
    }
}
