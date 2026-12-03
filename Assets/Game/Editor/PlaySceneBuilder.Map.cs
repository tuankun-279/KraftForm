using KraftForm.Game;
using KraftForm.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.EditorTools
{
    // The level map screen (#levels): bar, masked map viewport with pooled items, Replay / Next buttons.
    // The map art is generated with the Codex CLI (ArtRef/prompts raw5-raw10, cut by ArtRef/tools/cut_batch2.py).
    public static partial class PlaySceneBuilder
    {
        const string MapNodePath = "Assets/Game/Prefabs/MapNode.prefab";
        const string MapSpritePath = "Assets/Game/Prefabs/MapSprite.prefab";
        const string MapWaterPath = "Assets/Game/Prefabs/MapWater.prefab";
        const string MapRibbonPath = "Assets/Game/Prefabs/MapBatchRibbon.prefab";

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
            Kit(bg, Scrim);   // backdrop under the ground mesh, never seen
            bg.color = Hex("#c3dd9b"); bg.raycastTarget = true;
            vp.gameObject.AddComponent<RectMask2D>();
            // the map scrolls every frame: its own canvas, so the rest of the UI is not re-batched with it
            vp.gameObject.AddComponent<Canvas>();
            vp.gameObject.AddComponent<GraphicRaycaster>();
            view.Viewport = vp;
            // world units inside (x 0..400, y up = -world y); MapController scales and scrolls it
            var content = Layer("Content", vp);
            view.Content = content;

            var ground = Layer("Ground", content).gameObject.AddComponent<MapGround>();
            ground.raycastTarget = false;
            ground.Texture = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtPaths.MapTextures + "/ground.png");
            view.Ground = ground;
            view.PatchLayer = Layer("Patches", content);
            view.PaddyLayer = Layer("Paddies", content);
            view.FenceLayer = Layer("Pens", content);
            view.FlowerLayer = Layer("Flowers", content);
            view.WaterLayer = Layer("Waters", content);
            view.WaterPrefab = RibbonPrefab(MapWaterPath, "water.png", 4);
            view.PondLayer = Layer("Ponds", content);
            view.ReedLayer = Layer("Reeds", content);
            var road = Layer("Road", content).gameObject.AddComponent<MapRibbon>();
            road.raycastTarget = false;
            road.Texture = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtPaths.MapTextures + "/road.png");
            road.RepeatWidths = 3;
            view.Road = road;
            view.PlankLayer = Layer("Planks", content);
            view.DotLayer = Layer("Dots", content);
            view.ObjectLayer = Layer("Objects", content);
            view.SmokeLayer = Layer("Smoke", content);
            view.DrifterLayer = Layer("Boats", content);
            view.RibbonLayer = Layer("Ribbons", content);
            view.NodeLayer = Layer("Nodes", content);

            view.SpritePrefab = SpritePrefab();
            view.DotPrefab = view.SpritePrefab;
            view.NodePrefab = NodePrefab();
            view.RibbonPrefab = BatchRibbonPrefab();
            view.Sprites = MapSprites();
            view.NodeDone = Spr("map_node_cream");
            view.NodeNext = Spr("map_node_red");
            view.NodeLocked = Spr("map_node_locked");
            view.FlagOpen = Spr("map_flag_yellow");
            view.FlagDone = Spr("map_flag_red");

            var shadow = Node("CraneShadow", content);
            shadow.anchorMin = shadow.anchorMax = new Vector2(0, 1); shadow.pivot = new Vector2(0.5f, 0.5f);
            shadow.sizeDelta = new Vector2(32, 11);   // soft edged art: a little larger than the reference ellipse
            Paint(shadow, UiRole.Shadow, 1, false, "map_shadow");
            view.CraneShadow = shadow;
            var crane = Crane(content, "Crane", 100 / U, true);
            crane.anchorMin = crane.anchorMax = new Vector2(0, 1); crane.pivot = new Vector2(0.5f, 0.5f);
            crane.sizeDelta = new Vector2(100, 64);
            view.Crane = crane;
            view.CraneArt = crane.Find("Art").GetComponent<Image>();
            view.CraneUp = Spr("crane_red_up");
            view.CraneDown = Spr("crane_red_down");

            // paper clouds over the levels not made yet: a band, its paper puffs and the ribbon note
            var cloud = Node("Clouds", content);
            cloud.anchorMin = cloud.anchorMax = new Vector2(0, 1); cloud.pivot = new Vector2(0, 0);
            var cimg = cloud.gameObject.AddComponent<Image>();
            Kit(cimg, Flat);
            cimg.color = Hex("#f3eadb"); cimg.raycastTarget = false;
            var puffs = Node("Puffs", cloud);
            puffs.anchorMin = puffs.anchorMax = puffs.pivot = Vector2.zero;
            puffs.sizeDelta = Vector2.zero;
            view.PuffLayer = puffs;
            var note = Node("Note", cloud);
            note.anchorMin = note.anchorMax = new Vector2(0.5f, 0); note.pivot = new Vector2(0.5f, 0.5f);
            note.sizeDelta = new Vector2(300, 24);
            var nimg = Paper(note, UiRole.Text, "paper_ribbon", 1.1f * U, true);
            view.CloudButton = note.gameObject.AddComponent<Button>();
            view.CloudButton.targetGraphic = nimg;
            var nt = Node("Text", note); Stretch(nt);
            view.CloudNote = Label(nt, UiRole.Surface, 11 / U, FontStyles.Bold, "-");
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

        /// <summary>An empty world-unit layer under the map content, top-left anchored.</summary>
        static RectTransform Layer(string name, Transform parent)
        {
            var rt = Node(name, parent);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = Vector2.zero; rt.sizeDelta = Vector2.zero;
            return rt;
        }

        /// <summary>The one pooled scenery sprite: a raycast-free Image; MapController sets sprite, size and pivot.</summary>
        static Image SpritePrefab()
        {
            var go = new GameObject("MapSprite", typeof(RectTransform), typeof(Image));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0.5f, 0.06f);
            var img = go.GetComponent<Image>();
            img.sprite = Spr("map_dot"); img.raycastTarget = false;
            var p = PrefabUtility.SaveAsPrefabAsset(go, MapSpritePath);
            Object.DestroyImmediate(go);
            return p.GetComponent<Image>();
        }

        static MapRibbon RibbonPrefab(string path, string texture, float repeat)
        {
            var go = new GameObject("MapWater", typeof(RectTransform), typeof(CanvasRenderer));
            go.layer = LayerMask.NameToLayer("UI");
            var r = go.AddComponent<MapRibbon>();
            r.raycastTarget = false;
            r.Texture = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtPaths.MapTextures + "/" + texture);
            r.RepeatWidths = repeat;
            var p = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return p.GetComponent<MapRibbon>();
        }

        /// <summary>The ribbon between batches: dark paper ribbon, label in paper colour (batchRibbon of the reference).</summary>
        static MapBatchRibbon BatchRibbonPrefab()
        {
            var go = new GameObject("MapBatchRibbon", typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(84, 20);
            var r = go.AddComponent<MapBatchRibbon>();
            r.Rect = rt;
            r.Paper = Paper(rt, UiRole.Text, "paper_ribbon", 1.1f * U);
            var t = Node("Text", rt); Stretch(t);
            r.Label = Label(t, UiRole.Surface, 10 / U, FontStyles.Bold | FontStyles.UpperCase, "Batch 2");
            var p = PrefabUtility.SaveAsPrefabAsset(go, MapRibbonPath);
            Object.DestroyImmediate(go);
            return p.GetComponent<MapBatchRibbon>();
        }

        /// <summary>Every sprite of Art/UI/Map (generated with the Codex CLI, cut by ArtRef/tools/cut_batch2.py).</summary>
        static Sprite[] MapSprites()
        {
            var list = new System.Collections.Generic.List<Sprite>();
            foreach (var guid in AssetDatabase.FindAssets("t:Sprite", new[] { ArtPaths.UI + "/Map" }))
            {
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid));
                if (sp != null) list.Add(sp);
            }
            return list.ToArray();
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
            sh.sizeDelta = new Vector2(40, 20); sh.anchoredPosition = new Vector2(3, -6);
            it.Shadow = Paint(sh, UiRole.Shadow, 1, false, "map_shadow");
            var face = Node("Face", disc);
            face.sizeDelta = new Vector2(34, 34); face.anchoredPosition = new Vector2(0, -1);
            it.Face = face.gameObject.AddComponent<Image>();
            it.Face.sprite = Spr("map_node_cream"); it.Face.preserveAspect = true; it.Face.raycastTarget = false;
            var num = Node("Number", disc);
            num.sizeDelta = new Vector2(30, 28);
            it.Number = Disp(Label(num, UiRole.Text, 16 / U, FontStyles.Bold, "1"));
            var best = Node("Best", rt);
            best.anchoredPosition = new Vector2(0, -27); best.sizeDelta = new Vector2(36, 12);
            Paint(best, UiRole.Surface, 0.95f);
            var bt = Node("Text", best); Stretch(bt);
            it.BestText = Label(bt, UiRole.PositiveText, 8.5f / U, FontStyles.Bold, "0:00.0");
            it.Best = best.gameObject;
            // gate flag every fifth level: pole foot at the disc's upper right (the art is pole + cloth)
            var flag = Node("Flag", rt);
            var fs = Spr("map_flag_yellow");
            float fh = 30, fw = fs != null ? fh * fs.rect.width / fs.rect.height : 16;
            flag.pivot = new Vector2(0.1f, 0); flag.anchoredPosition = new Vector2(12, 6); flag.sizeDelta = new Vector2(fw, fh);
            it.FlagCloth = flag.gameObject.AddComponent<Image>();
            it.FlagCloth.sprite = fs; it.FlagCloth.raycastTarget = false;
            it.Flag = flag.gameObject;
            var p = PrefabUtility.SaveAsPrefabAsset(go, MapNodePath);
            Object.DestroyImmediate(go);
            return p.GetComponent<MapNodeItem>();
        }
    }
}
