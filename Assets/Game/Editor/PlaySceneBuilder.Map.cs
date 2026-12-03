using KraftForm.Game;
using KraftForm.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.EditorTools
{
    // The level map screen (#levels): bar, masked map viewport with pooled items, Replay / Next buttons.
    // Region art comes from the ChatGPT pipeline; until it is in, regions are flat ground tints from the reference.
    public static partial class PlaySceneBuilder
    {
        const string MapNodePath = "Assets/Game/Prefabs/MapNode.prefab";
        const string MapZonePath = "Assets/Game/Prefabs/MapZone.prefab";
        const string MapDotPath = "Assets/Game/Prefabs/MapDot.prefab";

        static MapView BuildMap(Transform parent)
        {
            var screen = Screen(parent, "Levels", 8);
            var view = screen.gameObject.AddComponent<MapView>();
            var col = Column(screen);

            var bar = Node("Bar", col);
            LE(bar, 44);
            HStack(bar, 10, 0, 0, 0, 0, TextAnchor.MiddleLeft);
            view.Back = IconBtn(bar, "Back", "icon_back");
            view.Title = Heavy(Text(bar, "Title", UiRole.Text, 16, FontStyles.Bold, "Batch 1 · Levels 1–20", TextAlignmentOptions.Center));
            LE((RectTransform)view.Title.transform, -1, -1, -1, 1);
            var sp = Node("Spacer", bar); LE(sp, 44, -1, 42);

            // .mapwrap: flex 1, full width (margin 0 -16px), clipped
            var wrap = Node("MapWrap", col);
            LE(wrap, -1, 1);
            var vp = Node("Viewport", wrap);
            Stretch(vp, -16 * U, -16 * U, 0, 0);
            var bg = vp.gameObject.AddComponent<Image>();
            bg.color = Hex("#c3dd9b"); bg.raycastTarget = true;
            vp.gameObject.AddComponent<RectMask2D>();
            view.Viewport = vp;
            var content = Node("Content", vp);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
            view.Content = content;

            view.ZonePrefab = ZonePrefab();
            view.DotPrefab = DotPrefab();
            view.NodePrefab = NodePrefab();

            var shadow = Node("CraneShadow", content);
            shadow.anchorMin = shadow.anchorMax = new Vector2(0, 1); shadow.pivot = new Vector2(0.5f, 0.5f);
            shadow.sizeDelta = new Vector2(26, 8);
            Paint(shadow, UiRole.Shadow, 1, false, "ui_circle");
            view.CraneShadow = shadow;
            var crane = Crane(content, "Crane", 100 / U, true);
            crane.anchorMin = crane.anchorMax = new Vector2(0, 1); crane.pivot = new Vector2(0.5f, 0.5f);
            crane.sizeDelta = new Vector2(100, 64);
            view.Crane = crane;
            view.CraneArt = crane.Find("Art").GetComponent<Image>();
            view.CraneUp = Spr("crane_red_up");
            view.CraneDown = Spr("crane_red_down");

            var cloud = Node("Clouds", content);
            cloud.anchorMin = cloud.anchorMax = new Vector2(0, 1); cloud.pivot = new Vector2(0, 0);
            var cimg = cloud.gameObject.AddComponent<Image>();
            cimg.color = Hex("#f3eadb"); cimg.raycastTarget = false;
            var note = Node("Note", cloud);
            note.anchorMin = note.anchorMax = new Vector2(0.5f, 0); note.pivot = new Vector2(0.5f, 0.5f);
            note.sizeDelta = new Vector2(300 * U, 24 * U);
            var nimg = Paper(note, UiRole.Text, "paper_ribbon", 1.1f, true);
            view.CloudButton = note.gameObject.AddComponent<Button>();
            view.CloudButton.targetGraphic = nimg;
            var nt = Node("Text", note); Stretch(nt);
            view.CloudNote = Label(nt, UiRole.Surface, 11, FontStyles.Bold, "-");
            view.CloudBand = cloud;

            // .lbtns: Replay (flex .8) and Next, each with an accent layer that follows the crane
            var btns = Node("Buttons", col);
            LE(btns, 48);
            HStack(btns, 10, 0, 0, 0, 0, TextAnchor.MiddleCenter, true);
            view.Replay = MapButton(btns, "Replay", 0.8f, out view.ReplayHot);
            view.Next = MapButton(btns, "Next", 1f, out view.NextHot);

            var ctrl = screen.gameObject.AddComponent<MapController>();
            ctrl.View = view;
            ctrl.ZoneTint = new[] { Hex("#c3dd9b"), Hex("#cfdf98"), Hex("#b9da9c"), Hex("#c6e2a2"), Hex("#a9cb8b"), Hex("#b7c99c") };
            ctrl.DoneDot = _theme.Get(UiRole.Accent);
            ctrl.TodoDot = new Color(160 / 255f, 126 / 255f, 85 / 255f, 0.55f);
            // the controller takes the viewport's pointer events
            var fwd = vp.gameObject.AddComponent<PointerForward>();
            fwd.Target = ctrl;
            return view;
        }

        static LabeledButton MapButton(Transform parent, string name, float flex, out CanvasGroup hot)
        {
            var rt = Node(name, parent);
            var le = rt.gameObject.AddComponent<LayoutElement>(); le.flexibleWidth = flex; le.preferredWidth = 1;
            var lb = Btn(rt, BtnKind.Normal, name, 16, false);
            var h = Node("Hot", rt);
            Stretch(h);
            h.SetSiblingIndex(1);
            Paper(h, UiRole.Accent, "paper_button", BtnSlice);
            Flap(h, UiRole.AccentLight);
            hot = h.gameObject.AddComponent<CanvasGroup>();
            hot.alpha = 0; hot.blocksRaycasts = false;
            return lb;
        }

        static Image ZonePrefab()
        {
            var go = new GameObject("MapZone", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
            go.GetComponent<Image>().raycastTarget = false;
            var p = PrefabUtility.SaveAsPrefabAsset(go, MapZonePath);
            Object.DestroyImmediate(go);
            return p.GetComponent<Image>();
        }

        static Image DotPrefab()
        {
            var go = new GameObject("MapDot", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0.5f, 0.5f);
            var img = go.GetComponent<Image>();
            img.sprite = Spr("ui_circle"); img.raycastTarget = false;
            var p = PrefabUtility.SaveAsPrefabAsset(go, MapDotPath);
            Object.DestroyImmediate(go);
            return p.GetComponent<Image>();
        }

        /// <summary>A level node: 30-unit disc (r = 15 world units), number, best time, flag every fifth level.</summary>
        static MapNodeItem NodePrefab()
        {
            var go = new GameObject("MapNode", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.zero;
            var it = go.AddComponent<MapNodeItem>();
            it.Rect = rt;
            var disc = Node("Disc", rt);
            disc.sizeDelta = new Vector2(30, 30);
            it.Disc = disc;
            var sh = Node("Shadow", disc);
            sh.sizeDelta = new Vector2(32, 16); sh.anchoredPosition = new Vector2(3, -6);
            Paint(sh, UiRole.Shadow, 1, false, "ui_circle");
            var rim = Node("Rim", disc);
            rim.sizeDelta = new Vector2(30, 28); rim.anchoredPosition = new Vector2(0, -3);
            it.Rim = Paint(rim, UiRole.Fold, 1, false, "ui_circle");
            var face = Node("Face", disc);
            face.sizeDelta = new Vector2(30, 28);
            it.Face = Paint(face, UiRole.Surface, 1, false, "ui_circle");
            var locked = Node("Locked", disc);
            locked.sizeDelta = new Vector2(30, 28);
            it.Locked = Paint(locked, UiRole.TextMuted, 0.6f, false, "ui_ring");
            var num = Node("Number", disc);
            num.sizeDelta = new Vector2(30, 28);
            it.Number = Disp(Label(num, UiRole.Text, 16 / U, FontStyles.Bold, "1"));
            var best = Node("Best", rt);
            best.anchoredPosition = new Vector2(0, -27); best.sizeDelta = new Vector2(36, 12);
            Paint(best, UiRole.Surface, 0.95f);
            var bt = Node("Text", best); Stretch(bt);
            it.BestText = Label(bt, UiRole.PositiveText, 8.5f / U, FontStyles.Bold, "0:00.0");
            it.Best = best.gameObject;
            var flag = Node("Flag", rt);
            flag.anchoredPosition = new Vector2(12, -6 + 26 / 2f); flag.sizeDelta = new Vector2(1.4f, 26);
            Paint(flag, UiRole.Text);
            var cloth = Node("Cloth", flag);
            cloth.anchorMin = cloth.anchorMax = new Vector2(0, 1); cloth.pivot = new Vector2(0, 1);
            cloth.sizeDelta = new Vector2(14, 10);
            it.FlagCloth = Paint(cloth, UiRole.Gold, 1, false, "ui_half");
            it.Flag = flag.gameObject;
            var p = PrefabUtility.SaveAsPrefabAsset(go, MapNodePath);
            Object.DestroyImmediate(go);
            return p.GetComponent<MapNodeItem>();
        }
    }
}
